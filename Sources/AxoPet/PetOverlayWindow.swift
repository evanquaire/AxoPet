import AppKit
import CoreGraphics

protocol PetViewInteractionDelegate: AnyObject {
    func buildContextMenu() -> NSMenu
}

final class PetCanvasView: NSView {
    let simulation: PetSimulation
    var screenOrigin: CGPoint
    weak var interactionDelegate: PetViewInteractionDelegate?

    private var isDraggingPet = false
    private var lastDragTimestamp: TimeInterval = 0
    private var lastDrawnLocalRect: CGRect = .null

    // Static cached colors & fonts to guarantee ZERO heap allocations per frame in draw(_:)
    private static let bannerFillColor = NSColor(red: 0.145, green: 0.129, blue: 0.195, alpha: 0.92)
    private static let bannerStrokeColor = NSColor(red: 0.882, green: 0.349, blue: 0.549, alpha: 0.75)
    private static let bannerTextColor = NSColor(red: 1.0, green: 0.92, blue: 0.96, alpha: 1.0)
    private static let bannerAttrsBySize: [SpeechBubbleSize: [NSAttributedString.Key: Any]] = {
        var map: [SpeechBubbleSize: [NSAttributedString.Key: Any]] = [:]
        for sz in SpeechBubbleSize.allCases {
            map[sz] = [
                .font: NSFont.systemFont(ofSize: sz.fontSize, weight: .semibold),
                .foregroundColor: bannerTextColor
            ]
        }
        return map
    }()

    /// Invalidates ONLY the tiny changed region (previous + current bounding box) instead of the entire Retina screen!
    func markActiveRegionDirty(globalContentRect: CGRect) {
        let localNow = globalContentRect.offsetBy(dx: -screenOrigin.x, dy: -screenOrigin.y)
        let clippedNow = localNow.intersection(bounds)
        let hasNow = !clippedNow.isNull && !clippedNow.isEmpty
        let hasPrev = !lastDrawnLocalRect.isNull && !lastDrawnLocalRect.isEmpty

        if !hasNow && !hasPrev {
            return // 0 GPU/CPU work on screens that do not contain the pet or any particles!
        }

        let dirty: CGRect
        if hasNow && hasPrev {
            dirty = lastDrawnLocalRect.union(clippedNow).intersection(bounds).integral
        } else if hasNow {
            dirty = clippedNow.integral
        } else {
            dirty = lastDrawnLocalRect.intersection(bounds).integral
        }

        lastDrawnLocalRect = hasNow ? clippedNow : .null
        if !dirty.isNull && !dirty.isEmpty {
            setNeedsDisplay(dirty)
        }
    }

    init(frame: NSRect, screenOrigin: CGPoint, simulation: PetSimulation) {
        self.simulation = simulation
        self.screenOrigin = screenOrigin
        super.init(frame: frame)
        wantsLayer = false
    }

    required init?(coder: NSCoder) {
        fatalError("init(coder:) has not been implemented")
    }

    override var isOpaque: Bool { false }

    override func acceptsFirstMouse(for event: NSEvent?) -> Bool {
        true
    }

