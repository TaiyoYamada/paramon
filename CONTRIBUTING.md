# Contributing

We accept bug reports and suggestions as issues. We do not accept pull requests from outside contributors.

## Setup

Install the tools listed under Requirements in the README.

## Branches and pull requests

Create a working branch from main, open a pull request, and merge it into main. Do not push directly to main. Name the branch after the kind and subject of the change, such as `feat/battle-history` or `fix/opening-taps`. Write issues and pull requests in English, and follow the pull request template for the description. CI runs only after a merge into main, so run `make verify` locally before you open a pull request.

## Commits

Keep features, fixes, tests, and documentation in separate commits. Follow Conventional Commits and write the description in English, for example `feat: show setting differences in match history`.

## Where code goes

Put battle logic in `Assets/Game/Battle`, and do not copy it into the UI, networking code, or notebooks. To change a generated file, change its source instead. When you change experiment conditions, keep the existing raw data and save the new results as a separate run.

## Verification

Run `make verify` to check formatting, lint, and tests. The project has no UI tests or end-to-end tests. Check screens by capturing them as described in the [capture guide](docs/capture.md).

## Bug reports and battle tuning

Report bugs with the issue template, and include the device and the steps to reproduce. When you tune battles, record the seed, settings, opponents, and evaluation metrics. Keep battle results reproducible and symmetric between the first and second player, and do not extend conclusions beyond the range that the numerical search covered.

## Running CI on a Mac

CI runs on a runner with the `self-hosted`, `macOS`, and `paramon` labels. On an Apple silicon development Mac, log in to the GitHub CLI with an account that has admin access and run `scripts/ci-once`. The script sets up the official runner in a temporary folder, verifies the SHA-256 of the runner binary, and takes one job. The runner unregisters itself when the job ends. To set up a permanent machine, configure it with the same labels and the tools listed in the README. While no runner is active, jobs wait in the queue.
