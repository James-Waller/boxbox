# 🚀 BoxBox - Releasing

The maintainer's guide to releasing BoxBox. [Contributing](../.github/CONTRIBUTING.md#-versioning) says how pull request titles set the version. This guide covers how a release is made, and why it works as it does.

## 📦 How to Release

1. In Actions, open [Release](https://github.com/James-Waller/boxbox/actions/workflows/release.yaml), choose **Run workflow** and run it on `main`. A run on any other branch fails at its first step.
2. The build job works out the version, builds the installer as that version and uploads `BoxBox-win-Setup.exe` to the Artifacts section of the run's summary page. Download it and try it.
3. Approve the publish job with **Review deployments**. It publishes the release with its notes, which creates the tag on the commit the installer was built from. Reject it instead, and nothing is published or tagged.

- If nothing merged since the last tag would bump the version, as no `feat`, `fix` or `perf` has landed, the build job fails with "Nothing to release", builds nothing and leaves nothing to approve. Merge one first.
- One release runs at a time. A second run waits until the first has finished, approval included.
- If publishing fails part-way, the workflow deletes its draft release, so the publish job can be re-run.

## 🏷️ Versions

Everything merged since the last tag becomes one release, whose version comes from the biggest bump among those pull requests' titles:

| Title | Version Bump |
|---|---|
| `fix:` or `perf:` | Patch, such as 0.1.0 to 0.1.1 |
| `feat:` | Minor, such as 0.1.0 to 0.2.0 |
| `feat!:`, `fix!:` or `perf!:` | Minor while the version is 0.x, major from 1.0 |

- These are the types that release, as they change code that ships. Every other type leaves the version as it is. A scope doesn't change the bump, so `fix(deps):` is a patch.
- The first release is 0.1.0. Releases are expected throughout 0.x, so people can try BoxBox before 1.0.
- The version lives only in the git tag, such as `v0.1.0`. No file in the repo holds it, so there are no version bump commits and nothing to drift out of step.
- [GitHub Releases](https://github.com/James-Waller/boxbox/releases) is the changelog, built from the pull request titles. There is no CHANGELOG file.
- Breaking changes bump the minor version before 1.0, so 1.0 stays a deliberate step rather than the side effect of a breaking change.
- A release is never marked as a prerelease, even in 0.x, as Velopack's GitHub update source skips prereleases, so installed copies would never update to one.

## ⚙️ Release Workflow

[Release](../.github/workflows/release.yaml) builds in one job and publishes in another:

- The build job has read-only permissions and no secrets. Only the publish job, in the `release` environment, which pauses for approval, holds a credential: a short-lived token from the release GitHub App, limited to this repo's contents and revoked when the job ends.
- The `release` environment holds the App's client ID in the `RELEASE_APP_CLIENT_ID` variable and its private key in the `RELEASE_APP_PRIVATE_KEY` secret. The App needs Contents read and write on this repo, and must be on the `v*` tag ruleset's bypass list, as publishing a release creates its tag.
- `GITHUB_TOKEN` never tags, and the workflow never pushes a tag with git, so only an approved release creates a version tag.
- The publish job creates the release as a draft, uploads its files, then publishes it, all through GitHub's REST API. GitHub creates the tag when the draft is published, so a failed upload never leaves a tag without a release.
- The publish job attaches the files the build job made, so the release carries the installer that was tried. `BoxBox-win-Setup.exe` keeps a name with no version, so [releases/latest/download/BoxBox-win-Setup.exe](https://github.com/James-Waller/boxbox/releases/latest/download/BoxBox-win-Setup.exe) always downloads the latest installer. The full package and `releases.win.json` are the files Velopack's GitHub update source reads.
- The build job builds the installer with the [build-installer](../.github/actions/build-installer/action.yaml) action, as CI does.
- The workflow installs [git-cliff](https://git-cliff.org) from its GitHub release. It pins the version and checks the download against the SHA-512 checksum file published with it, so updating git-cliff means changing both.

## 📝 Release Notes and cliff.toml

[cliff.toml](../cliff.toml) sets git-cliff up to follow the version table above:

- Its commit parsers keep `feat`, `fix` and `perf` commits, with or without a scope or `!`, and skip every other type and any commit that isn't Conventional Commits. What they keep becomes the release notes, grouped into Features, Fixes and Performance with breaking changes marked, and is also the workflow's test for whether there's anything to release.
- git-cliff bumps the patch version for any kept commit that isn't a `feat` or a breaking change, which covers `fix` and `perf`. `features_always_bump_minor` makes `feat` bump the minor version in 0.x too, and `breaking_always_bump_major = false` makes a breaking change bump the minor version in 0.x and the major version from 1.0.
- `initial_tag` makes the first release v0.1.0. Until a tag exists, git-cliff returns it whatever the commits are, so the workflow counts the commits the parsers keep rather than trusting the version alone.
- `tag_pattern` counts only `vX.Y.Z` tags as releases.

When a type is added, or changes whether it releases, change three places together: `TYPES` and `RELEASING_TYPES` in [pr-title.yaml](../.github/workflows/pr-title.yaml), which the title check enforces, cliff.toml's commit parsers, and the [Types](../.github/CONTRIBUTING.md#types) table in Contributing, which explains each type.

## 🤖 Dependabot

[Dependabot](../.github/dependabot.yaml)'s commit prefixes, which become its pull request titles, decide whether an update releases:

- `fix(deps):` for what ships: NuGet packages and .NET tools, the web client's production dependencies and the .NET SDK, whose runtime the installer bundles. vpk ships too, as it builds the installer's Setup and Update executables.
- `chore(deps-dev):` for the development dependencies of the web client and the site, and `chore(deps):` for GitHub Actions, which don't release.
- The web client's production and development dependencies are grouped separately, as a group mixing both would take the `fix` prefix. Velopack and vpk share a group, major updates included, so they stay at the same version.
