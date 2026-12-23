# PARAMON

A 3D auto-battler for iPad in which players design rewards and a character learns a strategy from battles. Learning and battles run on the device, and players on the same Wi-Fi network can battle each other over Bonjour.

## Requirements

- The Unity version specified in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt), with iOS Build Support
- Xcode 27.2
- uv, Python 3, clang-format 23.1.2, SwiftFormat 0.59.1, SwiftLint 0.65.1, xcb

## Run

1. Add this folder to Unity Hub, open `Assets/Scenes/Dock.unity`, and press Play.
2. To run on an iPad, run `scripts/editor IOS`, open `Builds/iOS/Unity-iPhone.xcodeproj` in Xcode, and install the app on the device.

## Commands

| Command | Description |
| --- | --- |
| `scripts/editor` | Import assets and compile |
| `scripts/editor Mac` | Build `Builds/Paramon.app` |
| `scripts/editor IOS` | Generate the Xcode project for iPad |
| `scripts/editor Simulator` | Generate the Xcode project for the iPad simulator |
| `scripts/capture` | Capture screens from the Mac build ([capture guide](docs/capture.md)) |
| `make format` | Format the code |
| `make lint` | Check formatting and run static analysis |
| `make test` | Verify assets, ruby text, battles, and networking |
| `make verify` | Run lint and tests |
| `make ci` | Run the same checks as `make verify`, except the battle tests in Unity |

CI runs `make ci` on a GitHub-hosted macOS runner for every pull request and every push to main. Unity does not run in CI, so run `make verify` locally to test battles.

## Documentation

The documents below are written in Japanese.

- [Game specification and architecture](docs/architecture.md)
- [Screen, ruby text, and interaction design](docs/design.md)
- [Behavior parameters](docs/parameters.md)
- [Battle rules and the signature moves of the 30 opponents](docs/battle.md)
- [Capture guide](docs/capture.md)
- [Balance experiments](experiments/README.md)
- [P2P networking and tests](docs/network.md)
- [Draft terms of use and privacy policy](docs/legal.md)
- [Independent review of the battle system](docs/ai-review.md)
- [Contributing](CONTRIBUTING.md)
