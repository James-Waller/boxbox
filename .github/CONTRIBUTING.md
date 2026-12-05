# 🏎️ Contributing to BoxBox

Thanks for taking an interest in BoxBox! This guide covers how to build and test BoxBox, how changes reach `main`, how releases work, and the conventions for commits, issues, code and writing.

Issues and pull requests come from collaborators only, and GitHub enforces that. Everyone else is welcome in [Discussions](https://github.com/James-Waller/boxbox/discussions), where questions, bug reports and ideas start.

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

- `dotnet format` fixes formatting and code style in place.
- The build treats warnings as errors and enforces code style, as [Directory.Build.props](../Directory.Build.props) and [.editorconfig](../.editorconfig) set, so a style problem fails the build rather than waiting for review.
- Tests use xUnit v3 on Microsoft.Testing.Platform, which `global.json` selects as the runner for `dotnet test`.
- `dotnet run --project src/BoxBox` starts the app in Development, as [launchSettings.json](../src/BoxBox/Properties/launchSettings.json) sets, and it serves until you stop it with Ctrl+C. Outside Development, the app opens the web client in the default browser once it has started, at the address it bound to.

### Web Client

You need the Node.js version that [.nvmrc](../.nvmrc) names. nvm and fnm read it from that file, and so does CI. From `web/`:

```bash
npm ci
npm run lint
npm run typecheck
npm run format
npm run build
```

- `npm run lint` runs ESLint, and `npm run typecheck` runs the TypeScript compiler.
- `npm run format` fixes formatting in place with Prettier, and `npm run format:check` reports what it would change without changing it.
- `npm run build` builds the client into `src/BoxBox/wwwroot`, which git ignores. The app serves it there, and answers any other path without a file extension, outside `/api`, with its `index.html`, so the client's routes survive a reload. Build the client before starting the app to see it.
- `npm run dev` starts Vite's dev server with hot reload, which serves until you stop it with Ctrl+C. It forwards `/api` and `/health` to the app at `http://localhost:5000`, so start the app in a second terminal.
- The favicon is `assets/brand/mark-small.svg` itself, so it follows the browser's light or dark mode through the SVG's media query. The `brandFavicon` plugin in [vite.config.ts](../web/vite.config.ts) serves that one file at `/favicon.svg` in dev and emits it there in the build. Widening `server.fs.allow` wouldn't work instead: the dev server doesn't route a link in `index.html` that points outside `web/` through it, and widening it would expose more of the repo to the dev server.

### Installer

The Windows installer is built with [Velopack](https://velopack.io)'s `vpk` tool, pinned as a local .NET tool in [.config/dotnet-tools.json](../.config/dotnet-tools.json). It builds on any OS. Build the web client first, as above, then from the repo root:

```bash
dotnet tool restore
dotnet publish src/BoxBox --configuration Release --runtime win-x64 --self-contained --output artifacts/publish
dotnet vpk "[win]" pack --packId BoxBox --packTitle BoxBox --packVersion 0.0.1-local --packDir artifacts/publish --mainExe BoxBox.exe --runtime win-x64 --icon src/BoxBox/boxbox.ico --noPortable --delta None --outputDir artifacts/installer
```

- The publish is self-contained, carrying the .NET runtime, so players don't need .NET installed. `RuntimeIdentifiers` in [BoxBox.csproj](../src/BoxBox/BoxBox.csproj) puts the win-x64 runtime packs in the lock file, so a locked restore covers the publish.
- `"[win]"` tells vpk to build a Windows package on another OS. It's quoted because the shell would otherwise read the brackets as a file pattern.
- `--packId` names the install folder and must never change once released, or a new version installs beside the old one rather than updating it.
- `--packVersion` takes a Semantic Versioning version, and vpk rejects anything below 0.0.1.
- `--noPortable` and `--delta None` skip the portable zip and the delta package, which only matter to releases.
- `artifacts/installer/BoxBox-win-Setup.exe` installs into `%LocalAppData%\BoxBox` without admin rights, adds Desktop and Start menu shortcuts, then starts BoxBox. It's unsigned, so Windows SmartScreen warns before running it. Uninstall it from Installed apps in Windows settings.
- `VelopackApp.Build().Run()` must stay the first line of [Program.cs](../src/BoxBox/Program.cs). Velopack runs the app with special arguments during install, update and uninstall, and that call handles them and exits. vpk checks for it when packing.
- Keep the `Velopack` package and the vpk tool at the same version, as Velopack recommends.

### Icons

The exe, installer and web client icons are generated from the SVGs in [assets/brand](../assets/brand) and committed, so building needs no image tools. After changing a brand SVG, regenerate them from `web/`:

```bash
npm run icons
```

[generate-icons.ts](../web/scripts/generate-icons.ts) says which SVG makes each file at which sizes. It renders with [resvg](https://github.com/linebender/resvg), which ignores the SVGs' `prefers-color-scheme` media query and so uses their fallback colours, as the [brand guide](../docs/brand/README.md#how-the-files-are-built) intends. The `.ico` files hold PNG images, which Windows has read since Vista. The SVG favicon isn't generated, as the [web client](#web-client) serves the brand SVG directly.

### Lock Files

Each .NET project has a `packages.lock.json`, and CI restores in locked mode, so it fails when a lock file doesn't match the packages. Package versions live in [Directory.Packages.props](../Directory.Packages.props). After adding, removing or updating a package, run `dotnet restore` and commit the updated lock files with the change.

Local .NET tools are pinned in [.config/dotnet-tools.json](../.config/dotnet-tools.json), which `dotnet tool restore` installs. It stays in `.config/`, where Dependabot looks for it, rather than at the repo root, where `dotnet new tool-manifest` creates it from .NET 10.

The web client's `package-lock.json` works the same way: CI installs with `npm ci`, which fails when the lock file doesn't match `package.json`. Commit the updated lock file with any package change.

### CI Checks

[CI](workflows/ci.yaml) runs on every pull request and every push to `main`, in four jobs:

- **app**: restores in locked mode, checks formatting with `dotnet format --verify-no-changes`, builds in Release and runs the tests.
- **web**: installs the web client with `npm ci` on the Node.js version in `.nvmrc`, then lints, type checks, checks formatting and builds it.
- **installer**: on pull requests only, builds the web client and the [installer](#installer) with the version `0.0.1-ci.<run number>`, then uploads the Setup.exe as a workflow artifact, kept for 14 days. To try a pull request, download it from the Artifacts section of the run's summary page. It runs on Linux, as vpk builds Windows packages on any OS.
- **secrets**: scans the pull request's commits, or the commits pushed to `main`, with [gitleaks](https://github.com/gitleaks/gitleaks). The workflow pins its version and checks the download against a checksum recorded from the release's checksums file, so updating gitleaks means changing both.

Within the app and web jobs, each check depends only on the restore or install step, so one failing check doesn't hide the others' results. The installer job's steps each need the one before, so they run in order.

A new push to a pull request cancels the run for its previous push. Pushes to `main` are grouped by commit, so their runs are never cancelled.

[Dependabot](dependabot.yaml) opens weekly pull requests for GitHub Actions, NuGet packages and the .NET tools in `.config/dotnet-tools.json`, the web client's npm packages and the .NET SDK in `global.json`. Minor and patch updates to the `Velopack` package and the vpk tool arrive in the same grouped NuGet pull request, which keeps them at the same version. It doesn't cover gitleaks, which is a download rather than an action, or the Node.js version in `.nvmrc`. It skips major updates to the .NET SDK and to `Microsoft.AspNetCore.*` packages, whose major version follows the target framework, so they move when `TargetFramework` in [Directory.Build.props](../Directory.Build.props) does.

---

## 🌿 Branches and Pull Requests

- `main` is the only long-lived branch. Work happens on short-lived branches named `<type>/<short-description>`, using the commit types below, such as `feat/udp-listener` or `docs/troubleshooting`.
- Keep pull requests focused: one logical change each.
- Fill in the pull request template, and delete any section that doesn't apply.
- Pull requests are squash merged, so each lands on `main` as a single commit whose message is the pull request title. Write the title in Conventional Commits form, as it becomes both the commit message and the release note.
- Mark a breaking change with `!` after the type, as in `feat!: change the recording file format`.
- Only the maintainer merges.
- `main` requires verified commits. GitHub signs the squash merge, so commits on your branch don't need signing.

---

## 🚀 Versioning and Releases

BoxBox follows [Semantic Versioning](https://semver.org/). Merging a pull request never releases. Releases are made on demand: when the maintainer decides to release, everything merged since the last tag becomes one release, whose version comes from the biggest bump among those pull requests' titles:

| Title | Version Bump |
|---|---|
| `fix:` | Patch, such as 0.1.0 to 0.1.1 |
| `feat:` | Minor, such as 0.1.0 to 0.2.0 |
| `feat!:` or `fix!:` | Minor while the version is 0.x, major from 1.0 |
| Any other type | No version bump |

- The first release is 0.1.0. Releases are expected throughout 0.x, so people can try BoxBox before 1.0.
- The version lives only in the git tag, such as `v0.1.0`. No file in the repo holds it, so there are no version bump commits and nothing to drift out of step.
- [GitHub Releases](https://github.com/James-Waller/boxbox/releases) is the changelog, built from the pull request titles. There is no CHANGELOG file.
- Breaking changes bump the minor version before 1.0, so 1.0 stays a deliberate step rather than the side effect of a breaking change.

---

## 📝 Commit Messages

BoxBox follows the [Conventional Commits](https://www.conventionalcommits.org/) specification, for commits and pull request titles alike.

### Format

```
type: short summary in present tense
```

A commit message is the summary line only, with no description. Pull requests squash merge with the title as the message and a blank body, so branch commit messages don't reach `main`, and the pull request description is where the why lives.

### Types

| Type | When to Use |
|------|------------|
| `feat` | New functionality |
| `fix` | Bug fix |
| `perf` | Performance improvement |
| `refactor` | Code change with no behaviour change |
| `test` | Tests only |
| `docs` | Documentation only |
| `ci` | CI/CD workflows and pipeline configuration |
| `chore` | Maintenance, dependencies, tooling and repo config |

### Rules

- Use **present tense**: "add feature" not "added feature"
- Keep the summary **under 72 characters**
- No full stop at the end of the summary line

---

## 🏷️ Issues

Only collaborators can open issues. Everyone else starts in Discussions, in the categories listed in [Getting Help](SUPPORT.md), and a confirmed report becomes an issue. Issues use the Job Card or Car Trouble template.

Every issue gets one type label and one size label. The [Labels](https://github.com/James-Waller/boxbox/labels) page says what each one means and when to use it.

Issue titles are plain English, describing the problem or the work, such as `Lap times freeze after a red flag` or `Show tyre wear on the pit wall`, rather than Conventional Commits.

---

## 🎨 Code Standards

### 🔷 C# - Microsoft Conventions

All C# code follows the official **Microsoft C# Coding Conventions**.

📖 Reference: https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

Key points:

- PascalCase for types, methods, and properties
- camelCase for local variables and parameters
- `_camelCase` for private fields (e.g. `_options`, `_channelWriter`)
- Prefix interfaces with `I`, as in `IPacketParser`
- Write types explicitly, with target-typed `new()` when the type is on the left, as in `List<Lap> laps = new();`. Use `var` only where a type can't be written, such as an anonymous type
- Prefer expression-bodied members for simple one-liners
- Async methods must be suffixed with `Async`
- Always use explicit access modifiers
- Use file-scoped namespace declarations - `namespace BoxBox;` not `namespace BoxBox { }`
- Place `using` directives outside namespace declarations
- Use string interpolation over concatenation
- Use `using` statements over `try/finally` for `IDisposable` cleanup

### 🟦 TypeScript / React

Web client code follows the rules of its tools: [typescript-eslint](https://typescript-eslint.io/)'s configs, React's [Rules of React](https://react.dev/reference/rules) and [Prettier](https://prettier.io/) for formatting. [.editorconfig](../.editorconfig) sets only indentation for web client files, as Prettier formats them.

On top of those:

- Functional components only - no class components
- Props interfaces named `ComponentNameProps`
- `const` by default, `let` only when reassignment is needed, never `var`
- Explicit return types on all functions
- No `any` - use proper types or `unknown`
- One component per file
- Named exports preferred over default exports (except page components)
- File names in kebab-case, as in `app-sidebar.tsx`, matching the files shadcn/ui writes

UI work follows the [brand guide](../docs/brand/README.md).

#### shadcn/ui Components

UI components come from [shadcn/ui](https://ui.shadcn.com/), configured by [components.json](../web/components.json). Add one from `web/` with `npx shadcn add <component>`.

- What `shadcn add` writes is generated, and `components.json` points both its components and their hooks at `src/components/ui/`, so everything in that folder is generated and nothing outside it is. Keep shadcn's file names and never edit these files by hand. Re-adding a component overwrites them, and a renamed copy would sit beside the new one as a duplicate. To change how one behaves, wrap it in a component of our own.
- Generated files are exempt from the conventions above. [eslint.config.js](../web/eslint.config.js) relaxes its rules for `src/components/ui/`, [.prettierignore](../web/.prettierignore) leaves it unformatted, and [.gitattributes](../.gitattributes) marks it `linguist-generated`, so GitHub collapses those files in pull request diffs.
- Files that `shadcn init` scaffolded once, such as `src/components/theme-provider.tsx`, are ours. We edit them, and they follow the conventions and lint rules like any other code.

---

## ✍️ Writing, Comments and Files

- Use British English spelling and terminology in comments, docs and UI text. Keep external identifiers as they are (e.g. CSS `color`, library APIs).
- Headings, table headers and form field labels use Title Case, with short joining words such as and, of, the, to, in and for in lower case unless they come first, as in `How to Make It Happen`. Commit messages, pull request titles and labels keep their own conventions.
- Do not use em dashes (—). Use a spaced hyphen instead, as in `this - that`.
- Do not hard-wrap prose in any format (Markdown, HTML, JSX, plain text). Write each paragraph or list item as a single line and let the editor wrap it. Code comments and commit messages are the exception: they follow the formatter and the commit message conventions above.
- Docs describe what exists. Plans live only in [the architecture](../docs/architecture.md) and [the roadmap](../docs/roadmap.md).
- Keep docs close to what they describe, and update the relevant README when behaviour changes.
- Give every fact one home, and link to it from anywhere else rather than repeating it.
- State rules in docs and point to the file that holds a list, naming the file and, where it helps, the constant or section. Do not copy lists that live in code or config, such as test values or enum members, as copies go stale.
- Code carries its meaning in names: types, members, variables, constants and test names. Don't write comments, including XML doc comments and TODOs; a TODO is an issue.
- The exception is a workaround: code that deliberately does something other than the obvious because something outside it is wrong, such as a value the spec has swapped or a bug in a tool. Start the comment with `Workaround:`, say what's wrong, and link the issue that tracks it, ours or upstream, so it can come out when that's fixed. If there's no issue yet, open one. `git grep "Workaround:"` lists them all.
- A reason a config file needs goes in the part of Contributing that describes that file, not in a comment in it.
- Files generated by tools, such as `web/src/components/ui/`, keep their own comments. So do the prompts in issue and pull request templates, which `/pr` follows, and the version after a pinned action's SHA, which Dependabot keeps current.
- Committed Claude Code files, such as `CLAUDE.md` and anything in `.claude/`, call the person working on BoxBox "the developer", never a name or "the user".
- YAML files use `.yaml`, never `.yml`. The exception is files whose name GitHub fixes, such as `.github/ISSUE_TEMPLATE/config.yml` and the discussion forms in `.github/DISCUSSION_TEMPLATE/`.

---

## 🔐 Security

If you discover a security vulnerability, please follow the process in [SECURITY.md](SECURITY.md) rather than opening a public issue or discussion.
