# 🗺️ BoxBox - Roadmap

## 📋 How work is planned

The current milestone on GitHub holds the issues needed to finish it. Everything else lives in the backlog: open issues with no milestone, picked up in any order. This roadmap describes direction and scope; the issues are the source of truth for individual tasks.

---

## 🏁 Current: Lights out

**Goal**: install BoxBox, play a race, follow it live on the PC or a tablet, then review your laps.

### 🎯 In scope

- **Game telemetry**: receiving UDP and parsing F1 25 with the 2026 Season Pack, as described in the [spec](specs/f1-25-season-pack-2026.md)
- **Setup**: the first launch asks where the game runs (the same PC, another PC or a console) and shows the game settings to match, with the address to type in when the game runs elsewhere
- **Connecting a tablet**: a QR code opens BoxBox on a tablet and pairs it, so it can change things as well as watch
- **Driving mode**: glanceable and tablet-first, with alerts
- **Pit wall mode**: everything live
- **Factory mode**: history and lap review, big screen first
- **Record and replay**: every session is recorded as it runs, lap summaries are always kept, and after a race a "Keep this race?" prompt saves its full telemetry
- **Storage page**: space used, with delete and export
- **Settings**, including Quit
- **Troubleshooting docs** for when nothing arrives

### 🚫 Not in this milestone

- Simulations
- Session types other than races
- Games other than F1 25 with the 2026 Season Pack

**Outcome**: a player installs BoxBox, races, follows the race on a tablet beside the wheel, and reviews their laps afterwards.

---

## 🔭 After that

Direction only, nothing committed. Each becomes a backlog issue when it is ready to be worked on.

- **First simulation and the C++ core**, with presets for how much the PC gives to simulations: High, Light, Off and Dedicated. The default follows the setup answer: Light when the game shares the PC, Dedicated otherwise
- **Strategy alerts**, and a "Box box" button from the pit wall to the driver
- **More sessions and games**: practice, qualifying and time trial, and more game versions
- **1.0**: code signing and the first stable release
