import AppKit
import Foundation

final class PetSimulation {
    /// Visible frames of all connected macOS screens in global screen coordinates
    var screenBounds: [CGRect] {
        didSet {
            if screenBounds.isEmpty {
                screenBounds = [CGRect(x: 0, y: 0, width: 1440, height: 900)]
            }
            if currentScreenIndex >= screenBounds.count {
                currentScreenIndex = 0
            }
            bounds = screenBounds[currentScreenIndex]
        }
    }
    var currentScreenIndex: Int = 0
    /// Active screen's visible frame (in global coordinates)
    var bounds: CGRect

    // Multi-screen playful hopping (stays mostly on primary screen 0, visits secondary ~once every 10 min!)
    private var nextScreenHopTimer: TimeInterval = Double.random(in: 570...630)
    private var secondaryScreenStayTimer: TimeInterval = 0
    private var isCrossingScreens: Bool = false
    private var borderCrossAnimTimer: TimeInterval = 0
    private let borderCrossAnimDuration: TimeInterval = 1.65

    // V3 Optional Care, Personality, Mood, Aging & Morph (ready for future races!)
    var isCareSystemEnabled: Bool = PetPreferences.shared.isCareSystemEnabled {
        didSet {
            PetPreferences.shared.isCareSystemEnabled = isCareSystemEnabled
            onStatsChanged?()
        }
    }
    var isAgingEnabled: Bool = PetPreferences.shared.isAgingEnabled {
        didSet {
            PetPreferences.shared.isAgingEnabled = isAgingEnabled
            onStatsChanged?()
        }
    }
    var personality: AxoPersonality = PetPreferences.shared.personality {
        didSet { PetPreferences.shared.personality = personality }
    }
    var petName: String = PetPreferences.shared.petName {
        didSet { PetPreferences.shared.petName = petName }
    }
    var morph: AxoMorph = PetPreferences.shared.morph {
        didSet { PetPreferences.shared.morph = morph }
    }
    var lifeStage: AxoLifeStage = PetPreferences.shared.lifeStage {
        didSet { PetPreferences.shared.lifeStage = lifeStage }
    }
    var stageAgeSeconds: TimeInterval = PetPreferences.shared.stageAgeSeconds
    var stageThresholdSeconds: TimeInterval = PetPreferences.shared.stageThresholdSeconds {
        didSet { PetPreferences.shared.stageThresholdSeconds = stageThresholdSeconds }
    }
    var generation: Int = PetPreferences.shared.generation {
        didSet { PetPreferences.shared.generation = generation }
    }
    var hunger: Double = PetPreferences.shared.hunger
    var happiness: Double = PetPreferences.shared.happiness

    // V5 Economy & Cosmetics
    var shells: Int = PetPreferences.shared.shells {
        didSet { PetPreferences.shared.shells = shells }
    }
    var ownedCosmetics: Set<AxoCosmetic> = PetPreferences.shared.ownedCosmetics {
        didSet { PetPreferences.shared.ownedCosmetics = ownedCosmetics }
    }
    var equippedCosmetics: [CosmeticSlot: AxoCosmetic] = PetPreferences.shared.equippedCosmetics {
        didSet { PetPreferences.shared.equippedCosmetics = equippedCosmetics }
    }
    private var passiveShellTimer: TimeInterval = 0

    var hasLegendaryCosmeticEquipped: Bool {
        equippedCosmetics.values.contains { $0.rarity == .legendary }
    }

    private var eggHatchingTimer: TimeInterval = 0
    private var lagoonAscendTimer: TimeInterval = 0
    private var moodHintCooldown: TimeInterval = 45.0
    private var lastAlertedMood: AxoMood = .happy
    private var personalityQuirkTimer: TimeInterval = Double.random(in: 22...42)
    private var auraSparkleTimer: TimeInterval = 0.6
    private var carePersistAccumulator: TimeInterval = 0
    private var isDraggingEgg: Bool = false

    var currentMood: AxoMood {
        guard isCareSystemEnabled else { return .happy }
        if hunger < 35 { return .hungry }
        if happiness < 35 { return .sulky }
        if happiness >= 80 && hunger >= 55 { return .ecstatic }
        return .happy
    }

    var isElderCrownVisible: Bool {
        isAgingEnabled && lifeStage == .elder && state != .egg && state != .sleeping && state != .focusReading && equippedCosmetics[.hat] == nil
    }

    // Animation test preview override (for the hidden test lab)
    private var previewDraggedTimer: TimeInterval = 0

    // Pet physics & smooth animation transform
    var position: CGPoint
    var velocity: CGVector = .zero
    var facingRight: Bool = false
    var visualScaleX: CGFloat = 1.0
    var visualScaleY: CGFloat = 1.0
    var rotationAngle: CGFloat = 0
    var state: PetState = .swimming

    // 3-frame Krita turn-around animation (no paper-card flip!)
    private var turnTimer: TimeInterval = 0
    private let turnDuration: TimeInterval = 0.24
    private var turningToRight: Bool = false

    // 2-frame Krita idle <-> swim transition animation
    private var swimTransitionTimer: TimeInterval = 0
    private let swimTransitionDuration: TimeInterval = 0.22
    private var transitioningToSwim: Bool = true
    private var lastMotionState: PetState = .swimming

    // User preferences
    var petSize: PetSize = PetPreferences.shared.petSize {
        didSet { PetPreferences.shared.petSize = petSize }
    }
    var isFollowCursor: Bool = PetPreferences.shared.isFollowCursor {
        didSet { PetPreferences.shared.isFollowCursor = isFollowCursor }
    }
    var areSpeechBubblesEnabled: Bool = PetPreferences.shared.areSpeechBubblesEnabled {
        didSet {
            PetPreferences.shared.areSpeechBubblesEnabled = areSpeechBubblesEnabled
            onStatsChanged?()
        }
    }
    var speechBubbleSize: SpeechBubbleSize = PetPreferences.shared.speechBubbleSize {
        didSet {
            PetPreferences.shared.speechBubbleSize = speechBubbleSize
            onStatsChanged?()
        }
    }
    var isEdgeOnlyMode: Bool = PetPreferences.shared.isEdgeOnlyMode {
        didSet {
            PetPreferences.shared.isEdgeOnlyMode = isEdgeOnlyMode
            if isEdgeOnlyMode && state == .swimming || (isEdgeOnlyMode && state == .floating) {
                pickNewSwimTarget()
                state = .swimming
            }
            onStatsChanged?()
        }
    }
    var isMinimalistMode: Bool = PetPreferences.shared.isMinimalistMode {
        didSet {
            PetPreferences.shared.isMinimalistMode = isMinimalistMode
            onStatsChanged?()
        }
    }
    var isPowerSaverMode: Bool = PetPreferences.shared.isPowerSaverMode {
        didSet {
            PetPreferences.shared.isPowerSaverMode = isPowerSaverMode
            onStatsChanged?()
        }
    }
    // V6 Contextual PC Activity reactions
    var isActivityReactionsEnabled: Bool = PetPreferences.shared.isActivityReactionsEnabled {
        didSet {
            PetPreferences.shared.isActivityReactionsEnabled = isActivityReactionsEnabled
            if !isActivityReactionsEnabled, case .activityReaction = state {
                state = .swimming
                pickNewSwimTarget()
            }
            onStatsChanged?()
        }
    }
    var detectedAppActivity: AppActivityKind? = nil
    private var nextActivityReactionTimer: TimeInterval = Double.random(in: 85...150)
    private var activityReactionDuration: TimeInterval = 16.0
    private var currentEdgeIndex: Int = 0  // 0: bottom, 1: right, 2: top, 3: left

    // Entities
    var particles: [Particle] = []
    var foods: [FoodItem] = []
    var toyPearl: ToyPearl?
    var speechBanner: PetSpeechBanner?

    // V2 Activity & Focus / Break state
    var isFocusModeActive: Bool = false
    var isBreakModeActive: Bool = false
    private var isSettledInFocusCorner: Bool = false
    private var nextPageTurnTimer: TimeInterval = 4.2
    private var pageTurnAnimTimer: TimeInterval = 0
    private var breakHeartTimer: TimeInterval = 3.5
    var totalBubblesPopped: Int = PetPreferences.shared.totalBubblesPopped {
        didSet { PetPreferences.shared.totalBubblesPopped = totalBubblesPopped }
    }
    var bestBubbleCombo: Int = PetPreferences.shared.bestBubbleCombo {
        didSet { PetPreferences.shared.bestBubbleCombo = bestBubbleCombo }
    }
    var currentBubbleCombo: Int = 0
    private var bubbleComboResetTimer: TimeInterval = 0
    var onStatsChanged: (() -> Void)?

    private static let swimSequence: [AxoSpriteFrame] = [.swim0, .swim1, .swim2, .swim3, .swim4, .swim5, .swim6, .swim7]

    /// Compact visual fingerprint to skip GPU redraws completely on ticks where nothing visibly changed!
    struct RenderSignature: Equatable {
        let px: Int
        let py: Int
        let frame: AxoSpriteFrame
        let flipped: Bool
        let rot: Int
        let sx: Int
        let sy: Int
        let size: PetSize
        let stage: AxoLifeStage
        let morph: AxoMorph
        let equippedCount: Int
        let equippedHash: Int
        let hasAnimatedCosmetic: Bool
        let entityCount: Int
        let bannerText: String?
        let bannerSize: SpeechBubbleSize
    }

    var currentRenderSignature: RenderSignature {
        var eqHash = 0
        var animCos = false
        for (slot, cos) in equippedCosmetics {
            eqHash ^= (slot.rawValue.hashValue &* 31) ^ cos.frameIndex
            if !isMinimalistMode && !isPowerSaverMode && (cos == .angelWings || cos == .cosmicAura || cos == .solarAmulet) {
                animCos = true
            }
        }
        return RenderSignature(
            px: Int((position.x * 2.0).rounded()),
            py: Int((position.y * 2.0).rounded()),
            frame: currentSpriteFrame,
            flipped: shouldFlipHorizontally,
            rot: Int((rotationAngle * 100.0).rounded()),
            sx: Int((visualScaleX * 100.0).rounded()),
            sy: Int((visualScaleY * 100.0).rounded()),
            size: petSize,
            stage: lifeStage,
            morph: morph,
            equippedCount: equippedCosmetics.count,
            equippedHash: eqHash,
            hasAnimatedCosmetic: animCos,
            entityCount: particles.count + foods.count + (toyPearl == nil ? 0 : 1),
            bannerText: areSpeechBubblesEnabled ? speechBanner?.text : nil,
            bannerSize: speechBubbleSize
        )
    }
    private(set) var elapsedTime: TimeInterval = 0
    private var swimAnimPhase: Double = 0
    private var idleAnimPhase: Double = 0
    private var stateTimer: TimeInterval = 0
    private var idleSinceInteraction: TimeInterval = 0
    private var swimTarget: CGPoint
    private var nextBubbleTimer: TimeInterval = 3.0
    private var nextSleepZTimer: TimeInterval = 1.6
    private var napMaxDuration: TimeInterval = 95.0
    private var sleepBubblePopTimer: TimeInterval = 0
    private var sleepHoverArmed: Bool = false
    private var blinkTimer: TimeInterval = 3.8
    private var isBlinking: Bool = false
    private var eatAnimTimer: TimeInterval = 0
    private var spinProgress: CGFloat = 0
    private var bounceImpulse: CGFloat = 0

    // Petting detection
    private var lastHoverPoint: CGPoint?
    private var pettingAccumulator: CGFloat = 0
    private var pettedHoldTimer: TimeInterval = 0
    private var heartCooldown: TimeInterval = 0

