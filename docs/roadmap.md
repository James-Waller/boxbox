# 🗺️ BoxBox - Roadmap

## 📋 How Work Is Planned

The current milestone on GitHub holds the issues needed to finish it. Everything else lives in the backlog: open issues with no milestone, picked up in any order. This roadmap describes direction and scope; the issues are the source of truth for individual tasks.

---

## 🏁 Current: Lights Out

**Goal**: install BoxBox, play a race, follow it live on the PC or a tablet, then review your laps.

### 🖥️ Modes

Each mode is for a different person at a different moment, and each device chooses one from the home screen.

- **Driving**: for the driver, glanced at beside the wheel. It gives only new information and tactics the game doesn't give, or gives badly, as notifications timed for the straights, with the latest held on screen and earlier ones a step back away. It never repeats what the game shows. Driving is built last, as everything it shows exists for the Pit wall first
- **Pit wall**: for a race engineer making quick decisions without watching the game. It shows what to decide now, tablet-first and touch-first, drilling down rather than packing everything onto one screen. It may repeat what the game shows, so the engineer never has to watch both screens
- **Factory**: full analysis of past races for finding time, big screen first

### 🎯 In Scope

- **Game telemetry**: receiving UDP and parsing F1 25 with the 2026 Season Pack, as described in the [spec](specs/f1-25-season-pack-2026.md)
- **Restricted telemetry**: rivals' zeroed data shown as unavailable rather than as zeroes
- **Setup**: the first launch asks where the game runs (the same PC, another PC or a console) and shows the game settings to match, with the address to type in when the game runs elsewhere. The answer can be changed in Settings, for a player with a wheel on the PC and a controller on the sofa
- **Home screen**: a big button for each mode, saying who it's for, so nobody changes mode by accident mid-race
- **Sharing and pairing**: any device can share BoxBox with a QR code so others can watch, and the PC pairs a device so it can change things too, as [Pairing](architecture.md#-pairing) describes
- **Engineer's calculations**: fuel to the flag and tyre life from the player's own burn and wear rates, gap trends to the cars around them, and where they would rejoin after a stop
- **Notifications**: race events, such as the safety car, penalties and retirements, and the engineer's calculations, flashed up on the Pit wall and timed for the straights in Driving
- **Wheel button actions**: BoxBox actions on the wheel, through the game's UDP Action buttons
- **Record and replay**: every session is recorded as it runs and lap summaries are always kept. "Keep this race" saves full telemetry at any time, and the player is asked after each race
- **Storage page**: space used, with delete and export
- **Running and quitting**: a tray icon shows BoxBox is running, with Open BoxBox and Quit. The web client can quit too, offering first to keep the session in progress. Starting at login is off unless the player turns it on
- **Settings page**: where the game runs, the ports, pairing, starting at login and the wheel buttons
- **Troubleshooting docs** for when nothing arrives or a tablet can't connect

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
- **Radio voice**: notifications read aloud like a race engineer, through the browser's built-in speech, chosen per device, with the current notification read again on request
- **Strategy notifications**: undercut window open, a rival on unusually fresh tyres, degradation worse than expected
- **Insight notifications**: conclusions from analysis given to the Pit wall instead of raw charts, such as losing time at a named corner, once corners are in the track files
- **Notification zones**: the player sets where on the lap Driving's notifications arrive
- **Urgent notifications**: ones that can't wait, such as "Box box" near pit entry or a yellow flag just ahead, skip the zones
- **Quick actions, keyboard shortcuts and controller bindings**
- **Data quality indicator**: counts of invalid values from the game
- **Units**: km/h or mph and °C or °F, seeded from the game's own settings

### 🏭 Factory

- **The race in progress**: Factory's analysis of the race while it runs, not only once it has finished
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
