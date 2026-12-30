import AppKit
import Foundation

enum PetState: Equatable {
    case egg
    case swimming
    case floating
    case sleeping
    case petted
    case dragged
    case chasingFood
    case chasingToy
    case happySpin
    case focusReading
    case breakRelax
    case ascendingToLagoon
    case activityReaction(AppActivityKind)
}

// MARK: - V6 Contextual PC Activity Detection

enum AppActivityKind: String, CaseIterable, Identifiable, Equatable {
    case gaming = "Jeu vidéo"
    case reading = "Lecture"
    case coding = "Code"
    case music = "Musique"
    case creative = "Créatif"

    var id: String { rawValue }

    var badge: String {
        switch self {
        case .gaming: return "🎮 Jeu"
        case .reading: return "📖 Lecture"
        case .coding: return "💻 Code"
        case .music: return "🎵 Musique"
        case .creative: return "🎨 Dessin"
        }
    }

    var statusText: String {
        switch self {
        case .gaming: return "Joue à la manette 🎮"
        case .reading: return "Lit un article 📖"
        case .coding: return "Code sur son mini PC 💻"
        case .music: return "Écoute de la musique 🎵"
        case .creative: return "Peint un chef-d'œuvre 🎨"
        }
    }

    var speechText: String {
        switch self {
        case .gaming: return "🎮 Bonne partie !"
        case .reading: return "📖 Lecture tranquille…"
        case .coding: return "💻 On code ensemble !"
        case .music: return "🎵 Trop bien ce son !"
        case .creative: return "🎨 Un peu d'art !"
        }
    }

    /// Privacy-friendly classification using ONLY the frontmost macOS app's bundle ID & name (zero permissions needed!)
    static func classify(bundleIdentifier: String?, appName: String?) -> AppActivityKind? {
        let bid = (bundleIdentifier ?? "").lowercased()
        let name = (appName ?? "").lowercased()

        // Ignore AxoPet itself or system background shells
        if bid.contains("axopet") || bid == "com.apple.loginwindow" || bid == "com.apple.finder" {
            return nil
        }

        // 1. Gaming
        let gamingTokens = [
            "steam", "minecraft", "roblox", "leagueoflegends", "riot", "epicgames",
            "blizzard", "battle.net", "retroarch", "openemu", "ryujinx", "dolphin",
            "pcsx2", "ppsspp", "cemu", "godot.player", "unityplayer", "geforcenow",
            "prism", "multimc", "balatro", "stardew", "hollowknight", "celeste",
            "hades", "factorio", "terraria", "valorant", "fortnite", "genshin",
            "worldofwarcraft", "hearthstone", "dota", "counter-strike", "osu"
        ]
        if gamingTokens.contains(where: { bid.contains($0) || name.contains($0) }) {
            return .gaming
        }

        // 2. Creative / Drawing / Design / Audio-Video creation
        let creativeTokens = [
            "krita", "photoshop", "illustrator", "indesign", "blender", "figma",
            "sketch", "affinity", "pixelmator", "procreate", "aseprite", "clipstudio",
            "logicpro", "garageband", "ableton", "flstudio", "davinci", "finalcut",
            "premiere", "aftereffects", "gimp", "inkscape", "cinema4d", "maya", "zbrush"
        ]
        if creativeTokens.contains(where: { bid.contains($0) || name.contains($0) }) {
            return .creative
        }

        // 3. Coding / Terminal / Dev
        let codingTokens = [
            "xcode", "vscode", "visual studio code", "cursor", "antigravity",
            "terminal", "iterm", "warp", "alacritty", "kitty", "ghostty", "hyper",
            "jetbrains", "intellij", "pycharm", "webstorm", "clion", "goland",
            "androidstudio", "sublime", "zed", "nova", "neovim", "vim", "emacs",
            "docker", "postman", "insomnia", "tableplus", "fork", "sourcetree", "github desktop"
        ]
        if codingTokens.contains(where: { bid.contains($0) || name.contains($0) }) {
            return .coding
        }

        // 4. Music / Video playback
        let musicTokens = [
            "spotify", "com.apple.music", "itunes", "deezer", "tidal", "soundcloud",
            "vlc", "iina", "quicktime", "plex", "infuse", "audacity", "music", "podcasts",
            "com.apple.tv", "netflix", "disney", "twitch"
        ]
        if musicTokens.contains(where: { bid.contains($0) || name.contains($0) }) {
            return .music
        }

        // 5. Reading / Browsers / Documents / Notes
        let readingTokens = [
            "safari", "chrome", "arc", "firefox", "brave", "edgemac", "opera", "vivaldi",
            "preview", "aperçu", "ibooks", "books", "kindle", "notion", "obsidian",
            "bear", "com.apple.notes", "pages", "word", "acrobat", "skim", "reeder",
            "netnewswire", "goodnotes", "craft", "logseq"
        ]
        if readingTokens.contains(where: { bid.contains($0) || name.contains($0) }) {
            return .reading
        }

        return nil
    }
}