    // Dragging tracking & silky-smooth damped tilt (zero jitter!)
    private var dragOffset: CGPoint = .zero
    private var lastDragPosition: CGPoint = .zero
    private var dragVelocity: CGVector = .zero
    private var smoothDragVx: CGFloat = 0
    private var dragBubbleCooldown: TimeInterval = 0.7

    init(screenBounds: [CGRect]) {
        let validScreens = screenBounds.isEmpty ? [CGRect(x: 0, y: 0, width: 1440, height: 900)] : screenBounds
        self.screenBounds = validScreens
        self.currentScreenIndex = 0
        self.bounds = validScreens[0]
        let start = CGPoint(x: validScreens[0].midX, y: validScreens[0].midY)
        self.position = start
        self.swimTarget = start
        if isAgingEnabled && lifeStage == .egg {
            self.state = .egg
            if stageThresholdSeconds > 60 {
                stageThresholdSeconds = AxoLifeStage.egg.rollRandomDurationSeconds()
            }
        } else {
            pickNewSwimTarget()
        }
    }

    func setMinimalistMode(_ enabled: Bool) {
        isMinimalistMode = enabled
        if enabled {
            // Disable care, aging, speech bubbles, app reactions, sleep, wave & cross-screen hops for pure calm!
            isCareSystemEnabled = false
            setAgingEnabled(false)
            areSpeechBubblesEnabled = false
            isActivityReactionsEnabled = false
            speechBanner = nil
            borderCrossAnimTimer = 0
            isCrossingScreens = false
            if state == .sleeping || state == .egg || state == .ascendingToLagoon || state == .happySpin || state == .swimming {
                state = .floating
                stateTimer = 0
                velocity = .zero
            } else if case .activityReaction = state {
                state = .floating
                stateTimer = 0
                velocity = .zero
            }
        }
        saveStateNow()
        onStatsChanged?()
    }

    func setAgingEnabled(_ enabled: Bool) {
        if enabled == isAgingEnabled { return }
        isAgingEnabled = enabled
        if enabled {
            // Turning ON Aging starts fresh in Egg mode (< 1 min to hatch)!
            lifeStage = .egg
            stageAgeSeconds = 0
            stageThresholdSeconds = AxoLifeStage.egg.rollRandomDurationSeconds()
            eggHatchingTimer = 0
            isFocusModeActive = false
            isBreakModeActive = false
            state = .egg
            velocity = .zero
            spawnBubbleBurst(count: 5)
            speechBanner = PetSpeechBanner(text: "🥚 Un œuf apparaît !", isHydrationReminder: false, remainingTime: 3.5)
        } else {
            isDraggingEgg = false
            eggHatchingTimer = 0
            if state == .egg || state == .ascendingToLagoon {
                state = .swimming
                pickNewSwimTarget()
            }
        }
        saveStateNow()
        onStatsChanged?()
    }

    /// Resets Bestiary, Generation, Age, Morph, Personality, Care & Bubble stats back to a brand-new start!
    func resetAllProgressToZero() {
        let prefs = PetPreferences.shared
        prefs.discoveredMorphs = [.leucistic]
        prefs.bestiaryCompletionClaimed = false
        morph = .leucistic
        petName = "AxoPet"
        generation = 1
        personality = AxoPersonality.allCases.randomElement() ?? .curious
        hunger = 90
        happiness = 90
        shells = AxoEconomy.startingShells
        ownedCosmetics = []
        equippedCosmetics = [:]
        passiveShellTimer = 0
        totalBubblesPopped = 0
        bestBubbleCombo = 0
        currentBubbleCombo = 0
        stageAgeSeconds = 0
        eggHatchingTimer = 0
        isDraggingEgg = false
        isFocusModeActive = false
        isBreakModeActive = false
        isCrossingScreens = false
        borderCrossAnimTimer = 0
        toyPearl = nil
        foods.removeAll()

        if isAgingEnabled {
            lifeStage = .egg
            stageThresholdSeconds = AxoLifeStage.egg.rollRandomDurationSeconds()
            state = .egg
            velocity = .zero
        } else {
            lifeStage = .adult
            stageThresholdSeconds = AxoLifeStage.adult.rollRandomDurationSeconds()
            state = .swimming
            pickNewSwimTarget()
        }

        speechBanner = PetSpeechBanner(text: "✨ Nouveau départ !", isHydrationReminder: false, remainingTime: 3.0)
        spawnBubbleBurst(count: 5)
        saveStateNow()
        onStatsChanged?()
    }

    func saveStateNow() {
        let prefs = PetPreferences.shared
        prefs.isCareSystemEnabled = isCareSystemEnabled
        prefs.isAgingEnabled = isAgingEnabled
        prefs.personality = personality
        prefs.petName = petName
        prefs.morph = morph
        prefs.lifeStage = lifeStage
        prefs.stageAgeSeconds = stageAgeSeconds
        prefs.stageThresholdSeconds = stageThresholdSeconds
        prefs.generation = generation
        prefs.hunger = hunger
        prefs.happiness = happiness
        prefs.shells = shells
        prefs.ownedCosmetics = ownedCosmetics
        prefs.equippedCosmetics = equippedCosmetics
        prefs.synchronize()
    }

    convenience init(bounds: CGRect) {
        self.init(screenBounds: [bounds])
    }

    var petFrameSize: CGSize {
        let stageMul: CGFloat = isAgingEnabled ? lifeStage.scaleMultiplier : 1.0
        let s = petSize.pixelScale * stageMul
        return CGSize(
            width: CGFloat(PixelArtLibrary.spriteWidth) * s,
            height: CGFloat(PixelArtLibrary.spriteHeight) * s
        )
    }

    var petHitRect: CGRect {
        let sz = petFrameSize
        return CGRect(
            x: position.x - sz.width * 0.5,
            y: position.y - sz.height * 0.5,
            width: sz.width,
            height: sz.height
        )
    }

    /// Tight global bounding box covering the axolotl, cosmetics, particles, food, pearl & speech banner.
    /// Used for dirty-rect rendering so macOS only redraws the tiny changed area instead of the whole display!
    var contentBoundingRect: CGRect {
        let sz = petFrameSize
        // Generous padding around pet to cover rotation, squash/stretch, Elder crown, hats & cosmic aura
        let padX = sz.width * 0.42 + 18
        let padY = sz.height * 0.52 + 18
        var rect = CGRect(
            x: position.x - sz.width * 0.5 - padX,
            y: position.y - sz.height * 0.5 - padY,
            width: sz.width + padX * 2,
            height: sz.height + padY * 2
        )
        for food in foods {
            rect = rect.union(CGRect(x: food.position.x - 28, y: food.position.y - 28, width: 56, height: 56))
        }
        if let pearl = toyPearl {
            rect = rect.union(CGRect(x: pearl.position.x - 28, y: pearl.position.y - 28, width: 56, height: 56))
        }
        for p in particles {
            rect = rect.union(CGRect(x: p.position.x - 28, y: p.position.y - 28, width: 56, height: 56))
        }
        if let bannerRect = speechBannerHitRect {
            rect = rect.union(bannerRect.insetBy(dx: -6, dy: -6))
        }
        return rect
    }

    /// True when the pet is calm/stationary enough that 20 FPS looks 100% identical to 60 FPS (saves ~65% CPU/battery!)
    var prefersLowPowerFrameRate: Bool {
        guard foods.isEmpty, toyPearl == nil, particles.isEmpty, !isCrossingScreens, borderCrossAnimTimer <= 0, turnTimer <= 0, swimTransitionTimer <= 0, sleepBubblePopTimer <= 0 else {
            return false
        }
        switch state {
        case .sleeping, .egg, .focusReading, .breakRelax, .activityReaction:
            return true
        case .floating:
            return isMinimalistMode || abs(velocity.dx) < 8 && abs(velocity.dy) < 8
        default:
            return false
        }
    }

    var shouldFlipHorizontally: Bool {
        // Wave, egg (including dragged egg), and turn frames are explicitly front/oriented, so never mirror them
        if state == .egg || isDraggingEgg || state == .ascendingToLagoon || borderCrossAnimTimer > 0 {
            return false
        }
        if turnTimer > 0 && state != .dragged && state != .sleeping && state != .happySpin {
            return false
        }
        return facingRight
    }

    var currentSpriteFrame: AxoSpriteFrame {
        if state == .egg || isDraggingEgg {
            if eggHatchingTimer > 0 { return .eggCrack }
            let idx = Int(elapsedTime * (isDraggingEgg ? 4.5 : 2.2)) % 2
            return idx == 0 ? .egg0 : .egg1
        }
        if state == .ascendingToLagoon {
            let idx = Int(elapsedTime * 5.0) % 2
            return idx == 0 ? .wave0 : .wave1
        }
        if eatAnimTimer > 0 {
            return .eat0
        }
        if borderCrossAnimTimer > 0 {
            let idx = Int(elapsedTime * 6.0) % 2
            return idx == 0 ? .wave0 : .wave1
        }
        if turnTimer > 0 && state != .dragged && state != .sleeping && state != .happySpin {
            let progress = 1.0 - (turnTimer / turnDuration)
            if turningToRight {
                // Turning Left -> Right: 3/4 left -> front -> 3/4 right
                if progress < 0.33 { return .turnLeft3Q }
                if progress < 0.67 { return .turnFront }
                return .turnRight3Q
            } else {
                // Turning Right -> Left: 3/4 right -> front -> 3/4 left
                if progress < 0.33 { return .turnRight3Q }
                if progress < 0.67 { return .turnFront }
                return .turnLeft3Q
            }
        }
        if swimTransitionTimer > 0 && (state == .swimming || state == .chasingFood || state == .floating) {
            let progress = 1.0 - (swimTransitionTimer / swimTransitionDuration)
            if transitioningToSwim {
                return progress < 0.5 ? .transition0 : .transition1
            } else {
                return progress < 0.5 ? .transition1 : .transition0
            }
        }
        switch state {
        case .dragged:
            let seq: [AxoSpriteFrame] = [.dragged0, .dragged1, .dragged2, .dragged3]
            let idx = Int(elapsedTime * 5.8) % seq.count
            return seq[idx]
        case .sleeping:
            if sleepBubblePopTimer > 0 {
                return sleepBubblePopTimer > 0.18 ? .sleepPop0 : .sleepPop1
            }
            let idx = Int(elapsedTime * 1.4) % 2
            return idx == 0 ? .sleep0 : .sleep1
        case .petted, .happySpin:
            let idx = Int(elapsedTime * 7.5) % 2
            return idx == 0 ? .happy0 : .happy1
        case .focusReading:
            if pageTurnAnimTimer > 0 {
                return pageTurnAnimTimer > 0.35 ? .readTurn0 : .readTurn1
            }
            if isBlinking {
                return .read1
            }
            return .read0
        case .breakRelax:
            let idx = Int(elapsedTime * 2.2) % 2
            return idx == 0 ? .breakChill0 : .breakChill1
        case .floating:
            if isCareSystemEnabled {
                if currentMood == .hungry {
                    return Int(elapsedTime * 2.6) % 2 == 0 ? .moodHungry0 : .moodHungry1
                }
                if currentMood == .sulky {
                    return Int(elapsedTime * 2.2) % 2 == 0 ? .moodSulky0 : .moodSulky1
                }
            }
            if isBlinking { return .blink }
            let idleSeq: [AxoSpriteFrame] = [.idle0, .idle1, .idle0, .idle3]
            return idleSeq[Int(idleAnimPhase) % idleSeq.count]
        case .swimming, .chasingFood, .chasingToy:
            if isCareSystemEnabled && state == .swimming {
                if currentMood == .hungry && Int(elapsedTime * 0.7) % 3 == 0 {
                    return Int(elapsedTime * 3.0) % 2 == 0 ? .moodHungry0 : .moodHungry1
                }
                if currentMood == .sulky && Int(elapsedTime * 0.7) % 3 == 0 {
                    return Int(elapsedTime * 2.5) % 2 == 0 ? .moodSulky0 : .moodSulky1
                }
            }
            if isBlinking { return .blink }
            return Self.swimSequence[Int(swimAnimPhase) % Self.swimSequence.count]
        case .egg:
            return eggHatchingTimer > 0 ? .eggCrack : .egg0
        case .ascendingToLagoon:
            return Int(elapsedTime * 5.0) % 2 == 0 ? .wave0 : .wave1
        case .activityReaction(let kind):
            switch kind {
            case .gaming:
                return Int(elapsedTime * 4.5) % 2 == 0 ? .gaming0 : .gaming1
            case .reading:
                if pageTurnAnimTimer > 0 {
                    return pageTurnAnimTimer > 0.14 ? .readTurn0 : .readTurn1
                }
                return Int(elapsedTime * 1.4) % 2 == 0 ? .read0 : .read1
            case .coding:
                return Int(elapsedTime * 5.0) % 2 == 0 ? .coding0 : .coding1
            case .music:
                return Int(elapsedTime * 3.2) % 2 == 0 ? .music0 : .music1
            case .creative:
                return Int(elapsedTime * 3.0) % 2 == 0 ? .creative0 : .creative1
            }
        }
    }

