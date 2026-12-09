# 🚀 BoxBox - Releasing

The maintainer's guide to releasing BoxBox. [Contributing](../.github/CONTRIBUTING.md#-versioning) says how pull request titles set the version. The reasons behind each setting are comments in [release.yaml](../.github/workflows/release.yaml), [cliff.toml](../cliff.toml) and [dependabot.yaml](../.github/dependabot.yaml).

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
- The first release is 0.1.0.
- The version lives only in the git tag, such as `v0.1.0`. No file in the repo holds it, so there are no version bump commits.
- [GitHub Releases](https://github.com/James-Waller/boxbox/releases) is the changelog, built from the pull request titles. There is no CHANGELOG file.

## ⚙️ Setup

The publish job runs in the `release` environment, which pauses it for approval:

- The environment holds the release GitHub App's client ID in the `RELEASE_APP_CLIENT_ID` variable and its private key in the `RELEASE_APP_PRIVATE_KEY` secret.
- The App needs Contents read and write on this repo, and must be on the `v*` tag ruleset's bypass list, as publishing a release creates its tag.

## 📝 Changing the Types

When a type is added, or changes whether it releases, change three places together: `TYPES` and `RELEASING_TYPES` in [pull-request.yaml](../.github/workflows/pull-request.yaml), which the Pull Request checks enforce, the commit parsers in [cliff.toml](../cliff.toml), which pick the commits that release and make up the notes, and the [Types](../.github/CONTRIBUTING.md#types) table in Contributing, which explains each type.

## 🤖 Dependabot

Dependabot's commit prefixes become its pull request titles, so they decide whether an update releases: `fix(deps):` for what ships, and `chore(deps):` or `chore(deps-dev):` for the rest. [dependabot.yaml](../.github/dependabot.yaml) sets the prefix for each ecosystem.
