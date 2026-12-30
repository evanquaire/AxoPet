import AppKit
import SwiftUI

enum ControlTab: String, CaseIterable, Identifiable {
    case games = "Jeux"
    case focus = "Focus"
    case shop = "Boutique"
    case bestiary = "Bestiaire"
    case settings = "Réglages"

    var id: String { rawValue }

    var navIcon: NavIcon {
        switch self {
        case .games: return .games
        case .focus: return .focus
        case .shop: return .shop
        case .bestiary: return .bestiary
        case .settings: return .settings
        }
    }
}

final class PetUIModel: ObservableObject {
    @Published var isVisible: Bool = true
    @Published var isClickThrough: Bool = PetPreferences.shared.isClickThrough
    @Published var isFollowCursor: Bool = PetPreferences.shared.isFollowCursor
    @Published var isSleeping: Bool = false
    @Published var petSize: PetSize = PetPreferences.shared.petSize
    @Published var statusText: String = "En train de nager"
    @Published var selectedTab: ControlTab = .games

    // V2 Mini-games stats
    @Published var totalBubblesPopped: Int = PetPreferences.shared.totalBubblesPopped
    @Published var bestBubbleCombo: Int = PetPreferences.shared.bestBubbleCombo

    // V2 Pomodoro Focus
    @Published var pomodoroPreset: PomodoroPreset = PetPreferences.shared.pomodoroPreset
    @Published var pomodoroCustomMinutes: Int = PetPreferences.shared.pomodoroCustomMinutes
    @Published var pomodoroCustomInput: String = "\(PetPreferences.shared.pomodoroCustomMinutes)"
    @Published var pomodoroPhase: PomodoroPhase = .idle
    @Published var pomodoroRunning: Bool = false
    @Published var pomodoroRemainingSeconds: Int = PetPreferences.shared.pomodoroCustomMinutes * 60

    // V2 Hydration Reminder
    @Published var hydrationEnabled: Bool = PetPreferences.shared.isHydrationEnabled
    @Published var hydrationInterval: HydrationInterval = PetPreferences.shared.hydrationInterval

    // V2.1 Multi-screen & Discreet Hidden Animation Test Panel
    @Published var screenCount: Int = 1
    @Published var showTestLab: Bool = false

    // V3 Optional Care, Personality, Mood, Aging & Morph
    @Published var careSystemEnabled: Bool = PetPreferences.shared.isCareSystemEnabled
    @Published var agingEnabled: Bool = PetPreferences.shared.isAgingEnabled
    @Published var personalityBadge: String = PetPreferences.shared.personality.badge
    @Published var moodLabel: String = AxoMood.happy.rawValue
    @Published var lifeStageLabel: String = PetPreferences.shared.lifeStage.label
    @Published var generation: Int = PetPreferences.shared.generation
    @Published var hunger: Double = PetPreferences.shared.hunger
    @Published var happiness: Double = PetPreferences.shared.happiness

    // V3.2 Speech bubbles & Edge-only work mode
    @Published var speechBubblesEnabled: Bool = PetPreferences.shared.areSpeechBubblesEnabled
    @Published var speechBubbleSize: SpeechBubbleSize = PetPreferences.shared.speechBubbleSize
    @Published var edgeOnlyMode: Bool = PetPreferences.shared.isEdgeOnlyMode
    @Published var minimalistMode: Bool = PetPreferences.shared.isMinimalistMode
    @Published var powerSaverMode: Bool = PetPreferences.shared.isPowerSaverMode
    @Published var hotKeysEnabled: Bool = PetPreferences.shared.areHotKeysEnabled
    @Published var showShortcutsPanel: Bool = false
    @Published var uiScale: UIScalePreset = PetPreferences.shared.uiScale

    // V4 Morphs & Bestiary
    @Published var currentMorph: AxoMorph = PetPreferences.shared.morph
    @Published var discoveredMorphs: Set<AxoMorph> = PetPreferences.shared.discoveredMorphs
    @Published var soundEnabled: Bool = PetPreferences.shared.isSoundEnabled

    // V5 Economy & Cosmetics
    @Published var shells: Int = PetPreferences.shared.shells
    @Published var ownedCosmetics: Set<AxoCosmetic> = PetPreferences.shared.ownedCosmetics
    @Published var equippedCosmetics: [CosmeticSlot: AxoCosmetic] = PetPreferences.shared.equippedCosmetics
    @Published var shopSlotFilter: CosmeticSlot? = nil

    // V6 Contextual PC Activity Reactions & Custom Pet Name
    @Published var activityReactionsEnabled: Bool = PetPreferences.shared.isActivityReactionsEnabled
    @Published var petName: String = PetPreferences.shared.petName
    @Published var petNameInput: String = PetPreferences.shared.petName

    var formattedPomodoroTime: String {
        let mins = pomodoroRemainingSeconds / 60
        let secs = pomodoroRemainingSeconds % 60
        return String(format: "%02d:%02d", mins, secs)
    }

    // Callbacks
    var onFeed: (() -> Void)?
    var onLaunchPearl: (() -> Void)?
    var onBubbleRain: (() -> Void)?
    var onToggleFollow: (() -> Void)?
    var onToggleSleep: (() -> Void)?
    var onToggleClickThrough: (() -> Void)?
    var onToggleVisibility: (() -> Void)?
    var onSelectSize: ((PetSize) -> Void)?
    var onSelectPomodoroPreset: ((PomodoroPreset) -> Void)?
    var onSetCustomFocusMinutes: ((Int) -> Void)?
    var onTogglePomodoro: (() -> Void)?
    var onStartBreak: (() -> Void)?
    var onResetPomodoro: (() -> Void)?
    var onToggleHydration: (() -> Void)?
    var onSelectHydrationInterval: ((HydrationInterval) -> Void)?
    var onTestHydration: (() -> Void)?
    var onClosePopover: (() -> Void)?
    var onQuit: (() -> Void)?
    var onToggleLaboPanel: (() -> Void)?
    var onCloseLaboPanel: (() -> Void)?

    // Hidden Animation Test Lab callbacks
    var onTestSwim: (() -> Void)?
    var onTestIdle: (() -> Void)?
    var onTestTurn: (() -> Void)?
    var onTestTransition: (() -> Void)?
    var onTestPetted: (() -> Void)?
    var onTestSpin: (() -> Void)?
    var onTestEat: (() -> Void)?
    var onTestSleep: (() -> Void)?
    var onTestDragged: (() -> Void)?
    var onTestFocusRead: (() -> Void)?
    var onTestPageTurn: (() -> Void)?
    var onTestBreakMug: (() -> Void)?
    var onTestWave: (() -> Void)?
    var onTestScreenHop: (() -> Void)?
    var onTestResetNormal: (() -> Void)?

    // V3 Optional Care & Aging callbacks
    var onToggleCareSystem: (() -> Void)?
    var onToggleAging: (() -> Void)?
    var onTestMood: ((AxoMood) -> Void)?
    var onTestLifeStage: ((AxoLifeStage) -> Void)?
    var onTestHatch: (() -> Void)?
    var onTestLagoon: (() -> Void)?

    // V3.2 Speech bubbles & Edge-only callbacks
    var onToggleSpeechBubbles: (() -> Void)?
    var onSelectSpeechBubbleSize: ((SpeechBubbleSize) -> Void)?
    var onToggleEdgeOnly: (() -> Void)?
    var onToggleMinimalist: (() -> Void)?
    var onTogglePowerSaver: (() -> Void)?
    var onToggleHotKeys: (() -> Void)?
    var onToggleShortcutsPanel: (() -> Void)?
    var onCloseShortcutsPanel: (() -> Void)?
    var onSelectUIScale: ((UIScalePreset) -> Void)?
    var onToggleSound: (() -> Void)?

    // V4 Bestiary & Morph Labo callbacks
    var onEquipMorph: ((AxoMorph) -> Void)?
    var onTestRollMorph: ((MorphRarity?) -> Void)?
    var onResetAllProgress: (() -> Void)?
    @Published var confirmingResetAll: Bool = false

    // V5 Shop & Economy callbacks
    var onBuyCosmetic: ((AxoCosmetic) -> Void)?
    var onToggleEquipCosmetic: ((AxoCosmetic) -> Void)?
    var onUnequipAllCosmetics: (() -> Void)?
    var onLabAddShells: ((Int) -> Void)?

