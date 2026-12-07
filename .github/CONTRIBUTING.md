# 🏎️ Contributing to BoxBox

Thanks for taking an interest in BoxBox! This guide covers how to build and test BoxBox, how changes reach `main`, how versioning works, and the conventions for commits, issues, code and writing.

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
- `dotnet run --project src/BoxBox` starts the app in Development, which serves until you stop it with Ctrl+C. Outside Development, the app opens the web client in the default browser when it starts.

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
- `npm run build` generates the [icons](#icons), then builds the client into `src/BoxBox/wwwroot`, which git ignores. The app serves it there, and answers any other path without a file extension, outside `/api`, with its `index.html`, so the client's routes survive a reload. Build the client before starting the app to see it.
- `npm run dev` starts Vite's dev server with hot reload, which serves until you stop it with Ctrl+C. It forwards `/api` and `/health` to the app at `http://localhost:5000`, so start the app in a second terminal.

### Installer

The Windows installer is built with [Velopack](https://velopack.io)'s `vpk` tool. Build the web client first, as above, then from the repo root:

```bash
dotnet tool restore
dotnet publish src/BoxBox --configuration Release --runtime win-x64 --self-contained --output artifacts/publish
dotnet vpk "[win]" pack --packId BoxBox --packTitle BoxBox --packVersion 0.0.1-local --packDir artifacts/publish --mainExe BoxBox.exe --runtime win-x64 --icon src/BoxBox/boxbox.ico --noPortable --delta None --outputDir artifacts/installer
```

- `artifacts/installer/BoxBox-win-Setup.exe` installs BoxBox for the current user, without admin rights, and starts it. It's unsigned, so Windows SmartScreen warns first.
- `"[win]"` builds a Windows package on any OS. Keep the quotes, or the shell reads the brackets as a file pattern.
- `--packId` must never change once released, or new versions install beside old ones instead of updating them.
- `VelopackApp.Build().Run()` must stay the first line of [Program.cs](../src/BoxBox/Program.cs), as Velopack starts the app with its own arguments during install and update.
- CI and the release build the installer with the [build-installer](actions/build-installer/action.yaml) action, which runs these steps with the version it's given.

### Icons

The icons are generated from the SVGs in [assets/brand](../assets/brand) each time the web client builds or its dev server starts, so they're never committed and can't go stale. [generate-icons.ts](../web/scripts/generate-icons.ts) lists them, and `npm run icons` from `web/` generates them on their own. [BoxBox.csproj](../src/BoxBox/BoxBox.csproj) sets the exe icon only when it exists, so the .NET build doesn't need the web client.

### Site

The website, [boxboxhq.racing](https://boxboxhq.racing), is plain HTML, CSS and JavaScript in [site/public](../site/public), with no framework or build. It's an assets-only Cloudflare Worker, configured by [wrangler.jsonc](../site/wrangler.jsonc), which attaches the custom domain. You need the Node.js version in `.nvmrc`. From `site/`:

```bash
npm ci
npm run format
npm run check
npm run dev
```

- `npm run format` fixes formatting in place with Prettier, and `npm run format:check` reports what it would change without changing it. [.prettierrc](../site/.prettierrc) has the web client's options without its Tailwind plugin, so keep the two in step.
- `npm run check` runs `wrangler deploy --dry-run`, which validates the config and the files without deploying or signing in.
- `npm run dev` serves the site at `http://localhost:8787` until you stop it with Ctrl+C.
- Before each check, preview and deploy, Wrangler runs [copy-brand.mjs](../site/copy-brand.mjs), which copies [assets/brand](../assets/brand) into `site/public/brand`, which git ignores. The page uses the brand files themselves, so its logo and favicon can't drift from them. The copy is a Node script rather than a shell command so it works the same in any shell.
- The page follows the visitor's light or dark setting. Its colours are copied from [colours.html](../docs/brand/colours.html) into [site.css](../site/public/site.css), so update them there when a token the site uses changes.
- [site.js](../site/public/site.js) fetches the lockup and inlines it without its own style rules, so the page's CSS colours it. As an image, Safari ignores the SVG's light and dark rules and draws its fallback colours. If the fetch fails or JavaScript is off, the image stays.
- [_headers](../site/public/_headers) sets a Content Security Policy that allows only the site's own files, so the page can't use inline scripts or styles.

[Site](workflows/site.yaml) deploys on each push to `main` that changes `site/`, `assets/brand/` or the workflow itself, and can be run by hand from `main`. It runs in the `site` environment, with the `CLOUDFLARE_ACCOUNT_ID` variable and the `CLOUDFLARE_API_TOKEN` secret. The site isn't part of the app, so its changes use a type that doesn't release, such as `docs`.

### Lock Files

Each .NET project has a `packages.lock.json`, and CI restores in locked mode, so it fails when a lock file doesn't match the packages. Package versions live in [Directory.Packages.props](../Directory.Packages.props). After adding, removing or updating a package, run `dotnet restore` and commit the updated lock files with the change.

Local .NET tools, such as vpk, are pinned in [.config/dotnet-tools.json](../.config/dotnet-tools.json), which `dotnet tool restore` installs. Keep it in `.config/`, where Dependabot looks for it, and keep vpk at the same version as the `Velopack` package. `BoxBox.csproj` lists win-x64 in `RuntimeIdentifiers` so the lock file covers the installer's publish.

The `package-lock.json` files of the web client and the [site](#site) work the same way: CI installs with `npm ci`, which fails when a lock file doesn't match its `package.json`. Commit the updated lock file with any package change.

### CI Checks

[CI](workflows/ci.yaml) runs on every pull request and every push to `main`, in five jobs:

- **app**: restores in locked mode, checks formatting with `dotnet format --verify-no-changes`, builds in Release and runs the tests.
- **web**: installs the web client with `npm ci` on the Node.js version in `.nvmrc`, then lints, type checks, checks formatting and builds it.
- **site**: installs the [site](#site)'s packages with `npm ci` on the Node.js version in `.nvmrc`, then checks formatting and runs `npm run check`.
- **installer**: on pull requests only, builds the [installer](#installer) with the build-installer action as version `0.0.1-ci.<run number>`. To try a pull request, download the Setup.exe from the Artifacts section of the run's summary page, where it's kept for 14 days.
- **secrets**: scans the pull request's commits, or the commits pushed to `main`, with [gitleaks](https://github.com/gitleaks/gitleaks). The workflow pins its version and checks the download against a checksum recorded from the release's checksums file, so updating gitleaks means changing both.

Within the app, web and site jobs, each check depends only on the restore or install step, so one failing check doesn't hide the others' results.

A new push to a pull request cancels the run for its previous push. Pushes to `main` are grouped by commit, so their runs are never cancelled.

[Dependabot](dependabot.yaml) opens weekly pull requests for GitHub Actions, including those the repo's own composite actions use, NuGet packages and .NET tools, the npm packages of the web client and the site, and the .NET SDK in `global.json`. It doesn't cover gitleaks or git-cliff, which are downloads rather than actions, or the Node.js version in `.nvmrc`. It skips major updates to the .NET SDK and to `Microsoft.AspNetCore.*` packages, whose major version follows the target framework, so they move when `TargetFramework` in [Directory.Build.props](../Directory.Build.props) does.

Its commit prefixes decide whether an update releases, as [Releasing](../docs/releasing.md#-dependabot) explains.

---

## 🌿 Branches and Pull Requests

- `main` is the only long-lived branch. Work happens on short-lived branches named `<type>/<short-description>`, using the commit types below, such as `feat/udp-listener` or `docs/troubleshooting`.
- Keep pull requests focused: one logical change each.
- Fill in the pull request template, and delete any section that doesn't apply.
- Pull requests are squash merged, so each lands on `main` as a single commit whose message is the pull request title. Write the title in Conventional Commits form, as it becomes both the commit message and the release note.
- Mark a change that breaks something players rely on with `!` after the type, as [Format](#format) describes.
- Only the maintainer merges.
- `main` requires verified commits. GitHub signs the squash merge, so commits on your branch don't need signing.

---

## 🚀 Versioning

BoxBox follows [Semantic Versioning](https://semver.org/), and the version comes from pull request titles. Merging a pull request never releases: the maintainer releases on demand, and everything merged since the last release goes out together. The types the [Types](#types) table marks as releasing bump the version, and the others don't. [Releasing](../docs/releasing.md) has the details.

---

## 📝 Commit Messages

BoxBox follows the [Conventional Commits](https://www.conventionalcommits.org/) specification, for commits and pull request titles alike.

### Format

```
type(scope)!: short summary in present tense
```

The scope and the `!` are optional. A scope names the area changed, as in `fix(deps):`.

The version is for players, so `!` marks a change that breaks something players rely on, such as their recordings, their settings, the supported games or Windows versions, or the ports BoxBox uses, as in `feat!: change the recording file format`. Only types that release may carry it, as the table below marks. A change that breaks only contributors, such as a new SDK requirement, gets no `!`: say so in the pull request description instead.

[PR Title](workflows/pr-title.yaml) checks every pull request title against this format, so the release tooling can parse everything that lands on `main`.

A commit message is the summary line only, with no description. Pull requests squash merge with the title as the message and a blank body, so branch commit messages don't reach `main`, and the pull request description is where the why lives.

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

A type that releases bumps the version, as [Releasing](../docs/releasing.md) describes, and may carry `!`. The table explains each type, and `TYPES` and `RELEASING_TYPES` in [pr-title.yaml](workflows/pr-title.yaml) are the list the title check enforces.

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
- Do not hard-wrap prose in prose files (Markdown and plain text). Write each paragraph or list item as a single line and let the editor wrap it.
- Files a formatter owns, such as HTML, JSX and TSX, CSS and YAML, follow the formatter's output, prose included: Prettier has no setting to leave text unwrapped in them, and fighting it costs more than the occasional reflowed paragraph. Code comments and commit messages follow the formatter and the commit message conventions above.
- Docs describe what exists. Plans live only in [the architecture](../docs/architecture.md) and [the roadmap](../docs/roadmap.md).
- Keep docs close to what they describe, and update the relevant README when behaviour changes.
- Give every fact one home, and link to it from anywhere else rather than repeating it.
- State rules in docs and point to the file that holds a list, naming the file and, where it helps, the constant or section. Do not copy lists that live in code or config, such as test values or enum members, as copies go stale.
- Code carries its meaning in names: types, members, variables, constants and test names. Don't write comments, including XML doc comments and TODOs; a TODO is an issue.
- The exception is a workaround: code that deliberately does something other than the obvious because something outside it is wrong, such as a value the spec has swapped or a bug in a tool. Start the comment with `Workaround:`, say what's wrong, and link the issue that tracks it, ours or upstream, so it can come out when that's fixed. If there's no issue yet, open one. `git grep "Workaround:"` lists them all.
- A reason a config file needs goes in the doc that describes that file, not in a comment in it.
- Files generated by tools, such as `web/src/components/ui/`, keep their own comments. So do the prompts in issue and pull request templates, which `/pr` follows, and the version after a pinned action's SHA, which Dependabot keeps current.
- Committed Claude Code files, such as `CLAUDE.md` and anything in `.claude/`, call the person working on BoxBox "the developer", never a name or "the user".
- YAML files use `.yaml`, never `.yml`. The exception is files whose name GitHub fixes, such as `.github/ISSUE_TEMPLATE/config.yml` and the discussion forms in `.github/DISCUSSION_TEMPLATE/`.

---

## 🔐 Security

If you discover a security vulnerability, please follow the process in [SECURITY.md](SECURITY.md) rather than opening a public issue or discussion.