enum AxoPersonality: String, CaseIterable {
    case curious = "Curieux"
    case playful = "Joueur"
    case dreamy = "Rêveur"
    case foodie = "Gourmand"
    case cuddly = "Câlin"

    var badge: String {
        switch self {
        case .curious: return "🔍 Curieux"
        case .playful: return "🫧 Joueur"
        case .dreamy: return "🌙 Rêveur"
        case .foodie: return "🦐 Gourmand"
        case .cuddly: return "💖 Câlin"
        }
    }
}

enum AxoMood: String, Equatable {
    case ecstatic = "Rayonnant ✨"
    case happy = "Content 😊"
    case hungry = "Petit creux 🦐"
    case sulky = "Boudeur 🥺"
}

enum AxoLifeStage: Int, CaseIterable, Comparable {
    case egg = 0
    case baby = 1
    case junior = 2
    case adult = 3
    case elder = 4

    static func < (lhs: AxoLifeStage, rhs: AxoLifeStage) -> Bool {
        lhs.rawValue < rhs.rawValue
    }

    var label: String {
        switch self {
        case .egg: return "Œuf 🥚"
        case .baby: return "Bébé 🐣"
        case .junior: return "Jeune 🌱"
        case .adult: return "Adulte 🌸"
        case .elder: return "Sage ✨"
        }
    }

    var scaleMultiplier: CGFloat {
        switch self {
        case .egg: return 1.0
        case .baby: return 0.68
        case .junior: return 0.85
        case .adult: return 1.0
        case .elder: return 1.06
        }
    }

    /// Random duration in active seconds before progressing to the next stage:
    /// Egg hatches in < 1 minute (30–55s); all other stages grow randomly between 1 and 2 hours!
    func rollRandomDurationSeconds() -> TimeInterval {
        switch self {
        case .egg: return TimeInterval.random(in: 30...55)
        case .baby, .junior, .adult, .elder: return TimeInterval.random(in: 3600...7200)
        }
    }
}

enum MorphRarity: String, CaseIterable, Comparable {
    case common = "Commun"
    case rare = "Rare"
    case legendary = "Légendaire"

    private var sortOrder: Int {
        switch self {
        case .common: return 0
        case .rare: return 1
        case .legendary: return 2
        }
    }

    static func < (lhs: MorphRarity, rhs: MorphRarity) -> Bool {
        lhs.sortOrder < rhs.sortOrder
    }

    var badgeIcon: String {
        switch self {
        case .common: return "●"
        case .rare: return "💎"
        case .legendary: return "🌟"
        }
    }
}

/// 10 Collectible Axolotl Races (5 Commun > 3 Rare > 2 Légendaire)
enum AxoMorph: String, CaseIterable, Identifiable {
    // Commun (5)
    case leucistic = "Rose Classique"
    case golden = "Doré Soleil"
    case mint = "Lagon Menthe"
    case pearl = "Perle Blanche"
    case melanoid = "Obsidienne"
    // Rare (3)
    case sakura = "Cerisier Sakura"
    case biolum = "Corail Aurore"
    case crystal = "Cristal Glacé"
    // Légendaire (2)
    case nebula = "Nébuleuse Galactique"
    case phoenix = "Phénix Solaire"

