# 🏗️ BoxBox - Architecture

> 🚦 The design below is decided and implementation is starting. See the [roadmap](roadmap.md) for what comes first.

## 🗺️ Overview

BoxBox is one .NET 11 process on the player's PC. It receives the game's UDP telemetry, parses it into BoxBox's own model, keeps the live session in memory, records it to disk and serves a React web client to any browser on the local network, pushing live updates over SignalR.

```mermaid
flowchart LR
    GAME["🎮 Game"] -- "UDP" --> LISTENER

    subgraph APP["BoxBox process (.NET 11)"]
        LISTENER["UDP listener"] --> PARSER["Parser for the packet format"]
        LISTENER --> RECORDER["Recorder"]
        REPLAY["Replay"] --> PARSER
        PARSER --> STORE["Session store"]
        STORE --> HUB["SignalR hub"]
        STORE --> DB[("SQLite")]
        STORE -.-> SIMS["Simulations (later)"]
        HTTP["HTTP server"]
    end

    RECORDER --> FILES[("Session files")]
    FILES --> REPLAY
    HUB --> BROWSERS["📱 Browsers on the network"]
    HTTP -- "web client" --> BROWSERS
```

---

## 🧱 One Process

The UDP listener, the parsers, the session store, the recorder, SQLite storage, the SignalR hub and the HTTP server all run in one process and talk through in-process calls. The process serves one web client, and each device chooses its mode. There is no app window: launching opens the web client in the default browser. BoxBox runs as a single instance, so a second launch opens the web client again rather than starting another process.

**Why**: a player installs one thing, with no message broker, database server or containers to run beside it, and the 60Hz path has no network hops or serialisation between components. A browser is needed for tablets anyway, so an app window would be a second user interface for the one screen that already has a browser.

**Trade-off**: with no window, the tray icon in the roadmap's Running and quitting is what shows BoxBox is running. It needs a native UI on each OS, which means a cross-platform UI library, such as Avalonia's `TrayIcon`, for one small piece of the app. GNOME hides tray icons unless an extension is installed, so there the web client's Quit is the fallback.

---

## 📁 Projects

The process is built from four projects. `BoxBox`, `BoxBox.Telemetry` and `BoxBox.Domain` exist so far: `BoxBox.Storage` is created when its first code needs it, with a test project beside it, as `BoxBox.Tests` sits beside the host.

| Project | Holds | References |
|---------|-------|------------|
| `BoxBox.Domain` | BoxBox's own model of a race and the engineer's calculations, with no I/O | Nothing |
| `BoxBox.Telemetry` | Everything that touches packet bytes: receiving, header checks, a parser for each packet format, the recording format, and recording and replay, over sockets and streams. Packet types are internal | Domain |
| `BoxBox.Storage` | SQLite and the lifecycle of recording files. Database types are internal | Domain |
| `BoxBox` | The host: the session store, notifications, networking, the HTTP server, the SignalR hub and the tray. It keeps its name, so `BoxBox.exe` and its paths don't change | All three |

Each parser maps a packet to a domain update. Telemetry emits those updates, with a session start before each new session, as session changes, and the session store applies them to the live session. The host connects the two, so Telemetry and the session store never reference each other.

Telemetry's public entry is `TelemetryListener`, built from internal parts that each do one job: a receiver, the recorder and a router that turns packets into session changes.

Development tools sit in `tools/`, apart from the app. `BoxBox.Play` plays a recording into BoxBox and references only Telemetry, using its public replay. `BoxBox.Schema` writes the JSON Schema of what the live hub sends, which the web client's types are generated from, so it references the host. The app never references a tool, and the installer never includes one.

**Why**:

