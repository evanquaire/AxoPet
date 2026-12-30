using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using AxoPet.Models;
using AxoPet.Services;
using AxoPet.Simulation;
using AxoPet.Views;
using Microsoft.Win32;
using SD = System.Drawing;
using WF = System.Windows.Forms;

namespace AxoPet
{
    public partial class App : Application
    {
        private Mutex? _singleInstanceMutex;
        private WF.NotifyIcon? _trayIcon;
        private SD.Icon? _trayIconGraphic;
        private ControlPanelWindow? _controlPanel;
        private LaboWindow? _laboWindow;
        private ShortcutsWindow? _shortcutsWindow;
        private bool _hasPositionedPanel;
        private bool _hasPositionedLabo;
        private bool _hasPositionedShortcuts;

        private readonly List<PetOverlayWindow> _overlayWindows = new();
        private PetSimulation _simulation = null!;
        private DispatcherTimer? _loopTimer;
        private double _currentLoopInterval = 1.0 / 60.0;
        private DispatcherTimer? _productivityTimer;
        private DispatcherTimer? _foregroundAndScreenGuardTimer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double _lastTickTime;
        private RenderSignature? _lastRenderSignature;
        private Point _lastMousePx;

        private bool _isPetVisible = true;
        private bool _isSystemSleeping;
        private bool _isScreenLocked;
        private bool _isScreensaverActive;
        private bool _isSessionInactive;
        private bool _wasPausedBySystem;
        private bool IsAppPausedBySystem => _isSystemSleeping || _isScreenLocked || _isScreensaverActive || _isSessionInactive;

        private bool _isClickThrough;
        private bool _hotKeysEnabled = true;
        private UIScalePreset _uiScale = UIScalePreset.Normal;

        // V2 Productivity state
        private PomodoroPreset _pomodoroPreset = PomodoroPreset.Classic25;
        private int _pomodoroCustomMinutes = 25;
        private PomodoroPhase _pomodoroPhase = PomodoroPhase.Idle;
        private bool _pomodoroRunning;
        private int _pomodoroRemainingSeconds = 25 * 60;

        private bool _hydrationEnabled = true;
        private HydrationInterval _hydrationInterval = HydrationInterval.Hour1;
        private double _secondsSinceHydration;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (_, args) =>
            {
                LogCrash("DispatcherUnhandledException", args.Exception);
                args.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    LogCrash("UnhandledException", ex);
                }
            };

            try
            {
                _singleInstanceMutex = new Mutex(true, "Local\\AxoPet_Windows_SingleInstance", out bool createdNew);
                if (!createdNew)
                {
                    Shutdown(0);
                    return;
                }

                var prefs = PetPreferences.Shared;
                _isClickThrough = prefs.IsClickThrough;
                _hotKeysEnabled = prefs.AreHotKeysEnabled;
                _uiScale = prefs.UIScale;
                _pomodoroPreset = prefs.PomodoroPreset;
                _pomodoroCustomMinutes = prefs.PomodoroCustomMinutes;
                _pomodoroRemainingSeconds = _pomodoroCustomMinutes * 60;
                _hydrationEnabled = prefs.IsHydrationEnabled;
                _hydrationInterval = prefs.HydrationInterval;

                double dpiScale = Win32Native.GetPrimaryDpiScale();
                var workingAreas = GetMonitorWorkingAreas();
                _simulation = new PetSimulation(workingAreas, dpiScale);
                _simulation.OnStatsChanged += () => Dispatcher.BeginInvoke(new Action(() => SyncUi()));

                RebuildOverlayWindows();
                SetupFloatingPanels();
                SetupTrayIcon();
                SetupHotKeys();
                SubscribeSystemEvents();

                _lastTickTime = _clock.Elapsed.TotalSeconds;
                StartLoop(1.0 / 60.0);
                UpdateProductivityTimerState();
                StartForegroundAndGuardTimer();

                // Force initial render immediately on startup
                foreach (var win in _overlayWindows)
                {
                    win.CanvasElement.InvalidateVisual();
                }
            }
            catch (Exception ex)
            {
                LogCrash("StartupError", ex);
                MessageBox.Show(
                    $"AxoPet n'a pas pu démarrer :\n\n{ex.Message}\n\nUn journal détaillé a été enregistré dans %APPDATA%\\AxoPet\\crash.log",
                    "AxoPet — Erreur au démarrage",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                Shutdown(1);
            }
        }

        private static void LogCrash(string kind, Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AxoPet");
                Directory.CreateDirectory(dir);
                string logPath = Path.Combine(dir, "crash.log");
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {kind}\n{ex}\n\n");
            }
            catch
            {
                // Ignore logging errors
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            UnsubscribeSystemEvents();
            HotKeyManager.Shared.Dispose();
            SoundManager.Shared.StopAll();
            _loopTimer?.Stop();
            _productivityTimer?.Stop();
            _foregroundAndScreenGuardTimer?.Stop();
            _simulation?.SaveStateNow();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayIconGraphic?.Dispose();
            _trayIconGraphic = null;

            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }

        // MARK: - Monitors & Overlays