    var id: String { rawValue }

    var rarity: MorphRarity {
        switch self {
        case .leucistic, .golden, .mint, .pearl, .melanoid:
            return .common
        case .sakura, .biolum, .crystal:
            return .rare
        case .nebula, .phoenix:
            return .legendary
        }
    }

    var lore: String {
        switch self {
        case .leucistic: return "L'axolotl rose iconique au sourire doux."
        case .golden: return "Brille comme un rayon de soleil dans l'eau."
        case .mint: return "Frais et apaisant comme un lagon tropical."
        case .pearl: return "Blanc nacré aux branchies corail délicates."
        case .melanoid: return "Velouté comme la nuit, aux yeux étoilés."
        case .sakura: return "Parsemé de pétales de cerisier en fleurs."
        case .biolum: return "Pointes bioluminescentes d'un bleu électrique."
        case .crystal: return "Scintille tel un pur cristal de glace."
        case .nebula: return "Porte la poussière d'étoiles d'une galaxie."
        case .phoenix: return "Rayonne d'une aura solaire céleste et dorée."
        }
    }

    /// Weighted rarity roll: 65% Commun, 27% Rare, 8% Légendaire!
    static func randomForNewEgg() -> AxoMorph {
        let roll = Double.random(in: 0..<100)
        let pool: [AxoMorph]
        if roll < 65.0 {
            pool = allCases.filter { $0.rarity == .common }
        } else if roll < 92.0 {
            pool = allCases.filter { $0.rarity == .rare }
        } else {
            pool = allCases.filter { $0.rarity == .legendary }
        }
        return pool.randomElement() ?? .leucistic
    }

    static func random(rarity: MorphRarity) -> AxoMorph {
        allCases.filter { $0.rarity == rarity }.randomElement() ?? .leucistic
    }
}

// MARK: - V5 Economy & Cosmetics

enum CosmeticSlot: String, CaseIterable, Identifiable {
    case hat = "Chapeau"
    case face = "Visage"
    case neck = "Collier"
    case accessory = "Aura / Dos"

    var id: String { rawValue }

    var shortLabel: String {
        switch self {
        case .hat: return "Chapeaux"
        case .face: return "Visage"
        case .neck: return "Colliers"
        case .accessory: return "Auras"
        }
    }
}

enum AxoCosmetic: String, CaseIterable, Identifiable {
    // Commun (6) — 60 to 90 🐚
    case leaf = "Feuille de Lotus"
    case shellNecklace = "Collier Coquillage"
    case roundGlasses = "Lunettes Rondes"
    case mustache = "Moustache Chic"
    case beret = "Béret d'Artiste"
    case bowTie = "Nœud Papillon"
    // Rare (4) — 240 to 340 🐚
    case sunglasses = "Lunettes Star"
    case crystalPendant = "Pendentif Saphir"
    case wizardHat = "Chapeau de Mage"
    case angelWings = "Ailes de Fée"
    // Légendaire (4) — 880 to 1200 🐚
    case starMask = "Masque Astral"
    case celestialCrown = "Couronne Astrale"
    case solarAmulet = "Amulette Solaire"
    case cosmicAura = "Aura Stellaire"

    var id: String { rawValue }

    /// Frame index in Krita-exported assets/cosmetics.png (48x32 per frame)
    var frameIndex: Int {
        switch self {
        case .leaf: return 0
        case .beret: return 1
        case .wizardHat: return 2
        case .celestialCrown: return 3
        case .roundGlasses: return 4
        case .mustache: return 5
        case .sunglasses: return 6
        case .starMask: return 7
        case .bowTie: return 8
        case .angelWings: return 9
        case .cosmicAura: return 10
        case .shellNecklace: return 11
        case .crystalPendant: return 12
        case .solarAmulet: return 13
        }
    }