    // MARK: - Main Simulation Tick (60 FPS)

    func update(dt: TimeInterval, mouseInView: CGPoint, canInteract: Bool) {
        let clampedDt = min(dt, isPowerSaverMode ? 0.16 : 0.05)
        elapsedTime += clampedDt
        stateTimer += clampedDt
        idleSinceInteraction += clampedDt
        heartCooldown = max(0, heartCooldown - clampedDt)
        eatAnimTimer = max(0, eatAnimTimer - clampedDt)
        turnTimer = max(0, turnTimer - clampedDt)
        swimTransitionTimer = max(0, swimTransitionTimer - clampedDt)

        if previewDraggedTimer > 0 {
            previewDraggedTimer = max(0, previewDraggedTimer - clampedDt)
            if previewDraggedTimer == 0 && state == .dragged {
                state = .swimming
                pickNewSwimTarget()
            }
        }

        // Update current screen index if pet has moved onto another display
        updateCurrentScreenIndex()

        // Cute border-crossing barrel-roll animation
        if borderCrossAnimTimer > 0 {
            borderCrossAnimTimer = max(0, borderCrossAnimTimer - clampedDt)
        }

        // Primary-screen preference: stays mostly on screen 0, brief playful visits to secondary screens!
        if !isMinimalistMode && screenBounds.count > 1 && !isFocusModeActive && !isBreakModeActive && !isFollowCursor && state != .dragged && state != .sleeping {
            if currentScreenIndex == 0 {
                secondaryScreenStayTimer = 0
                if !isCrossingScreens {
                    nextScreenHopTimer -= clampedDt
                    if nextScreenHopTimer <= 0 {
                        nextScreenHopTimer = Double.random(in: 570...630)
                        triggerPlayfulScreenHop()
                    }
                }
            } else {
                // On a secondary screen: don't stay too long (~12-20s), then hop back home!
                if !isCrossingScreens {
                    secondaryScreenStayTimer += clampedDt
                    if secondaryScreenStayTimer >= Double.random(in: 13...18) {
                        secondaryScreenStayTimer = 0
                        returnToPrimaryScreen()
                    }
                }
            }
        }

        // Advance 8-frame aquatic swim cycle smoothly & calmly
        let speed = Double(hypot(velocity.dx, velocity.dy))
        let swimFps = max(6.5, min(12.5, 6.5 + speed * 0.036))
        swimAnimPhase += clampedDt * swimFps
        idleAnimPhase += clampedDt * 2.8

        updateBlink(dt: clampedDt)
        updateParticles(dt: clampedDt)
        updateFoods(dt: clampedDt)
        updateToyPearl(dt: clampedDt)
        updateSpeechAndCombo(dt: clampedDt)
        updateCareAndAging(dt: clampedDt)
        updateMorphAura(dt: clampedDt)

        if state == .egg || state == .ascendingToLagoon {
            updateSpecialLifeStates(dt: clampedDt)
            updateVisualTransforms(dt: clampedDt)
            keepWithinBounds()
            return
        }

        if canInteract && state != .dragged && state != .sleeping {
            detectPetting(mouseInView: mouseInView, dt: clampedDt)
        } else {
            lastHoverPoint = nil
        }

        if !foods.isEmpty && state != .dragged && state != .happySpin {
            state = .chasingFood
            idleSinceInteraction = 0
        } else if toyPearl != nil && state != .dragged && state != .happySpin && state != .chasingFood {
            state = .chasingToy
            idleSinceInteraction = 0
        } else if state != .dragged && state != .happySpin && state != .petted {
            if isFocusModeActive {
                if state != .focusReading {
                    let corner = focusCornerPosition
                    let dist = hypot(corner.x - position.x, corner.y - position.y)
                    if dist <= 10 {
                        position = corner
                        velocity = .zero
                        rotationAngle = 0
                        facingRight = false
                        turnTimer = 0
                        swimTransitionTimer = 0
                        isSettledInFocusCorner = true
                        state = .focusReading
                        stateTimer = 0
                    } else {
                        isSettledInFocusCorner = false
                        state = .swimming
                    }
                }
            } else if isBreakModeActive {
                isSettledInFocusCorner = false
                if state != .breakRelax {
                    state = .breakRelax
                    stateTimer = 0
                    velocity = .zero
                }
            } else {
                isSettledInFocusCorner = false
                if state == .focusReading || state == .breakRelax {
                    state = .swimming
                    stateTimer = 0
                    pickNewSwimTarget()
                }
            }
        }

        switch state {
        case .dragged:
            // Smooth, gentle plushie tilt driven by low-pass filtered horizontal drag velocity
            smoothDragVx *= pow(0.015, CGFloat(clampedDt))
            dragVelocity.dx *= pow(0.015, CGFloat(clampedDt))
            dragVelocity.dy *= pow(0.015, CGFloat(clampedDt))

            let targetTilt = max(-0.24, min(0.24, -smoothDragVx * 0.0005))
            let gentleIdleSway = sin(elapsedTime * 3.8) * 0.03
            let desiredAngle = targetTilt + gentleIdleSway
            rotationAngle += (desiredAngle - rotationAngle) * min(1.0, CGFloat(clampedDt) * 10.0)

            // Occasional tiny happy bubble while being carried
            dragBubbleCooldown -= clampedDt
            if dragBubbleCooldown <= 0 {
                dragBubbleCooldown = Double.random(in: 1.1...1.9)
                spawnBubble(at: mouthPosition())
            }

        case .happySpin:
            spinProgress += CGFloat(clampedDt / 0.62)
            let eased = spinProgress * spinProgress * (3 - 2 * spinProgress)
            rotationAngle = eased * (.pi * 2) * (facingRight ? -1 : 1)
            position.y += sin(spinProgress * .pi) * 0.7
            if spinProgress >= 1.0 {
                rotationAngle = 0
                spinProgress = 0
                state = .swimming
                pickNewSwimTarget()
            }

        case .petted:
            pettedHoldTimer -= clampedDt
            velocity.dx *= pow(0.08, clampedDt)
            velocity.dy *= pow(0.08, clampedDt)
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += (velocity.dy + sin(elapsedTime * 7.5) * 16) * CGFloat(clampedDt)
            rotationAngle = sin(elapsedTime * 9) * 0.07
            if pettedHoldTimer <= 0 {
                state = .floating
                stateTimer = 0
            }

        case .sleeping:
            // If the sleep bubble is currently popping, play out the burst then wake up smoothly!
            if sleepBubblePopTimer > 0 {
                sleepBubblePopTimer = max(0, sleepBubblePopTimer - clampedDt)
                if sleepBubblePopTimer == 0 {
                    wakeUp()
                }
                break
            }

            // Detect hovering mouse over the sleeping axolotl to pop its sleep bubble!
            if canInteract {
                let overPet = petHitRect.insetBy(dx: -6, dy: -6).contains(mouseInView)
                if !overPet {
                    sleepHoverArmed = true
                } else if sleepHoverArmed {
                    triggerSleepBubblePop()
                    break
                }
            }

            velocity.dx *= pow(0.15, clampedDt)
            velocity.dy *= pow(0.15, clampedDt)
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += sin(elapsedTime * 1.35) * 7 * CGFloat(clampedDt)
            rotationAngle = sin(elapsedTime * 1.05) * 0.025

            nextSleepZTimer -= clampedDt
            if nextSleepZTimer <= 0 {
                nextSleepZTimer = Double.random(in: 1.9...2.8)
                spawnSleepZ()
            }

            // Automatically wake up after a short cozy nap (max 2 minutes!)
            if stateTimer >= napMaxDuration {
                wakeUp()
                speechBanner = PetSpeechBanner(text: "✨ Bien dormi !", isHydrationReminder: false, remainingTime: 2.6)
            }

        case .chasingFood:
            guard let nearest = nearestFood() else {
                state = .swimming
                pickNewSwimTarget()
                break
            }
            let foodSpeed: CGFloat = (isCareSystemEnabled && personality == .foodie) ? 250 : 215
            steerToward(target: nearest.position, maxSpeed: foodSpeed, responsiveness: 5.5, dt: clampedDt)
            if hypot(nearest.position.x - position.x, nearest.position.y - position.y) < petFrameSize.width * 0.36 {
                foods.removeAll { $0.id == nearest.id }
                eatAnimTimer = 0.42
                bounceImpulse = 0.16
                SoundManager.shared.play(.eat)
                if isCareSystemEnabled {
                    let prevHunger = hunger
                    let prevHappy = happiness
                    hunger = min(100, hunger + 35)
                    happiness = min(100, happiness + (personality == .foodie ? 20 : 12))
                    let hungerGain = hunger - prevHunger
                    let happyGain = happiness - prevHappy
                    let reward = AxoEconomy.feedReward(hungerGain: hungerGain, happyGain: happyGain)
                    if reward > 0 {
                        earnShells(reward)
                        if speechBanner == nil {
                            speechBanner = PetSpeechBanner(text: "🦐 Miam ! +\(reward) 🐚", isHydrationReminder: false, remainingTime: 2.0)
                        }
                    }
                    onStatsChanged?()
                }
                spawnHeartBurst(count: 2)
                spawnBubble(at: mouthPosition())
                if foods.isEmpty {
                    state = .floating
                    stateTimer = 0
                }
            }

        case .chasingToy:
            guard var pearl = toyPearl else {
                state = .swimming
                pickNewSwimTarget()
                break
            }
            steerToward(target: pearl.position, maxSpeed: 235, responsiveness: 6.2, dt: clampedDt)
            if hypot(pearl.position.x - position.x, pearl.position.y - position.y) < petFrameSize.width * 0.42 {
                // Playful nose boop! Bounce the pearl away joyfully
                pearl.hitsByPet += 1
                let launchDirX: CGFloat = facingRight ? 1 : -1
                pearl.velocity = CGVector(
                    dx: launchDirX * CGFloat.random(in: 210...310),
                    dy: CGFloat.random(in: 170...280)
                )
                bounceImpulse = 0.14
                SoundManager.shared.play(.pearlBoop)
                spawnHeartBurst(count: 1)
                spawnBubbleBurst(count: 2)
                if pearl.hitsByPet >= 5 {
                    particles.append(Particle(kind: .popBurst, position: pearl.position, velocity: .zero, lifetime: 0.35))
                    spawnHeartBurst(count: 3)
                    toyPearl = nil
                    state = .happySpin
                    spinProgress = 0
                } else {
                    toyPearl = pearl
                }
            }

        case .focusReading:
            // Settled quietly in the corner, lying flat reading its open book & turning pages!
            let corner = focusCornerPosition
            position.x += (corner.x - position.x) * min(1, CGFloat(clampedDt) * 8)
            position.y += (corner.y - position.y) * min(1, CGFloat(clampedDt) * 8)
            velocity = .zero
            rotationAngle = 0
            facingRight = false

            if pageTurnAnimTimer > 0 {
                pageTurnAnimTimer = max(0, pageTurnAnimTimer - clampedDt)
            } else {
                nextPageTurnTimer -= clampedDt
                if nextPageTurnTimer <= 0 {
                    pageTurnAnimTimer = 0.70
                    nextPageTurnTimer = Double.random(in: 4.5...7.5)
                }
            }

        case .breakRelax:
            // Cozy Break animation: gently floating with its steaming mug & happy vibes!
            let chillTargetY = max(bounds.minY + 120, min(bounds.maxY - 120, bounds.minY + bounds.height * 0.28))
            let chillTargetX = bounds.maxX - petFrameSize.width * 1.15
            let dx = chillTargetX - position.x
            let dy = chillTargetY - position.y
            position.x += dx * min(1, CGFloat(clampedDt) * 1.4)
            position.y += (dy * min(1, CGFloat(clampedDt) * 1.4)) + sin(elapsedTime * 2.2) * 12 * CGFloat(clampedDt)
            velocity = .zero
            rotationAngle = sin(elapsedTime * 1.8) * 0.04
            facingRight = false

            breakHeartTimer -= clampedDt
            if breakHeartTimer <= 0 {
                breakHeartTimer = Double.random(in: 3.2...5.2)
                if Bool.random() {
                    spawnBubble(at: mouthPosition())
                } else {
                    spawnHeartBurst(count: 1)
                }
            }

        case .egg, .ascendingToLagoon:
            break

        case .floating:
            if isFollowCursor {
                let distToMouse = hypot(mouseInView.x - position.x, mouseInView.y - position.y)
                if distToMouse > 95 {
                    state = .swimming
                    stateTimer = 0
                    break
                }
            }
            velocity.dx *= pow(0.18, clampedDt)
            velocity.dy *= pow(0.18, clampedDt)
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += (velocity.dy + sin(elapsedTime * 2.3) * 11) * CGFloat(clampedDt)
            rotationAngle *= pow(0.05, clampedDt)

            let baseFloat = isMinimalistMode ? Double.random(in: 6.5...12.0) : (isFocusModeActive ? Double.random(in: 4.0...7.0) : Double.random(in: 2.0...4.0))
            let personalityFloatMul: Double = (isCareSystemEnabled && personality == .dreamy) ? 1.85 : ((isCareSystemEnabled && personality == .curious) ? 0.65 : 1.0)
            if stateTimer > baseFloat * personalityFloatMul {
                state = .swimming
                stateTimer = 0
                pickNewSwimTarget()
            }
            maybeSpawnAmbientBubble(dt: clampedDt)
            checkAutoSleep()

        case .swimming:
            if isFocusModeActive {
                let corner = focusCornerPosition
                steerToward(target: corner, maxSpeed: 135, responsiveness: 4.0, dt: clampedDt)
                if hypot(corner.x - position.x, corner.y - position.y) <= 10 {
                    position = corner
                    velocity = .zero
                    rotationAngle = 0
                    facingRight = false
                    turnTimer = 0
                    swimTransitionTimer = 0
                    isSettledInFocusCorner = true
                    state = .focusReading
                    stateTimer = 0
                }
            } else if isFollowCursor {
                let dx = mouseInView.x - position.x
                let dy = mouseInView.y - position.y
                let dist = hypot(dx, dy)
                if dist > 78 {
                    let target = CGPoint(
                        x: mouseInView.x - (dx / dist) * 65,
                        y: mouseInView.y - (dy / dist) * 65
                    )
                    steerToward(target: target, maxSpeed: 160, responsiveness: 4.0, dt: clampedDt)
                } else {
                    state = .floating
                    stateTimer = 0
                }
            } else if borderCrossAnimTimer > 0 {
                // Pause gently right after crossing onto the new screen and wave hello with its paw!
                velocity.dx *= pow(0.06, clampedDt)
                velocity.dy *= pow(0.06, clampedDt)
                position.x += velocity.dx * CGFloat(clampedDt)
                position.y += (velocity.dy + sin(elapsedTime * 3.5) * 10) * CGFloat(clampedDt)
                rotationAngle *= pow(0.05, clampedDt)
            } else {
                var moodSpeedMul: CGFloat = 1.0
                if isCareSystemEnabled {
                    switch currentMood {
                    case .ecstatic: moodSpeedMul = 1.18
                    case .happy: moodSpeedMul = 1.0
                    case .hungry: moodSpeedMul = 0.78
                    case .sulky: moodSpeedMul = 0.65
                    }
                    // Distinct personality movement styles!
                    switch personality {
                    case .curious: moodSpeedMul *= 1.14
                    case .playful: moodSpeedMul *= 1.10
                    case .dreamy: moodSpeedMul *= 0.72
                    case .foodie: moodSpeedMul *= 1.0
                    case .cuddly: moodSpeedMul *= 0.92
                    }
                }
                let baseSpeed: CGFloat = isCrossingScreens ? 155 : (isMinimalistMode ? 42 : (isFocusModeActive ? 54 : 92 * moodSpeedMul))
                steerToward(target: swimTarget, maxSpeed: baseSpeed, responsiveness: isCrossingScreens ? 3.5 : (isMinimalistMode ? 1.6 : 2.3), dt: clampedDt)

                let dist = hypot(swimTarget.x - position.x, swimTarget.y - position.y)
                let maxSwimTime: TimeInterval = isCrossingScreens ? 24.0 : 11.0
                if dist < 28 || stateTimer > maxSwimTime {
                    isCrossingScreens = false
                    state = .floating
                    stateTimer = 0
                }
            }
            maybeSpawnAmbientBubble(dt: clampedDt)
            checkAutoSleep()
            maybeTriggerContextualActivity(dt: clampedDt)

        case .activityReaction(let kind):
            // Gentle calm hover while enjoying the contextual PC activity!
            velocity.dx *= pow(0.08, CGFloat(clampedDt))
            velocity.dy *= pow(0.08, CGFloat(clampedDt))
            let bobSpeed: Double = (kind == .music) ? 3.2 : 1.7
            let bobAmp: CGFloat = (kind == .music) ? 9.0 : 4.5
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += (velocity.dy + CGFloat(sin(elapsedTime * bobSpeed)) * bobAmp) * CGFloat(clampedDt)
            let targetAngle: CGFloat = (kind == .music) ? CGFloat(sin(elapsedTime * 3.2)) * 0.08 : 0
            rotationAngle += (targetAngle - rotationAngle) * min(1, CGFloat(clampedDt) * 7.0)

            if kind == .reading {
                if pageTurnAnimTimer > 0 {
                    pageTurnAnimTimer = max(0, pageTurnAnimTimer - clampedDt)
                } else {
                    nextPageTurnTimer -= clampedDt
                    if nextPageTurnTimer <= 0 {
                        pageTurnAnimTimer = 0.28
                        nextPageTurnTimer = Double.random(in: 3.5...6.0)
                    }
                }
            }

            if stateTimer >= activityReactionDuration {
                state = .swimming
                stateTimer = 0
                pickNewSwimTarget()
                onStatsChanged?()
            }
        }

        // Trigger smooth Krita idle <-> swim transition whenever entering/leaving swimming
        if state != lastMotionState {
            let wasSwimming = (lastMotionState == .swimming || lastMotionState == .chasingFood)
            let isNowSwimming = (state == .swimming || state == .chasingFood)
            if !wasSwimming && isNowSwimming && lastMotionState == .floating {
                transitioningToSwim = true
                swimTransitionTimer = swimTransitionDuration
            } else if wasSwimming && state == .floating {
                transitioningToSwim = false
                swimTransitionTimer = swimTransitionDuration
            }
            lastMotionState = state
        }

        updateVisualTransforms(dt: clampedDt)
        keepWithinBounds()
    }

