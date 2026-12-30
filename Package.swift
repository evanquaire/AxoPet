// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "AxoPet",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .executable(name: "AxoPet", targets: ["AxoPet"])
    ],
    targets: [
        .executableTarget(
            name: "AxoPet",
            path: "Sources/AxoPet",
            linkerSettings: [
                .linkedFramework("AppKit"),
                .linkedFramework("SwiftUI"),
                .linkedFramework("CoreGraphics"),
                .linkedFramework("QuartzCore"),
                .linkedFramework("Carbon")
            ]
        )
    ]
)