    var slot: CosmeticSlot {
        switch self {
        case .leaf, .beret, .wizardHat, .celestialCrown:
            return .hat
        case .roundGlasses, .mustache, .sunglasses, .starMask:
            return .face
        case .bowTie, .shellNecklace, .crystalPendant, .solarAmulet:
            return .neck
        case .angelWings, .cosmicAura:
            return .accessory
        }
    }

    var rarity: MorphRarity {
        switch self {
        case .leaf, .shellNecklace, .roundGlasses, .mustache, .beret, .bowTie:
            return .common
        case .sunglasses, .crystalPendant, .wizardHat, .angelWings:
            return .rare
        case .starMask, .celestialCrown, .solarAmulet, .cosmicAura:
            return .legendary
        }
    }

    var price: Int {
        switch self {
        case .leaf: return 60
        case .shellNecklace: return 70
        case .roundGlasses: return 75
        case .mustache: return 80
        case .beret: return 85
        case .bowTie: return 90
        case .sunglasses: return 240
        case .crystalPendant: return 260
        case .wizardHat: return 280
        case .angelWings: return 340
        case .starMask: return 880
        case .celestialCrown: return 950
        case .solarAmulet: return 1050
        case .cosmicAura: return 1200
        }
    }

    var lore: String {
        switch self {
        case .leaf: return "Feuille fraîche avec goutte de rosée."
        case .shellNecklace: return "Cordon turquoise et coquillage nacré."
        case .roundGlasses: return "Montures dorées vintage aux verres clairs."
        case .mustache: return "Petite moustache bouclée très distinguée."
        case .beret: return "Béret framboise chic d'artiste."
        case .bowTie: return "Nœud papillon satiné à fermoir doré."
        case .sunglasses: return "Solaires noires aux reflets néon."
        case .crystalPendant: return "Chaîne argentée et cristal saphir brillant."
        case .wizardHat: return "Chapeau pointu étoilé à boucle d'or."
        case .angelWings: return "Ailes irisées féeriques dans le dos."
        case .starMask: return "Masque royal bleu cobalt et or ailé."
        case .celestialCrown: return "Couronne royale en or et velours pourpre."
        case .solarAmulet: return "Collier d'or sculpté à cœur solaire rubis."
        case .cosmicAura: return "Orbite d'étoiles dorées et cyan autour du corps."
        }
    }

    /// Crop rectangle inside the 48x32 frame for crisp shop thumbnail preview
    var previewCropRect: CGRect {
        switch self {
        case .leaf: return CGRect(x: 9, y: 2, width: 12, height: 9)
        case .beret: return CGRect(x: 7, y: 2, width: 14, height: 9)
        case .wizardHat: return CGRect(x: 6, y: 0, width: 16, height: 11)
        case .celestialCrown: return CGRect(x: 6, y: 0, width: 16, height: 10)
        case .roundGlasses: return CGRect(x: 6, y: 11, width: 16, height: 7)
        case .mustache: return CGRect(x: 7, y: 14, width: 14, height: 7)
        case .sunglasses: return CGRect(x: 6, y: 12, width: 16, height: 7)
        case .starMask: return CGRect(x: 4, y: 11, width: 20, height: 8)
        case .bowTie: return CGRect(x: 8, y: 18, width: 13, height: 7)
        case .angelWings: return CGRect(x: 19, y: 5, width: 18, height: 13)
        case .cosmicAura: return CGRect(x: 0, y: 8, width: 47, height: 22)
        case .shellNecklace: return CGRect(x: 8, y: 18, width: 13, height: 8)
        case .crystalPendant: return CGRect(x: 7, y: 18, width: 15, height: 9)
        case .solarAmulet: return CGRect(x: 6, y: 17, width: 17, height: 11)
        }
    }
}

enum AxoEconomy {
    static let startingShells: Int = 25
    static let foodCost: Int = 3
    static let passiveIntervalSeconds: TimeInterval = 120.0 // +1 🐚 every 2 minutes (~30 🐚/h)
    static let passiveReward: Int = 1
    static let bestiaryCompletionBonus: Int = 300

    static func bestiaryDiscoveryReward(for rarity: MorphRarity) -> Int {
        switch rarity {
        case .common: return 35
        case .rare: return 90
        case .legendary: return 220
        }
    }

