# 🗺️ BoxBox - Roadmap

## 📋 How Work Is Planned

The current milestone on GitHub holds the issues needed to finish it. Everything else lives in the backlog: open issues with no milestone, picked up in any order. This roadmap describes direction and scope; the issues are the source of truth for individual tasks.

---

## 🏁 Current: Lights Out

**Goal**: install BoxBox, play a race, follow it live on the PC or a tablet, then review your laps.

### 🎯 In Scope

- **Game telemetry**: receiving UDP and parsing F1 25 with the 2026 Season Pack, as described in the [spec](specs/f1-25-season-pack-2026.md)
- **Setup**: the first launch asks where the game runs (the same PC, another PC or a console) and shows the game settings to match, with the address to type in when the game runs elsewhere. The answer can be changed in Settings, for a player with a wheel on the PC and a controller on the sofa
- **Connecting a tablet**: a QR code opens BoxBox on a tablet and pairs it, so it can change things as well as watch
- **Driving mode**: glanceable, tablet-first and touch-first, with alerts
- **Pit wall mode**: everything live, tablet-first and touch-first for someone sitting beside the driver, drilling down rather than packing everything onto one screen
- **Factory mode**: history and lap review, big screen first
- **Record and replay**: every session is recorded as it runs and lap summaries are always kept. "Keep this race" saves full telemetry at any time, and the player is asked after each race
- **Storage page**: space used, with delete and export
- **Running and quitting**: a tray icon shows BoxBox is running, with Open BoxBox and Quit. The web client can quit too, offering first to keep the session in progress. Starting at login is off unless the player turns it on
- **Settings**
- **Troubleshooting docs** for when nothing arrives

### 🚫 Not in This Milestone

- Simulations
- Session types other than races
- Games other than F1 25 with the 2026 Season Pack

**Outcome**: a player installs BoxBox, races, follows the race on a tablet beside the wheel, and reviews their laps afterwards.

---

## 🔭 After That

Direction only, nothing committed. Each idea becomes a backlog issue when it is ready to be worked on.

### 🧪 Simulations

Simulations run under presets for how much of the PC they may use: High, Light, Off and Dedicated. The default follows where the game is actually running: Light when it shares the PC, Dedicated otherwise. Heavy maths goes in the C++ core.

- **Monte Carlo race strategy**: thousands of race rollouts per candidate strategy, for live pit calls, pit wall what-ifs and reviewing strategy after the race
- **Rival pace estimation**: a Kalman filter estimating each rival's underlying pace and degradation from noisy lap times
- **Tyre thermal model**: surface, carcass and inner temperatures run a few laps ahead, checked against the game's own tyre temperatures
- **Vehicle frames and g-g plot**: motion converted into the car's own frame, for a g-g plot in Factory and car orientation on the circuit map
- **Setup scenarios**: a lap simulation calibrated from your own laps, for trade-offs such as downforce against top speed, once the tyre model shows that calibrating against game data works
- **Trained models**: degradation and lap time models trained offline in Python and run in the app through ONNX Runtime

Every model is checked against game data and regression-tested against recordings.

### 📻 Driving and Pit Wall

- **"Box box" button**: the pit wall taps it and the call flashes on the driver's tablet
- **Radio voice**: alerts read aloud like a race engineer, through the browser's built-in speech, chosen per device
- **Strategy alerts**: undercut window open, a rival on unusually fresh tyres, degradation worse than expected
- **Quick actions, keyboard shortcuts and controller bindings**
- **Wheel button actions**: BoxBox actions on the wheel, through the game's UDP Action buttons
- **Restricted telemetry**: rivals' zeroed data shown as unavailable rather than as zeroes
- **Data quality indicator**: counts of invalid values from the game
- **Units**: km/h or mph and °C or °F, seeded from the game's own settings

### 🏭 Factory

- **Lap comparison**: against your best lap or a friend's recording, and against a time trial rival's times and sectors, as the game sends no leaderboard traces
- **Frame stepping**: one packet at a time when comparing laps
- **Corners**: numbers and names on the circuit map and on a shared lap distance axis with sector boundaries
- **Long sessions**: downsampling for Factory charts
- **Per-lap storage**: full detail kept for the laps you choose rather than whole races

### 🎮 Sessions and Games

- **More sessions**: practice, qualifying and time trial
- **More games**: newer F1 games, EA SPORTS WRC, and other racing games whose data fits BoxBox's model (rally and bikes need changes to it)
- **Real F1 data** from OpenF1, later still

### 🌐 Website and Feedback

- **Website**: landing page, download, compatibility table, getting started, troubleshooting, a simulation settings guide and what's new
- **Feedback without GitHub**: bug and idea forms on the website and in the app that post to Discussions
- **Update check**: the app says when a new release is out
- **Streaming overlay**: a page made for OBS as a browser source

### 🧬 Shared Race Data

- **Opt-in race data sharing** to train the models: off by default, anonymised before upload, and deleted after a stated retention period

### 🚀 Releases

- **1.0**: code signing and the first stable release
- **Linux and macOS installers** when there's demand