    // V6 Contextual PC Activity & Naming callbacks
    var onToggleActivityReactions: (() -> Void)?
    var onTestActivityReaction: ((AppActivityKind) -> Void)?
    var onRenamePet: ((String) -> Void)?
}

/// Native AppKit view that enables silky-smooth window dragging on first click even inside SwiftUI NSHostingView.
struct WindowDragArea: NSViewRepresentable {
    func makeNSView(context: Context) -> DragNSView {
        DragNSView()
    }
    func updateNSView(_ nsView: DragNSView, context: Context) {}

    final class DragNSView: NSView {
        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        override var mouseDownCanMoveWindow: Bool { true }

        override func mouseDown(with event: NSEvent) {
            window?.performDrag(with: event)
        }
    }
}

struct PixelIconView: View {
    let cgImage: CGImage
    let width: CGFloat
    let height: CGFloat

    var body: some View {
        Image(decorative: cgImage, scale: 1.0)
            .interpolation(.none)
            .resizable()
            .frame(width: width, height: height)
    }
}

struct PetControlView: View {
    @ObservedObject var model: PetUIModel
    private var s: CGFloat { model.uiScale.factor }

    private let bgColor = Color(red: 0.145, green: 0.129, blue: 0.188)
    private let cardColor = Color(red: 0.192, green: 0.169, blue: 0.247)
    private let activeCardColor = Color(red: 0.255, green: 0.165, blue: 0.265)
    private let borderColor = Color(red: 0.295, green: 0.250, blue: 0.365)
    private let accentPink = Color(red: 0.882, green: 0.349, blue: 0.549)
    private let softPink = Color(red: 1.0, green: 0.878, blue: 0.933)
    private let softCyan = Color(red: 0.612, green: 0.847, blue: 0.969)
    private let mutedText = Color(red: 0.686, green: 0.635, blue: 0.773)

    var body: some View {
        VStack(spacing: 10 * s) {
            // Dedicated top grab handle bar
            ZStack {
                WindowDragArea()
                Capsule()
                    .fill(Color.white.opacity(0.28))
                    .frame(width: 42 * s, height: 4 * s)
            }
            .frame(height: 12 * s)

            headerCard
            tabBar

            Group {
                switch model.selectedTab {
                case .games:
                    gamesPanel
                case .focus:
                    focusPanel
                case .shop:
                    shopPanel
                case .bestiary:
                    bestiaryPanel
                case .settings:
                    settingsPanel
                }
            }
            .frame(maxWidth: .infinity)

            Spacer(minLength: 0)
        }
        .padding(.horizontal, 12 * s)
        .padding(.top, 6 * s)
        .padding(.bottom, 12 * s)
        .frame(width: round(294 * s), height: round(516 * s), alignment: .top)
        .background(
            RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                .fill(bgColor)
                .overlay(
                    RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                        .stroke(borderColor, lineWidth: 1.2)
                )
        )
        .clipShape(RoundedRectangle(cornerRadius: 16 * s, style: .continuous))
    }

    // MARK: - Header

    private var headerCard: some View {
        HStack(spacing: 10 * s) {
            ZStack {
                RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                    .fill(Color(red: 0.24, green: 0.20, blue: 0.31))
                    .overlay(
                        RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                            .stroke(softPink.opacity(0.35), lineWidth: 1)
                    )
                ZStack {
                    if let acc = model.equippedCosmetics[.accessory] {
                        PixelIconView(
                            cgImage: PixelArtLibrary.shared.cosmeticImage(for: acc),
                            width: 44 * s,
                            height: 29 * s
                        )
                    }
                    PixelIconView(
                        cgImage: PixelArtLibrary.shared.image(for: model.isSleeping ? .sleep0 : .swim0, morph: model.currentMorph),
                        width: 44 * s,
                        height: 29 * s
                    )
                    if let neck = model.equippedCosmetics[.neck] {
                        PixelIconView(
                            cgImage: PixelArtLibrary.shared.cosmeticImage(for: neck),
                            width: 44 * s,
                            height: 29 * s
                        )
                    }
                    if let face = model.equippedCosmetics[.face] {
                        PixelIconView(
                            cgImage: PixelArtLibrary.shared.cosmeticImage(for: face),
                            width: 44 * s,
                            height: 29 * s
                        )
                    }
                    if !model.isSleeping, let hat = model.equippedCosmetics[.hat] {
                        PixelIconView(
                            cgImage: PixelArtLibrary.shared.cosmeticImage(for: hat),
                            width: 44 * s,
                            height: 29 * s
                        )
                    }
                }
            }
            .frame(width: 50 * s, height: 40 * s)
            .onTapGesture(count: 2) {
                model.onToggleLaboPanel?()
            }

            VStack(alignment: .leading, spacing: 2.5 * s) {
                HStack(spacing: 5 * s) {
                    Text(model.petName)
                        .font(.system(size: 13.5 * s, weight: .semibold, design: .rounded))
                        .foregroundColor(softPink)
                        .lineLimit(1)
                        .truncationMode(.tail)
                    Text(model.currentMorph.rarity.badgeIcon)
                        .font(.system(size: 10 * s))
                        .fixedSize()
                    // V5 Shells wallet pill (always has plenty of room on line 1!)
                    Text("🐚 \(model.shells)")
                        .font(.system(size: 9.5 * s, weight: .bold, design: .rounded))
                        .foregroundColor(Color(red: 1.0, green: 0.87, blue: 0.48))
                        .lineLimit(1)
                        .fixedSize()
                        .padding(.horizontal, 5 * s)
                        .padding(.vertical, 1.5 * s)
                        .background(Capsule().fill(Color(red: 1.0, green: 0.82, blue: 0.36).opacity(0.18)))
                }
                HStack(spacing: 5 * s) {
                    if model.pomodoroPhase != .idle {
                        Text(model.formattedPomodoroTime)
                            .font(.system(size: 9.5 * s, weight: .bold, design: .monospaced))
                            .foregroundColor(.white)
                            .lineLimit(1)
                            .fixedSize()
                            .padding(.horizontal, 5 * s)
                            .padding(.vertical, 1 * s)
                            .background(Capsule().fill(model.pomodoroPhase == .focus ? accentPink : softCyan.opacity(0.65)))
                    } else {
                        Circle()
                            .fill(model.isVisible ? softCyan : mutedText)
                            .frame(width: 6 * s, height: 6 * s)
                    }
                    Text(model.statusText)
                        .font(.system(size: 10.5 * s, weight: .medium, design: .rounded))
                        .foregroundColor(model.isVisible ? softCyan : mutedText)
                        .lineLimit(1)
                        .truncationMode(.tail)
                }
                if model.careSystemEnabled || model.agingEnabled {
                    HStack(spacing: 5 * s) {
                        if model.careSystemEnabled {
                            Text(model.personalityBadge)
                                .font(.system(size: 9 * s, weight: .medium, design: .rounded))
                                .foregroundColor(mutedText)
                        }
                        if model.agingEnabled {
                            Text("· \(model.lifeStageLabel) (G\(model.generation))")
                                .font(.system(size: 9 * s, weight: .medium, design: .rounded))
                                .foregroundColor(softPink.opacity(0.85))
                        }
                    }
                    .lineLimit(1)
                }
            }

            Spacer()

            Button(action: { model.onClosePopover?() }) {
                Image(systemName: "xmark")
                    .font(.system(size: 10 * s, weight: .bold))
                    .foregroundColor(mutedText)
                    .frame(width: 24 * s, height: 24 * s)
                    .background(Circle().fill(Color.white.opacity(0.08)))
            }
            .buttonStyle(.plain)
            .help("Cacher le panneau")
        }
        .padding(.horizontal, 10 * s)
        .padding(.vertical, 8 * s)
        .background(
            ZStack {
                RoundedRectangle(cornerRadius: 12 * s, style: .continuous)
                    .fill(cardColor)
                WindowDragArea()
            }
        )
    }

    // MARK: - Krita Pixel-Art Icon Navigation Bar