    override func draw(_ dirtyRect: NSRect) {
        guard let ctx = NSGraphicsContext.current?.cgContext else { return }
        ctx.clear(dirtyRect)
        ctx.interpolationQuality = .none
        ctx.setShouldAntialias(false)

        // Translate global simulation coordinates into this display's local window space
        ctx.saveGState()
        ctx.translateBy(x: -screenOrigin.x, y: -screenOrigin.y)
        let globalDirty = dirtyRect.offsetBy(dx: screenOrigin.x, dy: screenOrigin.y)

        // 1. Draw floating food items & bouncy pearl toy (skip anything outside dirtyRect)
        if !simulation.foods.isEmpty {
            let foodImg = PixelArtLibrary.shared.image(for: .foodShrimp)
            let foodScale: CGFloat = 3.0
            let fw = CGFloat(foodImg.width) * foodScale
            let fh = CGFloat(foodImg.height) * foodScale
            for food in simulation.foods {
                let rect = CGRect(x: food.position.x - fw * 0.5, y: food.position.y - fh * 0.5, width: fw, height: fh)
                if rect.intersects(globalDirty) {
                    ctx.draw(foodImg, in: rect)
                }
            }
        }

        if let pearl = simulation.toyPearl {
            let pearlImg = PixelArtLibrary.shared.image(for: .toyPearl)
            let pScale: CGFloat = 2.8
            let w = CGFloat(pearlImg.width) * pScale
            let h = CGFloat(pearlImg.height) * pScale
            let rect = CGRect(x: pearl.position.x - w * 0.5, y: pearl.position.y - h * 0.5, width: w, height: h)
            if rect.intersects(globalDirty) {
                ctx.draw(pearlImg, in: rect)
            }
        }

        // 2. Draw Axolotl sprite (real Krita 3-frame turn animation, active Morph race, subtle squash-and-stretch)
        let axoImg = PixelArtLibrary.shared.image(for: simulation.currentSpriteFrame, morph: simulation.morph)
        let sz = simulation.petFrameSize
        let flipX: CGFloat = simulation.shouldFlipHorizontally ? -1.0 : 1.0
        ctx.saveGState()
        ctx.translateBy(x: simulation.position.x, y: simulation.position.y)
        ctx.rotate(by: simulation.rotationAngle)
        ctx.scaleBy(
            x: flipX * simulation.visualScaleX,
            y: simulation.visualScaleY
        )
        let drawRect = CGRect(x: -sz.width * 0.5, y: -sz.height * 0.5, width: sz.width, height: sz.height)

        let currentFrame = simulation.currentSpriteFrame
        let pxScale = sz.width / CGFloat(PixelArtLibrary.spriteWidth)
        let headDelta = Self.headPixelOffset(for: currentFrame)
        let t = simulation.elapsedTime

        // Helper to draw a single cosmetic with per-animation anchor tracking & live micro-motion
        func drawCosmetic(_ cosmetic: AxoCosmetic) {
            let cosImg = PixelArtLibrary.shared.cosmeticImage(for: cosmetic)
            var dxPx: CGFloat = headDelta.x
            var dyPx: CGFloat = headDelta.y
            var extraAlpha: CGFloat = 1.0
            var extraScaleY: CGFloat = 1.0

            switch cosmetic {
            case .angelWings:
                // Dorsal wings sit BEHIND the axolotl's head/gills on its back and flutter gently!
                switch currentFrame {
                case .turnFront, .wave0, .wave1, .coding0, .coding1, .gaming0, .gaming1:
                    dxPx = -3.0
                    dyPx = headDelta.y * 0.5
                case .turnLeft3Q:
                    dxPx = 2.0
                    dyPx = 0
                case .turnRight3Q:
                    dxPx = -6.0
                    dyPx = 0
                case .read0, .read1, .readTurn0, .readTurn1:
                    dxPx = 2.5
                    dyPx = 2.5
                case .sleep0, .sleep1, .sleepPop0:
                    dxPx = 0.5
                    dyPx = 2.5
                case .sleepPop1:
                    dxPx = 0.5
                    dyPx = 1.5
                case .creative0, .creative1:
                    dxPx = 7.0
                    dyPx = -2.0
                default:
                    dxPx = 2.0
                    dyPx = headDelta.y * 0.7
                }
                let isCalm = simulation.state == .sleeping || simulation.state == .focusReading || simulation.isMinimalistMode || simulation.isPowerSaverMode
                if !simulation.isPowerSaverMode {
                    let flapSpeed: Double = isCalm ? 1.5 : 7.5
                    let flapAmp: CGFloat = isCalm ? 0.02 : 0.08
                    extraScaleY = 1.0 + CGFloat(sin(t * flapSpeed)) * flapAmp
                    dyPx += CGFloat(sin(t * flapSpeed)) * (isCalm ? 0.1 : 0.45)
                }

            case .cosmicAura:
                // Full-body celestial orbit floats softly around the axolotl
                switch currentFrame {
                case .read0, .read1, .readTurn0, .readTurn1, .sleep0, .sleep1:
                    dxPx = 1.0
                    dyPx = 1.5
                default:
                    dxPx = 0
                    dyPx = 0
                }
                if !simulation.isMinimalistMode && !simulation.isPowerSaverMode {
                    dyPx += CGFloat(sin(t * 2.4)) * 0.85
                    extraAlpha = 0.86 + 0.14 * CGFloat(0.5 + 0.5 * sin(t * 3.6))
                } else {
                    extraAlpha = 0.82
                }

            case .solarAmulet:
                // Legendary solar amulet tracks the head/neck & shimmers gently (static in minimalist / power saver)
                extraAlpha = (simulation.isMinimalistMode || simulation.isPowerSaverMode) ? 0.95 : (0.90 + 0.10 * CGFloat(0.5 + 0.5 * sin(t * 4.2)))

            default:
                break
            }

            ctx.saveGState()
            // CoreGraphics Y points upward, while PNG pixel Y points downward -> negate dyPx
            ctx.translateBy(x: dxPx * pxScale, y: -dyPx * pxScale)
            if extraScaleY != 1.0 {
                ctx.scaleBy(x: 1.0, y: extraScaleY)
            }
            if extraAlpha < 1.0 {
                ctx.setAlpha(extraAlpha)
            }
            ctx.draw(cosImg, in: drawRect)
            ctx.restoreGState()
        }

        // 2a. Back-layer cosmetics (rendered BEHIND the axolotl so gills & body overlap naturally!)
        if simulation.state != .egg, let acc = simulation.equippedCosmetics[.accessory] {
            drawCosmetic(acc)
        }

        // 2b. Axolotl sprite
        ctx.draw(axoImg, in: drawRect)

        // 2c. Front-layer cosmetics (necklaces/bow tie, face items, hats — rendered IN FRONT of the axolotl)
        if simulation.state != .egg {
            let isPropBlockingNeck = (currentFrame == .coding0 || currentFrame == .coding1 || currentFrame == .gaming0 || currentFrame == .gaming1)
            if !isPropBlockingNeck, let neck = simulation.equippedCosmetics[.neck] {
                drawCosmetic(neck)
            }
            if let face = simulation.equippedCosmetics[.face] {
                drawCosmetic(face)
            }
            if simulation.state != .sleeping, let hat = simulation.equippedCosmetics[.hat] {
                drawCosmetic(hat)
            }
        }

        // Draw tiny golden starry crown on the wise Elder axolotl (only if no hat cosmetic is equipped)
        if simulation.isElderCrownVisible {
            let crownImg = PixelArtLibrary.shared.image(for: .elderCrown)
            let crownRect = CGRect(
                x: -sz.width * 0.5 - sz.width * 0.19,
                y: -sz.height * 0.5 + sz.height * 0.28,
                width: sz.width,
                height: sz.height
            )
            ctx.saveGState()
            ctx.translateBy(x: headDelta.x * pxScale, y: -headDelta.y * pxScale)
            ctx.draw(crownImg, in: crownRect)
            ctx.restoreGState()
        }
        ctx.restoreGState()

        // 3. Draw particles (bubbles, pop bursts, hearts, sleep Z)
        for p in simulation.particles {
            let sprite: ParticleSprite
            let scale: CGFloat
            var alpha: CGFloat = 1.0

            switch p.kind {
            case .bubble(let sizeIndex):
                switch sizeIndex {
                case 0: sprite = .bubbleSmall; scale = 2.6
                case 1: sprite = .bubbleMedium; scale = 2.6
                default: sprite = .bubbleLarge; scale = 2.6
                }
                if p.age > p.lifetime - 0.6 {
                    alpha = CGFloat(max(0, (p.lifetime - p.age) / 0.6))
                }
            case .popBurst:
                sprite = .popBurst
                scale = 2.8
                alpha = CGFloat(max(0, 1.0 - p.age / p.lifetime))
            case .heart:
                sprite = .heart
                scale = 2.4
                alpha = CGFloat(max(0, 1.0 - (p.age / p.lifetime) * 0.9))
            case .sleepZ:
                sprite = .sleepZ
                scale = 2.5
                alpha = CGFloat(max(0, 1.0 - (p.age / p.lifetime)))
            case .sparkle(let isGold):
                sprite = isGold ? .sparkleGold : .sparkleCyan
                scale = 2.2
                alpha = CGFloat(max(0, sin((p.age / p.lifetime) * .pi)))
            }

            let img = PixelArtLibrary.shared.image(for: sprite)
            let w = CGFloat(img.width) * scale
            let h = CGFloat(img.height) * scale
            let rect = CGRect(x: p.position.x - w * 0.5, y: p.position.y - h * 0.5, width: w, height: h)
            guard rect.intersects(globalDirty) else { continue }

            ctx.saveGState()
            ctx.setAlpha(alpha)
            ctx.draw(img, in: rect)
            ctx.restoreGState()
        }

        // 4. Draw discreet floating speech banner (zero per-frame color/font allocations!)
        if simulation.areSpeechBubblesEnabled, let banner = simulation.speechBanner, let bannerRect = simulation.speechBannerHitRect, bannerRect.intersects(globalDirty) {
            ctx.saveGState()
            ctx.setShouldAntialias(true)
            let radius = bannerRect.height * 0.42
            let path = NSBezierPath(roundedRect: bannerRect, xRadius: radius, yRadius: radius)
            Self.bannerFillColor.setFill()
            path.fill()
            Self.bannerStrokeColor.setStroke()
            path.lineWidth = 1.2
            path.stroke()

            let attrs = Self.bannerAttrsBySize[simulation.speechBubbleSize] ?? [:]
            let textSize = (banner.text as NSString).size(withAttributes: attrs)
            let textPoint = CGPoint(
                x: bannerRect.midX - textSize.width * 0.5,
                y: bannerRect.midY - textSize.height * 0.5
            )
            (banner.text as NSString).draw(at: textPoint, withAttributes: attrs)
            ctx.restoreGState()
        }

        ctx.restoreGState()
    }

