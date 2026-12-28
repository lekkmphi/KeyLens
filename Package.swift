// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "KeyLens",
    platforms: [.macOS(.v13)],
    products: [.executable(name: "KeyLens", targets: ["KeyLens"])],
    dependencies: [],
    targets: [
        .executableTarget(name: "KeyLens"),
        .testTarget(name: "KeyLensTests", dependencies: ["KeyLens"])
    ]
)