    private var tabBar: some View {
        HStack(spacing: 4 * s) {
            ForEach(ControlTab.allCases) { tab in
                let isSelected = model.selectedTab == tab
                Button(action: {
                    model.selectedTab = tab
                }) {
                    ZStack {
                        RoundedRectangle(cornerRadius: 7 * s, style: .continuous)
                            .fill(isSelected ? accentPink : Color.clear)
                        PixelIconView(
                            cgImage: PixelArtLibrary.shared.navIconImage(for: tab.navIcon),
                            width: 24 * s,
                            height: 24 * s
                        )
                        .opacity(isSelected ? 1.0 : 0.68)
                    }
                    .frame(maxWidth: .infinity)
                    .frame(height: 32 * s)
                    .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                .help(tab.rawValue)
            }
        }
        .padding(3 * s)
        .background(
            RoundedRectangle(cornerRadius: 9 * s, style: .continuous)
                .fill(Color.black.opacity(0.24))
        )
    }

    // MARK: - Jeux & Activités Tab

    private var gamesPanel: some View {
        VStack(spacing: 8 * s) {
            if model.careSystemEnabled {
                HStack(spacing: 8 * s) {
                    miniGauge(icon: "🦐", label: "Faim", value: model.hunger / 100.0, tint: Color(red: 1.0, green: 0.62, blue: 0.42))
                    miniGauge(icon: "💖", label: "Humeur", value: model.happiness / 100.0, tint: accentPink)
                }
            }
            HStack(spacing: 8 * s) {
                actionTile(title: "Nourrir (\(AxoEconomy.foodCost)🐚)", icon: .feed, isActive: false) {
                    model.onFeed?()
                }
                actionTile(title: "Perle", icon: .sparkle, isActive: false) {
                    model.onLaunchPearl?()
                }
            }
            HStack(spacing: 8 * s) {
                actionTile(title: "Bulles", icon: .bubbles, isActive: false) {
                    model.onBubbleRain?()
                }
                actionTile(title: "Suivre", icon: .follow, isActive: model.isFollowCursor) {
                    model.onToggleFollow?()
                }
            }
            HStack(spacing: 8 * s) {
                actionTile(title: model.isSleeping ? "Réveiller" : "Sieste", icon: .sleep, isActive: model.isSleeping) {
                    model.onToggleSleep?()
                }
                // Mini bubble pop score badge
                VStack(alignment: .leading, spacing: 2 * s) {
                    Text("🫧 \(model.totalBubblesPopped) éclatées")
                        .font(.system(size: 10.5 * s, weight: .semibold, design: .rounded))
                        .foregroundColor(softCyan)
                    Text("Record combo : x\(model.bestBubbleCombo)")
                        .font(.system(size: 9.5 * s, design: .rounded))
                        .foregroundColor(mutedText)
                }
                .padding(.horizontal, 10 * s)
                .frame(maxWidth: .infinity, minHeight: 42 * s, alignment: .leading)
                .background(
                    RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                        .fill(cardColor.opacity(0.75))
                        .overlay(
                            RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                                .stroke(borderColor.opacity(0.7), lineWidth: 1)
                        )
                )
            }
        }
    }

    private func miniGauge(icon: String, label: String, value: Double, tint: Color) -> some View {
        VStack(alignment: .leading, spacing: 3 * s) {
            HStack {
                Text("\(icon) \(label)")
                    .font(.system(size: 9.5 * s, weight: .medium, design: .rounded))
                    .foregroundColor(.white.opacity(0.85))
                Spacer()
                Text("\(Int(value * 100))%")
                    .font(.system(size: 9 * s, weight: .semibold, design: .monospaced))
                    .foregroundColor(mutedText)
            }
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(Color.white.opacity(0.1))
                    Capsule()
                        .fill(tint)
                        .frame(width: max(4, geo.size.width * CGFloat(max(0, min(1, value)))))
                }
            }
            .frame(height: 5 * s)
        }
        .padding(.horizontal, 8 * s)
        .padding(.vertical, 6 * s)
        .background(RoundedRectangle(cornerRadius: 9 * s, style: .continuous).fill(cardColor.opacity(0.85)))
    }

    private func actionTile(title: String, icon: UIIcon, isActive: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            HStack(spacing: 8 * s) {
                PixelIconView(
                    cgImage: PixelArtLibrary.shared.uiIconImage(for: icon),
                    width: 22 * s,
                    height: 22 * s
                )
                Text(title)
                    .font(.system(size: 11.5 * s, weight: .medium, design: .rounded))
                    .foregroundColor(isActive ? softPink : .white.opacity(0.92))
                Spacer(minLength: 0)
            }
            .padding(.horizontal, 10 * s)
            .frame(height: 42 * s)
            .background(
                RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                    .fill(isActive ? activeCardColor : cardColor)
                    .overlay(
                        RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                            .stroke(isActive ? accentPink : borderColor, lineWidth: isActive ? 1.5 : 1)
                    )
            )
        }
        .buttonStyle(.plain)
    }

    // MARK: - Focus & Productivité Tab

    private var focusPanel: some View {
        VStack(spacing: 8 * s) {
            // Pomodoro Card
            VStack(spacing: 8 * s) {
                HStack {
                    VStack(alignment: .leading, spacing: 1 * s) {
                        Text(model.pomodoroPhase == .onBreak ? "Pause détente ☕" : (model.pomodoroPhase == .focus ? "Focus · Lecture 📖" : "Mode Focus"))
                            .font(.system(size: 11.5 * s, weight: .semibold, design: .rounded))
                            .foregroundColor(model.pomodoroPhase == .onBreak ? softCyan : softPink)
                        Text(model.pomodoroRunning ? (model.pomodoroPhase == .onBreak ? "Thé chaud & détente !" : "Lit calmement dans son coin") : "Axolotl en mode normal")
                            .font(.system(size: 9.5 * s, design: .rounded))
                            .foregroundColor(mutedText)
                    }
                    Spacer()
                    Text(model.formattedPomodoroTime)
                        .font(.system(size: 18 * s, weight: .bold, design: .monospaced))
                        .foregroundColor(model.pomodoroPhase == .onBreak ? softCyan : .white)
                }

                HStack(spacing: 5 * s) {
                    // Preset pills
                    HStack(spacing: 3 * s) {
                        ForEach(PomodoroPreset.allCases) { preset in
                            let selected = model.pomodoroCustomMinutes == preset.rawValue
                            Button(action: { model.onSelectPomodoroPreset?(preset) }) {
                                Text(preset.label)
                                    .font(.system(size: 9.5 * s, weight: selected ? .semibold : .regular, design: .rounded))
                                    .foregroundColor(selected ? .white : mutedText)
                                    .padding(.horizontal, 6 * s)
                                    .padding(.vertical, 4 * s)
                                    .background(
                                        RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                            .fill(selected ? accentPink : Color.white.opacity(0.06))
                                    )
                            }
                            .buttonStyle(.plain)
                        }
                    }

                    Spacer()

                    // Start / Pause Focus
                    Button(action: { model.onTogglePomodoro?() }) {
                        Text(model.pomodoroRunning ? "Stop" : "Focus")
                            .font(.system(size: 10 * s, weight: .semibold, design: .rounded))
                            .foregroundColor(.white)
                            .padding(.horizontal, 8 * s)
                            .padding(.vertical, 5 * s)
                            .background(RoundedRectangle(cornerRadius: 7 * s, style: .continuous).fill(accentPink))
                    }
                    .buttonStyle(.plain)

                    // Direct Break button (☕ Pause)
                    Button(action: { model.onStartBreak?() }) {
                        Text("☕")
                            .font(.system(size: 11 * s))
                            .frame(width: 26 * s, height: 24 * s)
                            .background(
                                RoundedRectangle(cornerRadius: 7 * s, style: .continuous)
                                    .fill(model.pomodoroPhase == .onBreak && model.pomodoroRunning ? softCyan.opacity(0.4) : Color.white.opacity(0.08))
                            )
                    }
                    .buttonStyle(.plain)
                    .help("Passer en pause détente")

                    // Reset to normal
                    Button(action: { model.onResetPomodoro?() }) {
                        Image(systemName: "arrow.counterclockwise")
                            .font(.system(size: 10 * s, weight: .semibold))
                            .foregroundColor(mutedText)
                            .frame(width: 24 * s, height: 24 * s)
                            .background(RoundedRectangle(cornerRadius: 7 * s, style: .continuous).fill(Color.white.opacity(0.08)))
                    }
                    .buttonStyle(.plain)
                    .help("Revenir en mode normal")
                }

                // Compact custom focus duration row (1–180 min)
                HStack(spacing: 5 * s) {
                    Text("Durée perso :")
                        .font(.system(size: 10 * s, design: .rounded))
                        .foregroundColor(mutedText)
                    Spacer()
                    Button(action: {
                        let next = max(1, model.pomodoroCustomMinutes - 5)
                        model.onSetCustomFocusMinutes?(next)
                    }) {
                        Text("−")
                            .font(.system(size: 11 * s, weight: .bold))
                            .foregroundColor(.white.opacity(0.85))
                            .frame(width: 20 * s, height: 20 * s)
                            .background(RoundedRectangle(cornerRadius: 5 * s, style: .continuous).fill(Color.white.opacity(0.08)))
                    }
                    .buttonStyle(.plain)

                    TextField("25", text: $model.pomodoroCustomInput, onCommit: {
                        if let mins = Int(model.pomodoroCustomInput.trimmingCharacters(in: .whitespaces)) {
                            model.onSetCustomFocusMinutes?(mins)
                        } else {
                            model.pomodoroCustomInput = "\(model.pomodoroCustomMinutes)"
                        }
                    })
                    .textFieldStyle(.plain)
                    .multilineTextAlignment(.center)
                    .font(.system(size: 11 * s, weight: .semibold, design: .monospaced))
                    .foregroundColor(.white)
                    .frame(width: 34 * s, height: 20 * s)
                    .background(
                        RoundedRectangle(cornerRadius: 5 * s, style: .continuous)
                            .fill(Color.black.opacity(0.28))
                            .overlay(
                                RoundedRectangle(cornerRadius: 5 * s, style: .continuous)
                                    .stroke(borderColor, lineWidth: 0.8)
                            )
                    )

                    Text("min")
                        .font(.system(size: 9.5 * s, design: .rounded))
                        .foregroundColor(mutedText)

                    Button(action: {
                        let next = min(180, model.pomodoroCustomMinutes + 5)
                        model.onSetCustomFocusMinutes?(next)
                    }) {
                        Text("+")
                            .font(.system(size: 11 * s, weight: .bold))
                            .foregroundColor(.white.opacity(0.85))
                            .frame(width: 20 * s, height: 20 * s)
                            .background(RoundedRectangle(cornerRadius: 5 * s, style: .continuous).fill(Color.white.opacity(0.08)))
                    }
                    .buttonStyle(.plain)

                    Button(action: {
                        if let mins = Int(model.pomodoroCustomInput.trimmingCharacters(in: .whitespaces)) {
                            model.onSetCustomFocusMinutes?(mins)
                        }
                    }) {
                        Text("OK")
                            .font(.system(size: 9.5 * s, weight: .semibold, design: .rounded))
                            .foregroundColor(softPink)
                            .padding(.horizontal, 6 * s)
                            .padding(.vertical, 3 * s)
                            .background(RoundedRectangle(cornerRadius: 5 * s, style: .continuous).fill(accentPink.opacity(0.25)))
                    }
                    .buttonStyle(.plain)
                }
            }
            .padding(10 * s)
            .background(
                RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                    .fill(cardColor)
                    .overlay(
                        RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                            .stroke(model.pomodoroRunning ? accentPink.opacity(0.8) : borderColor, lineWidth: 1)
                    )
            )

            // Hydration Reminder Card
            VStack(spacing: 7 * s) {
                HStack {
                    Text("💧 Rappel d'eau")
                        .font(.system(size: 11.5 * s, weight: .semibold, design: .rounded))
                        .foregroundColor(.white.opacity(0.92))
                    Spacer()
                    Button(action: { model.onTestHydration?() }) {
                        Text("Tester")
                            .font(.system(size: 9.5 * s, weight: .medium, design: .rounded))
                            .foregroundColor(softCyan)
                            .padding(.horizontal, 7 * s)
                            .padding(.vertical, 3 * s)
                            .background(Capsule().fill(softCyan.opacity(0.16)))
                    }
                    .buttonStyle(.plain)

                    Button(action: { model.onToggleHydration?() }) {
                        Capsule()
                            .fill(model.hydrationEnabled ? accentPink : Color.white.opacity(0.15))
                            .frame(width: 30 * s, height: 17 * s)
                            .overlay(
                                Circle()
                                    .fill(Color.white)
                                    .frame(width: 13 * s, height: 13 * s)
                                    .offset(x: (model.hydrationEnabled ? 6.5 : -6.5) * s)
                            )
                    }
                    .buttonStyle(.plain)
                }

                HStack(spacing: 4 * s) {
                    Text("Fréquence :")
                        .font(.system(size: 10 * s, design: .rounded))
                        .foregroundColor(mutedText)
                    Spacer()
                    ForEach(HydrationInterval.allCases) { interval in
                        let selected = model.hydrationInterval == interval
                        Button(action: { model.onSelectHydrationInterval?(interval) }) {
                            Text(interval.label)
                                .font(.system(size: 10 * s, weight: selected ? .semibold : .regular, design: .rounded))
                                .foregroundColor(selected ? .white : mutedText)
                                .padding(.horizontal, 8 * s)
                                .padding(.vertical, 3.5 * s)
                                .background(
                                    RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                        .fill(selected ? accentPink : Color.white.opacity(0.06))
                                )
                        }
                        .buttonStyle(.plain)
                    }
                }
            }
            .padding(10 * s)
            .background(
                RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                    .fill(cardColor)
                    .overlay(
                        RoundedRectangle(cornerRadius: 11 * s, style: .continuous)
                            .stroke(borderColor, lineWidth: 1)
                    )
            )
        }
    }

    // MARK: - V4 Collectible Bestiary Tab

    // MARK: - V5 Boutique Cosmétiques Tab

    private var shopPanel: some View {
        let filtered = AxoCosmetic.allCases.filter { cos in
            model.shopSlotFilter == nil || cos.slot == model.shopSlotFilter
        }
        return VStack(spacing: 7 * s) {
            // Header bar with wallet, quick unequip-all & owned progress
            HStack(spacing: 5 * s) {
                Text("🛍️ Boutique")
                    .font(.system(size: 12 * s, weight: .bold, design: .rounded))
                    .foregroundColor(softPink)
                Spacer()
                if !model.equippedCosmetics.isEmpty {
                    Button(action: { model.onUnequipAllCosmetics?() }) {
                        Text("Tout retirer")
                            .font(.system(size: 9 * s, weight: .semibold, design: .rounded))
                            .foregroundColor(softPink.opacity(0.85))
                            .padding(.horizontal, 6 * s)
                            .padding(.vertical, 2 * s)
                            .background(Capsule().fill(Color.white.opacity(0.08)))
                    }
                    .buttonStyle(.plain)
                    .help("Retirer tous les cosmétiques équipés")
                }
                Text("\(model.ownedCosmetics.count)/\(AxoCosmetic.allCases.count)")
                    .font(.system(size: 10 * s, weight: .medium, design: .rounded))
                    .foregroundColor(mutedText)
                Text("🐚 \(model.shells)")
                    .font(.system(size: 10.5 * s, weight: .bold, design: .rounded))
                    .foregroundColor(Color(red: 1.0, green: 0.87, blue: 0.48))
                    .padding(.horizontal, 6 * s)
                    .padding(.vertical, 2 * s)
                    .background(Capsule().fill(Color(red: 1.0, green: 0.82, blue: 0.36).opacity(0.18)))
            }
            .padding(.horizontal, 2 * s)

            // Category filter pills (compact 5-pill bar: Tous / Chapeaux / Visage / Colliers / Auras)
            HStack(spacing: 3 * s) {
                shopFilterPill(title: "Tous", slot: nil)
                ForEach(CosmeticSlot.allCases) { slot in
                    shopFilterPill(title: slot.shortLabel, slot: slot)
                }
            }

            // Scrollable catalog
            ScrollView(.vertical, showsIndicators: false) {
                VStack(spacing: 6 * s) {
                    ForEach(filtered) { cosmetic in
                        shopRow(cosmetic)
                    }
                }
                .padding(.vertical, 2 * s)
            }
            .frame(maxHeight: 318 * s)
        }
    }

    private func shopFilterPill(title: String, slot: CosmeticSlot?) -> some View {
        let isSelected = model.shopSlotFilter == slot
        return Button(action: {
            model.shopSlotFilter = slot
        }) {
            Text(title)
                .font(.system(size: 8.8 * s, weight: .semibold, design: .rounded))
                .lineLimit(1)
                .minimumScaleFactor(0.82)
                .foregroundColor(isSelected ? .white : mutedText)
                .frame(maxWidth: .infinity)
                .padding(.vertical, 4 * s)
                .background(
                    RoundedRectangle(cornerRadius: 7 * s, style: .continuous)
                        .fill(isSelected ? accentPink : cardColor)
                )
        }
        .buttonStyle(.plain)
    }

    private func rarityColor(_ rarity: MorphRarity) -> Color {
        switch rarity {
        case .common: return Color(red: 0.65, green: 0.78, blue: 0.72)
        case .rare: return softCyan
        case .legendary: return Color(red: 1.0, green: 0.84, blue: 0.36)
        }
    }

    private func shopRow(_ cosmetic: AxoCosmetic) -> some View {
        let isOwned = model.ownedCosmetics.contains(cosmetic)
        let isEquipped = model.equippedCosmetics[cosmetic.slot] == cosmetic
        let canAfford = model.shells >= cosmetic.price
        let rColor = rarityColor(cosmetic.rarity)

        return HStack(spacing: 8 * s) {
            // Crisp pixel-art preview tile from Krita cosmetics.png
            ZStack {
                RoundedRectangle(cornerRadius: 8 * s, style: .continuous)
                    .fill(Color(red: 0.145, green: 0.125, blue: 0.195))
                    .overlay(
                        RoundedRectangle(cornerRadius: 8 * s, style: .continuous)
                            .stroke(isEquipped ? accentPink : rColor.opacity(0.45), lineWidth: isEquipped ? 1.4 : 0.9)
                    )
                PixelIconView(
                    cgImage: PixelArtLibrary.shared.cosmeticPreviewImage(for: cosmetic),
                    width: 30 * s,
                    height: 22 * s
                )
            }
            .frame(width: 40 * s, height: 34 * s)

            VStack(alignment: .leading, spacing: 2 * s) {
                Text(cosmetic.rawValue)
                    .font(.system(size: 10.5 * s, weight: .semibold, design: .rounded))
                    .foregroundColor(.white.opacity(0.95))
                    .lineLimit(1)
                HStack(spacing: 4 * s) {
                    Text("\(cosmetic.rarity.badgeIcon) \(cosmetic.rarity.rawValue)")
                        .font(.system(size: 8.5 * s, weight: .bold, design: .rounded))
                        .foregroundColor(rColor)
                    Text("· \(cosmetic.slot.rawValue)")
                        .font(.system(size: 8.5 * s, design: .rounded))
                        .foregroundColor(mutedText)
                }
            }

            Spacer(minLength: 2 * s)

            if isOwned {
                Button(action: {
                    model.onToggleEquipCosmetic?(cosmetic)
                }) {
                    Text(isEquipped ? "Retirer" : "Équiper")
                        .font(.system(size: 9.5 * s, weight: .bold, design: .rounded))
                        .foregroundColor(isEquipped ? softPink : .white)
                        .padding(.horizontal, 8 * s)
                        .padding(.vertical, 5 * s)
                        .background(
                            RoundedRectangle(cornerRadius: 7 * s, style: .continuous)
                                .fill(isEquipped ? Color.white.opacity(0.12) : accentPink)
                        )
                }
                .buttonStyle(.plain)
            } else {
                Button(action: {
                    model.onBuyCosmetic?(cosmetic)
                }) {
                    Text("\(cosmetic.price) 🐚")
                        .font(.system(size: 9.5 * s, weight: .bold, design: .rounded))
                        .foregroundColor(canAfford ? Color(red: 0.12, green: 0.08, blue: 0.16) : mutedText)
                        .padding(.horizontal, 8 * s)
                        .padding(.vertical, 5 * s)
                        .background(
                            RoundedRectangle(cornerRadius: 7 * s, style: .continuous)
                                .fill(canAfford ? Color(red: 1.0, green: 0.84, blue: 0.38) : Color.white.opacity(0.08))
                        )
                }
                .buttonStyle(.plain)
                .disabled(!canAfford)
            }
        }
        .padding(.horizontal, 8 * s)
        .padding(.vertical, 6 * s)
        .background(
            RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                .fill(isEquipped ? activeCardColor : cardColor)
                .overlay(
                    RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                        .stroke(isEquipped ? accentPink.opacity(0.75) : rColor.opacity(0.22), lineWidth: 1)
                )
        )
        .help(cosmetic.lore)
    }

    private var bestiaryPanel: some View {
        let total = AxoMorph.allCases.count
        let unlocked = model.discoveredMorphs.count
        let cCount = AxoMorph.allCases.filter { $0.rarity == .common && model.discoveredMorphs.contains($0) }.count
        let rCount = AxoMorph.allCases.filter { $0.rarity == .rare && model.discoveredMorphs.contains($0) }.count
        let lCount = AxoMorph.allCases.filter { $0.rarity == .legendary && model.discoveredMorphs.contains($0) }.count

        return VStack(spacing: 7 * s) {
            // Collection progress bar
            VStack(spacing: 4 * s) {
                HStack {
                    Text("Collection : \(unlocked) / \(total)")
                        .font(.system(size: 11 * s, weight: .semibold, design: .rounded))
                        .foregroundColor(softPink)
                    Spacer()
                    Text("● \(cCount)/5  💎 \(rCount)/3  🌟 \(lCount)/2")
                        .font(.system(size: 9 * s, weight: .medium, design: .rounded))
                        .foregroundColor(mutedText)
                }
                GeometryReader { geo in
                    ZStack(alignment: .leading) {
                        Capsule().fill(Color.white.opacity(0.1))
                        Capsule()
                            .fill(accentPink)
                            .frame(width: max(6, geo.size.width * CGFloat(unlocked) / CGFloat(max(1, total))))
                    }
                }
                .frame(height: 5 * s)
            }
            .padding(.horizontal, 10 * s)
            .padding(.vertical, 7 * s)
            .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

            // Scrollable list of all 10 races
            ScrollView(.vertical, showsIndicators: true) {
                VStack(spacing: 5 * s) {
                    ForEach(AxoMorph.allCases) { morph in
                        bestiaryRow(for: morph)
                    }
                }
                .padding(.trailing, 2 * s)
            }
            .frame(height: 292 * s)
        }
    }

    private func bestiaryRow(for morph: AxoMorph) -> some View {
        let isUnlocked = model.discoveredMorphs.contains(morph)
        let isEquipped = model.currentMorph == morph
        let rarityColor: Color = {
            switch morph.rarity {
            case .common: return Color(red: 0.65, green: 0.78, blue: 0.72)
            case .rare: return softCyan
            case .legendary: return Color(red: 1.0, green: 0.84, blue: 0.36)
            }
        }()

        return Button(action: {
            if isUnlocked {
                model.onEquipMorph?(morph)
            }
        }) {
            HStack(spacing: 8 * s) {
                ZStack {
                    RoundedRectangle(cornerRadius: 8 * s, style: .continuous)
                        .fill(Color.black.opacity(0.24))
                    PixelIconView(
                        cgImage: isUnlocked
                            ? PixelArtLibrary.shared.image(for: .swim0, morph: morph)
                            : PixelArtLibrary.shared.silhouetteImage(),
                        width: 40 * s,
                        height: 27 * s
                    )
                }
                .frame(width: 46 * s, height: 34 * s)

                VStack(alignment: .leading, spacing: 2 * s) {
                    HStack(spacing: 4 * s) {
                        Text(isUnlocked ? morph.rawValue : "???")
                            .font(.system(size: 11 * s, weight: .semibold, design: .rounded))
                            .foregroundColor(isUnlocked ? .white.opacity(0.95) : mutedText)
                            .lineLimit(1)
                        Text(morph.rarity.rawValue)
                            .font(.system(size: 8.5 * s, weight: .bold, design: .rounded))
                            .foregroundColor(rarityColor)
                            .padding(.horizontal, 5 * s)
                            .padding(.vertical, 1.5 * s)
                            .background(Capsule().fill(rarityColor.opacity(0.18)))
                    }
                    Text(isUnlocked ? morph.lore : "Éclos un nouvel œuf pour la découvrir 🥚")
                        .font(.system(size: 9 * s, design: .rounded))
                        .foregroundColor(mutedText)
                        .lineLimit(1)
                }

                Spacer(minLength: 2 * s)

                if isEquipped {
                    Text("Actif")
                        .font(.system(size: 9 * s, weight: .bold, design: .rounded))
                        .foregroundColor(.white)
                        .padding(.horizontal, 6 * s)
                        .padding(.vertical, 3 * s)
                        .background(Capsule().fill(accentPink))
                } else if isUnlocked {
                    Text("Choisir")
                        .font(.system(size: 9 * s, weight: .medium, design: .rounded))
                        .foregroundColor(softPink)
                        .padding(.horizontal, 6 * s)
                        .padding(.vertical, 3 * s)
                        .background(Capsule().fill(Color.white.opacity(0.08)))
                }
            }
            .padding(.horizontal, 8 * s)
            .padding(.vertical, 5 * s)
            .background(
                RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                    .fill(isEquipped ? activeCardColor : cardColor.opacity(isUnlocked ? 0.95 : 0.6))
                    .overlay(
                        RoundedRectangle(cornerRadius: 10 * s, style: .continuous)
                            .stroke(isEquipped ? accentPink : (morph.rarity == .legendary && isUnlocked ? rarityColor.opacity(0.55) : borderColor.opacity(0.5)), lineWidth: isEquipped ? 1.4 : 0.8)
                    )
            )
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }

    // MARK: - Settings Tab

    private func settingsSection<Content: View>(_ title: String, @ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 5 * s) {
            Text(title)
                .font(.system(size: 9.5 * s, weight: .semibold, design: .rounded))
                .foregroundColor(mutedText)
                .padding(.leading, 4 * s)
                .padding(.top, 2 * s)
            content()
        }
    }

    private var settingsPanel: some View {
        VStack(spacing: 6 * s) {
            ScrollView(.vertical, showsIndicators: false) {
                VStack(alignment: .leading, spacing: 8 * s) {
                    // 1. Apparence & Son
                    settingsSection("🎨 Apparence & Son") {
                        // Custom Pet Name field
                        HStack(spacing: 6 * s) {
                            Text("Nom")
                                .font(.system(size: 11.5 * s, weight: .medium, design: .rounded))
                                .foregroundColor(.white.opacity(0.88))
                            Spacer(minLength: 4 * s)
                            TextField("AxoPet", text: $model.petNameInput)
                                .textFieldStyle(.plain)
                                .font(.system(size: 11 * s, weight: .semibold, design: .rounded))
                                .foregroundColor(.white)
                                .padding(.horizontal, 7 * s)
                                .padding(.vertical, 3.5 * s)
                                .frame(width: 118 * s)
                                .background(
                                    RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                        .fill(Color.black.opacity(0.28))
                                        .overlay(
                                            RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                                .stroke(borderColor.opacity(0.8), lineWidth: 0.8)
                                        )
                                )
                                .onSubmit {
                                    model.onRenamePet?(model.petNameInput)
                                }
                            Button(action: {
                                model.onRenamePet?(model.petNameInput)
                            }) {
                                Text("OK")
                                    .font(.system(size: 10 * s, weight: .bold, design: .rounded))
                                    .foregroundColor(.white)
                                    .padding(.horizontal, 8 * s)
                                    .padding(.vertical, 4 * s)
                                    .background(RoundedRectangle(cornerRadius: 6 * s, style: .continuous).fill(accentPink))
                            }
                            .buttonStyle(.plain)
                            .help("Enregistrer le nom de ton axolotl")
                        }
                        .padding(.horizontal, 10 * s)
                        .padding(.vertical, 6 * s)
                        .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

                        HStack(spacing: 6 * s) {
                            Text("Taille")
                                .font(.system(size: 11.5 * s, weight: .medium, design: .rounded))
                                .foregroundColor(.white.opacity(0.88))
                            Spacer()
                            HStack(spacing: 3 * s) {
                                ForEach(PetSize.allCases, id: \.self) { size in
                                    let selected = model.petSize == size
                                    Button(action: { model.onSelectSize?(size) }) {
                                        Text(size.rawValue)
                                            .font(.system(size: 10.5 * s, weight: selected ? .semibold : .regular, design: .rounded))
                                            .foregroundColor(selected ? .white : mutedText)
                                            .padding(.horizontal, 8 * s)
                                            .padding(.vertical, 3.5 * s)
                                            .background(
                                                RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                                    .fill(selected ? accentPink : Color.white.opacity(0.06))
                                            )
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                        }
                        .padding(.horizontal, 10 * s)
                        .padding(.vertical, 6 * s)
                        .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

                        // UI Scale selector (85% / 100% / 115% / 130%)
                        HStack(spacing: 5 * s) {
                            Text("Taille UI")
                                .font(.system(size: 11 * s, weight: .medium, design: .rounded))
                                .foregroundColor(.white.opacity(0.88))
                            Spacer(minLength: 2 * s)
                            HStack(spacing: 2.5 * s) {
                                ForEach(UIScalePreset.allCases) { preset in
                                    let selected = model.uiScale == preset
                                    Button(action: { model.onSelectUIScale?(preset) }) {
                                        Text(preset.rawValue)
                                            .font(.system(size: 9.2 * s, weight: selected ? .semibold : .regular, design: .rounded))
                                            .foregroundColor(selected ? .white : mutedText)
                                            .padding(.horizontal, 5.5 * s)
                                            .padding(.vertical, 3.5 * s)
                                            .background(
                                                RoundedRectangle(cornerRadius: 5.5 * s, style: .continuous)
                                                    .fill(selected ? accentPink : Color.white.opacity(0.06))
                                            )
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                        }
                        .padding(.horizontal, 10 * s)
                        .padding(.vertical, 6 * s)
                        .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

                        // Speech bubbles toggle + inline P/M/G size selector
                        HStack(spacing: 6 * s) {
                            Text("💬 Bulles")
                                .font(.system(size: 11 * s, weight: .medium, design: .rounded))
                                .foregroundColor(.white.opacity(0.9))
                            Spacer()
                            if model.speechBubblesEnabled {
                                HStack(spacing: 2 * s) {
                                    ForEach(SpeechBubbleSize.allCases, id: \.self) { sz in
                                        let selected = model.speechBubbleSize == sz
                                        Button(action: { model.onSelectSpeechBubbleSize?(sz) }) {
                                            Text(sz.rawValue)
                                                .font(.system(size: 9.5 * s, weight: selected ? .bold : .regular, design: .rounded))
                                                .foregroundColor(selected ? .white : mutedText)
                                                .frame(width: 21 * s, height: 19 * s)
                                                .background(
                                                    RoundedRectangle(cornerRadius: 5 * s, style: .continuous)
                                                        .fill(selected ? accentPink : Color.white.opacity(0.06))
                                                )
                                        }
                                        .buttonStyle(.plain)
                                    }
                                }
                            }
                            Button(action: { model.onToggleSpeechBubbles?() }) {
                                Capsule()
                                    .fill(model.speechBubblesEnabled ? accentPink : Color.white.opacity(0.15))
                                    .frame(width: 30 * s, height: 17 * s)
                                    .overlay(
                                        Circle()
                                            .fill(Color.white)
                                            .frame(width: 13 * s, height: 13 * s)
                                            .offset(x: (model.speechBubblesEnabled ? 6.5 : -6.5) * s)
                                    )
                            }
                            .buttonStyle(.plain)
                        }
                        .padding(.horizontal, 10 * s)
                        .padding(.vertical, 5.5 * s)
                        .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

                        toggleRow(title: "Bruitages (SFX)", icon: .bubbles, isOn: model.soundEnabled) {
                            model.onToggleSound?()
                        }
                    }

                    // 2. Comportement & Vie
                    settingsSection("✨ Comportement & Vie") {
                        toggleRow(title: "Réactions aux applis", icon: .sparkle, isOn: model.activityReactionsEnabled) {
                            model.onToggleActivityReactions?()
                        }

                        toggleRow(title: "Humeur & soin (optionnel)", icon: .feed, isOn: model.careSystemEnabled) {
                            model.onToggleCareSystem?()
                        }

                        toggleRow(title: "Âge & croissance (optionnel)", icon: .sparkle, isOn: model.agingEnabled) {
                            model.onToggleAging?()
                        }
                    }

                    // 3. Bureau & Confort
                    settingsSection("🖥️ Bureau & Confort") {
                        toggleRow(title: "Mode minimaliste (Zen)", icon: .sleep, isOn: model.minimalistMode) {
                            model.onToggleMinimalist?()
                        }

                        toggleRow(title: "Économie d'énergie 🔋", icon: .sparkle, isOn: model.powerSaverMode) {
                            model.onTogglePowerSaver?()
                        }
                        .help("Préserve la batterie (8–15 FPS, sans particules d'aura) tout en gardant vie, humeur et croissance actives")

                        // Global Keyboard Shortcuts toggle + floating reference window button
                        HStack(spacing: 6 * s) {
                            Text("⌨️ Raccourcis")
                                .font(.system(size: 11.5 * s, weight: .medium, design: .rounded))
                                .foregroundColor(.white.opacity(0.9))
                            Spacer()
                            Button(action: { model.onToggleShortcutsPanel?() }) {
                                Text(model.showShortcutsPanel ? "Liste ✓" : "Voir")
                                    .font(.system(size: 9.5 * s, weight: .semibold, design: .rounded))
                                    .foregroundColor(model.showShortcutsPanel ? .white : softCyan)
                                    .padding(.horizontal, 7 * s)
                                    .padding(.vertical, 3 * s)
                                    .background(
                                        RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                            .fill(model.showShortcutsPanel ? accentPink : Color.white.opacity(0.08))
                                    )
                            }
                            .buttonStyle(.plain)
                            .help("Afficher la liste des raccourcis clavier")

                            Button(action: { model.onToggleHotKeys?() }) {
                                Capsule()
                                    .fill(model.hotKeysEnabled ? accentPink : Color.white.opacity(0.15))
                                    .frame(width: 30 * s, height: 17 * s)
                                    .overlay(
                                        Circle()
                                            .fill(Color.white)
                                            .frame(width: 13 * s, height: 13 * s)
                                            .offset(x: (model.hotKeysEnabled ? 6.5 : -6.5) * s)
                                    )
                            }
                            .buttonStyle(.plain)
                            .help("Activer ou désactiver les raccourcis clavier globaux")
                        }
                        .padding(.horizontal, 10 * s)
                        .padding(.vertical, 6 * s)
                        .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))

                        toggleRow(title: "Rester sur les bords", icon: .follow, isOn: model.edgeOnlyMode) {
                            model.onToggleEdgeOnly?()
                        }

                        toggleRow(title: "Mode clic-traversant", icon: .clickThrough, isOn: model.isClickThrough) {
                            model.onToggleClickThrough?()
                        }

                        toggleRow(title: model.isVisible ? "Axolotl affiché" : "Axolotl caché", icon: .visibility, isOn: model.isVisible) {
                            model.onToggleVisibility?()
                        }
                    }
                }
                .padding(.vertical, 1 * s)
            }
            .frame(maxHeight: 336 * s)

            HStack(spacing: 8 * s) {
                Button(action: { model.onQuit?() }) {
                    Text("Quitter")
                        .font(.system(size: 10.5 * s, weight: .medium, design: .rounded))
                        .foregroundColor(mutedText)
                }
                .buttonStyle(.plain)

                Text("·")
                    .font(.system(size: 10 * s))
                    .foregroundColor(mutedText.opacity(0.4))

                if model.confirmingResetAll {
                    Button(action: {
                        model.confirmingResetAll = false
                        model.onResetAllProgress?()
                    }) {
                        Text("Confirmer reset ?")
                            .font(.system(size: 10 * s, weight: .bold, design: .rounded))
                            .foregroundColor(Color(red: 1.0, green: 0.48, blue: 0.56))
                    }
                    .buttonStyle(.plain)

                    Button(action: { model.confirmingResetAll = false }) {
                        Text("Annuler")
                            .font(.system(size: 9.5 * s, design: .rounded))
                            .foregroundColor(mutedText)
                    }
                    .buttonStyle(.plain)
                } else {
                    Button(action: { model.confirmingResetAll = true }) {
                        Text("Repartir à zéro")
                            .font(.system(size: 10.5 * s, weight: .medium, design: .rounded))
                            .foregroundColor(Color(red: 1.0, green: 0.62, blue: 0.68).opacity(0.85))
                    }
                    .buttonStyle(.plain)
                    .help("Réinitialiser le bestiaire, les générations et l'âge")
                }

                Spacer()

                // Discreet hidden trigger for the separate floating Animation Test Lab panel
                Button(action: {
                    model.onToggleLaboPanel?()
                }) {
                    Text(model.showTestLab ? "Labo ✓" : "v6.0")
                        .font(.system(size: 9.5 * s, weight: .medium, design: .monospaced))
                        .foregroundColor(mutedText.opacity(model.showTestLab ? 0.95 : 0.42))
                }
                .buttonStyle(.plain)
                .help("Ouvrir / fermer le Labo Animations")
            }
            .padding(.horizontal, 4 * s)
            .padding(.top, 2 * s)
        }
    }

    private func toggleRow(title: String, icon: UIIcon, isOn: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            HStack(spacing: 8 * s) {
                PixelIconView(
                    cgImage: PixelArtLibrary.shared.uiIconImage(for: icon),
                    width: 20 * s,
                    height: 20 * s
                )
                Text(title)
                    .font(.system(size: 11.5 * s, weight: .medium, design: .rounded))
                    .foregroundColor(.white.opacity(0.9))
                Spacer()
                Capsule()
                    .fill(isOn ? accentPink : Color.white.opacity(0.15))
                    .frame(width: 30 * s, height: 17 * s)
                    .overlay(
                        Circle()
                            .fill(Color.white)
                            .frame(width: 13 * s, height: 13 * s)
                            .offset(x: (isOn ? 6.5 : -6.5) * s)
                    )
            }
            .padding(.horizontal, 10 * s)
            .padding(.vertical, 6 * s)
            .background(RoundedRectangle(cornerRadius: 10 * s, style: .continuous).fill(cardColor))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }
}

/// Separate, draggable, glitch-free floating panel for testing all animations & life stages!
struct LaboPanelView: View {
    @ObservedObject var model: PetUIModel
    private var s: CGFloat { model.uiScale.factor }

    private let bgColor = Color(red: 0.145, green: 0.129, blue: 0.188)
    private let cardColor = Color(red: 0.192, green: 0.169, blue: 0.247)
    private let borderColor = Color(red: 0.295, green: 0.250, blue: 0.365)
    private let accentPink = Color(red: 0.882, green: 0.349, blue: 0.549)
    private let softPink = Color(red: 1.0, green: 0.878, blue: 0.933)
    private let softCyan = Color(red: 0.612, green: 0.847, blue: 0.969)
    private let mutedText = Color(red: 0.686, green: 0.635, blue: 0.773)

    var body: some View {
        VStack(spacing: 8 * s) {
            ZStack {
                WindowDragArea()
                Capsule()
                    .fill(Color.white.opacity(0.28))
                    .frame(width: 38 * s, height: 3.5 * s)
            }
            .frame(height: 12 * s)

            HStack {
                Text("🧪 Labo Animations")
                    .font(.system(size: 12 * s, weight: .semibold, design: .rounded))
                    .foregroundColor(softPink)
                Spacer()
                Text("\(model.screenCount) écran\(model.screenCount > 1 ? "s" : "")")
                    .font(.system(size: 9.5 * s, design: .rounded))
                    .foregroundColor(softCyan)
                Button(action: { model.onCloseLaboPanel?() }) {
                    Image(systemName: "xmark")
                        .font(.system(size: 9.5 * s, weight: .bold))
                        .foregroundColor(mutedText)
                        .frame(width: 22 * s, height: 22 * s)
                        .background(Circle().fill(Color.white.opacity(0.08)))
                }
                .buttonStyle(.plain)
            }
            .background(WindowDragArea())

            ScrollView(.vertical, showsIndicators: false) {
            VStack(alignment: .leading, spacing: 8 * s) {
                laboSection("🌊 Mouvements") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("Nage") { model.onTestSwim?() }
                        pill("Repos") { model.onTestIdle?() }
                        pill("Demi-tour") { model.onTestTurn?() }
                        pill("Transition") { model.onTestTransition?() }
                        pill("Porté") { model.onTestDragged?() }
                        pill("Coucou 👋") { model.onTestWave?() }
                    }
                }

                laboSection("💖 Activités & Modes") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("Caresses") { model.onTestPetted?() }
                        pill("Looping") { model.onTestSpin?() }
                        pill("Manger") { model.onTestEat?() }
                        pill("Sieste") { model.onTestSleep?() }
                        pill("Lecture 📖") { model.onTestFocusRead?() }
                        pill("Page 📄") { model.onTestPageTurn?() }
                        pill("Pause ☕") { model.onTestBreakMug?() }
                    }
                }

                laboSection("🎭 Humeurs") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("Rayonnant") { model.onTestMood?(.ecstatic) }
                        pill("Affamé 🦐") { model.onTestMood?(.hungry) }
                        pill("Boudeur 🥺") { model.onTestMood?(.sulky) }
                    }
                }

                laboSection("🥚 Cycle de vie") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("Œuf 🥚") { model.onTestLifeStage?(.egg) }
                        pill("Éclore 🐣") { model.onTestHatch?() }
                        pill("Bébé") { model.onTestLifeStage?(.baby) }
                        pill("Adulte") { model.onTestLifeStage?(.adult) }
                        pill("Sage ✨") { model.onTestLifeStage?(.elder) }
                        pill("Lagon 🌟") { model.onTestLagoon?() }
                    }
                }

                laboSection("🧬 Races (V4)") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("Aléatoire 🎲") { model.onTestRollMorph?(nil) }
                        pill("Rare 💎") { model.onTestRollMorph?(.rare) }
                        pill("Légend. 🌟") { model.onTestRollMorph?(.legendary) }
                    }
                }

                laboSection("💰 Économie (V5)") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        pill("+500 🐚") { model.onLabAddShells?(500) }
                        pill("+5 000 🐚") { model.onLabAddShells?(5000) }
                    }
                }

                laboSection("🎬 Activités PC (V6)") {
                    LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible()), GridItem(.flexible())], spacing: 5 * s) {
                        ForEach(AppActivityKind.allCases) { kind in
                            pill(kind.badge) { model.onTestActivityReaction?(kind) }
                        }
                    }
                }
            }
            }

            HStack(spacing: 6 * s) {
                Button(action: { model.onTestScreenHop?() }) {
                    Text(model.screenCount > 1 ? "Changer d'écran 🖥️" : "1 écran détecté")
                        .font(.system(size: 10 * s, weight: .medium, design: .rounded))
                        .foregroundColor(model.screenCount > 1 ? softCyan : mutedText)
                        .frame(maxWidth: .infinity)
                        .padding(.vertical, 5 * s)
                        .background(RoundedRectangle(cornerRadius: 7 * s, style: .continuous).fill(Color.white.opacity(0.07)))
                }
                .buttonStyle(.plain)
                .disabled(model.screenCount <= 1)

                Button(action: { model.onTestResetNormal?() }) {
                    Text("Normal")
                        .font(.system(size: 10 * s, weight: .semibold, design: .rounded))
                        .foregroundColor(.white)
                        .padding(.horizontal, 12 * s)
                        .padding(.vertical, 5 * s)
                        .background(RoundedRectangle(cornerRadius: 7 * s, style: .continuous).fill(accentPink))
                }
                .buttonStyle(.plain)
            }

            Spacer(minLength: 0)
        }
        .padding(.horizontal, 12 * s)
        .padding(.top, 6 * s)
        .padding(.bottom, 12 * s)
        .frame(width: round(286 * s), height: round(552 * s), alignment: .top)
        .background(
            RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                .fill(bgColor)
                .overlay(
                    RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                        .stroke(borderColor, lineWidth: 1.2)
                )
        )
        .clipShape(RoundedRectangle(cornerRadius: 16 * s, style: .continuous))
    }

    private func laboSection<Content: View>(_ title: String, @ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 4 * s) {
            Text(title)
                .font(.system(size: 9.5 * s, weight: .semibold, design: .rounded))
                .foregroundColor(mutedText)
                .padding(.leading, 2 * s)
            content()
        }
    }

    private func pill(_ title: String, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(title)
                .font(.system(size: 9.5 * s, weight: .medium, design: .rounded))
                .foregroundColor(.white.opacity(0.92))
                .frame(maxWidth: .infinity)
                .padding(.vertical, 5 * s)
                .background(
                    RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                        .fill(cardColor)
                        .overlay(
                            RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                .stroke(borderColor.opacity(0.65), lineWidth: 0.8)
                        )
                )
        }
        .buttonStyle(.plain)
    }
}

