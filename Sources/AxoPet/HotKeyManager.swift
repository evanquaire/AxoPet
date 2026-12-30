import Carbon.HIToolbox
import Foundation

enum AxoHotKeyAction: UInt32, CaseIterable, Identifiable {
    case togglePanel = 1
    case feedPet = 2
    case togglePomodoro = 3
    case toggleClickThrough = 4
    case toggleEdgeOnly = 5
    case toggleMinimalist = 6
    case togglePetVisibility = 7

    var id: UInt32 { rawValue }

    var title: String {
        switch self {
        case .togglePanel: return "Ouvrir / Fermer le panneau"
        case .feedPet: return "Nourrir l'axolotl (3 🐚)"
        case .togglePomodoro: return "Démarrer / Pause Focus"
        case .toggleClickThrough: return "Mode clic-traversant"
        case .toggleEdgeOnly: return "Rester sur les bords"
        case .toggleMinimalist: return "Mode minimaliste (Zen)"
        case .togglePetVisibility: return "Afficher / Cacher l'axolotl"
        }
    }

    var shortcutLabel: String {
        switch self {
        case .togglePanel: return "⌃⌥ A"
        case .feedPet: return "⌃⌥ F"
        case .togglePomodoro: return "⌃⌥ P"
        case .toggleClickThrough: return "⌃⌥ C"
        case .toggleEdgeOnly: return "⌃⌥ B"
        case .toggleMinimalist: return "⌃⌥ Z"
        case .togglePetVisibility: return "⌃⌥ H"
        }
    }

    var targetCharacter: Character {
        switch self {
        case .togglePanel: return "a"
        case .feedPet: return "f"
        case .togglePomodoro: return "p"
        case .toggleClickThrough: return "c"
        case .toggleEdgeOnly: return "b"
        case .toggleMinimalist: return "z"
        case .togglePetVisibility: return "h"
        }
    }

    /// Fallback ANSI key codes if keyboard layout table is unavailable
    var fallbackAnsiKeyCode: UInt32 {
        switch self {
        case .togglePanel: return UInt32(kVK_ANSI_A)
        case .feedPet: return UInt32(kVK_ANSI_F)
        case .togglePomodoro: return UInt32(kVK_ANSI_P)
        case .toggleClickThrough: return UInt32(kVK_ANSI_C)
        case .toggleEdgeOnly: return UInt32(kVK_ANSI_B)
        case .toggleMinimalist: return UInt32(kVK_ANSI_Z)
        case .togglePetVisibility: return UInt32(kVK_ANSI_H)
        }
    }
}

/// Zero-CPU, event-driven global macOS hotkeys via Carbon HIToolbox (`RegisterEventHotKey`).
/// - Requires ZERO Accessibility permissions.
/// - Dynamically resolves physical key codes for the active keyboard layout (AZERTY, QWERTY, QWERTZ, etc.)!
/// - Uses Control + Option + Shift (⌃⌥⇧) to avoid conflicts with macOS, Safari, Firefox, VS Code, Photoshop, Krita, etc.
final class HotKeyManager {
    static let shared = HotKeyManager()

    var onAction: ((AxoHotKeyAction) -> Void)?
    private(set) var registeredCount: Int = 0

    private var eventHandlerRef: EventHandlerRef?
    private var hotKeyRefs: [EventHotKeyRef] = []
    private let signature: OSType = 0x41584F50 // 'AXOP'
    private var isRegistered = false
    private var isObservingLayout = false

    private init() {}

    deinit {
        unregisterAll()
        if let handler = eventHandlerRef {
            RemoveEventHandler(handler)
            eventHandlerRef = nil
        }
    }

    func setEnabled(_ enabled: Bool) {
        if enabled {
            registerAll()
        } else {
            unregisterAll()
        }
    }

