import AppKit
import CoreGraphics
import Foundation

enum AxoSpriteFrame: Int, CaseIterable, Hashable {
    case swim0 = 0
    case swim1 = 1
    case swim2 = 2
    case swim3 = 3
    case swim4 = 4
    case swim5 = 5
    case idle0 = 6
    case idle1 = 7
    case blink = 8
    case idle3 = 9
    case happy0 = 10
    case happy1 = 11
    case dragged0 = 12
    case dragged1 = 13
    case sleep0 = 14
    case sleep1 = 15
    case eat0 = 16
    case turnLeft3Q = 17
    case turnFront = 18
    case turnRight3Q = 19
    case dragged2 = 20
    case dragged3 = 21
    case swim6 = 22
    case swim7 = 23
    case transition0 = 24
    case transition1 = 25
    case read0 = 26
    case read1 = 27
    case readTurn0 = 28
    case readTurn1 = 29
    case breakChill0 = 30
    case breakChill1 = 31
    case wave0 = 32
    case wave1 = 33
    case egg0 = 34
    case egg1 = 35
    case eggCrack = 36
    case moodHungry0 = 37
    case moodHungry1 = 38
    case moodSulky0 = 39
    case moodSulky1 = 40
    case elderCrown = 41
    // V6 Contextual PC Activity frames (loaded from assets/activities_spritesheet.png)
    case gaming0 = 42
    case gaming1 = 43
    case coding0 = 44
    case coding1 = 45
    case music0 = 46
    case music1 = 47
    case creative0 = 48
    case creative1 = 49
    case sleepPop0 = 50
    case sleepPop1 = 51
}

enum ParticleSprite: Hashable {
    case bubbleSmall
    case bubbleMedium
    case bubbleLarge
    case popBurst
    case heart
    case sleepZ
    case foodShrimp
    case toyPearl
    case focusGlasses
    case sparkleGold
    case sparkleCyan
}

enum UIIcon: Int, CaseIterable, Hashable {
    case feed = 0
    case bubbles = 1
    case follow = 2
    case sleep = 3
    case clickThrough = 4
    case visibility = 5
    case settings = 6
    case sparkle = 7
}

enum NavIcon: Int, CaseIterable, Hashable {
    case games = 0
    case focus = 1
    case bestiary = 2
    case settings = 3
    case shop = 4
}

private struct MorphPalette {
    let outline: (UInt8, UInt8, UInt8)
    let body: (UInt8, UInt8, UInt8)
    let highlight: (UInt8, UInt8, UInt8)
    let shadow: (UInt8, UInt8, UInt8)
    let deepShadow: (UInt8, UInt8, UInt8)
    let gillMid: (UInt8, UInt8, UInt8)
    let gillTip: (UInt8, UInt8, UInt8)
    let gillBase: (UInt8, UInt8, UInt8)
    let tailFin: (UInt8, UInt8, UInt8)
    let tailEdge: (UInt8, UInt8, UInt8)
    let blush: (UInt8, UInt8, UInt8)
    let mouth: (UInt8, UInt8, UInt8)
    /// Optional Rare/Legendary pixel pattern accent (sakura petals, stardust, embers!)
    let patternDotA: (UInt8, UInt8, UInt8)?
    let patternDotB: (UInt8, UInt8, UInt8)?
}

final class PixelArtLibrary {
    static let shared = PixelArtLibrary()

    static let spriteWidth = 48
    static let spriteHeight = 32

    private var baseAxoCache: [AxoSpriteFrame: CGImage] = [:]
    private var morphAxoCache: [AxoMorph: [AxoSpriteFrame: CGImage]] = [:]
    private var silhouetteCache: CGImage?
    private var particleCache: [ParticleSprite: CGImage] = [:]
    private var uiIconCache: [UIIcon: CGImage] = [:]
    private var navIconCache: [NavIcon: CGImage] = [:]
    private var cosmeticCache: [AxoCosmetic: CGImage] = [:]
    private var cosmeticPreviewCache: [AxoCosmetic: CGImage] = [:]

