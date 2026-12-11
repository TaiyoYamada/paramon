// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "ParamonNetwork",
    platforms: [.iOS(.v15), .macOS(.v13)],
    products: [.library(name: "ParamonNetwork", targets: ["ParamonNetwork"])],
    targets: [
        .target(name: "ParamonNetwork"),
        .testTarget(name: "ParamonNetworkTests", dependencies: ["ParamonNetwork"]),
    ]
)
