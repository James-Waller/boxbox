# 🔐 Security Policy

## Supported Versions

Security fixes go into the latest release only. There are no releases yet.

---

## Reporting a Vulnerability

**Please do not report security vulnerabilities through public issues or discussions.**

Report them privately through GitHub's private vulnerability reporting:

1. Open the [Security tab](https://github.com/James-Waller/boxbox/security) of this repository
2. Choose **Report a vulnerability**

---

## What to Include

- A clear description of the vulnerability
- Steps to reproduce it
- The potential impact, such as changing settings without pairing or reading files outside BoxBox's own
- Any suggested mitigations, if you have them

---

## What to Expect

BoxBox is a volunteer project, so reports are handled on a best-effort basis, with no guaranteed response time. Each report is:

- **Acknowledged** as soon as it's seen
- **Assessed** for severity and impact
- **Credited** in the release notes once it is fixed, if you'd like that

---

## Scope

BoxBox is a local app: it receives game telemetry on the player's PC and serves a web client to devices on the same network. The [architecture](../docs/architecture.md) describes how networking and pairing work. Areas of particular concern:

- 📡 Malformed or hostile UDP packets that crash BoxBox or run code through its parsers
- 🔑 A device changing settings, recordings or anything else without pairing, or guessing a pairing token
- ⏺️ Crafted recording files that crash or exploit BoxBox when replayed or imported
- 📁 Exports, imports or the Storage page reading or writing files outside BoxBox's own folders
- 🧨 Script injection through text from the game, such as player names from online lobbies, shown in the web client
- 🌐 BoxBox being reachable from outside the local network without the player choosing that

---

## Out of Scope

- Watching a session without pairing: anyone on the local network can watch by design
- Reading traffic on the local network, including copying a pairing token: BoxBox serves plain HTTP on a home network by design, as described in the architecture
- Vulnerabilities in third-party dependencies (report those upstream)
- Attacks that need physical or administrator access to the player's PC
- Social engineering