    /// Shells earned when eating food: strictly 0 if hunger was already 100% (hungerGain < 1).
    /// Scales proportionally with actual hunger & happiness bar increase!
    static func feedReward(hungerGain: Double, happyGain: Double) -> Int {
        guard hungerGain >= 1.0 else { return 0 }
        let raw = (hungerGain / 35.0) * 6.0 + (max(0, happyGain) / 20.0) * 2.0
        return max(1, Int(raw.rounded()))
    }

    /// Shells earned when petting increases happiness: strictly 0 if happiness was already full.
    static func petReward(happyGain: Double) -> Int {
        guard happyGain >= 3.0 else { return 0 }
        let raw = (happyGain / 18.0) * 3.0
        return max(1, Int(raw.rounded()))
    }
}

enum SpeechBubbleSize: String, CaseIterable {
    case small = "P"
    case medium = "M"
    case large = "G"

    var width: CGFloat {
        switch self {
        case .small: return 148
        case .medium: return 188
        case .large: return 230
        }
    }

    var height: CGFloat {
        switch self {
        case .small: return 24
        case .medium: return 30
        case .large: return 36
        }
    }

    var fontSize: CGFloat {
        switch self {
        case .small: return 9.5
        case .medium: return 11.5
        case .large: return 13.5
        }
    }
}

enum PetSize: String, CaseIterable {
    case small = "Petit"
    case medium = "Moyen"
    case large = "Grand"

    /// Pixel scale multiplier (each 48x32 Krita art pixel becomes `pixelScale` points on screen)
    var pixelScale: CGFloat {
        switch self {
        case .small: return 2.0
        case .medium: return 2.8
        case .large: return 3.8
        }
    }
}

enum UIScalePreset: String, CaseIterable, Identifiable {
    case compact = "85%"
    case normal = "100%"
    case large = "115%"
    case extraLarge = "130%"

    var id: String { rawValue }

    var factor: CGFloat {
        switch self {
        case .compact: return 0.85
        case .normal: return 1.0
        case .large: return 1.15
        case .extraLarge: return 1.30
        }
    }
}

enum ParticleKind {
    case bubble(sizeIndex: Int)
    case popBurst
    case heart
    case sleepZ
    case sparkle(isGold: Bool)
}

struct Particle: Identifiable {
    let id = UUID()
    var kind: ParticleKind
    var position: CGPoint
    var velocity: CGVector
    var age: TimeInterval = 0
    var lifetime: TimeInterval
    var wobblePhase: CGFloat = CGFloat.random(in: 0...(2 * .pi))

    var isBubble: Bool {
        if case .bubble = kind { return true }
        return false
    }

    var bubbleRadius: CGFloat {
        if case .bubble(let sizeIndex) = kind {
            switch sizeIndex {
            case 0: return 10
            case 1: return 14
            default: return 18
            }
        }
        return 0
    }
}

struct FoodItem: Identifiable {
    let id = UUID()
    var position: CGPoint
    var velocity: CGVector
    var wobblePhase: CGFloat = CGFloat.random(in: 0...(2 * .pi))
    var age: TimeInterval = 0
}

struct ToyPearl: Identifiable {
    let id = UUID()
    var position: CGPoint
    var velocity: CGVector
    var age: TimeInterval = 0
    var bounces: Int = 0
    var hitsByPet: Int = 0
}

struct PetSpeechBanner {
    var text: String
    var isHydrationReminder: Bool
    var remainingTime: TimeInterval
}

enum PomodoroPreset: Int, CaseIterable, Identifiable {
    case short15 = 15
    case classic25 = 25
    case deep50 = 50

    var id: Int { rawValue }
    var label: String { "\(rawValue)m" }
    var focusSeconds: Int { rawValue * 60 }
    var breakSeconds: Int {
        switch self {
        case .short15: return 3 * 60
        case .classic25: return 5 * 60
        case .deep50: return 10 * 60
        }
    }
}

enum PomodoroPhase: Equatable {
    case idle
    case focus
    case onBreak
}