    private func updateVisualTransforms(dt: TimeInterval) {
        if isPowerSaverMode {
            // Static 1:1 scale in Power Saver mode maximizes skip-if-unchanged GPU savings!
            bounceImpulse = 0
            visualScaleX = 1.0
            visualScaleY = 1.0
            return
        }
        // Subtle squash & stretch for lifelike elasticity (no horizontal paper-flip!)
        bounceImpulse *= pow(0.008, CGFloat(dt))
        var targetSX: CGFloat = 1.0 + bounceImpulse
        var targetSY: CGFloat = 1.0 - bounceImpulse * 0.85

        switch state {
        case .dragged:
            targetSX = 0.97
            targetSY = 1.03
        case .petted:
            let pulse = sin(elapsedTime * 11) * 0.055
            targetSX = 1.05 + pulse
            targetSY = 0.95 - pulse
        case .sleeping:
            let breath = sin(elapsedTime * 1.8) * 0.025
            targetSX = 1.0 + breath
            targetSY = 1.0 - breath * 0.7
        case .activityReaction(let kind):
            if kind == .music {
                let groove = sin(elapsedTime * 6.4) * 0.035
                targetSX = 1.0 + groove
                targetSY = 1.0 - groove * 0.8
            } else if kind == .gaming {
                let hype = sin(elapsedTime * 9.0) * 0.022
                targetSX = 1.0 + hype
                targetSY = 1.0 - hype * 0.7
            }
        default:
            break
        }

        let scaleBlend = min(1.0, CGFloat(dt) * 12.0)
        visualScaleX += (targetSX - visualScaleX) * scaleBlend
        visualScaleY += (targetSY - visualScaleY) * scaleBlend
    }

    // MARK: - Direct User Interactions

    var speechBannerHitRect: CGRect? {
        guard areSpeechBubblesEnabled, speechBanner != nil else { return nil }
        let w = speechBubbleSize.width
        let h = speechBubbleSize.height
        let rawX = position.x - w * 0.5
        let clampedX = max(bounds.minX + 8, min(bounds.maxX - w - 8, rawX))
        // Place above pet by default, or neatly below if the pet is near the top edge!
        let aboveY = position.y + petFrameSize.height * 0.58
        let y: CGFloat
        if aboveY + h <= bounds.maxY - 8 {
            y = aboveY
        } else {
            y = max(bounds.minY + 8, position.y - petFrameSize.height * 0.58 - h)
        }
        return CGRect(x: clampedX, y: y, width: w, height: h)
    }

    func isPointInteractive(_ point: CGPoint) -> Bool {
        if let bannerRect = speechBannerHitRect, bannerRect.contains(point) {
            return true
        }
        if petHitRect.insetBy(dx: -8, dy: -8).contains(point) {
            return true
        }
        for p in particles where p.isBubble {
            if hypot(p.position.x - point.x, p.position.y - point.y) <= p.bubbleRadius + 8 {
                return true
            }
        }
        return false
    }

    func tryDismissSpeechBanner(at point: CGPoint) -> Bool {
        guard let banner = speechBanner, let rect = speechBannerHitRect, rect.contains(point) else {
            return false
        }
        if banner.isHydrationReminder {
            speechBanner = PetSpeechBanner(text: "Bravo ! 💧✨", isHydrationReminder: false, remainingTime: 2.2)
            triggerHappySpin()
        } else {
            speechBanner = nil
        }
        return true
    }