/// Separate draggable floating window listing all conflict-free global keyboard shortcuts (⌃⌥⇧).
struct ShortcutsPanelView: View {
    @ObservedObject var model: PetUIModel
    private var s: CGFloat { model.uiScale.factor }

    private let bgColor = Color(red: 0.145, green: 0.129, blue: 0.188)
    private let cardColor = Color(red: 0.192, green: 0.169, blue: 0.247)
    private let borderColor = Color(red: 0.295, green: 0.250, blue: 0.365)
    private let accentPink = Color(red: 0.882, green: 0.349, blue: 0.549)
    private let softPink = Color(red: 1.0, green: 0.878, blue: 0.933)
    private let softCyan = Color(red: 0.612, green: 0.847, blue: 0.969)
    private let mutedText = Color(red: 0.686, green: 0.635, blue: 0.773)

    var body: some View {
        VStack(spacing: 8 * s) {
            ZStack {
                WindowDragArea()
                Capsule()
                    .fill(Color.white.opacity(0.28))
                    .frame(width: 40 * s, height: 4 * s)
            }
            .frame(height: 12 * s)

            HStack {
                Text("⌨️ Raccourcis clavier")
                    .font(.system(size: 12.5 * s, weight: .bold, design: .rounded))
                    .foregroundColor(softPink)
                Spacer()
                Text(model.hotKeysEnabled ? "Actifs" : "Désactivés")
                    .font(.system(size: 9 * s, weight: .bold, design: .rounded))
                    .foregroundColor(model.hotKeysEnabled ? softCyan : mutedText)
                    .padding(.horizontal, 6 * s)
                    .padding(.vertical, 2 * s)
                    .background(Capsule().fill(Color.white.opacity(0.08)))
                Button(action: { model.onCloseShortcutsPanel?() }) {
                    Image(systemName: "xmark")
                        .font(.system(size: 10 * s, weight: .bold))
                        .foregroundColor(mutedText)
                        .frame(width: 22 * s, height: 22 * s)
                        .background(Circle().fill(Color.white.opacity(0.08)))
                }
                .buttonStyle(.plain)
            }
            .background(WindowDragArea())

            VStack(spacing: 5 * s) {
                ForEach(AxoHotKeyAction.allCases) { action in
                    HStack(spacing: 8 * s) {
                        Text(action.title)
                            .font(.system(size: 10.5 * s, weight: .medium, design: .rounded))
                            .foregroundColor(.white.opacity(model.hotKeysEnabled ? 0.92 : 0.45))
                            .lineLimit(1)
                        Spacer()
                        Text(action.shortcutLabel)
                            .font(.system(size: 10 * s, weight: .bold, design: .monospaced))
                            .foregroundColor(model.hotKeysEnabled ? softCyan : mutedText)
                            .padding(.horizontal, 7 * s)
                            .padding(.vertical, 3 * s)
                            .background(
                                RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                    .fill(Color.black.opacity(0.28))
                                    .overlay(
                                        RoundedRectangle(cornerRadius: 6 * s, style: .continuous)
                                            .stroke(borderColor.opacity(0.75), lineWidth: 0.8)
                                    )
                            )
                    }
                    .padding(.horizontal, 9 * s)
                    .padding(.vertical, 5 * s)
                    .background(RoundedRectangle(cornerRadius: 8 * s, style: .continuous).fill(cardColor))
                }
            }

            Text("Combinaison ⌃⌥ (Control + Option, 2 touches voisines) · Sans conflit avec macOS, Safari, Firefox, VS Code & Photoshop.")
                .font(.system(size: 8.5 * s, design: .rounded))
                .foregroundColor(mutedText)
                .multilineTextAlignment(.center)
                .padding(.horizontal, 4 * s)

            Spacer(minLength: 0)
        }
        .padding(.horizontal, 12 * s)
        .padding(.top, 6 * s)
        .padding(.bottom, 10 * s)
        .frame(width: round(280 * s), height: round(326 * s), alignment: .top)
        .background(
            RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                .fill(bgColor)
                .overlay(
                    RoundedRectangle(cornerRadius: 16 * s, style: .continuous)
                        .stroke(borderColor, lineWidth: 1.2)
                )
        )
        .clipShape(RoundedRectangle(cornerRadius: 16 * s, style: .continuous))
    }
}
