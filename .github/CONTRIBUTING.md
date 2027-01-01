# 🏎️ Contributing to BoxBox

Thanks for wanting to help with BoxBox! Whether this is your first contribution or you've been coding for years, you're welcome here.

This guide is an overview of the repo: how to build and test BoxBox, the conventions we follow, and the checks a pull request goes through. It doesn't walk through how the code works, so if anything in the code or this guide is unclear, ask in [Discussions](https://github.com/James-Waller/boxbox/discussions) and we'll gladly help. [The architecture](../docs/architecture.md) is a good place to start for how BoxBox is designed.

Bug reports and ideas start in Discussions too, as [Getting Help](SUPPORT.md) describes. Issues and pull requests come from collaborators, and GitHub enforces that. If you'd like to contribute code, tell us in Discussions what you'd like to work on, and we can talk about adding you as a collaborator. You're also free to fork BoxBox and take it your own way under its [GPL-3.0 licence](../LICENSE).

Everyone taking part follows the [Code of Conduct](CODE_OF_CONDUCT.md).

---

## 🛠️ Building and Testing

You need the .NET SDK that [global.json](../global.json) names, or a later feature band of the same release. From the repo root:

```bash
dotnet restore
dotnet format
dotnet build
dotnet test
```

- The build treats warnings as errors and enforces code style, so either fails it. `dotnet format` fixes style problems for you.
- `dotnet run --project src/BoxBox` starts the app.

### Web Client

You need the Node.js version that [.nvmrc](../.nvmrc) names. From `web/`:

```bash
npm ci
npm run lint
npm run typecheck
npm run format
npm run build
```

- The app serves the built client, so run `npm run build` before starting the app to see it.
- `npm run types` regenerates [live-message.ts](../web/src/lib/live-message.ts), the web client's types for what the app's live hub sends, from the C# types through [BoxBox.Schema](../tools/BoxBox.Schema). Run it after changing anything the hub sends, and commit the result: CI fails if it's out of date. It needs the .NET SDK too.
- `npm run dev` starts a dev server with hot reload. It forwards `/api` and `/health` to the app, so start the app in a second terminal.

### Installer

Build the web client first, as above, then from the repo root:

```bash
dotnet tool restore
dotnet publish src/BoxBox --configuration Release --runtime win-x64 --self-contained --output artifacts/publish
dotnet vpk "[win]" pack --packId BoxBox --packTitle BoxBox --packVersion 0.0.1-local --packDir artifacts/publish --mainExe BoxBox.exe --runtime win-x64 --icon src/BoxBox/boxbox.ico --noPortable --delta None --outputDir artifacts/installer
```

- `artifacts/installer/BoxBox-win-Setup.exe` installs and starts BoxBox. It's unsigned, so Windows SmartScreen warns first.
- Keep the quotes around `"[win]"`, or the shell reads the brackets as a file pattern.
- `VelopackApp.Build().Run()` must stay the first line of [Program.cs](../src/BoxBox/Program.cs), as Velopack starts the app with its own arguments during install and update.
- Keep vpk, pinned in [.config/dotnet-tools.json](../.config/dotnet-tools.json), at the same version as the `Velopack` package.
- CI and releases run the same steps through the [build-installer](actions/build-installer/action.yaml) action.

### Playing a Recording

`tools/BoxBox.Play` sends a recording to BoxBox's UDP port at the pace it was recorded, as the game would, so every screen can be seen moving without the game. Start the app, then from the repo root in a second terminal:

```bash
dotnet run --project tools/BoxBox.Play -- "<recording folder>"
```

- BoxBox records each session in a folder of its own under `BoxBox/Recordings/Unsaved` in the local application data folder, such as `%LocalAppData%\BoxBox\Recordings\Unsaved` on Windows.
- The recording plays once, then the tool exits. Add `--port <port>` when BoxBox listens on a port other than 20777.
- Names come from the folder's `identity.bbrec`. Without it, names are empty.
- BoxBox records the played session again, like any race.

### Icons

The icons are generated from the SVGs in [assets/brand](../assets/brand) whenever the web client builds or its dev server starts, so they're never committed. `npm run icons` from `web/` generates them on their own.

### Site