    func tryPopBubble(at point: CGPoint) -> Bool {
        guard let idx = particles.firstIndex(where: { p in
            p.isBubble && hypot(p.position.x - point.x, p.position.y - point.y) <= p.bubbleRadius + 8
        }) else {
            return false
        }
        let popped = particles.remove(at: idx)
        particles.append(Particle(
            kind: .popBurst,
            position: popped.position,
            velocity: .zero,
            lifetime: 0.28
        ))
        SoundManager.shared.play(.bubblePop)
        idleSinceInteraction = 0
        totalBubblesPopped += 1
        currentBubbleCombo += 1
        bubbleComboResetTimer = 3.2
        if currentBubbleCombo > bestBubbleCombo {
            bestBubbleCombo = currentBubbleCombo
        }
        if currentBubbleCombo >= 3 {
            speechBanner = PetSpeechBanner(
                text: "🫧 Combo x\(currentBubbleCombo) !",
                isHydrationReminder: false,
                remainingTime: 1.8
            )
            if currentBubbleCombo % 5 == 0 {
                spawnHeartBurst(count: 2)
            }
        }
        onStatsChanged?()
        return true
    }

    func beginDrag(at point: CGPoint) {
        idleSinceInteraction = 0
        isDraggingEgg = (state == .egg)
        state = .dragged
        dragOffset = CGPoint(x: position.x - point.x, y: position.y - point.y)
        lastDragPosition = position
        dragVelocity = .zero
        smoothDragVx = 0
        dragBubbleCooldown = 0.6
        turnTimer = 0
        swimTransitionTimer = 0
    }

    func updateDrag(to point: CGPoint, dt: TimeInterval = 1.0 / 60.0) {
        guard state == .dragged else { return }
        let nextPos = CGPoint(x: point.x + dragOffset.x, y: point.y + dragOffset.y)
        let safeDt = max(dt, 0.012)
        let rawVx = (nextPos.x - lastDragPosition.x) / safeDt
        let rawVy = (nextPos.y - lastDragPosition.y) / safeDt
        let clampedVx = max(-700, min(700, rawVx))
        let clampedVy = max(-700, min(700, rawVy))

        // Low-pass filter velocity so tilt & release glide are silky smooth
        smoothDragVx += (clampedVx - smoothDragVx) * 0.25
        dragVelocity = CGVector(dx: smoothDragVx * 0.32, dy: clampedVy * 0.25)

        position = nextPos
        lastDragPosition = nextPos
    }

    func endDrag() {
        guard state == .dragged else { return }
        if isDraggingEgg {
            isDraggingEgg = false
            velocity = .zero
            rotationAngle = 0
            state = .egg
            updateCurrentScreenIndex()
            return
        }
        velocity = dragVelocity
        bounceImpulse = 0.14
        state = .swimming
        stateTimer = 0
        rotationAngle = 0
        updateCurrentScreenIndex()
        pickNewSwimTarget()
    }

    func triggerHappySpin() {
        guard state != .egg && state != .ascendingToLagoon else { return }
        idleSinceInteraction = 0
        state = .happySpin
        spinProgress = 0
        bounceImpulse = 0.15
        spawnHeartBurst(count: 3)
        spawnBubbleBurst(count: 5)
    }

    func toggleSleep() {
        guard state != .egg && state != .ascendingToLagoon else { return }
        if state == .sleeping {
            wakeUp()
        } else {
            startNap()
        }
    }

    private func startNap() {
        state = .sleeping
        stateTimer = 0
        eatAnimTimer = 0
        sleepBubblePopTimer = 0
        sleepHoverArmed = false
        napMaxDuration = Double.random(in: 65...120)  // Max 2 minutes!
        velocity = .zero
        spawnSleepZ()
    }

    func triggerSleepBubblePop() {
        guard state == .sleeping, sleepBubblePopTimer <= 0 else { return }
        sleepBubblePopTimer = 0.36
        sleepHoverArmed = false
        bounceImpulse = 0.15
        SoundManager.shared.play(.sleepBubblePop)
        for dx in [-1.0, 1.0] {
            particles.append(Particle(
                kind: .popBurst,
                position: CGPoint(
                    x: position.x + CGFloat(dx) * petFrameSize.width * 0.36,
                    y: position.y + CGFloat.random(in: -8...12)
                ),
                velocity: .zero,
                lifetime: 0.28
            ))
        }
        onStatsChanged?()
    }

    func wakeUp() {
        idleSinceInteraction = 0
        sleepBubblePopTimer = 0
        sleepHoverArmed = false
        state = .swimming
        stateTimer = 0
        bounceImpulse = 0.12
        pickNewSwimTarget()
        spawnBubble(at: mouthPosition())
    }

    @discardableResult
    func dropFood() -> Bool {
        guard state != .egg && state != .ascendingToLagoon else {
            speechBanner = PetSpeechBanner(text: "🥚 L'œuf n'a pas encore faim !", isHydrationReminder: false, remainingTime: 2.2)
            onStatsChanged?()
            return false
        }
        guard shells >= AxoEconomy.foodCost else {
            speechBanner = PetSpeechBanner(text: "🐚 Pas assez (\(AxoEconomy.foodCost) 🐚 requis)", isHydrationReminder: false, remainingTime: 2.5)
            onStatsChanged?()
            return false
        }
        shells -= AxoEconomy.foodCost
        idleSinceInteraction = 0
        if state == .sleeping {
            wakeUp()
        } else if case .activityReaction = state {
            state = .swimming
        }
        let margin: CGFloat = 90
        let minX = bounds.minX + margin
        let maxX = max(minX + 20, bounds.maxX - margin)
        let dropX = CGFloat.random(in: minX...maxX)
        let dropY = bounds.maxY - 40
        foods.append(FoodItem(
            position: CGPoint(x: dropX, y: dropY),
            velocity: CGVector(dx: CGFloat.random(in: -14...14), dy: -42)
        ))
        onStatsChanged?()
        return true
    }

    func spawnBubbleBurst(count: Int = 5) {
        idleSinceInteraction = 0
        for _ in 0..<count {
            let jitter = CGPoint(
                x: mouthPosition().x + CGFloat.random(in: -22...22),
                y: mouthPosition().y + CGFloat.random(in: -12...16)
            )
            spawnBubble(at: jitter)
        }
    }

    func spawnBubbleRain() {
        idleSinceInteraction = 0
        if state == .sleeping { wakeUp() }
        for _ in 0..<10 {
            let x = max(bounds.minX + 40, min(bounds.maxX - 40, position.x + CGFloat.random(in: -180...180)))
            let y = max(bounds.minY + 40, min(bounds.maxY - 120, position.y + CGFloat.random(in: -90...60)))
            spawnBubble(at: CGPoint(x: x, y: y))
        }
    }

    func launchToyPearl() {
        guard state != .egg && state != .ascendingToLagoon else { return }
        idleSinceInteraction = 0
        if state == .sleeping { wakeUp() }
        let startX = bounds.midX + CGFloat.random(in: -180...180)
        let startY = bounds.maxY - 70
        let dir: CGFloat = Bool.random() ? 1 : -1
        toyPearl = ToyPearl(
            position: CGPoint(x: startX, y: startY),
            velocity: CGVector(dx: dir * CGFloat.random(in: 170...250), dy: -110)
        )
        state = .chasingToy
    }

    func triggerHydrationReminder() {
        idleSinceInteraction = 0
        if state == .sleeping { wakeUp() }
        speechBanner = PetSpeechBanner(
            text: "💧 Pense à boire de l'eau !",
            isHydrationReminder: true,
            remainingTime: 14.0
        )
        spawnBubbleBurst(count: 4)
    }

    func triggerPomodoroCelebration(message: String) {
        idleSinceInteraction = 0
        if state == .sleeping { wakeUp() }
        speechBanner = PetSpeechBanner(
            text: message,
            isHydrationReminder: false,
            remainingTime: 6.0
        )
        triggerHappySpin()
        spawnBubbleRain()
    }

    // MARK: - Internal Helpers

    private func steerToward(target: CGPoint, maxSpeed: CGFloat, responsiveness: CGFloat, dt: TimeInterval) {
        let dx = target.x - position.x
        let dy = target.y - position.y
        let dist = max(1, hypot(dx, dy))
        let slowRadius: CGFloat = 95
        let desiredSpeed = dist < slowRadius ? maxSpeed * (dist / slowRadius) : maxSpeed
        let desiredVx = (dx / dist) * desiredSpeed
        let desiredVy = (dy / dist) * desiredSpeed

        let blend = min(1, CGFloat(dt) * responsiveness)
        velocity.dx += (desiredVx - velocity.dx) * blend
        velocity.dy += (desiredVy - velocity.dy) * blend

        let bob = sin(elapsedTime * 2.2) * 8.5
        // Gentle, silky water-glide surge synced with the tail stroke
        let strokePulse = 1.0 + 0.06 * CGFloat(sin(swimAnimPhase * (.pi / 2.0)))
        position.x += velocity.dx * strokePulse * CGFloat(dt)
        position.y += (velocity.dy * strokePulse + bob) * CGFloat(dt)

        if velocity.dx > 10 && !facingRight {
            startTurn(toRight: true)
        } else if velocity.dx < -10 && facingRight {
            startTurn(toRight: false)
        }

        let rawTilt = atan2(velocity.dy, max(45, abs(velocity.dx))) * 0.24
        let clampedTilt = max(-0.20, min(0.20, rawTilt))
        let signedTilt = facingRight ? clampedTilt : -clampedTilt
        rotationAngle += (signedTilt - rotationAngle) * min(1, CGFloat(dt) * 6)
    }

    private var focusCornerPosition: CGPoint {
        CGPoint(
            x: bounds.maxX - petFrameSize.width * 0.62,
            y: bounds.minY + petFrameSize.height * 0.52
        )
    }

    private func startTurn(toRight: Bool) {
        facingRight = toRight
        turningToRight = toRight
        turnTimer = turnDuration
    }

    private func pickNewSwimTarget() {
        let padX = max(80, petFrameSize.width * 0.7)
        let padY = max(70, petFrameSize.height * 0.9)
        let minX = bounds.minX + padX
        let maxX = max(minX + 10, bounds.maxX - padX)
        let minY = bounds.minY + padY
        let maxY = max(minY + 10, bounds.maxY - padY)

        if isEdgeOnlyMode {
            // Cruise strictly along the 4 screen edges and turn via corners so it NEVER cuts across the center!
            let cornerDist: CGFloat = 140
            let nearBottomLeft = position.x < minX + cornerDist && position.y < minY + cornerDist
            let nearBottomRight = position.x > maxX - cornerDist && position.y < minY + cornerDist
            let nearTopRight = position.x > maxX - cornerDist && position.y > maxY - cornerDist
            let nearTopLeft = position.x < minX + cornerDist && position.y > maxY - cornerDist

            // Only switch to an adjacent edge when near a shared corner; otherwise swim toward a corner along current edge!
            if currentEdgeIndex == 0 {
                if nearBottomRight { currentEdgeIndex = Bool.random() ? 1 : 0 }
                else if nearBottomLeft { currentEdgeIndex = Bool.random() ? 3 : 0 }
            } else if currentEdgeIndex == 1 {
                if nearTopRight { currentEdgeIndex = Bool.random() ? 2 : 1 }
                else if nearBottomRight { currentEdgeIndex = Bool.random() ? 0 : 1 }
            } else if currentEdgeIndex == 2 {
                if nearTopLeft { currentEdgeIndex = Bool.random() ? 3 : 2 }
                else if nearTopRight { currentEdgeIndex = Bool.random() ? 1 : 2 }
            } else {
                if nearBottomLeft { currentEdgeIndex = Bool.random() ? 0 : 3 }
                else if nearTopLeft { currentEdgeIndex = Bool.random() ? 2 : 3 }
            }

            let insetMargin: CGFloat = 16
            switch currentEdgeIndex {
            case 0: // Bottom edge
                let targetX = Bool.random() ? (Bool.random() ? minX : maxX) : CGFloat.random(in: minX...maxX)
                swimTarget = CGPoint(x: targetX, y: minY + CGFloat.random(in: 0...insetMargin))
            case 1: // Right edge
                let targetY = Bool.random() ? (Bool.random() ? minY : maxY) : CGFloat.random(in: minY...maxY)
                swimTarget = CGPoint(x: maxX - CGFloat.random(in: 0...insetMargin), y: targetY)
            case 2: // Top edge
                let targetX = Bool.random() ? (Bool.random() ? minX : maxX) : CGFloat.random(in: minX...maxX)
                swimTarget = CGPoint(x: targetX, y: maxY - CGFloat.random(in: 0...insetMargin))
            default: // Left edge
                let targetY = Bool.random() ? (Bool.random() ? minY : maxY) : CGFloat.random(in: minY...maxY)
                swimTarget = CGPoint(x: minX + CGFloat.random(in: 0...insetMargin), y: targetY)
            }
            return
        }

        for _ in 0..<5 {
            let candidate = CGPoint(
                x: CGFloat.random(in: minX...maxX),
                y: CGFloat.random(in: minY...maxY)
            )
            if hypot(candidate.x - position.x, candidate.y - position.y) > 170 {
                swimTarget = candidate
                return
            }
        }
        swimTarget = CGPoint(x: CGFloat.random(in: minX...maxX), y: CGFloat.random(in: minY...maxY))
    }