        private static List<Rect> GetMonitorWorkingAreas()
        {
            var screens = WF.Screen.AllScreens;
            if (screens.Length == 0) return new List<Rect> { new(0, 0, 1440, 900) };
            // Primary screen first so index 0 is always the main display (matches macOS behavior!)
            var ordered = screens.OrderByDescending(s => s.Primary).ToArray();
            return ordered.Select(s => new Rect(s.WorkingArea.X, s.WorkingArea.Y, s.WorkingArea.Width, s.WorkingArea.Height)).ToList();
        }

        private void RebuildOverlayWindows()
        {
            foreach (var win in _overlayWindows)
            {
                win.Close();
            }
            _overlayWindows.Clear();

            double dpiScale = Win32Native.GetPrimaryDpiScale();
            var screens = WF.Screen.AllScreens.OrderByDescending(s => s.Primary).ToArray();
            _simulation.UpdateScreenBounds(
                screens.Select(s => new Rect(s.WorkingArea.X, s.WorkingArea.Y, s.WorkingArea.Width, s.WorkingArea.Height)),
                dpiScale
            );

            foreach (var screen in screens)
            {
                var boundsPx = new Rect(screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Width, screen.Bounds.Height);
                var win = new PetOverlayWindow(boundsPx, _simulation);
                win.CanvasElement.ContextMenuRequested += _ => ShowContextMenuAtCursor();
                if (_isPetVisible)
                {
                    win.Show();
                    win.PositionToExactMonitorPixels();
                }
                _overlayWindows.Add(win);
            }
            _lastRenderSignature = null;
        }

        // MARK: - Floating Panels & Callbacks