    /// Resolves the physical macOS virtual keyCode for a lowercase letter on the user's current keyboard layout
    /// (so 'A' and 'Z' work accurately on French AZERTY as well as US QWERTY!).
    static func resolveKeyCode(for target: Character, fallback: UInt32) -> UInt32 {
        guard let source = TISCopyCurrentKeyboardLayoutInputSource()?.takeRetainedValue(),
              let rawLayoutPtr = TISGetInputSourceProperty(source, kTISPropertyUnicodeKeyLayoutData) else {
            return fallback
        }
        let layoutData = Unmanaged<CFData>.fromOpaque(rawLayoutPtr).takeUnretainedValue()
        guard let bytePtr = CFDataGetBytePtr(layoutData) else { return fallback }
        let keyboardLayout = UnsafeRawPointer(bytePtr).assumingMemoryBound(to: UCKeyboardLayout.self)
        let kbdType = UInt32(LMGetKbdType())
        let wanted = String(target).lowercased()

        // Scan standard letter key codes (0..50 covers all ISO/ANSI letter keys)
        for code: UInt16 in 0...50 {
            var deadKeyState: UInt32 = 0
            var chars = [UniChar](repeating: 0, count: 4)
            var actualLength: Int = 0
            let status = UCKeyTranslate(
                keyboardLayout,
                code,
                UInt16(kUCKeyActionDisplay),
                0,
                kbdType,
                OptionBits(kUCKeyTranslateNoDeadKeysBit),
                &deadKeyState,
                chars.count,
                &actualLength,
                &chars
            )
            if status == noErr && actualLength == 1 {
                if let scalar = UnicodeScalar(chars[0]), String(Character(scalar)).lowercased() == wanted {
                    return UInt32(code)
                }
            }
        }
        return fallback
    }

    func registerAll() {
        guard !isRegistered else { return }

        if !isObservingLayout {
            isObservingLayout = true
            DistributedNotificationCenter.default().addObserver(
                self,
                selector: #selector(handleKeyboardLayoutChanged),
                name: NSNotification.Name(kTISNotifySelectedKeyboardInputSourceChanged as String),
                object: nil
            )
        }

        if eventHandlerRef == nil {
            var eventType = EventTypeSpec(
                eventClass: OSType(kEventClassKeyboard),
                eventKind: UInt32(kEventHotKeyPressed)
            )
            let userData = Unmanaged.passUnretained(self).toOpaque()
            InstallEventHandler(
                GetApplicationEventTarget(),
                { _, eventRef, userData -> OSStatus in
                    guard let eventRef = eventRef, let userData = userData else {
                        return OSStatus(eventNotHandledErr)
                    }
                    var hkID = EventHotKeyID()
                    let status = GetEventParameter(
                        eventRef,
                        EventParamName(kEventParamDirectObject),
                        EventParamType(typeEventHotKeyID),
                        nil,
                        MemoryLayout<EventHotKeyID>.size,
                        nil,
                        &hkID
                    )
                    let manager = Unmanaged<HotKeyManager>.fromOpaque(userData).takeUnretainedValue()
                    guard status == noErr,
                          hkID.signature == manager.signature,
                          let action = AxoHotKeyAction(rawValue: hkID.id) else {
                        return OSStatus(eventNotHandledErr)
                    }
                    DispatchQueue.main.async {
                        manager.onAction?(action)
                    }
                    return noErr
                },
                1,
                &eventType,
                userData,
                &eventHandlerRef
            )
        }

        let modifiers = UInt32(controlKey | optionKey)
        for action in AxoHotKeyAction.allCases {
            var ref: EventHotKeyRef?
            let resolvedCode = Self.resolveKeyCode(for: action.targetCharacter, fallback: action.fallbackAnsiKeyCode)
            let hkID = EventHotKeyID(signature: signature, id: action.rawValue)
            let status = RegisterEventHotKey(
                resolvedCode,
                modifiers,
                hkID,
                GetApplicationEventTarget(),
                0,
                &ref
            )
            if status == noErr, let ref = ref {
                hotKeyRefs.append(ref)
            }
        }
        registeredCount = hotKeyRefs.count
        isRegistered = true
    }

    func unregisterAll() {
        for ref in hotKeyRefs {
            UnregisterEventHotKey(ref)
        }
        hotKeyRefs.removeAll()
        registeredCount = 0
        isRegistered = false
    }

    @objc private func handleKeyboardLayoutChanged() {
        guard isRegistered else { return }
        unregisterAll()
        registerAll()
    }
}