- The domain and the parsers are tested without I/O.
- Internal packet and database types mean the compiler, not review, keeps them in their projects: nothing outside Telemetry can see a packet, so a new game adds a parser without touching anything else, as [Game Versions](#-game-versions) describes.
- Tools need parts without the whole app: the track outline generator in Track Data needs Telemetry, but not the live session.
- Creating projects only when code needs them leaves no empty projects to maintain.

**Trade-off**: the live session sits beside web hosting in the host. An Application project is extracted only if a second host needs it.

---

## 🔤 Languages

C# everywhere for now. C++ arrives later for the simulation core only, built as a native library and called from C# through `[LibraryImport]`. The core is pure: no I/O, no threads and no global state. C# passes data in and gets results back.

**Why**: one language keeps the first milestone simple, and parsing and serving telemetry at 60Hz doesn't need C++. Simulations are numeric loops run many times over, where C++ gives control of memory layout and SIMD. `[LibraryImport]` generates the marshalling code at compile time, so it works with trimming and native AOT, unlike `[DllImport]`, which marshals at run time. A pure core leaves threads, cancellation and I/O to C#, so the boundary is plain data with no callbacks or shared lifetimes, and the core can be tested on its own.

---

## 🐧 Cross-platform

Nothing Windows-native: no WPF, WinForms, registry or Windows-only APIs, and the tray icon comes from a cross-platform library. Everything builds and tests on Linux. Releases go out for Windows first, then Linux, then macOS on demand.

**Why**: development and CI work on any OS, and one codebase serves every platform. Windows comes first because that is where PC players run the game.

---

## 📦 Packaging

BoxBox is published self-contained, carrying its own .NET runtime, and packaged with [Velopack](https://velopack.io). On Windows the installer is per user: it installs into `%LocalAppData%` with no admin prompt. [Contributing](../.github/CONTRIBUTING.md#installer) shows how to build it.

**Why**:

- Self-contained means a player installs one thing, with no .NET runtime to find and install first, and BoxBox always runs on the runtime it was tested with.
- Velopack builds Windows and Linux packages from any OS, so the installer builds on Linux like everything else. macOS packages need a Mac, but come from the same tool, so one tool covers every platform in the release order above.
- Velopack also handles updates, with delta packages and a release feed, which the roadmap's update check builds on.

**Trade-off**: the runtime makes the installer about 60 MB, where a build that relied on an installed .NET would be a few MB.

---

## 🎮 Game Versions

Each packet format, given by `m_packetFormat` in every packet's header, has its own parser, which maps into BoxBox's own model. Nothing past the parser reads packet structures. Recordings keep their packet format and replay through the parser for that format.

One data file lists the supported games and, for dropped ones, the last release that supported them. The app and the website both read it.

**Why**: a new game adds a parser rather than changing an existing one, so supporting a new game doesn't drop an old one, and old recordings stay readable. With one data file, the app and the website can't disagree about what is supported.

---

## 📶 Live Data

The session store combines what the game sends into one live session, once, in the app, and every device sees that session. It reaches browsers over SignalR in two ways:

- **Fast data**, such as positions, speeds and gaps, goes as a snapshot of the current values on a fixed tick.
- **Slow data**, such as events, lap records and notifications, is pushed once when it changes, rather than on every tick.

A device that connects gets the current state first, so one that reconnects catches up from it rather than from the messages it missed.

Each device asks for its next message once it has the last, and gets whatever has changed since, so a slow device skips ticks rather than working through a queue of old ones.

**Why**:

- Combining once means the engineer's calculations run once rather than in every browser, and every device agrees.
- The game sends many packet types at up to 60Hz. A fixed tick gives browsers a steady rate that a tablet on Wi-Fi can keep up with, whatever the game sends, and each snapshot replaces the last, so one that arrives late or not at all costs nothing.
- Slow data changes rarely, so pushing it only when it changes keeps it off the tick.
- Catching up from the current state means the server keeps no history of messages to replay.
- Asking for each message, rather than having them pushed, keeps network buffers from filling with old snapshots: a pushed stream left a paused browser hundreds of stale messages to work through once it resumed.

**Trade-off**: fast data reaches browsers up to one tick late, a device whose round trip takes longer than a tick gets fewer snapshots, and each snapshot resends values that haven't changed.

---

## 🧵 Threading

The order of importance is the game, then the live loop, then simulations, then Factory.

- **The live loop** receives, parses, updates the session store and pushes to clients. It is the only writer of the live session: it builds a new immutable session for each update and swaps it in, so readers on other threads take the current one without a lock.
- **Simulations** run on their own worker threads, capped in number by the simulation preset so they never take every core, at low priority. They never hold anything the live loop waits on.
- **Factory** reads recordings in its own short-lived sessions on low-priority workers, below simulations. It shares only Telemetry's replay and parsers and the domain code with the live loop, never the live session. The work runs on the PC, whichever device is viewing Factory.
- **Auto-pause**: when the live loop falls behind, measured by its own backlog of unprocessed packets, simulations and Factory pause until it catches up. Factory has no pause of its own, so it carries on during a race when the game runs on another device.

**Why**: when BoxBox shares a PC with the game, the game's frame rate and the live feed matter more than a simulation or a lap review finishing sooner. BoxBox can't reserve cores for the game, because the OS scheduler decides that, so it limits what it takes instead. Pausing on the live loop's backlog, rather than whenever a race is live, lets Factory use a PC the game isn't running on. Factory's sessions share code with the live loop but no state, so reading a recording can never block or change the live session.

**To verify when built**: per-thread priority may have no effect in .NET on Linux, so the thread cap and auto-pause are the levers that work everywhere.

---

## 💾 Storage

- **SQLite** holds the session index, lap summaries and settings. Lap summaries are always kept.
- **Full telemetry** is recorded as the raw packets, compressed with Zstandard, in a folder per recording holding a telemetry file and an identity file. Every name from Participants and Lobby Info goes in the identity file, which shares a recording ID with the telemetry file.
- **The current session** is recorded into `Recordings/Unsaved`. Keeping a race moves its folder out of `Unsaved`, and what isn't kept is deleted.
- **Memory** holds full detail only for recent laps.

**Why**:

- SQLite is embedded and keeps everything in one file, with no server to install.
- Lap summaries are small, and they are what history and lap review need most.
- Raw packets are compact, can be parsed again when a parser improves, and are exactly what replay and tests read.
- Player names are personal data, often other people's from online lobbies. Keeping identity apart means a recording can be exported, shared or committed as test data without them.
- Full telemetry for a race is large, so it is kept only when asked for.
- Bounding memory stops a long race growing without limit.

---

## 📡 Networking

- The UDP listener uses a configurable port. It listens on loopback only until the player says the game runs on another device, then on the network too, receiving from every source, so a game on the same PC and a console on the network can both send without changing anything.
- BoxBox asks the game to send unicast: to `127.0.0.1` when it runs on the same PC, otherwise to the PC's local network address, which the app shows. On the network it also receives the game's broadcast mode, so a player who chose broadcast still gets their race.
- Each packet's source address tells BoxBox whether the game is sharing its PC.
- The HTTP server, which serves the web client and the SignalR hub, listens on loopback only until another device needs it, such as when either QR code is shown, then on the network too. It serves plain HTTP.
- The web port is 80, then 20780, then any free port, and is remembered between runs. The player can choose it in Settings, and if it ever has to move, the PC shows the new address.
- BoxBox announces itself on the network as `boxbox.local` over mDNS, and always shows its IP address too.
- Requests with an unknown Host header are refused.
- Listening on the network brings up Windows' own firewall prompt, after a screen in BoxBox that explains it. BoxBox never runs as administrator, as [Packaging](#-packaging) installs it per user: the prompt is Windows asking once to let it through.
- Notifications are in-page, pushed over SignalR: a banner, a colour flash and an optional sound. They are never the device's own system notifications.

**Why**:

- On the same PC, loopback keeps telemetry off the Wi-Fi entirely, and Windows' firewall doesn't filter loopback, so a player with one PC never sees the firewall prompt, and everyone else sees it only once they know what it's for.
- Broadcast sends every packet to every device on the network at up to 60Hz; unicast reaches only BoxBox.
- A configurable UDP port avoids clashes with other telemetry tools.
- Port 80 gives an address with no port to type, and keeping the port keeps bookmarks and home-screen shortcuts working.
- A name survives the router handing the PC a new address, but not every device or browser resolves `.local` names, so the address is always there too.
- Refusing unknown Host headers stops DNS rebinding, where a website points its own name at BoxBox to reach it through the player's browser.
- A home network has no certificate for HTTPS, and browsers allow system notifications and screen wake lock only in a secure context, so notifications have to live in the page.

**Trade-off**: allowing the firewall prompt needs an admin account or password once. Without it, everything on the PC still works, and only other devices are shut out.

---

## 🔐 Pairing

Once BoxBox listens on the network, anyone on it can open the web client and watch. Two QR codes bring other devices in:

- **Sharing**: any device showing BoxBox can show a QR code, with the address written out, that opens BoxBox on another device to watch.
- **Pairing**: only the PC shows this one, in Settings. It carries a single-use code that expires after a few minutes and gives the device a pairing token.

Changing anything, such as settings or recordings, needs a pairing token, and the server checks it on every action that changes state. The PC running BoxBox is trusted for requests over loopback, so the server also checks the Origin of every request that changes state, the SignalR handshake included, and refuses any from another site.

**Why**:

- Watching takes a guest one scan, while changing things stays with the devices the player paired at the PC.
- A pairing QR code that is photographed or passed on is useless once used or a few minutes after it was shown.
- Without the Origin check, any website open on the PC could act as it.

**Trade-off**: the token travels over plain HTTP, so anything that can read traffic on the network can copy it. Pairing stops a guest on the sofa from changing things; it does not stop a hostile device on the network. That fits a home network, and BoxBox is not meant to be reachable beyond one. See the [security policy](../.github/SECURITY.md) for what counts as a vulnerability.

---

## ⏺️ Record and Replay

The receiver and the recorder run from the app's start to its stop, whatever the live loop does. The recorder writes every packet it receives to the session's recording, on its own path from the receiver, so a stalled live loop and a slow disk never hold each other up. A recording closes after 30 seconds without packets, so an idle app holds no files open, and a session that carries on afterwards starts a new recording. A new session is decided once, on the receive side, and travels with every packet, so a new session ID starts a new live session and a new recording together. Replay reads a recording, makes the same session decision and feeds its packets through the same parser path as the UDP listener, so nothing downstream can tell replay from live. Committed recordings double as test data.

**Why**:

- The game can't run in CI, and the only faithful test data is the game's own output.
- Deciding sessions in one place means the session store and the recorder can't disagree, even when the live loop's backlog drops the packet that started a session.

**Trade-off**: the live loop isn't restarted yet, so a bug that escapes it stops the app. Restarting it comes with rebuilding the live session from its recording.

---

## 🗺️ Track Data

Each circuit has a committed track file holding its outline in the game's own world coordinates, its corner numbers and names (such as Copse at Silverstone), and which corner numbering it follows. A tool generates the outline from recorded races: the Motion packet carries every car's position, so the AI cars' laps trace the circuit. Corner numbers and names are added to the same file. For a circuit with no file yet, BoxBox traces an outline at run time from the first complete lap.

**Why**: maps are right from the first lap rather than after one, the outline lines up with live positions with no conversion, and corners get a home for the circuit map and distance axes, as they aren't in the game's data. Names live in data rather than code, because some are sponsor names that change.

---

## 🌍 Website

The website, boxboxhq.racing, is built from `site/` in this repo.

---

## 🌿 Git, Versioning and Releases

See [Contributing](../.github/CONTRIBUTING.md) and [Releasing](releasing.md).
