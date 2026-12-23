# Contributing

We accept bug reports and suggestions as issues. We do not accept pull requests from outside contributors.

## Setup

Install the tools listed under Requirements in the README.

## Branches and pull requests

Create a working branch from main, open a pull request, and merge it into main. Do not push directly to main. Name the branch after the kind and subject of the change, such as `feat/battle-history` or `fix/opening-taps`. Write issues and pull requests in English, and follow the pull request template for the description. CI does not run the battle tests in Unity, so run `make verify` locally before you open a pull request.

## Commits

Keep features, fixes, tests, and documentation in separate commits. Follow Conventional Commits and write the description in English, for example `feat: show setting differences in match history`.

## Where code goes

Put battle logic in `Assets/Game/Battle`, and do not copy it into the UI, networking code, or notebooks. To change a generated file, change its source instead. When you change experiment conditions, keep the existing raw data and save the new results as a separate run. Git ignores new runs in `experiments/results/runs`. Add a run with `git add -f` only when `experiments/results/latest` points to it or a document cites it.

## Verification

Run `make verify` to check formatting, lint, and tests. The project has no UI tests or end-to-end tests. Check screens by capturing them as described in the [capture guide](docs/capture.md).

## Bug reports and battle tuning

Report bugs with the issue template, and include the device and the steps to reproduce. When you tune battles, record the seed, settings, opponents, and evaluation metrics. Keep battle results reproducible and symmetric between the first and second player, and do not extend conclusions beyond the range that the numerical search covered.

## CI

CI runs `make ci` on a GitHub-hosted macOS runner for every pull request and every push to main. `make ci` runs every check in `make verify` except the battle tests in Unity. CI selects the Xcode version listed in the README from the versions preinstalled on the runner image, and installs the versions of clang-format, SwiftFormat, and SwiftLint listed in the README. When you change one of these versions, update both the README and `.github/workflows/verify.yml`.