    private func updateCurrentScreenIndex() {
        for (idx, rect) in screenBounds.enumerated() {
            if rect.insetBy(dx: -4, dy: -4).contains(position) {
                if currentScreenIndex != idx {
                    currentScreenIndex = idx
                    bounds = rect
                    secondaryScreenStayTimer = 0
                    if state != .dragged && !isMinimalistMode {
                        // Cute & funny wave animation when crossing onto another display!
                        borderCrossAnimTimer = borderCrossAnimDuration
                        bounceImpulse = 0.16
                        SoundManager.shared.play(.wave)
                        spawnBubbleBurst(count: 6)
                        spawnHeartBurst(count: 3)
                        let greeting = idx == 0 ? "De retour ! ✨" : "Coucou ! 👋"
                        speechBanner = PetSpeechBanner(
                            text: greeting,
                            isHydrationReminder: false,
                            remainingTime: 2.3
                        )
                    }
                }
                return
            }
        }
    }

    /// Sends the axolotl on a short, playful visit to a secondary display (or back to primary)!
    @discardableResult
    func triggerPlayfulScreenHop() -> Bool {
        guard screenBounds.count > 1 else { return false }
        let targetIdx: Int
        if currentScreenIndex == 0 {
            let secondary = screenBounds.indices.filter { $0 != 0 }
            guard let chosen = secondary.randomElement() else { return false }
            targetIdx = chosen
        } else {
            targetIdx = 0
        }
        return swimToScreen(index: targetIdx)
    }

    @discardableResult
    func returnToPrimaryScreen() -> Bool {
        guard screenBounds.count > 1, currentScreenIndex != 0 else { return false }
        return swimToScreen(index: 0)
    }

    private func swimToScreen(index targetIdx: Int) -> Bool {
        guard screenBounds.indices.contains(targetIdx) else { return false }
        let targetScreen = screenBounds[targetIdx]
        let padX = max(90, petFrameSize.width * 0.8)
        let padY = max(80, petFrameSize.height * 0.9)
        let minX = targetScreen.minX + padX
        let maxX = max(minX + 10, targetScreen.maxX - padX)
        let minY = targetScreen.minY + padY
        let maxY = max(minY + 10, targetScreen.maxY - padY)

        if isEdgeOnlyMode {
            // Stay along top or bottom perimeter even when hopping onto another monitor!
            let useBottom = Bool.random()
            currentEdgeIndex = useBottom ? 0 : 2
            let edgeY = useBottom ? (targetScreen.minY + padY) : (targetScreen.maxY - padY)
            swimTarget = CGPoint(x: CGFloat.random(in: minX...maxX), y: edgeY)
        } else {
            swimTarget = CGPoint(
                x: CGFloat.random(in: minX...maxX),
                y: CGFloat.random(in: minY...maxY)
            )
        }
        isCrossingScreens = true
        state = .swimming
        stateTimer = 0
        idleSinceInteraction = 0
        spawnBubbleBurst(count: 3)
        return true
    }

    // MARK: - Hidden Animation Test Triggers

    func testTriggerTurn() {
        previewDraggedTimer = 0
        if state == .sleeping || state == .focusReading || state == .breakRelax { state = .swimming }
        startTurn(toRight: !facingRight)
    }

    func testTriggerTransition() {
        previewDraggedTimer = 0
        transitioningToSwim.toggle()
        swimTransitionTimer = 0.45
        state = transitioningToSwim ? .swimming : .floating
    }

    func testTriggerPetted() {
        previewDraggedTimer = 0
        state = .petted
        pettedHoldTimer = 2.2
        spawnHeartBurst(count: 3)
    }

    func testTriggerEat() {
        previewDraggedTimer = 0
        eatAnimTimer = 0.9
        spawnHeartBurst(count: 2)
        spawnBubble(at: mouthPosition())
    }

    func testTriggerDraggedPreview() {
        state = .dragged
        previewDraggedTimer = 3.0
        smoothDragVx = 0
        turnTimer = 0
        swimTransitionTimer = 0
    }

    // MARK: - V3 Optional Care, Mood & Life-Cycle Engine

    private func updateCareAndAging(dt: TimeInterval) {
        // V5 Passive gentle shell income over time (+1 🐚 every 2 minutes)
        passiveShellTimer += dt
        if passiveShellTimer >= AxoEconomy.passiveIntervalSeconds {
            passiveShellTimer -= AxoEconomy.passiveIntervalSeconds
            earnShells(AxoEconomy.passiveReward)
        }

        if isCareSystemEnabled && state != .egg && !isDraggingEgg && state != .ascendingToLagoon {
            let hungerRate: Double = (personality == .foodie) ? 0.042 : 0.030
            let happyRate: Double = (personality == .cuddly) ? 0.028 : 0.020
            hunger = max(10, hunger - hungerRate * dt)
            happiness = max(12, happiness - happyRate * dt)

            carePersistAccumulator += dt
            let persistInterval: TimeInterval = isPowerSaverMode ? 30.0 : 10.0
            if carePersistAccumulator >= persistInterval {
                carePersistAccumulator = 0
                let prefs = PetPreferences.shared
                prefs.hunger = hunger
                prefs.happiness = happiness
                prefs.stageAgeSeconds = stageAgeSeconds
                onStatsChanged?()
            }

            // Active personality quirks (makes each personality noticeably unique!)
            personalityQuirkTimer -= dt
            if personalityQuirkTimer <= 0 && !isFocusModeActive && !isBreakModeActive && state == .swimming {
                personalityQuirkTimer = Double.random(in: 26...48)
                switch personality {
                case .playful:
                    triggerHappySpin()
                    if speechBanner == nil {
                        speechBanner = PetSpeechBanner(text: "🫧 On joue ?", isHydrationReminder: false, remainingTime: 2.4)
                    }
                case .curious:
                    let mouse = NSEvent.mouseLocation
                    if bounds.contains(mouse) {
                        swimTarget = CGPoint(x: mouse.x + CGFloat.random(in: -60...60), y: mouse.y + CGFloat.random(in: -50...50))
                    }
                    if speechBanner == nil {
                        speechBanner = PetSpeechBanner(text: "👀 Qu'est-ce que tu fais ?", isHydrationReminder: false, remainingTime: 2.6)
                    }
                case .dreamy:
                    state = .floating
                    stateTimer = 0
                    if speechBanner == nil {
                        speechBanner = PetSpeechBanner(text: "☁️ Tellement paisible…", isHydrationReminder: false, remainingTime: 2.6)
                    }
                case .foodie:
                    if speechBanner == nil {
                        speechBanner = PetSpeechBanner(text: "🦐 Une crevette ?", isHydrationReminder: false, remainingTime: 2.5)
                    }
                case .cuddly:
                    spawnHeartBurst(count: 2)
                    if speechBanner == nil {
                        speechBanner = PetSpeechBanner(text: "💖 J'aime être avec toi", isHydrationReminder: false, remainingTime: 2.6)
                    }
                }
            }

            let moodNow = currentMood
            if moodNow != lastAlertedMood {
                if moodNow == .hungry {
                    SoundManager.shared.play(.hungry)
                } else if moodNow == .sulky {
                    SoundManager.shared.play(.sulky)
                }
                lastAlertedMood = moodNow
            }

            moodHintCooldown -= dt
            if moodHintCooldown <= 0 && speechBanner == nil && !isFocusModeActive && state != .sleeping {
                if moodNow == .hungry {
                    speechBanner = PetSpeechBanner(text: "🦐 Petit creux…", isHydrationReminder: false, remainingTime: 3.5)
                    SoundManager.shared.play(.hungry)
                    moodHintCooldown = 65.0
                } else if moodNow == .sulky {
                    speechBanner = PetSpeechBanner(text: "🥺 Un petit câlin ?", isHydrationReminder: false, remainingTime: 3.5)
                    SoundManager.shared.play(.sulky)
                    moodHintCooldown = 65.0
                }
            }
        }

        if isAgingEnabled && state != .ascendingToLagoon {
            stageAgeSeconds += dt
            if lifeStage == .egg {
                if state != .egg && !isDraggingEgg { state = .egg }
                let remaining = stageThresholdSeconds - stageAgeSeconds
                if remaining <= 2.2 && eggHatchingTimer <= 0 && !isDraggingEgg {
                    eggHatchingTimer = 2.2
                    SoundManager.shared.play(.eggCrack)
                }
                if stageAgeSeconds >= stageThresholdSeconds && !isDraggingEgg {
                    hatchEggNow()
                }
            } else if stageAgeSeconds >= stageThresholdSeconds {
                advanceLifeStage()
            }
        }
    }

    private func updateSpecialLifeStates(dt: TimeInterval) {
        if state == .egg {
            velocity = .zero
            position.y += sin(elapsedTime * 2.4) * 9 * CGFloat(dt)
            rotationAngle = sin(elapsedTime * 3.0) * 0.07
            if eggHatchingTimer > 0 {
                eggHatchingTimer = max(0, eggHatchingTimer - dt)
                rotationAngle = sin(elapsedTime * 18.0) * 0.14
                if eggHatchingTimer == 0 {
                    hatchEggNow()
                }
            }
        } else if state == .ascendingToLagoon {
            lagoonAscendTimer -= dt
            position.y += 28 * CGFloat(dt)
            rotationAngle = sin(elapsedTime * 3.0) * 0.05
            if Int(elapsedTime * 10) % 4 == 0 {
                spawnBubble(at: CGPoint(x: position.x + CGFloat.random(in: -18...18), y: position.y - 10))
            }
            if lagoonAscendTimer <= 0 {
                completeLagoonTransitionToNewEgg()
            }
        }
    }

    private func updateMorphAura(dt: TimeInterval) {
        guard !isMinimalistMode, !isPowerSaverMode, state != .sleeping else { return }
        if morph.rarity == .legendary || hasLegendaryCosmeticEquipped {
            auraSparkleTimer -= dt
            if auraSparkleTimer <= 0 {
                auraSparkleTimer = Double.random(in: 0.35...0.65)
                spawnMorphSparkle(count: 1)
            }
        } else if morph.rarity == .rare {
            auraSparkleTimer -= dt
            if auraSparkleTimer <= 0 {
                auraSparkleTimer = Double.random(in: 1.4...2.4)
                spawnMorphSparkle(count: 1)
            }
        }
    }

