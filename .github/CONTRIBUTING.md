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
- **installer** builds the installer. To try a pull request, download the Setup.exe from the Artifacts section of the run's summary page, where it's kept for 14 days.
- **secrets** scans the pull request's commits with [gitleaks](https://github.com/gitleaks/gitleaks).

[Pull Request](workflows/pull-request.yaml) checks the title, as [Format](#format) describes, and the branch name, linked issue and tasks, as [Branches and Pull Requests](#-branches-and-pull-requests) describes. Each check runs even if an earlier one fails, so one run reports every problem. Pull requests from the bots in `EXEMPT_BOTS` skip every check but the title.

---

## 🌿 Branches and Pull Requests

- `main` is the only long-lived branch. Work on a short-lived branch from `main` named `<type>/<short-description>`, using a commit type below and a lower-case kebab-case description, such as `feat/udp-listener` or `docs/troubleshooting`.
- Keep pull requests focused, one logical change each. Fill in the [template](pull_request_template.md), and delete any section whose prompt says to when it doesn't apply.
- Pull requests are squash merged, and the title becomes both the commit message on `main` and the release note, so write it in Conventional Commits form.
- A pull request whose type releases must close an issue, with `Closes`, `Fixes` or `Resolves #N` in its description.
- Whatever its type, every task must be complete, both in the pull request's description and in any issue it closes, such as a Job Card's Done When. Each Manual Checks task is marked complete once it passes. The reviewer marks the issue's tasks and the Review tasks complete during review.
- Mark the issue's tasks complete first. Marking a task complete in the pull request edits its description, which re-runs the Pull Request check by itself, but marking one complete in an issue doesn't, so the check must then be re-run by hand.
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

The build enforces the C# conventions in [.editorconfig](../.editorconfig), and `npm run lint` the TypeScript ones in [eslint.config.js](../web/eslint.config.js), so `dotnet format` and lint tell you what's wrong. Review checks the few the tools can't, listed below.

### 🔷 C#

C# follows the [Microsoft C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions). On top of what the build checks:

- String interpolation over concatenation
- `using` statements over `try/finally` for `IDisposable` cleanup
- Expression-bodied members for simple one-liners

### 🟦 TypeScript / React

Web client code follows [typescript-eslint](https://typescript-eslint.io/)'s configs, React's [Rules of React](https://react.dev/reference/rules) and [Prettier](https://prettier.io/). On top of what lint checks:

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

## ✍️ Writing, Comments and Files

- Use British English spelling and terminology in comments, docs and UI text. Keep external identifiers as they are (e.g. CSS `color`, library APIs).
- Headings, table headers and form field labels use Title Case, with short joining words such as and, of, the, to, in and for in lower case unless they come first, as in `How to Make It Happen`. Commit messages, pull request titles and labels keep their own conventions.
- Do not use em dashes (—). Use a spaced hyphen instead, as in `this - that`.
- Do not hard-wrap prose in Markdown and plain text files. Write each paragraph or list item as a single line and let the editor wrap it. Files a formatter owns, such as HTML, TSX, CSS and YAML, follow its output, prose included.
- Docs describe what exists. Plans live only in [the architecture](../docs/architecture.md) and [the roadmap](../docs/roadmap.md).
- Keep docs close to what they describe, and update the relevant README when behaviour changes.
- Give every fact one home, and link to it from anywhere else rather than repeating it.
- Don't copy lists that live in code or config, such as test values or enum members, into docs, as copies go stale. Name the file and, where it helps, the constant or section.
- Code carries its meaning in names: types, members, variables, constants and test names. C#, TypeScript, JavaScript, CSS and HTML have no comments, including XML doc comments and TODOs, as a TODO is an issue. In CSS, name magic numbers as custom properties.
- The exception is a workaround: code that deliberately does something other than the obvious because something outside it is wrong, such as a value the spec has swapped or a bug in a tool. Start the comment with `Workaround:`, say what's wrong, and link the issue that tracks it, ours or upstream, so it can come out when that's fixed. If there's no issue yet, open one. `git grep "Workaround:"` lists them all.
- Config files can't name their reasons, so a short comment may explain a non-obvious setting: why, never what, ideally one line. This covers workflows, `dependabot.yaml`, `cliff.toml`, `wrangler.jsonc`, `.editorconfig`, MSBuild files, git and ignore files, and config written as code, such as `eslint.config.js` and `vite.config.ts`.
- Where a format has no comments, such as `package.json` or a JSON `.prettierrc`, the reason lives in the pull request that made the change.
- Generated files, such as `web/src/components/ui/`, keep their own comments. So do the prompts in issue and pull request templates, which `/pr` follows, and the version after a pinned action's SHA, which Dependabot keeps current.
- Docs name three roles: the developer, who makes a change; the reviewer, who reviews its pull request; and the owner, who alone merges, releases, changes repository settings and enforces the Code of Conduct. Committed Claude Code files, such as `CLAUDE.md` and anything in `.claude/`, use them too, never a name or "the user".
- YAML files use `.yaml`, never `.yml`. The exception is files whose name GitHub fixes, such as `.github/ISSUE_TEMPLATE/config.yml` and the discussion forms in `.github/DISCUSSION_TEMPLATE/`.

---

## 🔐 Security

If you discover a security vulnerability, please follow the process in [SECURITY.md](SECURITY.md) rather than opening a public issue or discussion.
