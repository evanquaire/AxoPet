import AppKit
import Foundation

enum AxoSoundEffect: String, CaseIterable {
    case bubblePop = "sfx_bubble_pop"
    case eat = "sfx_eat"
    case pet = "sfx_pet"
    case pearlBoop = "sfx_pearl_boop"
    case grow = "sfx_grow"
    case rare = "sfx_rare"
    case legendary = "sfx_legendary"
    case lagoon = "sfx_lagoon"
    case chime = "sfx_chime"
    case water = "sfx_water"
    case wave = "sfx_wave"
    case hungry = "sfx_hungry"
    case sulky = "sfx_sulky"
    case eggCrack = "sfx_egg_crack"
    case buy = "sfx_buy"
    case equip = "sfx_equip"
    case sleepBubblePop = "sfx_sleep_bubble_pop"

    var minCooldown: TimeInterval {
        switch self {
        case .bubblePop: return 0.07
        case .pet: return 0.55
        case .pearlBoop: return 0.18
        case .hungry, .sulky: return 15.0
        default: return 0.15
        }
    }

    var defaultVolume: Float {
        switch self {
        case .bubblePop: return 0.55
        case .pet: return 0.45
        case .eat: return 0.55
        case .pearlBoop: return 0.50
        case .grow: return 0.55
        case .rare: return 0.58
        case .legendary: return 0.72
        case .lagoon: return 0.58
        case .chime: return 0.55
        case .water: return 0.60
        case .wave: return 0.50
        case .hungry: return 0.52
        case .sulky: return 0.50
        case .eggCrack: return 0.56
        case .buy: return 0.62
        case .equip: return 0.52
        case .sleepBubblePop: return 0.42
        }
    }
}

final class SoundManager {
    static let shared = SoundManager()

    var isEnabled: Bool = PetPreferences.shared.isSoundEnabled {
        didSet { PetPreferences.shared.isSoundEnabled = isEnabled }
    }
    /// Temporarily silences & stops all SFX while the Mac is asleep, locked, or screensaver is active
    var isSuspended: Bool = false {
        didSet {
            if isSuspended {
                stopAll()
            }
        }
    }

    func stopAll() {
        for sound in cachedSounds.values where sound.isPlaying {
            sound.stop()
        }
    }

    private var soundURLs: [AxoSoundEffect: URL] = [:]
    private var cachedSounds: [AxoSoundEffect: NSSound] = [:]
    private var lastPlayedAt: [AxoSoundEffect: TimeInterval] = [:]

    private init() {
        locateSoundFiles()
    }

    private func locateSoundFiles() {
        let baseDirs: [URL] = [
            Bundle.main.resourceURL?.appendingPathComponent("sfx"),
            URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent("assets/sfx"),
            Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("assets/sfx")
        ].compactMap { $0 }

        for effect in AxoSoundEffect.allCases {
            for dir in baseDirs {
                let candidate = dir.appendingPathComponent("\(effect.rawValue).wav")
                if FileManager.default.fileExists(atPath: candidate.path) {
                    soundURLs[effect] = candidate
                    break
                }
            }
        }
    }

    func play(_ effect: AxoSoundEffect) {
        guard isEnabled, !isSuspended else { return }
        let now = CACurrentMediaTime()
        if let last = lastPlayedAt[effect], now - last < effect.minCooldown {
            return
        }
        lastPlayedAt[effect] = now

        if let cached = cachedSounds[effect] {
            if cached.isPlaying {
                // Allow overlapping rapid pops by copying the already-loaded sound in memory
                if let copy = cached.copy() as? NSSound {
                    copy.volume = effect.defaultVolume
                    copy.play()
                }
            } else {
                cached.volume = effect.defaultVolume
                cached.play()
            }
            return
        }

        guard let url = soundURLs[effect],
              let sound = NSSound(contentsOf: url, byReference: true) else {
            return
        }
        sound.volume = effect.defaultVolume
        cachedSounds[effect] = sound
        sound.play()
    }
}