    private let particlePalette: [Character: (UInt8, UInt8, UInt8, UInt8)] = [
        ".": (0, 0, 0, 0),
        "o": (90, 44, 70, 255),      // Warm plum outline
        "u": (235, 249, 255, 240),   // Bubble highlight
        "c": (166, 222, 250, 195),   // Bubble translucent cyan
        "B": (106, 176, 219, 235),   // Bubble outline
        "h": (255, 92, 141, 255),    // Heart pink-red
        "H": (255, 166, 193, 255),   // Heart highlight
        "z": (130, 174, 235, 255),   // Sleep Z periwinkle
        "Z": (205, 228, 255, 255),   // Sleep Z highlight
        "r": (255, 145, 92, 255),    // Shrimp coral orange
        "R": (255, 194, 150, 255),   // Shrimp highlight
        "k": (184, 78, 44, 255),     // Shrimp outline
        // Pearl toy & focus glasses
        "v": (236, 196, 255, 255),   // Pearl lavender glow
        "V": (174, 126, 214, 255),   // Pearl outline
        "g": (52, 46, 68, 255),      // Glasses frame dark slate
        "l": (176, 232, 255, 150),   // Glasses lens translucent cyan
        // Legendary aura sparkles
        "y": (255, 224, 102, 255),   // Gold sparkle
        "Y": (255, 250, 214, 255),   // Bright white-gold core
        "C": (112, 248, 255, 255)    // Cosmic cyan sparkle
    ]

    private init() {
        loadKritaSpritesheet()
        loadKritaActivitiesSpritesheet()
        loadKritaUIIcons()
        loadKritaNavIcons()
        loadKritaCosmetics()
        preloadParticles()
    }

    func uiIconImage(for icon: UIIcon) -> CGImage {
        uiIconCache[icon] ?? makeEmptyPlaceholder()
    }

    func navIconImage(for icon: NavIcon) -> CGImage {
        navIconCache[icon] ?? makeEmptyPlaceholder()
    }

    func cosmeticImage(for cosmetic: AxoCosmetic) -> CGImage {
        cosmeticCache[cosmetic] ?? makeEmptyPlaceholder()
    }

    func cosmeticPreviewImage(for cosmetic: AxoCosmetic) -> CGImage {
        cosmeticPreviewCache[cosmetic] ?? cosmeticImage(for: cosmetic)
    }

    func image(for frame: AxoSpriteFrame, morph: AxoMorph = .leucistic) -> CGImage {
        if morph == .leucistic || frame == .elderCrown {
            return baseAxoCache[frame] ?? makeEmptyPlaceholder()
        }
        if let cached = morphAxoCache[morph]?[frame] {
            return cached
        }
        guard let base = baseAxoCache[frame] else {
            return makeEmptyPlaceholder()
        }
        let recolored = applyMorph(morph, to: base, frame: frame)
        // Cap cached morphs to 2 in RAM so browsing all 10 races keeps memory footprint tiny
        if morphAxoCache[morph] == nil && morphAxoCache.count >= 2 {
            morphAxoCache.removeAll(keepingCapacity: true)
        }
        morphAxoCache[morph, default: [:]][frame] = recolored
        return recolored
    }

    func silhouetteImage() -> CGImage {
        if let cached = silhouetteCache { return cached }
        guard let base = baseAxoCache[.swim0] else { return makeEmptyPlaceholder() }
        let w = base.width
        let h = base.height
        var pixels = extractRGBA(from: base)
        for i in stride(from: 0, to: pixels.count, by: 4) {
            if pixels[i + 3] > 20 {
                pixels[i] = 56
                pixels[i + 1] = 44
                pixels[i + 2] = 74
                pixels[i + 3] = 225
            }
        }
        let img = makeCGImage(pixels: pixels, width: w, height: h)
        silhouetteCache = img
        return img
    }