The website, [boxboxhq.racing](https://boxboxhq.racing), lives in [site](../site) and deploys on each push to `main` that changes it. From `site/`:

```bash
npm ci
npm run format
npm run check
npm run dev
```

- `npm run check` validates the site with a deploy dry run.
- `npm run dev` serves it at `http://localhost:8787`.

The site doesn't ship to players, so its changes use a type that doesn't release, such as `docs`.

### CI Checks

[CI](workflows/ci.yaml) runs on every pull request, and all its jobs must pass:

- **app**, **web** and **site** run the commands above, with formatting checked rather than fixed.
- **app-windows** builds and tests the app on Windows, where BoxBox ships, leaving the format check to **app**.
- **installer** builds the installer. To try a pull request, download the Setup.exe from the Artifacts section of the run's summary page, where it's kept for 14 days.
- **secrets** scans the pull request's commits with [gitleaks](https://github.com/gitleaks/gitleaks).

[Pull Request](workflows/pull-request.yaml) checks the title, as [Format](#format) describes, and the branch name, linked issue and tasks, as [Branches and Pull Requests](#-branches-and-pull-requests) describes. Each check runs even if an earlier one fails, so one run reports every problem. Pull requests from the bots in `EXEMPT_BOTS` skip every check but the title.

---

## 🌿 Branches and Pull Requests

- `main` is the only long-lived branch. Work on a short-lived branch from `main` named `<type>/<short-description>`, using a commit type below and a lower-case kebab-case description, such as `feat/udp-listener` or `docs/troubleshooting`.
- Keep pull requests focused, one logical change each. Fill in the [template](pull_request_template.md), following each section's prompt, including when to delete the section.
- Pull requests are squash merged, and the title becomes both the commit message on `main` and the release note, so write it in Conventional Commits form.
- A pull request whose type releases must close an issue, with `Closes`, `Fixes` or `Resolves #N` in its description.
- Whatever its type, every task must be complete, both in the pull request's description and in any issue it closes, such as a Job Card's Done When. Each Manual Checks task is marked complete once it passes. The reviewer marks the issue's tasks and the Review tasks complete during review.
- Mark the issue's tasks complete before the pull request's. Completing one in the pull request re-runs the Pull Request check, but completing one in an issue doesn't.
- Only the owner merges.
- `main` requires verified commits. GitHub signs the squash merge, so commits on your branch don't need signing.

---

## 🚀 Versioning

BoxBox follows [Semantic Versioning](https://semver.org/), and the version comes from pull request titles: the types the [Types](#types) table marks as releasing bump it. Merging never releases. The owner releases on demand, as [Releasing](../docs/releasing.md) describes.

---

## 📝 Commit Messages

Commits and pull request titles follow [Conventional Commits](https://www.conventionalcommits.org/).

### Format

```
type(scope)!: short summary in present tense
```

- The scope is optional and names the area changed, as in `fix(deps):`.
- `!` marks a change that breaks something players rely on, such as their recordings, their settings, the supported games or Windows versions, or the ports BoxBox uses, as in `feat!: change the recording file format`. Only a type that releases may carry it. A change that breaks only contributors, such as a new SDK requirement, gets no `!`: say so in the pull request description instead.
- A commit message is the summary line only. Branch commit messages don't reach `main`, so the why goes in the pull request description.

### Types

| Type | When to Use | Releases |
|------|------------|----------|
| `feat` | New functionality | Yes |
| `fix` | Bug fix | Yes |
| `perf` | Performance improvement | Yes |
| `refactor` | Code change with no behaviour change | No |
| `test` | Tests only | No |
| `docs` | Documentation only | No |
| `ci` | CI/CD workflows and pipeline configuration | No |
| `chore` | Maintenance, dependencies, tooling and repo config | No |

`TYPES` and `RELEASING_TYPES` in [pull-request.yaml](workflows/pull-request.yaml) are the list the title and branch name checks enforce.

### Rules

- Use **present tense**: "add feature" not "added feature"
- Keep the summary **under 72 characters**
- No full stop at the end of the summary line

---

## 🏷️ Issues

Issues use the Job Card or Car Trouble template, and get one type label and one size label from the [Labels](https://github.com/James-Waller/boxbox/labels) page, which says what each one means.

Titles are plain English, describing the problem or the work, such as `Lap times freeze after a red flag` or `Show tyre wear on the pit wall`, rather than Conventional Commits.

---

## 🎨 Code Standards

The build enforces the C# conventions in [.editorconfig](../.editorconfig), and `npm run lint` the TypeScript ones in [eslint.config.js](../web/eslint.config.js). Review checks the rest, below.

### 📛 Naming

In C# and TypeScript:

- Methods are verbs that say what they do: `IncrementReceivedCount()`, not `CountReceived()`. Tests and React components are named for what they check or render.
- Properties, fields and constants are nouns that say what they hold, with the unit or kind unless a type already says it: `StopwatchTimestamp`, `FastestPacketsPerSecond`. One holding a function is named like a method: `setTheme`.
- Anything true or false reads as a yes or no: `IsPortAlreadyInUse()`, `ListenOnNetwork`.
- `Try` marks an operation that can fail without throwing: `TryOpen()`, `tryStoreTheme()`.
- A value whose meaning isn't obvious gets a named type, such as a delegate or record, rather than an `Action`, `Func` or tuple: `ReportState`.
- Each stage has its own word: a datagram on the socket, a packet once received (`ReceivedPacket`), and BoxBox's model once parsed.

### 💬 Comments

- C#, TypeScript, JavaScript, CSS and HTML have no comments, not even XML doc comments or TODOs: a TODO is an issue. In CSS, name magic numbers as custom properties.
- The exception is a workaround for a fault outside the code, such as a spec error or a tool's bug: start it with `Workaround:`, say what's wrong and link the issue tracking it, ours or upstream.
- Config files, including config written as code such as `eslint.config.js`, may give a short reason for a non-obvious setting: why, never what. Where a format has no comments, such as `package.json`, the reason goes in the pull request.
- Generated files, template prompts and the version after a pinned action's SHA keep their comments.

### 🧱 Boundaries

[The architecture](../docs/architecture.md#-projects) says what each project may hold and reference.

- Types are internal, like `PacketRouter`, unless another project uses them. Test classes and the fixtures they take must be public.
- Production code has no members only tests use, except an internal constructor for passing in dependencies, as in `TelemetryListener`. Tests reach internals through `InternalsVisibleTo`, and keep helpers such as `RunningListener` in test projects.
- A library's root holds its public API, except `BoxBox.Domain`, which is all public and grouped into folders by role. Internal types sit in folders named by their job, such as `Receiving` in `BoxBox.Telemetry`.

### 🔷 C#

C# follows the [Microsoft C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions). On top of what the build checks:

- String interpolation over concatenation
- `using` statements over `try/finally` for `IDisposable` cleanup
- Expression-bodied members for simple one-liners

### 🟦 TypeScript / React

Web client code follows [typescript-eslint](https://typescript-eslint.io/)'s configs, React's [Rules of React](https://react.dev/reference/rules) and [Prettier](https://prettier.io/). On top of what lint checks:

- Annotate a variable's type when its line doesn't make it clear, as in `let pending: LiveState = drawn`, and leave it to inference when the line does, as with a literal, a constructor or a comparison
- Function components only, no class components
- Props interfaces named `ComponentNameProps`
- One component per file
- Named exports rather than default exports, except for page components
- File names in kebab-case, as in `app-sidebar.tsx`, matching the files shadcn/ui writes

UI work follows the [brand guide](../docs/brand/README.md).

#### shadcn/ui Components

UI components come from [shadcn/ui](https://ui.shadcn.com/), configured by [components.json](../web/components.json). Add one from `web/` with `npx shadcn add <component>`.

- Everything in `src/components/ui/` is written by `shadcn add`, which overwrites it when a component is re-added. Never edit or rename those files, and to change how a component behaves, wrap it in a component of our own. They're exempt from the conventions above.
- Files that `shadcn init` scaffolded once, such as `src/components/theme-provider.tsx`, are ours, and follow the conventions like any other code.

---

## ✍️ Writing and Files

- Use British English in comments, docs and UI text, keeping external identifiers such as CSS `color`.
- Headings, table headers and form labels use Title Case, with short joining words such as and, of and the in lower case unless first: `How to Make It Happen`.
- Use a spaced hyphen, never an em dash (—): `this - that`.
- Don't hard-wrap Markdown or plain text: one line per paragraph or list item. Files a formatter owns, such as YAML, follow its output.
- Docs describe what exists. Plans live only in [the architecture](../docs/architecture.md) and [the roadmap](../docs/roadmap.md).
- Give every fact one home, close to what it describes and kept current, and link to it rather than repeating it or copying lists from code or config.
- Docs, `CLAUDE.md` and `.claude/` name roles, never people or "the user": the developer, the reviewer and the owner, who alone merges, releases, changes repository settings and enforces the Code of Conduct.
- YAML files use `.yaml`, except where GitHub fixes the name, as in `.github/ISSUE_TEMPLATE/config.yml`.

---

## 🔐 Security

If you discover a security vulnerability, please follow the process in [SECURITY.md](SECURITY.md) rather than opening a public issue or discussion.