    // MARK: - Mouse Events (Global Screen Coordinates for Seamless Multi-Monitor Dragging)

    override func mouseDown(with event: NSEvent) {
        let point = NSEvent.mouseLocation

        if simulation.tryDismissSpeechBanner(at: point) {
            return
        }

        if simulation.tryPopBubble(at: point) {
            return
        }

        if simulation.petHitRect.insetBy(dx: -8, dy: -8).contains(point) {
            if event.clickCount == 2 {
                simulation.triggerHappySpin()
                return
            }
            isDraggingPet = true
            lastDragTimestamp = event.timestamp
            simulation.beginDrag(at: point)
        }
    }

    override func mouseDragged(with event: NSEvent) {
        guard isDraggingPet else { return }
        let point = NSEvent.mouseLocation
        let dt = max(0.008, event.timestamp - lastDragTimestamp)
        lastDragTimestamp = event.timestamp
        simulation.updateDrag(to: point, dt: dt)
    }

    override func mouseUp(with event: NSEvent) {
        if isDraggingPet {
            isDraggingPet = false
            simulation.endDrag()
        }
    }

    override func rightMouseDown(with event: NSEvent) {
        let point = NSEvent.mouseLocation
        guard simulation.petHitRect.insetBy(dx: -10, dy: -10).contains(point),
              let menu = interactionDelegate?.buildContextMenu() else {
            return
        }
        NSMenu.popUpContextMenu(menu, with: event, for: self)
    }