        private void SetupFloatingPanels()
        {
            var cb = new PetUiCallbacks
            {
                OnFeed = FeedPet,
                OnLaunchPearl = LaunchPearl,
                OnBubbleRain = MakeBubbleRain,
                OnToggleFollow = ToggleFollowCursor,
                OnToggleSleep = ToggleSleep,
                OnToggleClickThrough = ToggleClickThrough,
                OnToggleVisibility = ToggleVisibility,
                OnSelectSize = size => { _simulation.PetSize = size; _simulation.SaveStateNow(); SyncUi(); },
                OnSelectPomodoroPreset = SelectPomodoroPreset,
                OnSetCustomFocusMinutes = SetCustomFocusMinutes,
                OnTogglePomodoro = TogglePomodoro,
                OnStartBreak = StartBreakMode,
                OnResetPomodoro = ResetPomodoro,
                OnToggleHydration = () =>
                {
                    _hydrationEnabled = !_hydrationEnabled;
                    PetPreferences.Shared.IsHydrationEnabled = _hydrationEnabled;
                    PetPreferences.Shared.Save();
                    _secondsSinceHydration = 0;
                    SyncUi();
                },
                OnSelectHydrationInterval = iv =>
                {
                    _hydrationInterval = iv;
                    PetPreferences.Shared.HydrationInterval = iv;
                    PetPreferences.Shared.Save();
                    _secondsSinceHydration = 0;
                    SyncUi();
                },
                OnTestHydration = () =>
                {
                    EnsureVisible();
                    _simulation.TriggerHydrationReminder();
                    SoundManager.Shared.Play(AxoSoundEffect.Water);
                },
                OnClosePanel = CloseControlPanel,
                OnQuit = QuitApp,
                OnToggleLabo = ToggleLaboWindow,
                OnToggleShortcuts = ToggleShortcutsWindow,
                OnToggleCareSystem = () =>
                {
                    _simulation.IsCareSystemEnabled = !_simulation.IsCareSystemEnabled;
                    if (_simulation.IsCareSystemEnabled) _simulation.IsMinimalistMode = false;
                    _simulation.SaveStateNow();
                    SyncUi();
                },
                OnToggleAging = () =>
                {
                    bool next = !_simulation.IsAgingEnabled;
                    if (next) _simulation.IsMinimalistMode = false;
                    _simulation.SetAgingEnabled(next);
                    SyncUi();
                },
                OnToggleSpeechBubbles = () =>
                {
                    _simulation.AreSpeechBubblesEnabled = !_simulation.AreSpeechBubblesEnabled;
                    _simulation.SaveStateNow();
                    SyncUi();
                },
                OnSelectSpeechBubbleSize = sz =>
                {
                    _simulation.SpeechBubbleSize = sz;
                    _simulation.SpeechBanner = new PetSpeechBanner { Text = $"💬 Taille {sz.ShortLabel()} !", RemainingTime = 2.0 };
                    _simulation.SaveStateNow();
                    SyncUi();
                },
                OnToggleEdgeOnly = () =>
                {
                    _simulation.IsEdgeOnlyMode = !_simulation.IsEdgeOnlyMode;
                    _simulation.SaveStateNow();
                    SyncUi();
                },
                OnToggleMinimalist = ToggleMinimalist,
                OnTogglePowerSaver = TogglePowerSaver,
                OnToggleHotKeys = () =>
                {
                    _hotKeysEnabled = !_hotKeysEnabled;
                    PetPreferences.Shared.AreHotKeysEnabled = _hotKeysEnabled;
                    PetPreferences.Shared.Save();
                    HotKeyManager.Shared.SetEnabled(_hotKeysEnabled && !IsAppPausedBySystem);
                    SyncUi();
                },
                OnSelectUIScale = ApplyUIScale,
                OnToggleSound = () =>
                {
                    SoundManager.Shared.IsEnabled = !SoundManager.Shared.IsEnabled;
                    PetPreferences.Shared.Save();
                    if (SoundManager.Shared.IsEnabled) SoundManager.Shared.Play(AxoSoundEffect.BubblePop);
                    SyncUi();
                },
                OnEquipMorph = m => { EnsureVisible(); _simulation.EquipMorph(m); SyncUi(); },
                OnResetAllProgress = () => { EnsureVisible(); ResetPomodoro(); _simulation.ResetAllProgressToZero(); SyncUi(force: true); },
                OnBuyCosmetic = c => { EnsureVisible(); _simulation.BuyCosmetic(c); SyncUi(); },
                OnToggleEquipCosmetic = c => { EnsureVisible(); _simulation.ToggleEquipCosmetic(c); SyncUi(); },
                OnUnequipAllCosmetics = () => { _simulation.UnequipAllCosmetics(); SyncUi(); },
                OnToggleActivityReactions = () =>
                {
                    _simulation.IsActivityReactionsEnabled = !_simulation.IsActivityReactionsEnabled;
                    if (_simulation.IsActivityReactionsEnabled) _simulation.IsMinimalistMode = false;
                    _simulation.SaveStateNow();
                    SyncUi();
                },
                OnRenamePet = name =>
                {
                    _simulation.RenamePet(name);
                    UpdateTrayTooltip();
                    SyncUi(force: true);
                },
                // Labo callbacks
                OnTestSwim = () => { EnsureVisible(); ResetPomodoro(); _simulation.TestResetNormal(); SyncUi(); },
                OnTestIdle = () => { EnsureVisible(); ResetPomodoro(); _simulation.State = PetState.Floating; _simulation.Velocity = new Vector(0, 0); SyncUi(); },
                OnTestTurn = () => { EnsureVisible(); _simulation.TestTriggerTurn(); },
                OnTestTransition = () => { EnsureVisible(); _simulation.TestTriggerTransition(); },
                OnTestPetted = () => { EnsureVisible(); _simulation.TestTriggerPetted(); SyncUi(); },
                OnTestSpin = () => { EnsureVisible(); _simulation.TriggerHappySpin(); SyncUi(); },
                OnTestEat = () => { EnsureVisible(); _simulation.TestTriggerEat(); },
                OnTestSleep = () => { EnsureVisible(); ResetPomodoro(); if (_simulation.State != PetState.Sleeping) _simulation.ToggleSleep(); SyncUi(); },
                OnTestDragged = () => { EnsureVisible(); _simulation.TestTriggerDraggedPreview(); SyncUi(); },
                OnTestFocusRead = () => { EnsureVisible(); _pomodoroPhase = PomodoroPhase.Focus; _pomodoroRunning = true; SyncUi(); },
                OnTestPageTurn = () =>
                {
                    EnsureVisible();
                    if (_simulation.State != PetState.FocusReading)
                    {
                        _pomodoroPhase = PomodoroPhase.Focus;
                        _pomodoroRunning = true;
                        _simulation.IsFocusModeActive = true;
                        _simulation.State = PetState.FocusReading;
                    }
                    _simulation.TestTriggerPageTurn();
                    SyncUi();
                },
                OnTestBreakMug = () => { EnsureVisible(); _pomodoroPhase = PomodoroPhase.OnBreak; _pomodoroRunning = true; SyncUi(); },
                OnTestWave = () => { EnsureVisible(); _simulation.TestTriggerWave(); SyncUi(); },
                OnTestScreenHop = () => { EnsureVisible(); ResetPomodoro(); _simulation.TriggerPlayfulScreenHop(); SyncUi(); },
                OnTestResetNormal = () => { EnsureVisible(); ResetPomodoro(); _simulation.TestResetNormal(); SyncUi(); },
                OnTestMood = mood => { EnsureVisible(); ResetPomodoro(); _simulation.TestSetMood(mood); SyncUi(); },
                OnTestLifeStage = stage => { EnsureVisible(); ResetPomodoro(); _simulation.TestSetLifeStage(stage); SyncUi(); },
                OnTestHatch = () => { EnsureVisible(); ResetPomodoro(); _simulation.TestTriggerHatch(); SyncUi(); },
                OnTestLagoon = () =>
                {
                    EnsureVisible();
                    ResetPomodoro();
                    _simulation.IsAgingEnabled = true;
                    _simulation.LifeStage = AxoLifeStage.Elder;
                    _simulation.TriggerStarryLagoonRetirement();
                    SyncUi();
                },
                OnTestRollMorph = r => { EnsureVisible(); _simulation.TestRollMorph(r); SyncUi(); },
                OnLabAddShells = amt => { EnsureVisible(); _simulation.LabAddShells(amt); SyncUi(); },
                OnTestActivityReaction = k => { EnsureVisible(); ResetPomodoro(); _simulation.TriggerActivityReaction(k, 16.0, showSpeech: true); SyncUi(); }
            };

            _controlPanel = new ControlPanelWindow(cb);
            _laboWindow = new LaboWindow(cb);
            _shortcutsWindow = new ShortcutsWindow();
            SyncUi(force: true);
        }

        private void ApplyUIScale(UIScalePreset preset)
        {
            _uiScale = preset;
            PetPreferences.Shared.UIScale = preset;
            PetPreferences.Shared.Save();
            SyncUi(force: true);
        }

        private void ToggleControlPanel()
        {
            if (_controlPanel == null) return;
            if (_controlPanel.IsVisible)
            {
                CloseControlPanel();
            }
            else
            {
                OpenControlPanel();
            }
        }