    private func spawnMorphSparkle(count: Int) {
        for _ in 0..<count {
            let isGold: Bool
            switch morph {
            case .phoenix: isGold = true
            case .nebula: isGold = Bool.random()
            case .biolum, .crystal: isGold = false
            default: isGold = true
            }
            particles.append(Particle(
                kind: .sparkle(isGold: isGold),
                position: CGPoint(
                    x: position.x + CGFloat.random(in: -petFrameSize.width * 0.45...petFrameSize.width * 0.45),
                    y: position.y + CGFloat.random(in: -petFrameSize.height * 0.4...petFrameSize.height * 0.45)
                ),
                velocity: CGVector(dx: CGFloat.random(in: -10...10), dy: CGFloat.random(in: 12...26)),
                lifetime: Double.random(in: 0.9...1.5)
            ))
        }
    }

    // MARK: - V5 Economy & Cosmetics Actions

    func earnShells(_ amount: Int) {
        guard amount > 0 else { return }
        shells += amount
        onStatsChanged?()
    }

    func labAddShells(_ amount: Int) {
        guard amount > 0 else { return }
        shells += amount
        SoundManager.shared.play(.buy)
        speechBanner = PetSpeechBanner(text: "🧪 +\(amount) 🐚 ajoutés !", isHydrationReminder: false, remainingTime: 2.4)
        saveStateNow()
        onStatsChanged?()
    }

    @discardableResult
    private func unlockMorphWithBestiaryReward(_ targetMorph: AxoMorph) -> Int {
        let prefs = PetPreferences.shared
        let alreadyKnown = prefs.discoveredMorphs.contains(targetMorph)
        prefs.unlockMorph(targetMorph)
        guard !alreadyKnown else { return 0 }

        var bonus = AxoEconomy.bestiaryDiscoveryReward(for: targetMorph.rarity)
        if prefs.discoveredMorphs.count == AxoMorph.allCases.count && !prefs.bestiaryCompletionClaimed {
            prefs.bestiaryCompletionClaimed = true
            bonus += AxoEconomy.bestiaryCompletionBonus
        }
        earnShells(bonus)
        return bonus
    }

    @discardableResult
    func buyCosmetic(_ cosmetic: AxoCosmetic) -> Bool {
        guard !ownedCosmetics.contains(cosmetic), shells >= cosmetic.price else { return false }
        shells -= cosmetic.price
        ownedCosmetics.insert(cosmetic)
        // Auto-equip in its exclusive slot (replaces any previous item in the same slot)
        equippedCosmetics[cosmetic.slot] = cosmetic
        SoundManager.shared.play(.buy)
        if cosmetic.rarity == .legendary {
            SoundManager.shared.play(.legendary)
            spawnMorphSparkle(count: 12)
        } else if cosmetic.rarity == .rare {
            spawnMorphSparkle(count: 5)
        }
        spawnHeartBurst(count: 2)
        speechBanner = PetSpeechBanner(text: "🛍️ \(cosmetic.rawValue) !", isHydrationReminder: false, remainingTime: 3.0)
        saveStateNow()
        onStatsChanged?()
        return true
    }

    func toggleEquipCosmetic(_ cosmetic: AxoCosmetic) {
        guard ownedCosmetics.contains(cosmetic) else { return }
        if equippedCosmetics[cosmetic.slot] == cosmetic {
            equippedCosmetics.removeValue(forKey: cosmetic.slot)
        } else {
            // Exclusive per slot: automatically replaces any other cosmetic of the same slot!
            equippedCosmetics[cosmetic.slot] = cosmetic
            if cosmetic.rarity == .legendary {
                spawnMorphSparkle(count: 6)
            }
        }
        SoundManager.shared.play(.equip)
        saveStateNow()
        onStatsChanged?()
    }

    // MARK: - V6 Contextual PC Activity Reactions

    func updateFrontmostApp(bundleIdentifier: String?, appName: String?) {
        let detected = AppActivityKind.classify(bundleIdentifier: bundleIdentifier, appName: appName)
        if detected != detectedAppActivity {
            detectedAppActivity = detected
            // Reset timer to a gentle natural delay when user switches to a new activity category
            if detected != nil && nextActivityReactionTimer > 55.0 {
                nextActivityReactionTimer = Double.random(in: 35...65)
            }
        }
    }

    private func maybeTriggerContextualActivity(dt: TimeInterval) {
        guard isActivityReactionsEnabled,
              !isMinimalistMode,
              !isFocusModeActive,
              !isBreakModeActive,
              !isFollowCursor,
              foods.isEmpty,
              toyPearl == nil,
              !isCrossingScreens,
              let kind = detectedAppActivity else {
            return
        }
        nextActivityReactionTimer -= dt
        if nextActivityReactionTimer <= 0 {
            nextActivityReactionTimer = Double.random(in: 120...210)
            triggerActivityReaction(kind, duration: Double.random(in: 13...19), showSpeech: true)
        }
    }

    func triggerActivityReaction(_ kind: AppActivityKind, duration: TimeInterval = 16.0, showSpeech: Bool = true) {
        guard state != .egg && state != .ascendingToLagoon else { return }
        idleSinceInteraction = 0
        isFocusModeActive = false
        isBreakModeActive = false
        state = .activityReaction(kind)
        stateTimer = 0
        activityReactionDuration = duration
        velocity = .zero
        turnTimer = 0
        swimTransitionTimer = 0
        nextPageTurnTimer = 3.2
        pageTurnAnimTimer = 0
        bounceImpulse = 0.10
        if showSpeech {
            speechBanner = PetSpeechBanner(text: kind.speechText, isHydrationReminder: false, remainingTime: 3.0)
        }
        onStatsChanged?()
    }

    func renamePet(_ rawName: String) {
        let trimmed = String(rawName.trimmingCharacters(in: .whitespacesAndNewlines).prefix(18))
        petName = trimmed.isEmpty ? "AxoPet" : trimmed
        speechBanner = PetSpeechBanner(text: "💖 Je m'appelle \(petName) !", isHydrationReminder: false, remainingTime: 2.8)
        spawnHeartBurst(count: 3)
        SoundManager.shared.play(.pet)
        saveStateNow()
        onStatsChanged?()
    }

    func unequipAllCosmetics() {
        guard !equippedCosmetics.isEmpty else { return }
        equippedCosmetics.removeAll()
        SoundManager.shared.play(.equip)
        saveStateNow()
        onStatsChanged?()
    }

    func equipMorph(_ newMorph: AxoMorph) {
        let bestiaryBonus = unlockMorphWithBestiaryReward(newMorph)
        morph = newMorph
        if newMorph.rarity == .legendary {
            spawnMorphSparkle(count: 8)
            SoundManager.shared.play(.legendary)
        } else if newMorph.rarity == .rare {
            spawnMorphSparkle(count: 4)
            SoundManager.shared.play(.rare)
        }
        if bestiaryBonus > 0 {
            speechBanner = PetSpeechBanner(text: "📖 Nouveau ! +\(bestiaryBonus) 🐚", isHydrationReminder: false, remainingTime: 3.2)
        }
        spawnBubbleBurst(count: 3)
        saveStateNow()
        onStatsChanged?()
    }

    func testRollMorph(forcedRarity: MorphRarity? = nil) {
        let rolled = forcedRarity.map { AxoMorph.random(rarity: $0) } ?? AxoMorph.randomForNewEgg()
        let wasNew = !PetPreferences.shared.discoveredMorphs.contains(rolled)
        equipMorph(rolled)
        let prefix = rolled.rarity == .legendary ? "🌟 LÉGENDAIRE ! " : (rolled.rarity == .rare ? "💎 RARE ! " : "✨ ")
        let extra = wasNew ? " (+\(AxoEconomy.bestiaryDiscoveryReward(for: rolled.rarity)) 🐚)" : ""
        speechBanner = PetSpeechBanner(text: "\(prefix)\(rolled.rawValue)\(extra)", isHydrationReminder: false, remainingTime: 3.5)
    }

    func hatchEggNow() {
        isDraggingEgg = false
        eggHatchingTimer = 0
        lifeStage = .baby
        stageAgeSeconds = 0
        stageThresholdSeconds = AxoLifeStage.baby.rollRandomDurationSeconds()
        let bestiaryBonus = unlockMorphWithBestiaryReward(morph)
        let bonusTag = bestiaryBonus > 0 ? " +\(bestiaryBonus)🐚" : ""
        state = .happySpin
        spinProgress = 0
        spawnHeartBurst(count: 4)
        spawnBubbleBurst(count: 8)
        if morph.rarity == .legendary {
            spawnMorphSparkle(count: 12)
            SoundManager.shared.play(.legendary)
            speechBanner = PetSpeechBanner(text: "🌟 LÉGENDAIRE ! \(morph.rawValue)\(bonusTag)", isHydrationReminder: false, remainingTime: 5.5)
        } else if morph.rarity == .rare {
            spawnMorphSparkle(count: 6)
            SoundManager.shared.play(.rare)
            speechBanner = PetSpeechBanner(text: "💎 RARE ! \(morph.rawValue)\(bonusTag)", isHydrationReminder: false, remainingTime: 4.8)
        } else {
            SoundManager.shared.play(.grow)
            speechBanner = PetSpeechBanner(text: "🐣 \(morph.rawValue) (\(personality.rawValue))\(bonusTag)", isHydrationReminder: false, remainingTime: 4.5)
        }
        saveStateNow()
        onStatsChanged?()
    }

    private func advanceLifeStage() {
        stageAgeSeconds = 0
        switch lifeStage {
        case .egg:
            hatchEggNow()
        case .baby:
            lifeStage = .junior
            stageThresholdSeconds = AxoLifeStage.junior.rollRandomDurationSeconds()
            SoundManager.shared.play(.grow)
            spawnHeartBurst(count: 3)
            speechBanner = PetSpeechBanner(text: "🌱 J'ai grandi !", isHydrationReminder: false, remainingTime: 3.5)
        case .junior:
            lifeStage = .adult
            stageThresholdSeconds = AxoLifeStage.adult.rollRandomDurationSeconds()
            SoundManager.shared.play(.grow)
            spawnHeartBurst(count: 3)
            speechBanner = PetSpeechBanner(text: "🌸 Me voilà adulte !", isHydrationReminder: false, remainingTime: 3.5)
        case .adult:
            lifeStage = .elder
            stageThresholdSeconds = AxoLifeStage.elder.rollRandomDurationSeconds()
            SoundManager.shared.play(.rare)
            spawnHeartBurst(count: 4)
            speechBanner = PetSpeechBanner(text: "✨ Axolotl Sage !", isHydrationReminder: false, remainingTime: 4.0)
        case .elder:
            triggerStarryLagoonRetirement()
        }
        saveStateNow()
        onStatsChanged?()
    }

    /// Wholesome, joyful end-of-cycle: the wise Elder ascends to the Starry Lagoon and leaves a brand-new Egg!
    func triggerStarryLagoonRetirement() {
        isFocusModeActive = false
        isBreakModeActive = false
        state = .ascendingToLagoon
        lagoonAscendTimer = 3.4
        velocity = .zero
        SoundManager.shared.play(.lagoon)
        spawnHeartBurst(count: 5)
        spawnBubbleBurst(count: 8)
        speechBanner = PetSpeechBanner(
            text: "✨ Vers le Lagon Étoilé ! Nouvel œuf 🥚",
            isHydrationReminder: false,
            remainingTime: 4.5
        )
        onStatsChanged?()
    }