enum HydrationInterval: Int, CaseIterable, Identifiable {
    case min30 = 30
    case hour1 = 60
    case hour2 = 120

    var id: Int { rawValue }
    var label: String {
        switch self {
        case .min30: return "30m"
        case .hour1: return "1h"
        case .hour2: return "2h"
        }
    }
    var seconds: TimeInterval { TimeInterval(rawValue * 60) }
}

final class PetPreferences {
    static let shared = PetPreferences()
    private let defaults = UserDefaults.standard

    private enum Keys {
        static let petSize = "axo_pet_size"
        static let clickThrough = "axo_click_through"
        static let followCursor = "axo_follow_cursor"
        static let hydrationEnabled = "axo_hydration_enabled"
        static let hydrationInterval = "axo_hydration_interval"
        static let pomodoroPreset = "axo_pomodoro_preset"
        static let pomodoroCustomMinutes = "axo_pomodoro_custom_minutes"
        static let totalBubblesPopped = "axo_bubbles_popped"
        static let bestBubbleCombo = "axo_best_combo"
        // V3 Optional Care, Personality, Aging & Morph
        static let careSystemEnabled = "axo_care_enabled"
        static let agingEnabled = "axo_aging_enabled"
        static let personality = "axo_personality"
        static let morph = "axo_morph"
        static let lifeStage = "axo_life_stage"
        static let stageAgeSeconds = "axo_stage_age"
        static let stageThresholdSeconds = "axo_stage_threshold"
        static let generation = "axo_generation"
        static let hunger = "axo_hunger"
        static let happiness = "axo_happiness"
        // V3.2 Speech bubbles & Edge-only work mode
        static let speechBubblesEnabled = "axo_speech_enabled"
        static let speechBubbleSize = "axo_speech_size"
        static let edgeOnlyMode = "axo_edge_only"
        static let minimalistMode = "axo_minimalist_mode"
        static let powerSaverMode = "axo_power_saver_mode"
        static let hotKeysEnabled = "axo_hotkeys_enabled"
        static let uiScale = "axo_ui_scale"
        // V4 Bestiary persistence
        static let discoveredMorphs = "axo_discovered_morphs"
        // V4.1 Sound effects
        static let soundEnabled = "axo_sound_enabled"
        // V5 Economy & Cosmetics
        static let shells = "axo_shells"
        static let ownedCosmetics = "axo_owned_cosmetics"
        static let equippedCosmetics = "axo_equipped_cosmetics"
        static let bestiaryCompletionClaimed = "axo_bestiary_complete_claimed"
        // V6 Contextual PC activity reactions
        static let activityReactionsEnabled = "axo_activity_reactions_enabled"
        static let petName = "axo_pet_name"
    }