        private void OpenControlPanel()
        {
            if (_controlPanel == null) return;
            SyncUi(force: true);
            if (!_hasPositionedPanel)
            {
                var wa = SystemParameters.WorkArea;
                _controlPanel.Left = Math.Max(wa.Left + 12, wa.Right - _controlPanel.Width - 16);
                _controlPanel.Top = Math.Max(wa.Top + 12, wa.Bottom - _controlPanel.Height - 16);
                _hasPositionedPanel = true;
            }
            _controlPanel.Show();
            _controlPanel.Activate();
        }

        private void CloseControlPanel()
        {
            _controlPanel?.Hide();
        }

        private void ToggleLaboWindow()
        {
            if (_laboWindow == null) return;
            if (_laboWindow.IsVisible)
            {
                _laboWindow.Hide();
            }
            else
            {
                _laboWindow.ApplyScale(_uiScale);
                if (!_hasPositionedLabo && _controlPanel != null)
                {
                    var wa = SystemParameters.WorkArea;
                    double targetX = _controlPanel.Left - _laboWindow.Width - 10;
                    if (targetX < wa.Left + 10) targetX = Math.Min(wa.Right - _laboWindow.Width - 10, _controlPanel.Left + _controlPanel.Width + 10);
                    _laboWindow.Left = Math.Clamp(targetX, wa.Left + 10, wa.Right - _laboWindow.Width - 10);
                    _laboWindow.Top = Math.Clamp(_controlPanel.Top, wa.Top + 10, wa.Bottom - _laboWindow.Height - 10);
                    _hasPositionedLabo = true;
                }
                _laboWindow.Show();
                _laboWindow.Activate();
            }
        }

        private void ToggleShortcutsWindow()
        {
            if (_shortcutsWindow == null) return;
            if (_shortcutsWindow.IsVisible)
            {
                _shortcutsWindow.Hide();
            }
            else
            {
                _shortcutsWindow.ApplySnapshot(BuildUiSnapshot());
                if (!_hasPositionedShortcuts && _controlPanel != null)
                {
                    var wa = SystemParameters.WorkArea;
                    double targetX = _controlPanel.Left - _shortcutsWindow.Width - 10;
                    if (targetX < wa.Left + 10) targetX = Math.Min(wa.Right - _shortcutsWindow.Width - 10, _controlPanel.Left + _controlPanel.Width + 10);
                    _shortcutsWindow.Left = Math.Clamp(targetX, wa.Left + 10, wa.Right - _shortcutsWindow.Width - 10);
                    _shortcutsWindow.Top = Math.Clamp(_controlPanel.Top, wa.Top + 10, wa.Bottom - _shortcutsWindow.Height - 10);
                    _hasPositionedShortcuts = true;
                }
                _shortcutsWindow.Show();
                _shortcutsWindow.Activate();
            }
        }

        // MARK: - System Tray & Context Menu

        private void SetupTrayIcon()
        {
            _trayIconGraphic = PixelArtLibrary.Shared.CreateTrayIcon();
            _trayIcon = new WF.NotifyIcon
            {
                Icon = _trayIconGraphic,
                Visible = true,
                Text = $"{_simulation.PetName} — Cliquer pour ouvrir le panneau"
            };
            _trayIcon.MouseClick += (_, args) =>
            {
                if (args.Button == WF.MouseButtons.Left)
                {
                    Dispatcher.BeginInvoke(new Action(ToggleControlPanel));
                }
                else if (args.Button == WF.MouseButtons.Right)
                {
                    Dispatcher.BeginInvoke(new Action(ShowContextMenuAtCursor));
                }
            };
        }

        private void UpdateTrayTooltip()
        {
            if (_trayIcon == null) return;
            string text = _pomodoroPhase != PomodoroPhase.Idle
                ? $"{_simulation.PetName} · {(_pomodoroPhase == PomodoroPhase.OnBreak ? "Pause" : "Focus")} {_pomodoroRemainingSeconds / 60:00}:{_pomodoroRemainingSeconds % 60:00}"
                : $"{_simulation.PetName} — Cliquer pour ouvrir le panneau";
            if (text.Length > 63) text = text[..63]; // NotifyIcon.Text 63-char Win32 limit
            _trayIcon.Text = text;
        }

        private void ShowContextMenuAtCursor()
        {
            var menu = BuildContextMenu();
            menu.Closed += (_, _) => Dispatcher.BeginInvoke(new Action(menu.Dispose));
            var pt = WF.Cursor.Position;
            menu.Show(pt);
        }