    func image(for particle: ParticleSprite) -> CGImage {
        if let cached = particleCache[particle] {
            return cached
        }
        let img = renderParticle(grid: particleGrid(for: particle))
        particleCache[particle] = img
        return img
    }

    /// Crisp 18x18 monochrome template icon for the macOS menu bar
    func menuBarIcon() -> NSImage {
        let iconGrid: [String] = [
            "..................",
            "..................",
            "..o............o..",
            "...o..oooooo..o...",
            ".o..oo......oo..o.",
            "..oo..........oo..",
            ".o..o........o..o.",
            "..oo..oo..oo..oo..",
            "...o..oo..oo..o...",
            "....o........o....",
            "....o..o..o..o....",
            ".....o..oo..o.....",
            "......oooooo......",
            ".....o......o.....",
            "....o.o....o.o....",
            "..................",
            "..................",
            ".................."
        ]
        let width = 18
        let height = 18
        var pixels = [UInt8](repeating: 0, count: width * height * 4)
        for (y, row) in iconGrid.enumerated() {
            for (x, ch) in row.enumerated() where x < width {
                if ch == "o" {
                    let idx = (y * width + x) * 4
                    pixels[idx + 3] = 255
                }
            }
        }
        let cg = makeCGImage(pixels: pixels, width: width, height: height)
        let img = NSImage(cgImage: cg, size: NSSize(width: 18, height: 18))
        img.isTemplate = true
        return img
    }

    // MARK: - Krita Spritesheet Loader

    private func loadKritaSpritesheet() {
        let candidateURLs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("axolotl_spritesheet.png"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/axolotl_spritesheet.png"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/axolotl_spritesheet.png")
        ].compactMap { $0 }