    var petSize: PetSize {
        get {
            guard let raw = defaults.string(forKey: Keys.petSize),
                  let val = PetSize(rawValue: raw) else { return .medium }
            return val
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.petSize) }
    }

    var isClickThrough: Bool {
        get { defaults.bool(forKey: Keys.clickThrough) }
        set { defaults.set(newValue, forKey: Keys.clickThrough) }
    }

    var isFollowCursor: Bool {
        get { defaults.bool(forKey: Keys.followCursor) }
        set { defaults.set(newValue, forKey: Keys.followCursor) }
    }

    var isHydrationEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.hydrationEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.hydrationEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.hydrationEnabled) }
    }

    var hydrationInterval: HydrationInterval {
        get {
            let raw = defaults.integer(forKey: Keys.hydrationInterval)
            return HydrationInterval(rawValue: raw) ?? .hour1
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.hydrationInterval) }
    }

    var pomodoroPreset: PomodoroPreset {
        get {
            let raw = defaults.integer(forKey: Keys.pomodoroPreset)
            return PomodoroPreset(rawValue: raw) ?? .classic25
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.pomodoroPreset) }
    }

    var pomodoroCustomMinutes: Int {
        get {
            let val = defaults.integer(forKey: Keys.pomodoroCustomMinutes)
            return val >= 1 ? min(180, val) : pomodoroPreset.rawValue
        }
        set {
            defaults.set(max(1, min(180, newValue)), forKey: Keys.pomodoroCustomMinutes)
        }
    }

    var totalBubblesPopped: Int {
        get { defaults.integer(forKey: Keys.totalBubblesPopped) }
        set { defaults.set(newValue, forKey: Keys.totalBubblesPopped) }
    }

    var bestBubbleCombo: Int {
        get { defaults.integer(forKey: Keys.bestBubbleCombo) }
        set { defaults.set(newValue, forKey: Keys.bestBubbleCombo) }
    }

    var isCareSystemEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.careSystemEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.careSystemEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.careSystemEnabled) }
    }

    var isAgingEnabled: Bool {
        get { defaults.bool(forKey: Keys.agingEnabled) }
        set { defaults.set(newValue, forKey: Keys.agingEnabled) }
    }

    var personality: AxoPersonality {
        get {
            if let raw = defaults.string(forKey: Keys.personality),
               let p = AxoPersonality(rawValue: raw) {
                return p
            }
            let chosen = AxoPersonality.allCases.randomElement() ?? .curious
            defaults.set(chosen.rawValue, forKey: Keys.personality)
            return chosen
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.personality) }
    }

    var morph: AxoMorph {
        get {
            if let raw = defaults.string(forKey: Keys.morph),
               let m = AxoMorph(rawValue: raw) {
                return m
            }
            // First launch always starts with the classic pink axolotl (.leucistic)
            defaults.set(AxoMorph.leucistic.rawValue, forKey: Keys.morph)
            unlockMorph(.leucistic)
            return .leucistic
        }
        set {
            defaults.set(newValue.rawValue, forKey: Keys.morph)
        }
    }

    var discoveredMorphs: Set<AxoMorph> {
        get {
            let arr = defaults.stringArray(forKey: Keys.discoveredMorphs) ?? []
            var set = Set(arr.compactMap { AxoMorph(rawValue: $0) })
            set.insert(.leucistic) // Starter morph is always discovered
            return set
        }
        set {
            var withStarter = newValue
            withStarter.insert(.leucistic)
            defaults.set(withStarter.map(\.rawValue), forKey: Keys.discoveredMorphs)
        }
    }

    func unlockMorph(_ morph: AxoMorph) {
        var current = discoveredMorphs
        if current.insert(morph).inserted {
            discoveredMorphs = current
        }
    }

    var lifeStage: AxoLifeStage {
        get {
            if defaults.object(forKey: Keys.lifeStage) == nil { return .adult }
            return AxoLifeStage(rawValue: defaults.integer(forKey: Keys.lifeStage)) ?? .adult
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.lifeStage) }
    }

    var stageAgeSeconds: TimeInterval {
        get { defaults.double(forKey: Keys.stageAgeSeconds) }
        set { defaults.set(newValue, forKey: Keys.stageAgeSeconds) }
    }

    var stageThresholdSeconds: TimeInterval {
        get {
            let val = defaults.double(forKey: Keys.stageThresholdSeconds)
            if val > 1 { return val }
            let rolled = lifeStage.rollRandomDurationSeconds()
            defaults.set(rolled, forKey: Keys.stageThresholdSeconds)
            return rolled
        }
        set { defaults.set(newValue, forKey: Keys.stageThresholdSeconds) }
    }

    func synchronize() {
        defaults.synchronize()
    }

    var generation: Int {
        get { max(1, defaults.integer(forKey: Keys.generation)) }
        set { defaults.set(max(1, newValue), forKey: Keys.generation) }
    }

    var hunger: Double {
        get {
            if defaults.object(forKey: Keys.hunger) == nil { return 85.0 }
            return defaults.double(forKey: Keys.hunger)
        }
        set { defaults.set(max(0, min(100, newValue)), forKey: Keys.hunger) }
    }

    var happiness: Double {
        get {
            if defaults.object(forKey: Keys.happiness) == nil { return 85.0 }
            return defaults.double(forKey: Keys.happiness)
        }
        set { defaults.set(max(0, min(100, newValue)), forKey: Keys.happiness) }
    }

    var areSpeechBubblesEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.speechBubblesEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.speechBubblesEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.speechBubblesEnabled) }
    }

    var speechBubbleSize: SpeechBubbleSize {
        get {
            guard let raw = defaults.string(forKey: Keys.speechBubbleSize),
                  let val = SpeechBubbleSize(rawValue: raw) else { return .medium }
            return val
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.speechBubbleSize) }
    }

    var isEdgeOnlyMode: Bool {
        get { defaults.bool(forKey: Keys.edgeOnlyMode) }
        set { defaults.set(newValue, forKey: Keys.edgeOnlyMode) }
    }

    var isMinimalistMode: Bool {
        get { defaults.bool(forKey: Keys.minimalistMode) }
        set { defaults.set(newValue, forKey: Keys.minimalistMode) }
    }

    var isPowerSaverMode: Bool {
        get { defaults.bool(forKey: Keys.powerSaverMode) }
        set { defaults.set(newValue, forKey: Keys.powerSaverMode) }
    }

    var areHotKeysEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.hotKeysEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.hotKeysEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.hotKeysEnabled) }
    }

    var uiScale: UIScalePreset {
        get {
            guard let raw = defaults.string(forKey: Keys.uiScale),
                  let val = UIScalePreset(rawValue: raw) else { return .normal }
            return val
        }
        set { defaults.set(newValue.rawValue, forKey: Keys.uiScale) }
    }

    var isSoundEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.soundEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.soundEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.soundEnabled) }
    }

    // MARK: - V5 Economy & Cosmetics Persistence

    var shells: Int {
        get {
            if defaults.object(forKey: Keys.shells) == nil {
                return AxoEconomy.startingShells
            }
            return max(0, defaults.integer(forKey: Keys.shells))
        }
        set { defaults.set(max(0, newValue), forKey: Keys.shells) }
    }

    var ownedCosmetics: Set<AxoCosmetic> {
        get {
            let arr = defaults.stringArray(forKey: Keys.ownedCosmetics) ?? []
            return Set(arr.compactMap { AxoCosmetic(rawValue: $0) })
        }
        set {
            defaults.set(newValue.map(\.rawValue), forKey: Keys.ownedCosmetics)
        }
    }

    var equippedCosmetics: [CosmeticSlot: AxoCosmetic] {
        get {
            guard let dict = defaults.dictionary(forKey: Keys.equippedCosmetics) as? [String: String] else {
                return [:]
            }
            var result: [CosmeticSlot: AxoCosmetic] = [:]
            for (slotRaw, cosRaw) in dict {
                if let slot = CosmeticSlot(rawValue: slotRaw),
                   let cos = AxoCosmetic(rawValue: cosRaw),
                   cos.slot == slot {
                    result[slot] = cos
                }
            }
            return result
        }
        set {
            var raw: [String: String] = [:]
            for (slot, cos) in newValue {
                raw[slot.rawValue] = cos.rawValue
            }
            defaults.set(raw, forKey: Keys.equippedCosmetics)
        }
    }

    var bestiaryCompletionClaimed: Bool {
        get { defaults.bool(forKey: Keys.bestiaryCompletionClaimed) }
        set { defaults.set(newValue, forKey: Keys.bestiaryCompletionClaimed) }
    }

    var isActivityReactionsEnabled: Bool {
        get {
            if defaults.object(forKey: Keys.activityReactionsEnabled) == nil { return true }
            return defaults.bool(forKey: Keys.activityReactionsEnabled)
        }
        set { defaults.set(newValue, forKey: Keys.activityReactionsEnabled) }
    }

    var petName: String {
        get {
            let saved = defaults.string(forKey: Keys.petName)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
            return saved.isEmpty ? "AxoPet" : saved
        }
        set {
            let trimmed = String(newValue.trimmingCharacters(in: .whitespacesAndNewlines).prefix(18))
            defaults.set(trimmed.isEmpty ? "AxoPet" : trimmed, forKey: Keys.petName)
        }
    }
}