        private WF.ContextMenuStrip BuildContextMenu()
        {
            var menu = new WF.ContextMenuStrip();
            var hdr = new WF.ToolStripMenuItem($"{_simulation.PetName} · {_simulation.Morph.DisplayName()} · 🐚 {_simulation.Shells}")
            {
                Enabled = false
            };
            menu.Items.Add(hdr);
            menu.Items.Add("Ouvrir le panneau AxoPet", null, (_, _) => OpenControlPanel());
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add($"Nourrir (crevette · {AxoEconomy.FoodCost} 🐚)", null, (_, _) => FeedPet());
            menu.Items.Add("Lancer une perle", null, (_, _) => LaunchPearl());
            menu.Items.Add("Pluie de bulles", null, (_, _) => MakeBubbleRain());

            var followItem = new WF.ToolStripMenuItem("Suivre mon curseur", null, (_, _) => ToggleFollowCursor())
            {
                Checked = _simulation.IsFollowCursor
            };
            menu.Items.Add(followItem);

            menu.Items.Add(_simulation.State == PetState.Sleeping ? "Réveiller l'axolotl" : "Faire une sieste", null, (_, _) => ToggleSleep());
            menu.Items.Add(new WF.ToolStripSeparator());

            var clickItem = new WF.ToolStripMenuItem("Mode clic-traversant", null, (_, _) => ToggleClickThrough()) { Checked = _isClickThrough };
            var zenItem = new WF.ToolStripMenuItem("Mode minimaliste (Zen)", null, (_, _) => ToggleMinimalist()) { Checked = _simulation.IsMinimalistMode };
            var ecoItem = new WF.ToolStripMenuItem("Économie d'énergie 🔋", null, (_, _) => TogglePowerSaver()) { Checked = _simulation.IsPowerSaverMode };
            menu.Items.Add(clickItem);
            menu.Items.Add(zenItem);
            menu.Items.Add(ecoItem);
            menu.Items.Add(_isPetVisible ? "Cacher l'axolotl" : "Afficher l'axolotl", null, (_, _) => ToggleVisibility());
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add("Quitter AxoPet", null, (_, _) => QuitApp());
            return menu;
        }

        // MARK: - Global Hotkeys

        private void SetupHotKeys()
        {
            HotKeyManager.Shared.ActionTriggered += action =>
            {
                if (IsAppPausedBySystem) return;
                switch (action)
                {
                    case AxoHotKeyAction.TogglePanel: ToggleControlPanel(); break;
                    case AxoHotKeyAction.FeedPet: FeedPet(); break;
                    case AxoHotKeyAction.TogglePomodoro: TogglePomodoro(); break;
                    case AxoHotKeyAction.ToggleClickThrough: ToggleClickThrough(); break;
                    case AxoHotKeyAction.ToggleEdgeOnly:
                        _simulation.IsEdgeOnlyMode = !_simulation.IsEdgeOnlyMode;
                        _simulation.SaveStateNow();
                        SyncUi();
                        break;
                    case AxoHotKeyAction.ToggleMinimalist: ToggleMinimalist(); break;
                    case AxoHotKeyAction.TogglePetVisibility: ToggleVisibility(); break;
                }
            };
            HotKeyManager.Shared.SetEnabled(_hotKeysEnabled);
        }

        // MARK: - System Sleep / Lock Screen / Screensaver Full Pause

        private void SubscribeSystemEvents()
        {
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.SessionEnding += OnSessionEnding;
        }