    var isCurrentlyDragging: Bool {
        isDraggingPet
    }

    /// Exact per-frame head anchor offset (in 48x32 art pixels, +x right, +y down) relative to `idle0`.
    /// Keeps hats, glasses, masks, mustaches and bow ties locked to the axolotl's head in EVERY animation!
    static func headPixelOffset(for frame: AxoSpriteFrame) -> CGPoint {
        switch frame {
        case .swim0, .swim1, .swim3, .swim4, .swim5, .swim6, .swim7,
             .idle0, .blink, .eat0, .transition0, .transition1,
             .moodSulky0, .moodSulky1, .elderCrown:
            return .zero
        case .swim2:
            return CGPoint(x: 0, y: 0.5)
        case .idle1:
            return CGPoint(x: 0, y: 1.0)
        case .idle3:
            return CGPoint(x: 0, y: -1.0)
        case .happy0:
            return CGPoint(x: 0, y: -1.0)
        case .happy1:
            return CGPoint(x: 0, y: 1.0)
        case .dragged0, .dragged1, .dragged2, .dragged3:
            return CGPoint(x: 0, y: -1.0)
        case .sleep0, .sleep1, .sleepPop0:
            return CGPoint(x: 0.5, y: 2.5)
        case .sleepPop1:
            return CGPoint(x: 0.5, y: 1.5)
        case .turnLeft3Q:
            return CGPoint(x: 5.5, y: 0)
        case .turnFront:
            return CGPoint(x: 10.0, y: 0)
        case .turnRight3Q:
            return CGPoint(x: 14.0, y: 0)
        case .read0, .readTurn0, .readTurn1:
            return CGPoint(x: 3.5, y: 3.0)
        case .read1:
            return CGPoint(x: 3.5, y: 3.5)
        case .breakChill0:
            return CGPoint(x: 1.0, y: -0.5)
        case .breakChill1:
            return CGPoint(x: 2.0, y: 0.5)
        case .wave0:
            return CGPoint(x: 9.8, y: 0)
        case .wave1:
            return CGPoint(x: 9.8, y: 1.0)
        case .moodHungry0, .moodHungry1:
            return CGPoint(x: -0.5, y: -0.5)
        case .gaming0, .gaming1, .coding0, .coding1:
            return CGPoint(x: 10.0, y: 0)
        case .creative0, .creative1:
            return CGPoint(x: 11.0, y: -3.0)
        case .music0:
            return CGPoint(x: 0, y: -1.0)
        case .music1:
            return CGPoint(x: 0, y: 1.0)
        case .egg0, .egg1, .eggCrack:
            return .zero
        }
    }
}

final class PetOverlayWindow: NSPanel {
    init(screen: NSScreen) {
        super.init(
            contentRect: screen.frame,
            styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        level = .floating
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        ignoresMouseEvents = true
        hidesOnDeactivate = false
        isMovable = false
        isReleasedWhenClosed = false
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}