    private func completeLagoonTransitionToNewEgg() {
        generation += 1
        personality = AxoPersonality.allCases.randomElement() ?? .curious
        morph = AxoMorph.randomForNewEgg()
        hunger = 95
        happiness = 95
        lifeStage = .egg
        stageAgeSeconds = 0
        stageThresholdSeconds = AxoLifeStage.egg.rollRandomDurationSeconds()
        eggHatchingTimer = 0
        position = CGPoint(x: bounds.midX, y: bounds.midY)
        state = .egg
        spawnBubbleBurst(count: 6)
        speechBanner = PetSpeechBanner(
            text: "🥚 Nouvel œuf (Gén. \(generation)) !",
            isHydrationReminder: false,
            remainingTime: 4.0
        )
        saveStateNow()
        onStatsChanged?()
    }

    // MARK: - V3 Labo Test Helpers

    func testSetMood(_ mood: AxoMood) {
        isCareSystemEnabled = true
        if state == .egg || state == .ascendingToLagoon {
            lifeStage = .adult
            state = .floating
        }
        switch mood {
        case .ecstatic:
            hunger = 95; happiness = 95
            spawnHeartBurst(count: 3)
            speechBanner = PetSpeechBanner(text: "✨ Rayonnant !", isHydrationReminder: false, remainingTime: 2.2)
        case .happy:
            hunger = 75; happiness = 70
        case .hungry:
            hunger = 20; happiness = 75
            state = .floating
            lastAlertedMood = .hungry
            SoundManager.shared.play(.hungry)
            speechBanner = PetSpeechBanner(text: "🦐 Petit creux…", isHydrationReminder: false, remainingTime: 2.5)
        case .sulky:
            hunger = 80; happiness = 20
            state = .floating
            lastAlertedMood = .sulky
            SoundManager.shared.play(.sulky)
            speechBanner = PetSpeechBanner(text: "🥺 Un petit câlin ?", isHydrationReminder: false, remainingTime: 2.5)
        }
        onStatsChanged?()
    }

    func testSetLifeStage(_ stage: AxoLifeStage) {
        isAgingEnabled = true
        lifeStage = stage
        stageAgeSeconds = 0
        stageThresholdSeconds = stage.rollRandomDurationSeconds()
        eggHatchingTimer = 0
        if stage == .egg {
            state = .egg
        } else {
            state = .swimming
            pickNewSwimTarget()
        }
        saveStateNow()
        onStatsChanged?()
    }

    func testTriggerHatch() {
        isAgingEnabled = true
        lifeStage = .egg
        state = .egg
        eggHatchingTimer = 1.4
        SoundManager.shared.play(.eggCrack)
    }

    func testTriggerPageTurn() {
        pageTurnAnimTimer = 0.85
    }

    func testTriggerWave() {
        previewDraggedTimer = 0
        borderCrossAnimTimer = borderCrossAnimDuration
        SoundManager.shared.play(.wave)
        spawnHeartBurst(count: 2)
        spawnBubbleBurst(count: 3)
        speechBanner = PetSpeechBanner(text: "Coucou ! 👋", isHydrationReminder: false, remainingTime: 2.0)
    }

    func testResetNormal() {
        previewDraggedTimer = 0
        isCrossingScreens = false
        borderCrossAnimTimer = 0
        isFocusModeActive = false
        isBreakModeActive = false
        toyPearl = nil
        foods.removeAll()
        state = .swimming
        stateTimer = 0
        pickNewSwimTarget()
    }

    private func keepWithinBounds() {
        // When crossing between screens or following cursor across displays, clamp to the union of all screens!
        let activeUnion = screenBounds.reduce(screenBounds[0]) { $0.union($1) }
        let clampRect = (screenBounds.count > 1 && (isCrossingScreens || isFollowCursor || state == .dragged))
            ? activeUnion
            : bounds

        let halfW = petFrameSize.width * 0.5
        let halfH = petFrameSize.height * 0.5
        let minX = clampRect.minX + halfW
        let maxX = max(minX, clampRect.maxX - halfW)
        let minY = clampRect.minY + halfH
        let maxY = max(minY, clampRect.maxY - halfH)

        if position.x < minX {
            position.x = minX
            velocity.dx = abs(velocity.dx) * 0.6
        } else if position.x > maxX {
            position.x = maxX
            velocity.dx = -abs(velocity.dx) * 0.6
        }

        if position.y < minY {
            position.y = minY
            velocity.dy = abs(velocity.dy) * 0.6
        } else if position.y > maxY {
            position.y = maxY
            velocity.dy = -abs(velocity.dy) * 0.6
        }
    }

    private func detectPetting(mouseInView: CGPoint, dt: TimeInterval) {
        if petHitRect.contains(mouseInView) {
            if let prev = lastHoverPoint {
                let moved = hypot(mouseInView.x - prev.x, mouseInView.y - prev.y)
                if moved > 2 && moved < 90 {
                    pettingAccumulator += moved
                }
            }
            lastHoverPoint = mouseInView

            if pettingAccumulator > 48 {
                pettingAccumulator = 0
                idleSinceInteraction = 0
                if state != .happySpin {
                    state = .petted
                    pettedHoldTimer = 1.3
                    if isCareSystemEnabled {
                        let prevHappy = happiness
                        let bonus: Double = (personality == .cuddly) ? 18 : 11
                        happiness = min(100, happiness + bonus)
                        let happyGain = happiness - prevHappy
                        let reward = AxoEconomy.petReward(happyGain: happyGain)
                        if reward > 0 {
                            earnShells(reward)
                        }
                        onStatsChanged?()
                    }
                    if heartCooldown <= 0 {
                        spawnHeartBurst(count: 1)
                        SoundManager.shared.play(.pet)
                        heartCooldown = 0.42
                    }
                }
            }
        } else {
            lastHoverPoint = nil
            pettingAccumulator = max(0, pettingAccumulator - CGFloat(dt) * 40)
        }
    }

    private func checkAutoSleep() {
        guard !isFollowCursor, !isMinimalistMode else { return }
        let sleepDelay: TimeInterval = (isCareSystemEnabled && personality == .dreamy) ? 28 : 50
        if idleSinceInteraction > sleepDelay {
            startNap()
        }
    }

    private func updateBlink(dt: TimeInterval) {
        blinkTimer -= dt
        if isBlinking {
            if blinkTimer <= 0 {
                isBlinking = false
                blinkTimer = Double.random(in: 2.8...5.4)
            }
        } else if blinkTimer <= 0 {
            isBlinking = true
            blinkTimer = 0.14
        }
    }

    private func maybeSpawnAmbientBubble(dt: TimeInterval) {
        nextBubbleTimer -= dt
        if nextBubbleTimer <= 0 {
            let range: ClosedRange<Double>
            if isMinimalistMode {
                range = 18.0...34.0
            } else if isPowerSaverMode {
                range = 12.0...22.0
            } else if isCareSystemEnabled && personality == .playful {
                range = 2.0...4.2
            } else {
                range = 4.0...8.5
            }
            nextBubbleTimer = Double.random(in: range)
            spawnBubble(at: mouthPosition())
        }
    }

    private func mouthPosition() -> CGPoint {
        let dir: CGFloat = facingRight ? 1 : -1
        return CGPoint(
            x: position.x + dir * petFrameSize.width * 0.28,
            y: position.y + petFrameSize.height * 0.05
        )
    }

    private func spawnBubble(at point: CGPoint) {
        let sizeIndex = Int.random(in: 0...2)
        particles.append(Particle(
            kind: .bubble(sizeIndex: sizeIndex),
            position: point,
            velocity: CGVector(dx: CGFloat.random(in: -8...8), dy: CGFloat.random(in: 26...46)),
            lifetime: Double.random(in: 5.0...9.0)
        ))
    }

    private func spawnHeartBurst(count: Int) {
        for _ in 0..<count {
            particles.append(Particle(
                kind: .heart,
                position: CGPoint(
                    x: position.x + CGFloat.random(in: -22...22),
                    y: position.y + petFrameSize.height * 0.35 + CGFloat.random(in: 0...12)
                ),
                velocity: CGVector(dx: CGFloat.random(in: -14...14), dy: CGFloat.random(in: 30...48)),
                lifetime: Double.random(in: 1.2...1.8)
            ))
        }
    }

    private func spawnSleepZ() {
        particles.append(Particle(
            kind: .sleepZ,
            position: CGPoint(
                x: position.x + (facingRight ? 18 : -18),
                y: position.y + petFrameSize.height * 0.38
            ),
            velocity: CGVector(dx: CGFloat.random(in: 6...14), dy: 24),
            lifetime: 2.2
        ))
    }

    private func nearestFood() -> FoodItem? {
        foods.min { a, b in
            hypot(a.position.x - position.x, a.position.y - position.y) <
            hypot(b.position.x - position.x, b.position.y - position.y)
        }
    }

    private func updateParticles(dt: TimeInterval) {
        for i in particles.indices {
            particles[i].age += dt
            particles[i].position.x += (particles[i].velocity.dx + sin(elapsedTime * 3.0 + particles[i].wobblePhase) * 12) * CGFloat(dt)
            particles[i].position.y += particles[i].velocity.dy * CGFloat(dt)
        }
        particles.removeAll { p in
            p.age >= p.lifetime || p.position.y > bounds.maxY + 40
        }
    }

    private func updateFoods(dt: TimeInterval) {
        for i in foods.indices {
            foods[i].age += dt
            foods[i].position.x += sin(elapsedTime * 2.5 + foods[i].wobblePhase) * 14 * CGFloat(dt)
            foods[i].position.y += foods[i].velocity.dy * CGFloat(dt)
            if foods[i].position.y < bounds.minY + 24 {
                foods[i].position.y = bounds.minY + 24
                foods[i].velocity.dy = 0
            }
        }
        foods.removeAll { $0.age > 25 }
    }

    private func updateToyPearl(dt: TimeInterval) {
        guard var pearl = toyPearl else { return }
        pearl.age += dt
        // Gentle aquatic gravity & elastic bounces off screen edges
        pearl.velocity.dy -= 260 * CGFloat(dt)
        pearl.velocity.dx *= pow(0.92, CGFloat(dt))
        pearl.position.x += pearl.velocity.dx * CGFloat(dt)
        pearl.position.y += pearl.velocity.dy * CGFloat(dt)

        let pad: CGFloat = 22
        if pearl.position.x < bounds.minX + pad {
            pearl.position.x = bounds.minX + pad
            pearl.velocity.dx = abs(pearl.velocity.dx) * 0.85
            pearl.bounces += 1
        } else if pearl.position.x > bounds.maxX - pad {
            pearl.position.x = bounds.maxX - pad
            pearl.velocity.dx = -abs(pearl.velocity.dx) * 0.85
            pearl.bounces += 1
        }

        if pearl.position.y < bounds.minY + pad {
            pearl.position.y = bounds.minY + pad
            pearl.velocity.dy = max(130, abs(pearl.velocity.dy) * 0.82)
            pearl.bounces += 1
        } else if pearl.position.y > bounds.maxY - pad {
            pearl.position.y = bounds.maxY - pad
            pearl.velocity.dy = -abs(pearl.velocity.dy) * 0.82
        }

        if pearl.age > 16.0 {
            particles.append(Particle(kind: .popBurst, position: pearl.position, velocity: .zero, lifetime: 0.3))
            toyPearl = nil
        } else {
            toyPearl = pearl
        }
    }

    private func updateSpeechAndCombo(dt: TimeInterval) {
        if bubbleComboResetTimer > 0 {
            bubbleComboResetTimer -= dt
            if bubbleComboResetTimer <= 0 && currentBubbleCombo > 0 {
                currentBubbleCombo = 0
                onStatsChanged?()
            }
        }
        if var banner = speechBanner {
            banner.remainingTime -= dt
            speechBanner = banner.remainingTime > 0 ? banner : nil
        }
    }
}