        private void UnsubscribeSystemEvents()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.SessionEnding -= OnSessionEnding;
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RebuildOverlayWindows();
                SyncUi();
            }));
        }

        private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (e.Mode == PowerModes.Suspend)
                {
                    _isSystemSleeping = true;
                    RefreshSystemPauseState();
                }
                else if (e.Mode == PowerModes.Resume)
                {
                    _isSystemSleeping = false;
                    RefreshSystemPauseState();
                }
            }));
        }

        private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                switch (e.Reason)
                {
                    case SessionSwitchReason.SessionLock:
                        _isScreenLocked = true;
                        break;
                    case SessionSwitchReason.SessionUnlock:
                        _isScreenLocked = false;
                        _isSystemSleeping = false;
                        _isScreensaverActive = false;
                        _isSessionInactive = false;
                        break;
                    case SessionSwitchReason.ConsoleDisconnect:
                    case SessionSwitchReason.RemoteDisconnect:
                    case SessionSwitchReason.SessionLogoff:
                        _isSessionInactive = true;
                        break;
                    case SessionSwitchReason.ConsoleConnect:
                    case SessionSwitchReason.RemoteConnect:
                    case SessionSwitchReason.SessionLogon:
                        _isSessionInactive = false;
                        break;
                }
                RefreshSystemPauseState();
            }));
        }

        private void OnSessionEnding(object? sender, SessionEndingEventArgs e)
        {
            _isSystemSleeping = true;
            RefreshSystemPauseState();
        }

        private void RefreshSystemPauseState()
        {
            bool shouldPause = IsAppPausedBySystem;
            if (shouldPause == _wasPausedBySystem) return;
            _wasPausedBySystem = shouldPause;

            if (shouldPause)
            {
                SoundManager.Shared.IsSuspended = true;
                HotKeyManager.Shared.SetEnabled(false);
                StopLoop();
                _productivityTimer?.Stop();
                _productivityTimer = null;
                _simulation?.SaveStateNow();
            }
            else
            {
                SoundManager.Shared.IsSuspended = false;
                HotKeyManager.Shared.SetEnabled(_hotKeysEnabled);
                _lastTickTime = _clock.Elapsed.TotalSeconds;
                if (_isPetVisible)
                {
                    StartLoop(_currentLoopInterval);
                }
                UpdateProductivityTimerState();
            }
        }

        // MARK: - Foreground App Observer (V6) & Lock/Screensaver Guard (2.5s interval -> ~0% CPU)

        private void StartForegroundAndGuardTimer()
        {
            _foregroundAndScreenGuardTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(2.5)
            };
            _foregroundAndScreenGuardTimer.Tick += (_, _) =>
            {
                bool ssRunning = Win32Native.IsScreensaverRunning();
                if (ssRunning != _isScreensaverActive)
                {
                    _isScreensaverActive = ssRunning;
                    RefreshSystemPauseState();
                }

                if (!IsAppPausedBySystem && _simulation.IsActivityReactionsEnabled && !_simulation.IsMinimalistMode)
                {
                    var (procName, title) = Win32Native.GetForegroundAppInfo();
                    _simulation.UpdateForegroundApp(procName, title);
                }
            };
            _foregroundAndScreenGuardTimer.Start();
        }

        // MARK: - Pomodoro & Hydration Productivity Timer (1 Hz, lazy)

        private void UpdateProductivityTimerState()
        {
            bool needsTimer = !IsAppPausedBySystem && (_pomodoroRunning || (_hydrationEnabled && !_simulation.IsMinimalistMode));
            if (needsTimer && _productivityTimer == null)
            {
                _productivityTimer = new DispatcherTimer(DispatcherPriority.Background)
                {
                    Interval = TimeSpan.FromSeconds(1.0)
                };
                _productivityTimer.Tick += (_, _) => TickProductivity();
                _productivityTimer.Start();
            }
            else if (!needsTimer && _productivityTimer != null)
            {
                _productivityTimer.Stop();
                _productivityTimer = null;
            }
        }

        private void TickProductivity()
        {
            if (IsAppPausedBySystem)
            {
                return;
            }

            if (_pomodoroRunning)
            {
                if (_pomodoroRemainingSeconds > 0)
                {
                    _pomodoroRemainingSeconds -= 1;
                }
                else if (_pomodoroPhase == PomodoroPhase.Focus)
                {
                    _pomodoroPhase = PomodoroPhase.OnBreak;
                    _pomodoroRemainingSeconds = Math.Max(1, _pomodoroCustomMinutes / 5) * 60;
                    EnsureVisible();
                    _simulation.TriggerPomodoroCelebration("🎉 Pause ! Bravo !");
                    SoundManager.Shared.Play(AxoSoundEffect.Chime);
                }
                else
                {
                    _pomodoroPhase = PomodoroPhase.Idle;
                    _pomodoroRunning = false;
                    _pomodoroRemainingSeconds = _pomodoroCustomMinutes * 60;
                    EnsureVisible();
                    _simulation.TriggerPomodoroCelebration("✨ Prêt pour un Focus ?");
                    SoundManager.Shared.Play(AxoSoundEffect.Chime);
                }
                SyncUi();
            }

            if (_hydrationEnabled && !_simulation.IsMinimalistMode)
            {
                _secondsSinceHydration += 1.0;
                if (_secondsSinceHydration >= _hydrationInterval.Seconds())
                {
                    _secondsSinceHydration = 0;
                    if (_isPetVisible)
                    {
                        _simulation.TriggerHydrationReminder();
                        SoundManager.Shared.Play(AxoSoundEffect.Water);
                    }
                }
            }
        }

        // MARK: - Actions

        private void SelectPomodoroPreset(PomodoroPreset preset)
        {
            _pomodoroPreset = preset;
            PetPreferences.Shared.PomodoroPreset = preset;
            SetCustomFocusMinutes((int)preset);
        }

        private void SetCustomFocusMinutes(int mins)
        {
            int clamped = Math.Clamp(mins, 1, 180);
            _pomodoroCustomMinutes = clamped;
            PetPreferences.Shared.PomodoroCustomMinutes = clamped;
            PetPreferences.Shared.Save();
            if (!_pomodoroRunning)
            {
                _pomodoroPhase = PomodoroPhase.Idle;
                _pomodoroRemainingSeconds = clamped * 60;
            }
            SyncUi();
        }

        private void TogglePomodoro()
        {
            EnsureVisible();
            if (_pomodoroRunning)
            {
                _pomodoroRunning = false;
            }
            else
            {
                if (_pomodoroPhase == PomodoroPhase.Idle || _pomodoroPhase == PomodoroPhase.OnBreak)
                {
                    _pomodoroPhase = PomodoroPhase.Focus;
                    _pomodoroRemainingSeconds = _pomodoroCustomMinutes * 60;
                    if (_simulation.State == PetState.Sleeping) _simulation.WakeUp();
                }
                _pomodoroRunning = true;
            }
            SyncUi();
        }

        private void StartBreakMode()
        {
            EnsureVisible();
            if (_pomodoroPhase == PomodoroPhase.OnBreak && _pomodoroRunning)
            {
                ResetPomodoro();
                return;
            }
            _pomodoroPhase = PomodoroPhase.OnBreak;
            _pomodoroRemainingSeconds = Math.Max(1, _pomodoroCustomMinutes / 5) * 60;
            _pomodoroRunning = true;
            if (_simulation.State == PetState.Sleeping) _simulation.WakeUp();
            _simulation.TriggerPomodoroCelebration("☕ Pause détente !");
            SoundManager.Shared.Play(AxoSoundEffect.Chime);
            SyncUi();
        }

        private void ResetPomodoro()
        {
            _pomodoroRunning = false;
            _pomodoroPhase = PomodoroPhase.Idle;
            _pomodoroRemainingSeconds = _pomodoroCustomMinutes * 60;
            SyncUi();
        }

        private void ToggleVisibility()
        {
            _isPetVisible = !_isPetVisible;
            foreach (var win in _overlayWindows)
            {
                if (_isPetVisible)
                {
                    win.Show();
                    win.PositionToExactMonitorPixels();
                }
                else
                {
                    win.Hide();
                }
            }
            if (_isPetVisible) StartLoop(1.0 / 60.0);
            else StopLoop();
            SyncUi();
        }

        private void EnsureVisible()
        {
            if (_isPetVisible) return;
            _isPetVisible = true;
            foreach (var win in _overlayWindows)
            {
                win.Show();
                win.PositionToExactMonitorPixels();
            }
            StartLoop(1.0 / 60.0);
        }

        private void ToggleClickThrough()
        {
            _isClickThrough = !_isClickThrough;
            PetPreferences.Shared.IsClickThrough = _isClickThrough;
            PetPreferences.Shared.Save();
            if (_isClickThrough)
            {
                foreach (var win in _overlayWindows) win.SetClickThrough(true);
            }
            SyncUi();
        }

        private void ToggleMinimalist()
        {
            _simulation.SetMinimalistMode(!_simulation.IsMinimalistMode);
            SyncUi();
        }

        private void TogglePowerSaver()
        {
            _simulation.IsPowerSaverMode = !_simulation.IsPowerSaverMode;
            _simulation.SaveStateNow();
            SyncUi();
        }

        private void FeedPet()
        {
            EnsureVisible();
            _simulation.DropFood();
            SyncUi();
        }

        private void LaunchPearl()
        {
            EnsureVisible();
            _simulation.LaunchToyPearl();
            SyncUi();
        }

        private void MakeBubbleRain()
        {
            EnsureVisible();
            _simulation.SpawnBubbleRain();
            SyncUi();
        }

        private void ToggleFollowCursor()
        {
            EnsureVisible();
            _simulation.IsFollowCursor = !_simulation.IsFollowCursor;
            if (_simulation.IsFollowCursor && _simulation.State == PetState.Sleeping) _simulation.WakeUp();
            _simulation.SaveStateNow();
            SyncUi();
        }

        private void ToggleSleep()
        {
            EnsureVisible();
            _simulation.ToggleSleep();
            SyncUi();
        }

        private void QuitApp()
        {
            Shutdown(0);
        }

        // MARK: - UI Snapshot Sync

        private PetUiSnapshot BuildUiSnapshot()
        {
            string status;
            if (!_isPetVisible) status = "Caché";
            else if (_simulation.IsMinimalistMode) status = "Mode minimaliste 🍃";
            else if (_pomodoroPhase == PomodoroPhase.Focus && _pomodoroRunning)
                status = _simulation.State == PetState.FocusReading ? "Lit dans son coin 📖" : "Va lire dans son coin…";
            else if (_pomodoroPhase == PomodoroPhase.OnBreak && _pomodoroRunning)
                status = "En pause détente ☕";
            else
            {
                status = _simulation.State.Kind switch
                {
                    PetStateKind.Swimming => _simulation.IsFollowCursor ? "Suit ton curseur" : "En train de nager",
                    PetStateKind.Floating => "Flotte tranquillement",
                    PetStateKind.Sleeping => "Fait une sieste zZz",
                    PetStateKind.Petted or PetStateKind.HappySpin => "Tout content !",
                    PetStateKind.Dragged => "Dans les airs !",
                    PetStateKind.ChasingFood => "Miam, une crevette !",
                    PetStateKind.ActivityReaction => (_simulation.State.Activity ?? AppActivityKind.Reading).StatusText(),
                    PetStateKind.ChasingToy => "Joue avec la perle !",
                    PetStateKind.FocusReading => "Lit dans son coin 📖",
                    PetStateKind.BreakRelax => "En pause détente ☕",
                    PetStateKind.Egg => "Un œuf qui frétille 🥚",
                    PetStateKind.AscendingToLagoon => "Vers le Lagon Étoilé ✨",
                    _ => "En train de nager"
                };
            }

            double stagePct = _simulation.StageThresholdSeconds > 0
                ? Math.Clamp((_simulation.StageAgeSeconds / _simulation.StageThresholdSeconds) * 100.0, 0, 100)
                : 0;

            return new PetUiSnapshot
            {
                IsVisible = _isPetVisible,
                IsClickThrough = _isClickThrough,
                IsFollowCursor = _simulation.IsFollowCursor,
                IsSleeping = _simulation.State == PetState.Sleeping,
                PetSize = _simulation.PetSize,
                StatusText = status,
                TotalBubblesPopped = _simulation.TotalBubblesPopped,
                BestBubbleCombo = _simulation.BestBubbleCombo,
                PomodoroPreset = _pomodoroPreset,
                PomodoroCustomMinutes = _pomodoroCustomMinutes,
                PomodoroPhase = _pomodoroPhase,
                PomodoroRunning = _pomodoroRunning,
                PomodoroRemainingSeconds = _pomodoroRemainingSeconds,
                HydrationEnabled = _hydrationEnabled,
                HydrationInterval = _hydrationInterval,
                ScreenCount = _simulation.ScreenBounds.Count,
                CareSystemEnabled = _simulation.IsCareSystemEnabled,
                AgingEnabled = _simulation.IsAgingEnabled,
                PersonalityBadge = _simulation.Personality.Badge(),
                MoodLabel = _simulation.CurrentMood.Label(),
                LifeStageLabel = _simulation.LifeStage.Label(),
                StageProgressPercent = stagePct,
                Generation = _simulation.Generation,
                Hunger = _simulation.Hunger,
                Happiness = _simulation.Happiness,
                SpeechBubblesEnabled = _simulation.AreSpeechBubblesEnabled,
                SpeechBubbleSize = _simulation.SpeechBubbleSize,
                EdgeOnlyMode = _simulation.IsEdgeOnlyMode,
                MinimalistMode = _simulation.IsMinimalistMode,
                PowerSaverMode = _simulation.IsPowerSaverMode,
                HotKeysEnabled = _hotKeysEnabled,
                HotKeysRegisteredCount = HotKeyManager.Shared.RegisteredCount,
                UIScale = _uiScale,
                CurrentMorph = _simulation.Morph,
                DiscoveredMorphs = PetPreferences.Shared.DiscoveredMorphs,
                SoundEnabled = SoundManager.Shared.IsEnabled,
                Shells = _simulation.Shells,
                OwnedCosmetics = new HashSet<AxoCosmetic>(_simulation.OwnedCosmetics),
                EquippedCosmetics = new Dictionary<CosmeticSlot, AxoCosmetic>(_simulation.EquippedCosmetics),
                ActivityReactionsEnabled = _simulation.IsActivityReactionsEnabled,
                PetName = _simulation.PetName
            };
        }

        private void SyncUi(bool force = false)
        {
            _simulation.IsFocusModeActive = _pomodoroPhase == PomodoroPhase.Focus && _pomodoroRunning;
            _simulation.IsBreakModeActive = _pomodoroPhase == PomodoroPhase.OnBreak && _pomodoroRunning;
            UpdateTrayTooltip();
            UpdateProductivityTimerState();

            bool panelVis = _controlPanel?.IsVisible == true;
            bool laboVis = _laboWindow?.IsVisible == true;
            bool scVis = _shortcutsWindow?.IsVisible == true;
            if (!force && !panelVis && !laboVis && !scVis) return;

            var snap = BuildUiSnapshot();
            if (force || panelVis) _controlPanel?.ApplySnapshot(snap);
            if (force || laboVis) _laboWindow?.ApplyScale(snap.UIScale);
            if (force || scVis) _shortcutsWindow?.ApplySnapshot(snap);
        }

        // MARK: - Adaptive Simulation Loop

        private void StartLoop(double intervalSeconds)
        {
            if (IsAppPausedBySystem) return;
            _loopTimer?.Stop();
            _currentLoopInterval = intervalSeconds;
            _lastTickTime = _clock.Elapsed.TotalSeconds;

            _loopTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromSeconds(intervalSeconds)
            };
            _loopTimer.Tick += (_, _) => Tick();
            _loopTimer.Start();
        }

        private void StopLoop()
        {
            _loopTimer?.Stop();
            _loopTimer = null;
        }

        private void Tick()
        {
            if (!_isPetVisible || IsAppPausedBySystem) return;

            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastTickTime;
            _lastTickTime = now;

            var globalMouse = Win32Native.GetCursorPositionPx();
            bool canInteract = !_isClickThrough;
            bool anyDragging = _overlayWindows.Any(w => w.CanvasElement.IsCurrentlyDragging);

            if (_isClickThrough)
            {
                foreach (var win in _overlayWindows) win.SetClickThrough(true);
            }
            else if (globalMouse != _lastMousePx || anyDragging || !_simulation.PrefersLowPowerFrameRate)
            {
                _lastMousePx = globalMouse;
                bool overInteractive = _simulation.IsPointInteractive(globalMouse);
                foreach (var win in _overlayWindows)
                {
                    bool inWin = win.ScreenBoundsPx.Contains(globalMouse);
                    bool shouldIgnore = !((inWin && overInteractive) || win.CanvasElement.IsCurrentlyDragging);
                    win.SetClickThrough(shouldIgnore);
                }
            }

            var prevState = _simulation.State;
            _simulation.Update(dt, globalMouse, canInteract && !anyDragging);
            if ((_controlPanel?.IsVisible == true || _laboWindow?.IsVisible == true) && _simulation.State != prevState)
            {
                SyncUi();
            }

            var sig = _simulation.CurrentRenderSignature;
            bool mustRedraw = _lastRenderSignature != sig || sig.HasAnimatedCosmetic || sig.EntityCount > 0 || anyDragging;
            if (mustRedraw)
            {
                _lastRenderSignature = sig;
                var contentRect = _simulation.ContentBoundingRect;
                foreach (var win in _overlayWindows)
                {
                    win.CanvasElement.RefreshIfActive(contentRect);
                }
            }

            double desiredInterval;
            if (_simulation.IsPowerSaverMode)
            {
                desiredInterval = anyDragging
                    ? (1.0 / 30.0)
                    : (_simulation.PrefersLowPowerFrameRate ? (1.0 / 8.0) : (1.0 / 15.0));
            }
            else
            {
                desiredInterval = (!anyDragging && _simulation.PrefersLowPowerFrameRate) ? (1.0 / 20.0) : (1.0 / 60.0);
            }

            if (Math.Abs(desiredInterval - _currentLoopInterval) > 0.005)
            {
                StartLoop(desiredInterval);
            }
        }
    }
}
