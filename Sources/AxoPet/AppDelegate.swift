import AppKit
import Foundation
import SwiftUI

final class PetControlPanel: NSPanel {
    var onEscapePressed: (() -> Void)?

    init(contentViewController: NSViewController, size: NSSize = NSSize(width: 294, height: 320)) {
        super.init(
            contentRect: NSRect(origin: .zero, size: size),
            styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        self.contentViewController = contentViewController
        isOpaque = false
        backgroundColor = .clear
        hasShadow = true
        level = .floating
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        isMovableByWindowBackground = true
        hidesOnDeactivate = false
        isReleasedWhenClosed = false
    }

    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { false }

    override func cancelOperation(_ sender: Any?) {
        onEscapePressed?()
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate, PetViewInteractionDelegate {
    private var statusItem: NSStatusItem!
    private var controlPanel: PetControlPanel!
    private var laboPanel: PetControlPanel!
    private var shortcutsPanel: PetControlPanel!
    private var hasPositionedPanel = false
    private var hasPositionedLabo = false
    private var hasPositionedShortcuts = false
    private let uiModel = PetUIModel()
    private var overlayWindows: [PetOverlayWindow] = []
    private var canvasViews: [PetCanvasView] = []
    private var simulation: PetSimulation!
    private var timer: Timer?
    private var currentLoopInterval: TimeInterval = 1.0 / 60.0
    private var productivityTimer: Timer?
    private var lastTickTime: CFTimeInterval = CACurrentMediaTime()
    private var lastStatusBarTitle: String = ""
    private var lastRenderSignature: PetSimulation.RenderSignature?
    private var lastMousePoint: CGPoint = .zero

    private var isPetVisible: Bool = true
    private var isSystemSleeping: Bool = false
    private var isDisplayAsleep: Bool = false
    private var isScreenLocked: Bool = false
    private var isScreensaverActive: Bool = false
    private var isSessionInactive: Bool = false
    private var isAppPausedBySystem: Bool {
        isSystemSleeping || isDisplayAsleep || isScreenLocked || isScreensaverActive || isSessionInactive
    }
    private var wasPausedBySystem: Bool = false
    private var isClickThrough: Bool = PetPreferences.shared.isClickThrough {
        didSet { PetPreferences.shared.isClickThrough = isClickThrough }
    }
    private var hotKeysEnabled: Bool = PetPreferences.shared.areHotKeysEnabled {
        didSet {
            PetPreferences.shared.areHotKeysEnabled = hotKeysEnabled
            HotKeyManager.shared.setEnabled(hotKeysEnabled)
        }
    }
    private var uiScale: UIScalePreset = PetPreferences.shared.uiScale {
        didSet { PetPreferences.shared.uiScale = uiScale }
    }

    // V2 Productivity state
    private var pomodoroPreset: PomodoroPreset = PetPreferences.shared.pomodoroPreset {
        didSet { PetPreferences.shared.pomodoroPreset = pomodoroPreset }
    }
    private var pomodoroCustomMinutes: Int = PetPreferences.shared.pomodoroCustomMinutes {
        didSet { PetPreferences.shared.pomodoroCustomMinutes = pomodoroCustomMinutes }
    }
    private var pomodoroPhase: PomodoroPhase = .idle
    private var pomodoroRunning: Bool = false
    private var pomodoroRemainingSeconds: Int = PetPreferences.shared.pomodoroCustomMinutes * 60

    private var hydrationEnabled: Bool = PetPreferences.shared.isHydrationEnabled {
        didSet { PetPreferences.shared.isHydrationEnabled = hydrationEnabled }
    }
    private var hydrationInterval: HydrationInterval = PetPreferences.shared.hydrationInterval {
        didSet { PetPreferences.shared.hydrationInterval = hydrationInterval }
    }
    private var secondsSinceHydration: TimeInterval = 0

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)

        let visibleFrames = NSScreen.screens.map(\.visibleFrame)
        simulation = PetSimulation(screenBounds: visibleFrames)
        simulation.onStatsChanged = { [weak self] in
            self?.syncUIModel()
        }

        rebuildOverlayWindows()

        setupPopoverAndUIModel()
        setupStatusBar()
        setupHotKeys()
        observeScreenChanges()
        observeFrontmostAppChanges()
        observeSystemSleepAndWake()
        startLoop()
        startProductivityTimer()
    }

    private func observeSystemSleepAndWake() {
        let nc = NSWorkspace.shared.notificationCenter
        nc.addObserver(self, selector: #selector(handleMachineWillSleep), name: NSWorkspace.willSleepNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleMachineDidWake), name: NSWorkspace.didWakeNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleScreensDidSleep), name: NSWorkspace.screensDidSleepNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleScreensDidWake), name: NSWorkspace.screensDidWakeNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleSessionResign), name: NSWorkspace.sessionDidResignActiveNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleSessionBecomeActive), name: NSWorkspace.sessionDidBecomeActiveNotification, object: nil)
        nc.addObserver(self, selector: #selector(handleMachineWillSleep), name: NSWorkspace.willPowerOffNotification, object: nil)

        // True macOS Lock Screen & Screensaver notifications (DistributedNotificationCenter!)
        let dnc = DistributedNotificationCenter.default()
        dnc.addObserver(self, selector: #selector(handleScreenLocked), name: NSNotification.Name("com.apple.screenIsLocked"), object: nil)
        dnc.addObserver(self, selector: #selector(handleScreenUnlocked), name: NSNotification.Name("com.apple.screenIsUnlocked"), object: nil)
        dnc.addObserver(self, selector: #selector(handleScreensaverStart), name: NSNotification.Name("com.apple.screensaver.didstart"), object: nil)
        dnc.addObserver(self, selector: #selector(handleScreensaverStop), name: NSNotification.Name("com.apple.screensaver.didstop"), object: nil)

        // Check initial lock state in case launched while locked
        if Self.isCGSessionLocked() {
            isScreenLocked = true
            refreshSystemPauseState()
        }
    }

    private static func isCGSessionLocked() -> Bool {
        guard let dict = CGSessionCopyCurrentDictionary() as? [String: Any] else { return false }
        if let locked = dict["CGSSessionScreenIsLocked"] as? Bool, locked {
            return true
        }
        if let onConsole = dict["kCGSessionOnConsoleKey"] as? Bool, !onConsole {
            return true
        }
        return false
    }

    @objc private func handleMachineWillSleep() {
        isSystemSleeping = true
        refreshSystemPauseState()
    }

    @objc private func handleMachineDidWake() {
        isSystemSleeping = false
        // Re-check lock screen state: waking onto the Lock Screen MUST stay paused until unlocked!
        isScreenLocked = Self.isCGSessionLocked()
        refreshSystemPauseState()
    }

    @objc private func handleScreensDidSleep() {
        isDisplayAsleep = true
        refreshSystemPauseState()
    }

    @objc private func handleScreensDidWake() {
        isDisplayAsleep = false
        // If screen woke up on the Lock Screen (e.g. moving mouse while locked), stay completely paused!
        if Self.isCGSessionLocked() {
            isScreenLocked = true
        }
        refreshSystemPauseState()
    }

    @objc private func handleSessionResign() {
        isSessionInactive = true
        refreshSystemPauseState()
    }

    @objc private func handleSessionBecomeActive() {
        isSessionInactive = false
        isScreenLocked = Self.isCGSessionLocked()
        refreshSystemPauseState()
    }

    @objc private func handleScreenLocked() {
        isScreenLocked = true
        refreshSystemPauseState()
    }

    @objc private func handleScreenUnlocked() {
        isScreenLocked = false
        isDisplayAsleep = false
        isSystemSleeping = false
        isScreensaverActive = false
        refreshSystemPauseState()
    }

    @objc private func handleScreensaverStart() {
        isScreensaverActive = true
        refreshSystemPauseState()
    }

    @objc private func handleScreensaverStop() {
        isScreensaverActive = false
        isScreenLocked = Self.isCGSessionLocked()
        refreshSystemPauseState()
    }

    private func refreshSystemPauseState() {
        let shouldPause = isAppPausedBySystem
        guard shouldPause != wasPausedBySystem else { return }
        wasPausedBySystem = shouldPause

        if shouldPause {
            SoundManager.shared.isSuspended = true
            HotKeyManager.shared.setEnabled(false)
            stopLoop()
            productivityTimer?.invalidate()
            productivityTimer = nil
            simulation?.saveStateNow()
        } else {
            SoundManager.shared.isSuspended = false
            HotKeyManager.shared.setEnabled(hotKeysEnabled)
            lastTickTime = CACurrentMediaTime()
            if isPetVisible {
                startLoop(interval: currentLoopInterval)
            }
            updateProductivityTimerState()
        }
    }

    private func setupHotKeys() {
        HotKeyManager.shared.onAction = { [weak self] action in
            guard let self = self else { return }
            switch action {
            case .togglePanel:
                self.togglePopover()
            case .feedPet:
                self.feedPet()
            case .togglePomodoro:
                self.togglePomodoro()
            case .toggleClickThrough:
                self.toggleClickThrough()
            case .toggleEdgeOnly:
                self.simulation.isEdgeOnlyMode.toggle()
                self.syncUIModel()
            case .toggleMinimalist:
                self.toggleMinimalistFromMenu()
            case .togglePetVisibility:
                self.toggleVisibility()
            }
        }
        HotKeyManager.shared.setEnabled(hotKeysEnabled)
    }

    private func observeFrontmostAppChanges() {
        if let front = NSWorkspace.shared.frontmostApplication {
            simulation.updateFrontmostApp(bundleIdentifier: front.bundleIdentifier, appName: front.localizedName)
        }
        NSWorkspace.shared.notificationCenter.addObserver(
            self,
            selector: #selector(handleFrontmostAppChanged(_:)),
            name: NSWorkspace.didActivateApplicationNotification,
            object: nil
        )
    }

    @objc private func handleFrontmostAppChanged(_ notification: Notification) {
        let app = (notification.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication)
            ?? NSWorkspace.shared.frontmostApplication
        simulation?.updateFrontmostApp(bundleIdentifier: app?.bundleIdentifier, appName: app?.localizedName)
    }

    private func rebuildOverlayWindows() {
        for win in overlayWindows {
            win.orderOut(nil)
            win.close()
        }
        overlayWindows.removeAll()
        canvasViews.removeAll()

        let screens = NSScreen.screens
        simulation.screenBounds = screens.map(\.visibleFrame)

        for screen in screens {
            let win = PetOverlayWindow(screen: screen)
            let canvas = PetCanvasView(
                frame: NSRect(origin: .zero, size: screen.frame.size),
                screenOrigin: screen.frame.origin,
                simulation: simulation
            )
            canvas.interactionDelegate = self
            win.contentView = canvas
            if isPetVisible {
                win.orderFrontRegardless()
            }
            overlayWindows.append(win)
            canvasViews.append(canvas)
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        HotKeyManager.shared.unregisterAll()
        simulation?.saveStateNow()
        timer?.invalidate()
        productivityTimer?.invalidate()
    }

    // MARK: - Discreet Draggable Control Panel

    private func setupPopoverAndUIModel() {
        uiModel.onFeed = { [weak self] in self?.feedPet() }
        uiModel.onLaunchPearl = { [weak self] in self?.launchPearl() }
        uiModel.onBubbleRain = { [weak self] in self?.makeBubbleRain() }
        uiModel.onToggleFollow = { [weak self] in self?.toggleFollowCursor() }
        uiModel.onToggleSleep = { [weak self] in self?.toggleSleep() }
        uiModel.onToggleClickThrough = { [weak self] in self?.toggleClickThrough() }
        uiModel.onToggleVisibility = { [weak self] in self?.toggleVisibility() }
        uiModel.onSelectSize = { [weak self] size in
            self?.simulation.petSize = size
            self?.syncUIModel()
        }
        uiModel.onSelectPomodoroPreset = { [weak self] preset in
            self?.selectPomodoroPreset(preset)
        }
        uiModel.onSetCustomFocusMinutes = { [weak self] mins in
            self?.setCustomFocusMinutes(mins)
        }
        uiModel.onTogglePomodoro = { [weak self] in self?.togglePomodoro() }
        uiModel.onStartBreak = { [weak self] in self?.startBreakMode() }
        uiModel.onResetPomodoro = { [weak self] in self?.resetPomodoro() }
        uiModel.onToggleHydration = { [weak self] in
            self?.hydrationEnabled.toggle()
            self?.secondsSinceHydration = 0
            self?.syncUIModel()
        }
        uiModel.onSelectHydrationInterval = { [weak self] interval in
            self?.hydrationInterval = interval
            self?.secondsSinceHydration = 0
            self?.syncUIModel()
        }
        uiModel.onTestHydration = { [weak self] in
            self?.ensureVisible()
            self?.simulation.triggerHydrationReminder()
            SoundManager.shared.play(.water)
        }
        uiModel.onClosePopover = { [weak self] in self?.closePopover() }
        uiModel.onQuit = { [weak self] in self?.quitApp() }

        // Hidden Animation Test Lab callbacks
        uiModel.onTestSwim = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.testResetNormal()
            self?.syncUIModel()
        }
        uiModel.onTestIdle = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.state = .floating
            self?.simulation.velocity = .zero
            self?.syncUIModel()
        }
        uiModel.onTestTurn = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerTurn()
        }
        uiModel.onTestTransition = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerTransition()
        }
        uiModel.onTestPetted = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerPetted()
            self?.syncUIModel()
        }
        uiModel.onTestSpin = { [weak self] in
            self?.ensureVisible()
            self?.simulation.triggerHappySpin()
            self?.syncUIModel()
        }
        uiModel.onTestEat = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerEat()
        }
        uiModel.onTestSleep = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            if self?.simulation.state != .sleeping {
                self?.simulation.toggleSleep()
            }
            self?.syncUIModel()
        }
        uiModel.onTestDragged = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerDraggedPreview()
            self?.syncUIModel()
        }
        uiModel.onTestFocusRead = { [weak self] in
            self?.ensureVisible()
            self?.pomodoroPhase = .focus
            self?.pomodoroRunning = true
            self?.syncUIModel()
        }
        uiModel.onTestPageTurn = { [weak self] in
            self?.ensureVisible()
            if self?.simulation.state != .focusReading {
                self?.pomodoroPhase = .focus
                self?.pomodoroRunning = true
                self?.simulation.isFocusModeActive = true
                self?.simulation.state = .focusReading
            }
            self?.simulation.testTriggerPageTurn()
            self?.syncUIModel()
        }
        uiModel.onTestBreakMug = { [weak self] in
            self?.ensureVisible()
            self?.pomodoroPhase = .onBreak
            self?.pomodoroRunning = true
            self?.syncUIModel()
        }
        uiModel.onTestWave = { [weak self] in
            self?.ensureVisible()
            self?.simulation.testTriggerWave()
            self?.syncUIModel()
        }
        uiModel.onTestScreenHop = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            _ = self?.simulation.triggerPlayfulScreenHop()
            self?.syncUIModel()
        }
        uiModel.onTestResetNormal = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.testResetNormal()
            self?.syncUIModel()
        }
        uiModel.onToggleCareSystem = { [weak self] in
            guard let self = self else { return }
            self.simulation.isCareSystemEnabled.toggle()
            if self.simulation.isCareSystemEnabled {
                self.simulation.isMinimalistMode = false
            }
            self.simulation.saveStateNow()
            self.syncUIModel()
        }
        uiModel.onToggleAging = { [weak self] in
            guard let self = self else { return }
            let next = !self.simulation.isAgingEnabled
            if next {
                self.simulation.isMinimalistMode = false
            }
            self.simulation.setAgingEnabled(next)
            self.syncUIModel()
        }
        uiModel.onToggleSpeechBubbles = { [weak self] in
            self?.simulation.areSpeechBubblesEnabled.toggle()
            self?.syncUIModel()
        }
        uiModel.onSelectSpeechBubbleSize = { [weak self] size in
            self?.simulation.speechBubbleSize = size
            self?.simulation.speechBanner = PetSpeechBanner(text: "💬 Taille \(size.rawValue) !", isHydrationReminder: false, remainingTime: 2.0)
            self?.syncUIModel()
        }
        uiModel.onToggleEdgeOnly = { [weak self] in
            self?.simulation.isEdgeOnlyMode.toggle()
            self?.syncUIModel()
        }
        uiModel.onToggleMinimalist = { [weak self] in
            guard let self = self else { return }
            self.simulation.setMinimalistMode(!self.simulation.isMinimalistMode)
            self.syncUIModel()
        }
        uiModel.onTogglePowerSaver = { [weak self] in
            guard let self = self else { return }
            self.simulation.isPowerSaverMode.toggle()
            self.syncUIModel()
        }
        uiModel.onToggleHotKeys = { [weak self] in
            guard let self = self else { return }
            self.hotKeysEnabled.toggle()
            self.syncUIModel()
        }
        uiModel.onToggleShortcutsPanel = { [weak self] in
            self?.toggleShortcutsPanel()
        }
        uiModel.onCloseShortcutsPanel = { [weak self] in
            self?.closeShortcutsPanel()
        }
        uiModel.onSelectUIScale = { [weak self] preset in
            self?.applyUIScale(preset)
        }
        uiModel.onToggleSound = { [weak self] in
            SoundManager.shared.isEnabled.toggle()
            if SoundManager.shared.isEnabled {
                SoundManager.shared.play(.bubblePop)
            }
            self?.syncUIModel()
        }
        uiModel.onEquipMorph = { [weak self] morph in
            self?.ensureVisible()
            self?.simulation.equipMorph(morph)
            self?.syncUIModel()
        }
        uiModel.onTestRollMorph = { [weak self] rarity in
            self?.ensureVisible()
            self?.simulation.testRollMorph(forcedRarity: rarity)
            self?.syncUIModel()
        }
        uiModel.onResetAllProgress = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.resetAllProgressToZero()
            self?.uiModel.petNameInput = self?.simulation.petName ?? "AxoPet"
            self?.syncUIModel()
        }
        // V5 Shop & Economy callbacks
        uiModel.onBuyCosmetic = { [weak self] cosmetic in
            self?.ensureVisible()
            _ = self?.simulation.buyCosmetic(cosmetic)
            self?.syncUIModel()
        }
        uiModel.onToggleEquipCosmetic = { [weak self] cosmetic in
            self?.ensureVisible()
            self?.simulation.toggleEquipCosmetic(cosmetic)
            self?.syncUIModel()
        }
        uiModel.onUnequipAllCosmetics = { [weak self] in
            self?.simulation.unequipAllCosmetics()
            self?.syncUIModel()
        }
        uiModel.onLabAddShells = { [weak self] amount in
            self?.ensureVisible()
            self?.simulation.labAddShells(amount)
            self?.syncUIModel()
        }
        // V6 Contextual PC Activity callbacks
        uiModel.onToggleActivityReactions = { [weak self] in
            guard let self = self else { return }
            self.simulation.isActivityReactionsEnabled.toggle()
            if self.simulation.isActivityReactionsEnabled {
                self.simulation.isMinimalistMode = false
            }
            self.simulation.saveStateNow()
            self.syncUIModel()
        }
        uiModel.onTestActivityReaction = { [weak self] kind in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.triggerActivityReaction(kind, duration: 16.0, showSpeech: true)
            self?.syncUIModel()
        }
        uiModel.onRenamePet = { [weak self] newName in
            guard let self = self else { return }
            self.simulation.renamePet(newName)
            self.uiModel.petNameInput = self.simulation.petName
            self.statusItem.button?.toolTip = "\(self.simulation.petName) — Cliquer pour afficher/cacher le panneau"
            self.syncUIModel()
        }
        uiModel.onToggleLaboPanel = { [weak self] in
            self?.toggleLaboPanel()
        }
        uiModel.onCloseLaboPanel = { [weak self] in
            self?.closeLaboPanel()
        }
        uiModel.onTestMood = { [weak self] mood in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.testSetMood(mood)
            self?.syncUIModel()
        }
        uiModel.onTestLifeStage = { [weak self] stage in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.testSetLifeStage(stage)
            self?.syncUIModel()
        }
        uiModel.onTestHatch = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.testTriggerHatch()
            self?.syncUIModel()
        }
        uiModel.onTestLagoon = { [weak self] in
            self?.ensureVisible()
            self?.resetPomodoro()
            self?.simulation.isAgingEnabled = true
            self?.simulation.lifeStage = .elder
            self?.simulation.triggerStarryLagoonRetirement()
            self?.syncUIModel()
        }
        let s = uiScale.factor
        let hosting = NSHostingController(rootView: PetControlView(model: uiModel))
        let panel = PetControlPanel(contentViewController: hosting, size: NSSize(width: round(294 * s), height: round(516 * s)))
        panel.onEscapePressed = { [weak self] in self?.closePopover() }
        controlPanel = panel

        let laboHosting = NSHostingController(rootView: LaboPanelView(model: uiModel))
        let labo = PetControlPanel(contentViewController: laboHosting, size: NSSize(width: round(286 * s), height: round(552 * s)))
        labo.onEscapePressed = { [weak self] in self?.closeLaboPanel() }
        laboPanel = labo

        let shortcutsHosting = NSHostingController(rootView: ShortcutsPanelView(model: uiModel))
        let shortcuts = PetControlPanel(contentViewController: shortcutsHosting, size: NSSize(width: round(280 * s), height: round(326 * s)))
        shortcuts.onEscapePressed = { [weak self] in self?.closeShortcutsPanel() }
        shortcutsPanel = shortcuts

        syncUIModel(force: true)
    }

    private func applyUIScale(_ preset: UIScalePreset) {
        uiScale = preset
        uiModel.uiScale = preset
        let s = preset.factor
        resizePanelKeepingTop(controlPanel, newSize: NSSize(width: round(294 * s), height: round(516 * s)))
        resizePanelKeepingTop(laboPanel, newSize: NSSize(width: round(286 * s), height: round(552 * s)))
        resizePanelKeepingTop(shortcutsPanel, newSize: NSSize(width: round(280 * s), height: round(326 * s)))
        syncUIModel(force: true)
    }

    private func resizePanelKeepingTop(_ panel: PetControlPanel, newSize: NSSize) {
        let oldFrame = panel.frame
        var nextOrigin = NSPoint(x: oldFrame.minX, y: oldFrame.maxY - newSize.height)
        if let screen = panel.screen ?? NSScreen.main {
            let vis = screen.visibleFrame
            nextOrigin.x = max(vis.minX + 10, min(vis.maxX - newSize.width - 10, nextOrigin.x))
            nextOrigin.y = max(vis.minY + 10, min(vis.maxY - newSize.height - 10, nextOrigin.y))
        }
        panel.setFrame(NSRect(origin: nextOrigin, size: newSize), display: true, animate: false)
    }

    private func toggleShortcutsPanel() {
        if shortcutsPanel.isVisible {
            closeShortcutsPanel()
        } else {
            openShortcutsPanel()
        }
    }

    private func openShortcutsPanel() {
        syncUIModel(force: true)
        if !hasPositionedShortcuts {
            let mainFrame = controlPanel.frame
            let scSize = shortcutsPanel.frame.size
            // Place on the opposite side of Labo if Labo is open, so the two floating panels never overlap!
            let preferRight = laboPanel.isVisible && laboPanel.frame.minX < mainFrame.minX
            let targetX = preferRight ? (mainFrame.maxX + 10) : (mainFrame.minX - scSize.width - 10)
            let targetY = mainFrame.maxY - scSize.height
            if let screen = controlPanel.screen ?? NSScreen.main {
                let vis = screen.visibleFrame
                let fallbackX = preferRight ? (mainFrame.minX - scSize.width - 10) : (mainFrame.maxX + 10)
                let chosenX = (targetX >= vis.minX + 10 && targetX + scSize.width <= vis.maxX - 10) ? targetX : fallbackX
                let x = max(vis.minX + 10, min(vis.maxX - scSize.width - 10, chosenX))
                let y = max(vis.minY + 12, min(vis.maxY - scSize.height - 12, targetY))
                shortcutsPanel.setFrameOrigin(NSPoint(x: x, y: y))
            }
            hasPositionedShortcuts = true
        }
        uiModel.showShortcutsPanel = true
        shortcutsPanel.orderFrontRegardless()
        shortcutsPanel.makeKey()
    }

    private func closeShortcutsPanel() {
        uiModel.showShortcutsPanel = false
        shortcutsPanel.orderOut(nil)
    }

    private func toggleLaboPanel() {
        if laboPanel.isVisible {
            closeLaboPanel()
        } else {
            openLaboPanel()
        }
    }

    private func openLaboPanel() {
        syncUIModel(force: true)
        if !hasPositionedLabo {
            let mainFrame = controlPanel.frame
            let laboSize = laboPanel.frame.size
            let targetX = mainFrame.minX - laboSize.width - 10
            let targetY = mainFrame.maxY - laboSize.height
            if let screen = controlPanel.screen ?? NSScreen.main {
                let vis = screen.visibleFrame
                let x = targetX >= vis.minX + 10 ? targetX : min(vis.maxX - laboSize.width - 10, mainFrame.maxX + 10)
                let y = max(vis.minY + 12, min(vis.maxY - laboSize.height - 12, targetY))
                laboPanel.setFrameOrigin(NSPoint(x: x, y: y))
            }
            hasPositionedLabo = true
        }
        uiModel.showTestLab = true
        laboPanel.orderFrontRegardless()
        laboPanel.makeKey()
    }

    private func closeLaboPanel() {
        uiModel.showTestLab = false
        laboPanel.orderOut(nil)
    }

    private func setupStatusBar() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.image = PixelArtLibrary.shared.menuBarIcon()
            button.imagePosition = .imageLeading
            button.toolTip = "AxoPet — Cliquer pour afficher/cacher le panneau"
            button.target = self
            button.action = #selector(togglePopover)
        }
        updateStatusBarTitle()
    }

    private func updateStatusBarTitle() {
        guard let button = statusItem?.button else { return }
        let newTitle: String
        if pomodoroPhase != .idle {
            let mins = pomodoroRemainingSeconds / 60
            let secs = pomodoroRemainingSeconds % 60
            let prefix = pomodoroPhase == .onBreak ? "☕ " : " "
            newTitle = String(format: "%@%02d:%02d", prefix, mins, secs)
        } else {
            newTitle = ""
        }
        guard newTitle != lastStatusBarTitle else { return }
        lastStatusBarTitle = newTitle
        button.title = newTitle
        if !newTitle.isEmpty {
            button.font = NSFont.monospacedDigitSystemFont(ofSize: 12, weight: .medium)
        }
    }

    @objc private func togglePopover() {
        if controlPanel.isVisible {
            closePopover()
        } else {
            openPopover()
        }
    }

    @objc private func openPopover() {
        syncUIModel(force: true)
        if !hasPositionedPanel {
            positionPanelNearStatusItem()
            hasPositionedPanel = true
        }
        controlPanel.orderFrontRegardless()
        controlPanel.makeKey()
    }

    private func positionPanelNearStatusItem() {
        let panelSize = controlPanel.frame.size
        if let button = statusItem.button, let btnWindow = button.window {
            let btnFrame = btnWindow.frame
            let x = btnFrame.midX - panelSize.width * 0.5
            let y = btnFrame.minY - panelSize.height - 8
            if let screen = btnWindow.screen ?? NSScreen.main {
                let vis = screen.visibleFrame
                let clampedX = max(vis.minX + 12, min(vis.maxX - panelSize.width - 12, x))
                let clampedY = max(vis.minY + 12, min(vis.maxY - panelSize.height - 12, y))
                controlPanel.setFrameOrigin(NSPoint(x: clampedX, y: clampedY))
                return
            }
        }
        if let screen = NSScreen.main {
            let vis = screen.visibleFrame
            controlPanel.setFrameOrigin(NSPoint(
                x: vis.maxX - panelSize.width - 20,
                y: vis.maxY - panelSize.height - 20
            ))
        }
    }

    private func closePopover() {
        controlPanel.orderOut(nil)
    }

    private func syncUIModel(force: Bool = false) {
        simulation.isFocusModeActive = (pomodoroPhase == .focus && pomodoroRunning)
        simulation.isBreakModeActive = (pomodoroPhase == .onBreak && pomodoroRunning)
        updateStatusBarTitle()
        updateProductivityTimerState()

        // Avoid waking SwiftUI layout engine when all control panels are hidden!
        guard force || controlPanel.isVisible || laboPanel.isVisible || shortcutsPanel.isVisible else { return }

        uiModel.isVisible = isPetVisible
        uiModel.isClickThrough = isClickThrough
        uiModel.isFollowCursor = simulation.isFollowCursor
        uiModel.isSleeping = (simulation.state == .sleeping)
        uiModel.petSize = simulation.petSize
        uiModel.totalBubblesPopped = simulation.totalBubblesPopped
        uiModel.bestBubbleCombo = simulation.bestBubbleCombo

        uiModel.pomodoroPreset = pomodoroPreset
        uiModel.pomodoroCustomMinutes = pomodoroCustomMinutes
        uiModel.pomodoroPhase = pomodoroPhase
        uiModel.pomodoroRunning = pomodoroRunning
        uiModel.pomodoroRemainingSeconds = pomodoroRemainingSeconds
        uiModel.hydrationEnabled = hydrationEnabled
        uiModel.hydrationInterval = hydrationInterval
        uiModel.screenCount = simulation.screenBounds.count
        uiModel.careSystemEnabled = simulation.isCareSystemEnabled
        uiModel.agingEnabled = simulation.isAgingEnabled
        uiModel.personalityBadge = simulation.personality.badge
        uiModel.moodLabel = simulation.currentMood.rawValue
        uiModel.lifeStageLabel = simulation.lifeStage.label
        uiModel.generation = simulation.generation
        uiModel.hunger = simulation.hunger
        uiModel.happiness = simulation.happiness
        uiModel.speechBubblesEnabled = simulation.areSpeechBubblesEnabled
        uiModel.speechBubbleSize = simulation.speechBubbleSize
        uiModel.edgeOnlyMode = simulation.isEdgeOnlyMode
        uiModel.minimalistMode = simulation.isMinimalistMode
        uiModel.powerSaverMode = simulation.isPowerSaverMode
        uiModel.hotKeysEnabled = hotKeysEnabled
        uiModel.uiScale = uiScale
        uiModel.currentMorph = simulation.morph
        uiModel.discoveredMorphs = PetPreferences.shared.discoveredMorphs
        uiModel.soundEnabled = SoundManager.shared.isEnabled
        uiModel.shells = simulation.shells
        uiModel.ownedCosmetics = simulation.ownedCosmetics
        uiModel.equippedCosmetics = simulation.equippedCosmetics
        uiModel.activityReactionsEnabled = simulation.isActivityReactionsEnabled
        uiModel.petName = simulation.petName

        if !isPetVisible {
            uiModel.statusText = "Caché"
        } else if simulation.isMinimalistMode {
            uiModel.statusText = "Mode minimaliste 🍃"
        } else if pomodoroPhase == .focus && pomodoroRunning {
            uiModel.statusText = simulation.state == .focusReading ? "Lit dans son coin 📖" : "Va lire dans son coin…"
        } else if pomodoroPhase == .onBreak && pomodoroRunning {
            uiModel.statusText = "En pause détente ☕"
        } else {
            switch simulation.state {
            case .swimming:
                uiModel.statusText = simulation.isFollowCursor ? "Suit ton curseur" : "En train de nager"
            case .floating:
                uiModel.statusText = "Flotte tranquillement"
            case .sleeping:
                uiModel.statusText = "Fait une sieste zZz"
            case .petted, .happySpin:
                uiModel.statusText = "Tout content !"
            case .dragged:
                uiModel.statusText = "Dans les airs !"
            case .chasingFood:
                uiModel.statusText = "Miam, une crevette !"
            case .activityReaction(let kind):
                uiModel.statusText = kind.statusText
            case .chasingToy:
                uiModel.statusText = "Joue avec la perle !"
            case .focusReading:
                uiModel.statusText = "Lit dans son coin 📖"
            case .breakRelax:
                uiModel.statusText = "En pause détente ☕"
            case .egg:
                uiModel.statusText = "Un œuf qui frétille 🥚"
            case .ascendingToLagoon:
                uiModel.statusText = "Vers le Lagon Étoilé ✨"
            }
        }
    }

    // MARK: - Pomodoro & Hydration Productivity Timer (1 Hz)

    private func startProductivityTimer() {
        updateProductivityTimerState()
    }

    /// Only runs the 1 Hz productivity timer when Pomodoro or Hydration is actually active (0 wakeups when idle, locked, or asleep!)
    private func updateProductivityTimerState() {
        let needsTimer = !isAppPausedBySystem && (pomodoroRunning || (hydrationEnabled && !simulation.isMinimalistMode))
        if needsTimer && productivityTimer == nil {
            let t = Timer(timeInterval: 1.0, repeats: true) { [weak self] _ in
                self?.tickProductivity()
            }
            t.tolerance = 0.25
            RunLoop.main.add(t, forMode: .common)
            productivityTimer = t
        } else if !needsTimer && productivityTimer != nil {
            productivityTimer?.invalidate()
            productivityTimer = nil
        }
    }

    private func tickProductivity() {
        // Belt-and-suspenders guard: if macOS locked the screen before notification arrived, pause immediately!
        if isAppPausedBySystem || Self.isCGSessionLocked() {
            if !isScreenLocked && Self.isCGSessionLocked() {
                isScreenLocked = true
                refreshSystemPauseState()
            }
            return
        }
        // 1. Pomodoro countdown
        if pomodoroRunning {
            if pomodoroRemainingSeconds > 0 {
                pomodoroRemainingSeconds -= 1
            } else {
                if pomodoroPhase == .focus {
                    // Focus session finished -> celebrate & start break!
                    pomodoroPhase = .onBreak
                    pomodoroRemainingSeconds = max(1, pomodoroCustomMinutes / 5) * 60
                    ensureVisible()
                    simulation.triggerPomodoroCelebration(message: "🎉 Pause ! Bravo !")
                    playSubtleSound("Glass")
                } else {
                    // Break finished -> ready for next focus!
                    pomodoroPhase = .idle
                    pomodoroRunning = false
                    pomodoroRemainingSeconds = pomodoroCustomMinutes * 60
                    ensureVisible()
                    simulation.triggerPomodoroCelebration(message: "✨ Prêt pour un Focus ?")
                    playSubtleSound("Purr")
                }
            }
            syncUIModel()
        }

        // 2. Hydration reminder (paused in Minimalist / Zen mode for zero distraction)
        if hydrationEnabled && !simulation.isMinimalistMode {
            secondsSinceHydration += 1
            if secondsSinceHydration >= hydrationInterval.seconds {
                secondsSinceHydration = 0
                if isPetVisible {
                    simulation.triggerHydrationReminder()
                    SoundManager.shared.play(.water)
                }
            }
        }
    }

    private func selectPomodoroPreset(_ preset: PomodoroPreset) {
        pomodoroPreset = preset
        setCustomFocusMinutes(preset.rawValue)
    }

    private func setCustomFocusMinutes(_ rawMinutes: Int) {
        let clamped = max(1, min(180, rawMinutes))
        pomodoroCustomMinutes = clamped
        uiModel.pomodoroCustomInput = "\(clamped)"
        if !pomodoroRunning {
            pomodoroPhase = .idle
            pomodoroRemainingSeconds = clamped * 60
        }
        syncUIModel()
    }

    private func togglePomodoro() {
        ensureVisible()
        if pomodoroRunning {
            pomodoroRunning = false
        } else {
            if pomodoroPhase == .idle || pomodoroPhase == .onBreak {
                pomodoroPhase = .focus
                pomodoroRemainingSeconds = pomodoroCustomMinutes * 60
                if simulation.state == .sleeping {
                    simulation.wakeUp()
                }
            }
            pomodoroRunning = true
        }
        syncUIModel()
    }

    private func startBreakMode() {
        ensureVisible()
        if pomodoroPhase == .onBreak && pomodoroRunning {
            // Clicking ☕ while already in break ends break and returns to normal
            resetPomodoro()
            return
        }
        pomodoroPhase = .onBreak
        pomodoroRemainingSeconds = max(1, pomodoroCustomMinutes / 5) * 60
        pomodoroRunning = true
        if simulation.state == .sleeping {
            simulation.wakeUp()
        }
        simulation.triggerPomodoroCelebration(message: "☕ Pause détente !")
        playSubtleSound("Glass")
        syncUIModel()
    }

    private func resetPomodoro() {
        pomodoroRunning = false
        pomodoroPhase = .idle
        pomodoroRemainingSeconds = pomodoroCustomMinutes * 60
        syncUIModel()
    }

    private func playSubtleSound(_ name: String) {
        if SoundManager.shared.isEnabled {
            SoundManager.shared.play(.chime)
        }
    }

    // MARK: - Right-Click Context Menu on Axolotl

    func buildContextMenu() -> NSMenu {
        let menu = NSMenu()

        let headerInfo = NSMenuItem(title: "\(simulation.petName) · \(simulation.morph.rawValue) · 🐚 \(simulation.shells)", action: nil, keyEquivalent: "")
        headerInfo.isEnabled = false
        menu.addItem(headerInfo)

        let panelItem = NSMenuItem(title: "Ouvrir le panneau AxoPet", action: #selector(openPopover), keyEquivalent: "")
        panelItem.target = self
        menu.addItem(panelItem)

        menu.addItem(.separator())

        let feedItem = NSMenuItem(title: "Nourrir (crevette · \(AxoEconomy.foodCost) 🐚)", action: #selector(feedPet), keyEquivalent: "")
        feedItem.target = self
        menu.addItem(feedItem)

        let pearlItem = NSMenuItem(title: "Lancer une perle", action: #selector(launchPearl), keyEquivalent: "")
        pearlItem.target = self
        menu.addItem(pearlItem)

        let bubblesItem = NSMenuItem(title: "Pluie de bulles", action: #selector(makeBubbleRain), keyEquivalent: "")
        bubblesItem.target = self
        menu.addItem(bubblesItem)

        let followItem = NSMenuItem(title: "Suivre mon curseur", action: #selector(toggleFollowCursor), keyEquivalent: "")
        followItem.target = self
        followItem.state = simulation.isFollowCursor ? .on : .off
        menu.addItem(followItem)

        let sleepTitle = simulation.state == .sleeping ? "Réveiller l'axolotl" : "Faire une sieste"
        let sleepItem = NSMenuItem(title: sleepTitle, action: #selector(toggleSleep), keyEquivalent: "")
        sleepItem.target = self
        menu.addItem(sleepItem)

        menu.addItem(.separator())

        let clickThroughItem = NSMenuItem(title: "Mode clic-traversant", action: #selector(toggleClickThrough), keyEquivalent: "")
        clickThroughItem.target = self
        clickThroughItem.state = isClickThrough ? .on : .off
        menu.addItem(clickThroughItem)

        let zenItem = NSMenuItem(title: "Mode minimaliste (Zen)", action: #selector(toggleMinimalistFromMenu), keyEquivalent: "")
        zenItem.target = self
        zenItem.state = simulation.isMinimalistMode ? .on : .off
        menu.addItem(zenItem)

        let ecoItem = NSMenuItem(title: "Économie d'énergie 🔋", action: #selector(togglePowerSaverFromMenu), keyEquivalent: "")
        ecoItem.target = self
        ecoItem.state = simulation.isPowerSaverMode ? .on : .off
        menu.addItem(ecoItem)

        let hideItem = NSMenuItem(title: "Cacher l'axolotl", action: #selector(toggleVisibility), keyEquivalent: "")
        hideItem.target = self
        menu.addItem(hideItem)

        menu.addItem(.separator())

        let quitItem = NSMenuItem(title: "Quitter AxoPet", action: #selector(quitApp), keyEquivalent: "q")
        quitItem.target = self
        menu.addItem(quitItem)

        return menu
    }

    // MARK: - Actions

    @objc private func toggleVisibility() {
        isPetVisible.toggle()
        for win in overlayWindows {
            if isPetVisible {
                win.orderFrontRegardless()
            } else {
                win.orderOut(nil)
            }
        }
        if isPetVisible {
            startLoop(interval: 1.0 / 60.0)
        } else {
            stopLoop()
        }
        syncUIModel()
    }

    @objc private func toggleClickThrough() {
        isClickThrough.toggle()
        if isClickThrough {
            for win in overlayWindows {
                win.ignoresMouseEvents = true
            }
        }
        syncUIModel()
    }

    @objc private func toggleMinimalistFromMenu() {
        simulation.setMinimalistMode(!simulation.isMinimalistMode)
        syncUIModel()
    }

    @objc private func togglePowerSaverFromMenu() {
        simulation.isPowerSaverMode.toggle()
        syncUIModel()
    }

    @objc private func feedPet() {
        ensureVisible()
        simulation.dropFood()
        syncUIModel()
    }

    @objc private func launchPearl() {
        ensureVisible()
        simulation.launchToyPearl()
        syncUIModel()
    }

    @objc private func makeBubbleRain() {
        ensureVisible()
        simulation.spawnBubbleRain()
        syncUIModel()
    }

    @objc private func toggleFollowCursor() {
        ensureVisible()
        simulation.isFollowCursor.toggle()
        if simulation.isFollowCursor && simulation.state == .sleeping {
            simulation.wakeUp()
        }
        syncUIModel()
    }

    @objc private func toggleSleep() {
        ensureVisible()
        simulation.toggleSleep()
        syncUIModel()
    }

    @objc private func quitApp() {
        NSApp.terminate(nil)
    }

    private func ensureVisible() {
        if !isPetVisible {
            isPetVisible = true
            for win in overlayWindows {
                win.orderFrontRegardless()
            }
            startLoop(interval: 1.0 / 60.0)
        }
    }

    // MARK: - Simulation Loop (Adaptive 60 Hz Active / 20 Hz Calm + Dirty-Rect Rendering)

    private func startLoop(interval: TimeInterval = 1.0 / 60.0) {
        guard !isAppPausedBySystem else { return }
        timer?.invalidate()
        currentLoopInterval = interval
        lastTickTime = CACurrentMediaTime()
        let t = Timer(timeInterval: interval, repeats: true) { [weak self] _ in
            self?.tick()
        }
        // Timer coalescing helps macOS keep CPU cores in low-power idle states
        if simulation.isPowerSaverMode {
            t.tolerance = interval >= 0.1 ? 0.045 : 0.022
        } else {
            t.tolerance = interval >= 0.04 ? 0.015 : 0.004
        }
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }

    private func stopLoop() {
        timer?.invalidate()
        timer = nil
    }

    private func tick() {
        guard isPetVisible, !isAppPausedBySystem else { return }

        let now = CACurrentMediaTime()
        let dt = now - lastTickTime
        lastTickTime = now

        let globalMouse = NSEvent.mouseLocation
        let canInteract = !isClickThrough
        let anyDragging = canvasViews.contains { $0.isCurrentlyDragging }

        if isClickThrough {
            for win in overlayWindows where !win.ignoresMouseEvents {
                win.ignoresMouseEvents = true
            }
        } else if globalMouse != lastMousePoint || anyDragging || !simulation.prefersLowPowerFrameRate {
            lastMousePoint = globalMouse
            let overInteractive = simulation.isPointInteractive(globalMouse)
            for (win, canvas) in zip(overlayWindows, canvasViews) {
                let mouseInThisWindow = win.frame.contains(globalMouse)
                let shouldIgnore = !((mouseInThisWindow && overInteractive) || canvas.isCurrentlyDragging)
                if win.ignoresMouseEvents != shouldIgnore {
                    win.ignoresMouseEvents = shouldIgnore
                }
            }
        }

        let prevState = simulation.state
        simulation.update(dt: dt, mouseInView: globalMouse, canInteract: canInteract && !anyDragging)
        if (controlPanel.isVisible || laboPanel.isVisible) && simulation.state != prevState {
            syncUIModel()
        }

        // Skip-if-unchanged + dirty-rect rendering: 0% GPU on ticks where nothing visibly moved or animated!
        let sig = simulation.currentRenderSignature
        let mustRedraw = (sig != lastRenderSignature) || sig.hasAnimatedCosmetic || sig.entityCount > 0 || anyDragging
        if mustRedraw {
            lastRenderSignature = sig
            let contentRect = simulation.contentBoundingRect
            for canvas in canvasViews {
                canvas.markActiveRegionDirty(globalContentRect: contentRect)
            }
        }

        // Adaptive FPS:
        // - Normal mode: 60 Hz active / 20 Hz calm
        // - Power Saver mode: 15 Hz active / 8 Hz calm (30 Hz while dragging for responsiveness) -> huge battery savings!
        let desiredInterval: TimeInterval
        if simulation.isPowerSaverMode {
            if anyDragging {
                desiredInterval = 1.0 / 30.0
            } else if simulation.prefersLowPowerFrameRate {
                desiredInterval = 1.0 / 8.0
            } else {
                desiredInterval = 1.0 / 15.0
            }
        } else {
            desiredInterval = (!anyDragging && simulation.prefersLowPowerFrameRate) ? (1.0 / 20.0) : (1.0 / 60.0)
        }
        if abs(desiredInterval - currentLoopInterval) > 0.005 {
            startLoop(interval: desiredInterval)
        }
    }

    // MARK: - Screen Handling

    private func observeScreenChanges() {
        NotificationCenter.default.addObserver(
            self,
            selector: #selector(handleScreenChange),
            name: NSApplication.didChangeScreenParametersNotification,
            object: nil
        )
    }

    @objc private func handleScreenChange() {
        rebuildOverlayWindows()
        syncUIModel()
    }
}