        var sheetImage: CGImage?
        for url in candidateURLs {
            if let nsImg = NSImage(contentsOf: url),
               let cg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) {
                sheetImage = cg
                break
            }
        }

        guard let sheet = sheetImage else {
            NSLog("AxoPet: Failed to locate Krita spritesheet axolotl_spritesheet.png")
            return
        }

        let fw = Self.spriteWidth
        let fh = Self.spriteHeight
        for frame in AxoSpriteFrame.allCases where frame.rawValue <= 41 {
            let rect = CGRect(x: frame.rawValue * fw, y: 0, width: fw, height: fh)
            if let cropped = sheet.cropping(to: rect) {
                baseAxoCache[frame] = cropped
            }
        }
    }

    private func loadKritaActivitiesSpritesheet() {
        let candidateURLs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("activities_spritesheet.png"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/activities_spritesheet.png"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/activities_spritesheet.png")
        ].compactMap { $0 }

        var sheetImage: CGImage?
        for url in candidateURLs {
            if let nsImg = NSImage(contentsOf: url),
               let cg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) {
                sheetImage = cg
                break
            }
        }

        guard let sheet = sheetImage else {
            NSLog("AxoPet: Failed to locate Krita activities_spritesheet.png")
            return
        }

        let fw = Self.spriteWidth
        let fh = Self.spriteHeight
        let activityFrames: [AxoSpriteFrame] = [
            .gaming0, .gaming1, .coding0, .coding1, .music0, .music1, .creative0, .creative1,
            .sleepPop0, .sleepPop1
        ]
        for (idx, frame) in activityFrames.enumerated() {
            let rect = CGRect(x: idx * fw, y: 0, width: fw, height: fh)
            if let cropped = sheet.cropping(to: rect) {
                baseAxoCache[frame] = cropped
            }
        }
    }

    private func loadKritaCosmetics() {
        let candidateURLs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("cosmetics.png"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/cosmetics.png"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/cosmetics.png")
        ].compactMap { $0 }

        var sheetImage: CGImage?
        for url in candidateURLs {
            if let nsImg = NSImage(contentsOf: url),
               let cg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) {
                sheetImage = cg
                break
            }
        }

        guard let sheet = sheetImage else {
            NSLog("AxoPet: Failed to locate Krita cosmetics sheet cosmetics.png")
            return
        }

        let fw = Self.spriteWidth
        let fh = Self.spriteHeight
        for cos in AxoCosmetic.allCases {
            let rect = CGRect(x: cos.frameIndex * fw, y: 0, width: fw, height: fh)
            if let cropped = sheet.cropping(to: rect) {
                cosmeticCache[cos] = cropped
                if let preview = cropped.cropping(to: cos.previewCropRect) {
                    cosmeticPreviewCache[cos] = preview
                }
            }
        }
    }

    // MARK: - V4 Morph Palette Remapping & Rare/Legendary Visual Details

    private func palette(for morph: AxoMorph) -> MorphPalette {
        switch morph {
        case .leucistic:
            return MorphPalette(
                outline: (90, 44, 70), body: (250, 185, 209), highlight: (255, 224, 238),
                shadow: (231, 144, 178), deepShadow: (214, 119, 157),
                gillMid: (225, 89, 140), gillTip: (248, 134, 177), gillBase: (178, 56, 102),
                tailFin: (252, 230, 240), tailEdge: (237, 164, 193),
                blush: (244, 120, 164), mouth: (135, 56, 95),
                patternDotA: nil, patternDotB: nil
            )
        case .golden:
            return MorphPalette(
                outline: (110, 69, 24), body: (255, 224, 122), highlight: (255, 246, 196),
                shadow: (232, 178, 67), deepShadow: (204, 145, 42),
                gillMid: (255, 134, 54), gillTip: (255, 182, 92), gillBase: (201, 82, 27),
                tailFin: (255, 243, 188), tailEdge: (245, 196, 86),
                blush: (255, 142, 102), mouth: (150, 82, 32),
                patternDotA: nil, patternDotB: nil
            )
        case .mint:
            return MorphPalette(
                outline: (29, 84, 89), body: (168, 240, 219), highlight: (219, 255, 243),
                shadow: (110, 201, 178), deepShadow: (82, 171, 152),
                gillMid: (38, 181, 168), gillTip: (102, 232, 216), gillBase: (22, 125, 120),
                tailFin: (216, 252, 244), tailEdge: (126, 217, 196),
                blush: (255, 158, 182), mouth: (42, 118, 116),
                patternDotA: nil, patternDotB: nil
            )
        case .pearl:
            return MorphPalette(
                outline: (92, 73, 97), body: (250, 246, 250), highlight: (255, 255, 255),
                shadow: (221, 210, 227), deepShadow: (196, 182, 204),
                gillMid: (242, 114, 143), gillTip: (255, 170, 190), gillBase: (191, 69, 101),
                tailFin: (255, 252, 255), tailEdge: (227, 212, 232),
                blush: (255, 150, 172), mouth: (148, 86, 118),
                patternDotA: nil, patternDotB: nil
            )
        case .melanoid:
            return MorphPalette(
                outline: (26, 22, 38), body: (78, 70, 102), highlight: (118, 108, 148),
                shadow: (54, 48, 74), deepShadow: (40, 35, 56),
                gillMid: (133, 82, 217), gillTip: (182, 138, 255), gillBase: (83, 43, 153),
                tailFin: (110, 96, 145), tailEdge: (70, 58, 99),
                blush: (188, 110, 180), mouth: (175, 156, 214),
                patternDotA: nil, patternDotB: nil
            )
        case .sakura:
            return MorphPalette(
                outline: (102, 34, 68), body: (255, 212, 229), highlight: (255, 242, 248),
                shadow: (242, 162, 194), deepShadow: (224, 128, 168),
                gillMid: (214, 51, 108), gillTip: (255, 128, 172), gillBase: (150, 25, 71),
                tailFin: (255, 236, 244), tailEdge: (245, 142, 184),
                blush: (255, 98, 152), mouth: (145, 42, 86),
                patternDotA: (235, 72, 132), patternDotB: (255, 248, 252)
            )
        case .biolum:
            return MorphPalette(
                outline: (62, 42, 82), body: (255, 174, 148), highlight: (255, 225, 204),
                shadow: (232, 126, 108), deepShadow: (204, 96, 86),
                gillMid: (34, 216, 245), gillTip: (168, 248, 255), gillBase: (0, 148, 194),
                tailFin: (178, 246, 255), tailEdge: (54, 220, 248),
                blush: (255, 122, 122), mouth: (148, 62, 74),
                patternDotA: (92, 244, 255), patternDotB: (255, 242, 196)
            )
        case .crystal:
            return MorphPalette(
                outline: (34, 72, 118), body: (174, 226, 255), highlight: (237, 250, 255),
                shadow: (117, 188, 235), deepShadow: (82, 152, 212),
                gillMid: (61, 154, 240), gillTip: (222, 248, 255), gillBase: (29, 95, 168),
                tailFin: (228, 248, 255), tailEdge: (126, 206, 252),
                blush: (180, 168, 255), mouth: (56, 104, 158),
                patternDotA: (255, 255, 255), patternDotB: (120, 236, 255)
            )
        case .nebula:
            return MorphPalette(
                outline: (22, 14, 48), body: (54, 38, 106), highlight: (126, 86, 224),
                shadow: (34, 22, 74), deepShadow: (24, 16, 56),
                gillMid: (240, 70, 200), gillTip: (112, 248, 255), gillBase: (133, 33, 156),
                tailFin: (176, 122, 255), tailEdge: (102, 236, 255),
                blush: (255, 102, 214), mouth: (178, 240, 255),
                patternDotA: (255, 236, 130), patternDotB: (112, 248, 255)
            )
        case .phoenix:
            return MorphPalette(
                outline: (104, 26, 18), body: (255, 204, 77), highlight: (255, 247, 184),
                shadow: (235, 130, 38), deepShadow: (196, 84, 22),
                gillMid: (255, 68, 48), gillTip: (255, 234, 102), gillBase: (184, 24, 24),
                tailFin: (255, 234, 120), tailEdge: (255, 86, 48),
                blush: (255, 104, 68), mouth: (168, 42, 24),
                patternDotA: (255, 252, 210), patternDotB: (255, 76, 42)
            )
        }
    }

    private func applyMorph(_ morph: AxoMorph, to base: CGImage, frame: AxoSpriteFrame) -> CGImage {
        let w = base.width
        let h = base.height
        var pixels = extractRGBA(from: base)
        let target = palette(for: morph)

        let baseColors: [(Int, Int, Int, (UInt8, UInt8, UInt8))] = [
            (90, 44, 70, target.outline),
            (250, 185, 209, target.body),
            (255, 224, 238, target.highlight),
            (231, 144, 178, target.shadow),
            (214, 119, 157, target.deepShadow),
            (225, 89, 140, target.gillMid),
            (248, 134, 177, target.gillTip),
            (178, 56, 102, target.gillBase),
            (252, 230, 240, target.tailFin),
            (237, 164, 193, target.tailEdge),
            (244, 120, 164, target.blush),
            (135, 56, 95, target.mouth)
        ]

        for y in 0..<h {
            for x in 0..<w {
                let i = (y * w + x) * 4
                let a = pixels[i + 3]
                if a < 10 { continue }
                let r = Int(pixels[i])
                let g = Int(pixels[i + 1])
                let b = Int(pixels[i + 2])

                var mapped = false
                for (br, bg, bb, dst) in baseColors {
                    if abs(r - br) <= 14 && abs(g - bg) <= 14 && abs(b - bb) <= 14 {
                        pixels[i] = dst.0
                        pixels[i + 1] = dst.1
                        pixels[i + 2] = dst.2
                        mapped = true

                        // Add subtle Rare/Legendary pixel markings on body & tail pixels!
                        if (br == 250 && bg == 185 && bb == 209) || (br == 252 && bg == 230 && bb == 240) {
                            if let dotA = target.patternDotA, ((x * 7 + y * 13) % 23 == 0) && x > 18 && x < 42 && y > 10 && y < 23 {
                                pixels[i] = dotA.0; pixels[i + 1] = dotA.1; pixels[i + 2] = dotA.2
                            } else if let dotB = target.patternDotB, ((x * 11 + y * 5) % 29 == 0) && x > 16 && x < 43 && y > 11 && y < 22 {
                                pixels[i] = dotB.0; pixels[i + 1] = dotB.1; pixels[i + 2] = dotB.2
                            }
                        }
                        break
                    }
                }
                _ = mapped
            }
        }
        return makeCGImage(pixels: pixels, width: w, height: h)
    }

    private func extractRGBA(from cgImage: CGImage) -> [UInt8] {
        let w = cgImage.width
        let h = cgImage.height
        var pixels = [UInt8](repeating: 0, count: w * h * 4)
        let colorSpace = CGColorSpaceCreateDeviceRGB()
        let ctx = CGContext(
            data: &pixels,
            width: w,
            height: h,
            bitsPerComponent: 8,
            bytesPerRow: w * 4,
            space: colorSpace,
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        )!
        ctx.draw(cgImage, in: CGRect(x: 0, y: 0, width: w, height: h))
        // Un-premultiply RGB so color matching is exact
        for i in stride(from: 0, to: pixels.count, by: 4) {
            let a = pixels[i + 3]
            if a > 0 && a < 255 {
                let af = Float(a) / 255.0
                pixels[i] = UInt8(min(255, Float(pixels[i]) / af))
                pixels[i + 1] = UInt8(min(255, Float(pixels[i + 1]) / af))
                pixels[i + 2] = UInt8(min(255, Float(pixels[i + 2]) / af))
            }
        }
        return pixels
    }

    private func loadKritaUIIcons() {
        let candidateURLs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("ui_icons.png"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/ui_icons.png"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/ui_icons.png")
        ].compactMap { $0 }

        var sheetImage: CGImage?
        for url in candidateURLs {
            if let nsImg = NSImage(contentsOf: url),
               let cg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) {
                sheetImage = cg
                break
            }
        }

        guard let sheet = sheetImage else {
            NSLog("AxoPet: Failed to locate Krita UI icons ui_icons.png")
            return
        }

        for icon in UIIcon.allCases {
            let rect = CGRect(x: icon.rawValue * 16, y: 0, width: 16, height: 16)
            if let cropped = sheet.cropping(to: rect) {
                uiIconCache[icon] = cropped
            }
        }
    }

    private func loadKritaNavIcons() {
        let candidateURLs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("nav_icons.png"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/nav_icons.png"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/nav_icons.png")
        ].compactMap { $0 }

        var sheetImage: CGImage?
        for url in candidateURLs {
            if let nsImg = NSImage(contentsOf: url),
               let cg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) {
                sheetImage = cg
                break
            }
        }
        guard let sheet = sheetImage else {
            NSLog("AxoPet: Failed to locate Krita nav icons nav_icons.png")
            return
        }
        for icon in NavIcon.allCases {
            let rect = CGRect(x: icon.rawValue * 16, y: 0, width: 16, height: 16)
            if let cropped = sheet.cropping(to: rect) {
                navIconCache[icon] = cropped
            }
        }
    }

    private func preloadParticles() {
        let allParticles: [ParticleSprite] = [
            .bubbleSmall, .bubbleMedium, .bubbleLarge,
            .popBurst, .heart, .sleepZ, .foodShrimp,
            .toyPearl, .focusGlasses, .sparkleGold, .sparkleCyan
        ]
        for p in allParticles {
            particleCache[p] = renderParticle(grid: particleGrid(for: p))
        }
    }

    private func renderParticle(grid: [String]) -> CGImage {
        let height = grid.count
        let width = grid.first?.count ?? 1
        var pixels = [UInt8](repeating: 0, count: width * height * 4)

        for (y, row) in grid.enumerated() {
            for (x, ch) in row.enumerated() where x < width {
                let color = particlePalette[ch] ?? (0, 0, 0, 0)
                let idx = (y * width + x) * 4
                pixels[idx] = color.0
                pixels[idx + 1] = color.1
                pixels[idx + 2] = color.2
                pixels[idx + 3] = color.3
            }
        }
        return makeCGImage(pixels: pixels, width: width, height: height)
    }

    private func makeCGImage(pixels: [UInt8], width: Int, height: Int) -> CGImage {
        let colorSpace = CGColorSpaceCreateDeviceRGB()
        let bitmapInfo = CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue)
        var premultiplied = pixels
        for i in stride(from: 0, to: premultiplied.count, by: 4) {
            let a = Float(premultiplied[i + 3]) / 255.0
            premultiplied[i] = UInt8(Float(premultiplied[i]) * a)
            premultiplied[i + 1] = UInt8(Float(premultiplied[i + 1]) * a)
            premultiplied[i + 2] = UInt8(Float(premultiplied[i + 2]) * a)
        }
        let data = Data(premultiplied)
        let provider = CGDataProvider(data: data as CFData)!
        return CGImage(
            width: width,
            height: height,
            bitsPerComponent: 8,
            bitsPerPixel: 32,
            bytesPerRow: width * 4,
            space: colorSpace,
            bitmapInfo: bitmapInfo,
            provider: provider,
            decode: nil,
            shouldInterpolate: false,
            intent: .defaultIntent
        )!
    }

    private func makeEmptyPlaceholder() -> CGImage {
        makeCGImage(pixels: [UInt8](repeating: 0, count: 4), width: 1, height: 1)
    }

    private func particleGrid(for particle: ParticleSprite) -> [String] {
        switch particle {
        case .bubbleSmall:
            return [
                ".BBB.",
                "BuccB",
                "BcccB",
                "BcccB",
                ".BBB."
            ]
        case .bubbleMedium:
            return [
                "..BBBB..",
                ".BucccB.",
                "BuccccB.",
                "BccccccB",
                "BccccccB",
                "BcccccuB",
                ".BccccB.",
                "..BBBB.."
            ]
        case .bubbleLarge:
            return [
                "...BBBB...",
                ".BBucccBB.",
                ".BucccccB.",
                "BuccccccB.",
                "BccccccccB",
                "BccccccccB",
                "BccccccccB",
                ".BcccccuB.",
                ".BBccccBB.",
                "...BBBB..."
            ]
        case .popBurst:
            return [
                "u...B...u",
                ".B.....B.",
                ".........",
                "B..u.u..B",
                ".........",
                ".B.....B.",
                "u...B...u"
            ]
        case .heart:
            return [
                ".oo...oo.",
                "oHho.ohho",
                "oHhhohhho",
                "ohhhhhhho",
                ".ohhhhho.",
                "..ohhho..",
                "...oho...",
                "....o...."
            ]
        case .sleepZ:
            return [
                "zzzzzz",
                "ZZ..zz",
                "...zz.",
                "..zz..",
                ".zz...",
                "zzzzzz"
            ]
        case .foodShrimp:
            return [
                "..kkkk..",
                ".kRRrrk.",
                "kRrrrkkk",
                "krrrk...",
                ".krrk...",
                "..kk...."
            ]
        case .toyPearl:
            return [
                "...VVVV...",
                ".VVuvvvVV.",
                ".VuuvvvvV.",
                "VuvvvccvvV",
                "VvvvvccvvV",
                "VvvvcccvvV",
                "VvvccvvuvV",
                ".VvvvvvvV.",
                ".VVvvvvVV.",
                "...VVVV..."
            ]
        case .focusGlasses:
            return [
                ".gggg...gggg.",
                "gullgg.gullgg",
                "glllgggglllgg",
                ".gggg...gggg."
            ]
        case .sparkleGold:
            return [
                "..y..",
                ".yYy.",
                "yYYYy",
                ".yYy.",
                "..y.."
            ]
        case .sparkleCyan:
            return [
                "..C..",
                ".CYC.",
                "CYYYC",
                ".CYC.",
                "..C.."
            ]
        }
    }
}
