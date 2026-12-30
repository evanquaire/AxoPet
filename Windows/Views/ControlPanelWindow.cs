using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AxoPet.Models;
using AxoPet.Services;

namespace AxoPet.Views
{
    /// <summary>
    /// Snapshot of app &amp; simulation state passed to the floating UI panels on sync.
    /// </summary>
    public sealed class PetUiSnapshot
    {
        public bool IsVisible { get; set; } = true;
        public bool IsClickThrough { get; set; }
        public bool IsFollowCursor { get; set; }
        public bool IsSleeping { get; set; }
        public PetSize PetSize { get; set; } = PetSize.Medium;
        public string StatusText { get; set; } = "En train de nager";
        public int TotalBubblesPopped { get; set; }
        public int BestBubbleCombo { get; set; }
        public PomodoroPreset PomodoroPreset { get; set; } = PomodoroPreset.Classic25;
        public int PomodoroCustomMinutes { get; set; } = 25;
        public PomodoroPhase PomodoroPhase { get; set; } = PomodoroPhase.Idle;
        public bool PomodoroRunning { get; set; }
        public int PomodoroRemainingSeconds { get; set; } = 1500;
        public bool HydrationEnabled { get; set; } = true;
        public HydrationInterval HydrationInterval { get; set; } = HydrationInterval.Hour1;
        public int ScreenCount { get; set; } = 1;
        public bool CareSystemEnabled { get; set; } = true;
        public bool AgingEnabled { get; set; }
        public string PersonalityBadge { get; set; } = "🔍 Curieux";
        public string MoodLabel { get; set; } = "Content 😊";
        public string LifeStageLabel { get; set; } = "Adulte 🌸";
        public double StageProgressPercent { get; set; }
        public int Generation { get; set; } = 1;
        public double Hunger { get; set; } = 85;
        public double Happiness { get; set; } = 85;
        public bool SpeechBubblesEnabled { get; set; } = true;
        public SpeechBubbleSize SpeechBubbleSize { get; set; } = SpeechBubbleSize.Medium;
        public bool EdgeOnlyMode { get; set; }
        public bool MinimalistMode { get; set; }
        public bool PowerSaverMode { get; set; }
        public bool HotKeysEnabled { get; set; } = true;
        public int HotKeysRegisteredCount { get; set; }
        public UIScalePreset UIScale { get; set; } = UIScalePreset.Normal;
        public AxoMorph CurrentMorph { get; set; } = AxoMorph.Leucistic;
        public HashSet<AxoMorph> DiscoveredMorphs { get; set; } = new() { AxoMorph.Leucistic };
        public bool SoundEnabled { get; set; } = true;
        public int Shells { get; set; } = AxoEconomy.StartingShells;
        public HashSet<AxoCosmetic> OwnedCosmetics { get; set; } = new();
        public Dictionary<CosmeticSlot, AxoCosmetic> EquippedCosmetics { get; set; } = new();
        public bool ActivityReactionsEnabled { get; set; } = true;
        public string PetName { get; set; } = "AxoPet";

        public string FormattedPomodoroTime =>
            $"{PomodoroRemainingSeconds / 60:00}:{PomodoroRemainingSeconds % 60:00}";
    }

    public sealed class PetUiCallbacks
    {
        public Action? OnFeed { get; set; }
        public Action? OnLaunchPearl { get; set; }
        public Action? OnBubbleRain { get; set; }
        public Action? OnToggleFollow { get; set; }
        public Action? OnToggleSleep { get; set; }
        public Action? OnToggleClickThrough { get; set; }
        public Action? OnToggleVisibility { get; set; }
        public Action<PetSize>? OnSelectSize { get; set; }
        public Action<PomodoroPreset>? OnSelectPomodoroPreset { get; set; }
        public Action<int>? OnSetCustomFocusMinutes { get; set; }
        public Action? OnTogglePomodoro { get; set; }
        public Action? OnStartBreak { get; set; }
        public Action? OnResetPomodoro { get; set; }
        public Action? OnToggleHydration { get; set; }
        public Action<HydrationInterval>? OnSelectHydrationInterval { get; set; }
        public Action? OnTestHydration { get; set; }
        public Action? OnClosePanel { get; set; }
        public Action? OnQuit { get; set; }
        public Action? OnToggleLabo { get; set; }
        public Action? OnToggleShortcuts { get; set; }
        public Action? OnToggleCareSystem { get; set; }
        public Action? OnToggleAging { get; set; }
        public Action? OnToggleSpeechBubbles { get; set; }
        public Action<SpeechBubbleSize>? OnSelectSpeechBubbleSize { get; set; }
        public Action? OnToggleEdgeOnly { get; set; }
        public Action? OnToggleMinimalist { get; set; }
        public Action? OnTogglePowerSaver { get; set; }
        public Action? OnToggleHotKeys { get; set; }
        public Action<UIScalePreset>? OnSelectUIScale { get; set; }
        public Action? OnToggleSound { get; set; }
        public Action<AxoMorph>? OnEquipMorph { get; set; }
        public Action? OnResetAllProgress { get; set; }
        public Action<AxoCosmetic>? OnBuyCosmetic { get; set; }
        public Action<AxoCosmetic>? OnToggleEquipCosmetic { get; set; }
        public Action? OnUnequipAllCosmetics { get; set; }
        public Action? OnToggleActivityReactions { get; set; }
        public Action<string>? OnRenamePet { get; set; }

        // Labo callbacks
        public Action? OnTestSwim { get; set; }
        public Action? OnTestIdle { get; set; }
        public Action? OnTestTurn { get; set; }
        public Action? OnTestTransition { get; set; }
        public Action? OnTestPetted { get; set; }
        public Action? OnTestSpin { get; set; }
        public Action? OnTestEat { get; set; }
        public Action? OnTestSleep { get; set; }
        public Action? OnTestDragged { get; set; }
        public Action? OnTestFocusRead { get; set; }
        public Action? OnTestPageTurn { get; set; }
        public Action? OnTestBreakMug { get; set; }
        public Action? OnTestWave { get; set; }
        public Action? OnTestScreenHop { get; set; }
        public Action? OnTestResetNormal { get; set; }
        public Action<AxoMood>? OnTestMood { get; set; }
        public Action<AxoLifeStage>? OnTestLifeStage { get; set; }
        public Action? OnTestHatch { get; set; }
        public Action? OnTestLagoon { get; set; }
        public Action<MorphRarity?>? OnTestRollMorph { get; set; }
        public Action<int>? OnLabAddShells { get; set; }
        public Action<AppActivityKind>? OnTestActivityReaction { get; set; }
    }

    public sealed class ControlPanelWindow : Window
    {
        private readonly PetUiCallbacks _cb;
        private PetUiSnapshot _snap = new();
        private ControlTab _selectedTab = ControlTab.Games;
        private CosmeticSlot? _shopSlotFilter;
        private bool _confirmingReset;

        private const double BaseWidth = 304.0;
        private const double BaseHeight = 534.0;

        public ControlPanelWindow(PetUiCallbacks callbacks)
        {
            _cb = callbacks;
            Title = "AxoPet";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    _cb.OnClosePanel?.Invoke();
                    e.Handled = true;
                }
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            Win32Native.SetToolWindowStyle(new WindowInteropHelper(this).Handle);
        }

        public void ApplySnapshot(PetUiSnapshot snap)
        {
            bool scaleChanged = snap.UIScale != _snap.UIScale;
            _snap = snap;
            // Don't rebuild and steal keyboard focus while user is actively typing in a TextBox!
            if (!scaleChanged && IsVisible && Keyboard.FocusedElement is TextBox tb && tb.IsDescendantOf(this))
            {
                return;
            }
            double s = snap.UIScale.Factor();
            Width = Math.Round(BaseWidth * s);
            Height = Math.Round(BaseHeight * s);
            RebuildContent(s);
        }

        private void RebuildContent(double s)
        {
            var outer = new Border
            {
                Background = UiTheme.BgBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(16 * s),
                Padding = new Thickness(12 * s, 6 * s, 12 * s, 12 * s)
            };

            var root = new DockPanel { LastChildFill = true };

            var topStack = new StackPanel();
            topStack.Children.Add(UiTheme.MakeDragGrabBar(this, s));
            topStack.Children.Add(BuildHeaderCard(s));
            topStack.Children.Add(BuildTabBar(s));
            DockPanel.SetDock(topStack, Dock.Top);
            root.Children.Add(topStack);

            UIElement body = _selectedTab switch
            {
                ControlTab.Games => BuildGamesTab(s),
                ControlTab.Focus => BuildFocusTab(s),
                ControlTab.Shop => BuildShopTab(s),
                ControlTab.Bestiary => BuildBestiaryTab(s),
                ControlTab.Settings => BuildSettingsTab(s),
                _ => BuildGamesTab(s)
            };
            root.Children.Add(body);

            outer.Child = root;
            Content = outer;
        }

        private UIElement BuildHeaderCard(double s)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Live portrait with active morph & equipped cosmetics (double-click to toggle Labo!)
            var portraitGrid = new Grid { Width = 48 * s, Height = 36 * s };
            if (_snap.EquippedCosmetics.TryGetValue(CosmeticSlot.Accessory, out var acc))
            {
                portraitGrid.Children.Add(UiTheme.MakePixelImage(PixelArtLibrary.Shared.CosmeticImage(acc), 44 * s, 29 * s));
            }
            portraitGrid.Children.Add(UiTheme.MakePixelImage(PixelArtLibrary.Shared.Image(AxoSpriteFrame.Idle0, _snap.CurrentMorph), 44 * s, 29 * s));
            if (_snap.EquippedCosmetics.TryGetValue(CosmeticSlot.Neck, out var neck))
            {
                portraitGrid.Children.Add(UiTheme.MakePixelImage(PixelArtLibrary.Shared.CosmeticImage(neck), 44 * s, 29 * s));
            }
            if (_snap.EquippedCosmetics.TryGetValue(CosmeticSlot.Face, out var face))
            {
                portraitGrid.Children.Add(UiTheme.MakePixelImage(PixelArtLibrary.Shared.CosmeticImage(face), 44 * s, 29 * s));
            }
            if (_snap.EquippedCosmetics.TryGetValue(CosmeticSlot.Hat, out var hat))
            {
                portraitGrid.Children.Add(UiTheme.MakePixelImage(PixelArtLibrary.Shared.CosmeticImage(hat), 44 * s, 29 * s));
            }

            var portraitBox = new Border
            {
                Background = UiTheme.SubCardBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10 * s),
                Child = portraitGrid,
                Cursor = Cursors.Hand,
                ToolTip = "Double-clic pour ouvrir le Labo"
            };
            portraitBox.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ClickCount == 2)
                {
                    _cb.OnToggleLabo?.Invoke();
                    e.Handled = true;
                }
            };
            Grid.SetColumn(portraitBox, 0);
            grid.Children.Add(portraitBox);

            // Title & status
            var info = new StackPanel
            {
                Margin = new Thickness(9 * s, 0, 6 * s, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = _snap.PetName,
                Foreground = UiTheme.WhiteTextBrush,
                FontSize = 13 * s,
                FontWeight = FontWeights.Bold,
                MaxWidth = 110 * s,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            titleRow.Children.Add(new Border
            {
                Background = UiTheme.SubCardBrush,
                CornerRadius = new CornerRadius(6 * s),
                Padding = new Thickness(5 * s, 1 * s, 5 * s, 1 * s),
                Margin = new Thickness(6 * s, 0, 0, 0),
                Child = new TextBlock
                {
                    Text = $"🐚 {_snap.Shells}",
                    Foreground = UiTheme.GoldBrush,
                    FontSize = 10 * s,
                    FontWeight = FontWeights.SemiBold
                }
            });
            info.Children.Add(titleRow);

            string subLine = _snap.PomodoroPhase != PomodoroPhase.Idle
                ? $"{(_snap.PomodoroPhase == PomodoroPhase.OnBreak ? "☕" : "⏱️")} {_snap.FormattedPomodoroTime} · {_snap.StatusText}"
                : _snap.StatusText;
            info.Children.Add(new TextBlock
            {
                Text = subLine,
                Foreground = UiTheme.MutedTextBrush,
                FontSize = 10 * s,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2 * s, 0, 0)
            });

            // Drag window when grabbing header text area
            info.Background = Brushes.Transparent;
            info.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);

            // Close button
            var closeBtn = UiTheme.MakePillButton(
                "✕",
                s,
                () => _cb.OnClosePanel?.Invoke(),
                customBg: UiTheme.SubCardBrush,
                customFg: UiTheme.MutedTextBrush,
                fontSize: 10.5,
                padding: new Thickness(7 * s, 4 * s, 7 * s, 4 * s)
            );
            closeBtn.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(closeBtn, 2);
            grid.Children.Add(closeBtn);

            var card = UiTheme.MakeCard(grid, s, padding: new Thickness(8 * s, 7 * s, 8 * s, 7 * s));
            card.Margin = new Thickness(0, 4 * s, 0, 8 * s);
            return card;
        }

        private UIElement BuildTabBar(double s)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 8 * s) };
            (ControlTab Tab, NavIcon Icon, string Tip)[] tabs =
            {
                (ControlTab.Games, NavIcon.Games, "Jeux & Actions"),
                (ControlTab.Focus, NavIcon.Focus, "Focus & Hydratation"),
                (ControlTab.Shop, NavIcon.Shop, "Boutique cosmétiques"),
                (ControlTab.Bestiary, NavIcon.Bestiary, "Bestiaire (10 races)"),
                (ControlTab.Settings, NavIcon.Settings, "Réglages")
            };

            for (int i = 0; i < tabs.Length; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var (tab, navIcon, tip) = tabs[i];
                bool active = _selectedTab == tab;

                var border = new Border
                {
                    Background = active ? UiTheme.ActiveCardBrush : UiTheme.CardBrush,
                    BorderBrush = active ? UiTheme.AccentPinkBrush : UiTheme.BorderBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9 * s),
                    Padding = new Thickness(0, 6 * s, 0, 6 * s),
                    Margin = new Thickness(i == 0 ? 0 : 2.5 * s, 0, i == tabs.Length - 1 ? 0 : 2.5 * s, 0),
                    Child = UiTheme.MakePixelImage(PixelArtLibrary.Shared.NavIconImage(navIcon), 16 * s, 16 * s),
                    ToolTip = tip
                };

                var btn = new Button
                {
                    Content = border,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Template = UiTheme.CreateBareButtonTemplate()
                };
                var captured = tab;
                btn.Click += (_, _) =>
                {
                    _selectedTab = captured;
                    _confirmingReset = false;
                    RebuildContent(s);
                };
                Grid.SetColumn(btn, i);
                grid.Children.Add(btn);
            }
            return grid;
        }

        // MARK: - Tab 1: Jeux & Actions

        private UIElement BuildGamesTab(double s)
        {
            var stack = new StackPanel();

            if (_snap.CareSystemEnabled)
            {
                var careStack = new StackPanel();
                var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4 * s) };
                var moodTxt = new TextBlock
                {
                    Text = _snap.MoodLabel,
                    Foreground = UiTheme.SoftCyanBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                DockPanel.SetDock(moodTxt, Dock.Right);
                topRow.Children.Add(moodTxt);
                topRow.Children.Add(new TextBlock
                {
                    Text = _snap.PersonalityBadge,
                    Foreground = UiTheme.SoftPinkBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold
                });
                careStack.Children.Add(topRow);
                careStack.Children.Add(UiTheme.MakeProgressBar("🦐 Faim", _snap.Hunger, UiTheme.AccentPinkBrush, s));
                careStack.Children.Add(UiTheme.MakeProgressBar("💖 Humeur", _snap.Happiness, UiTheme.SoftCyanBrush, s));

                var careCard = UiTheme.MakeCard(careStack, s);
                careCard.Margin = new Thickness(0, 0, 0, 7 * s);
                stack.Children.Add(careCard);
            }

            if (_snap.AgingEnabled)
            {
                var ageStack = new StackPanel();
                var ageRow = new DockPanel();
                var genTxt = new TextBlock
                {
                    Text = $"Gén. {_snap.Generation}",
                    Foreground = UiTheme.GoldBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                DockPanel.SetDock(genTxt, Dock.Right);
                ageRow.Children.Add(genTxt);
                ageRow.Children.Add(new TextBlock
                {
                    Text = $"Stade : {_snap.LifeStageLabel}",
                    Foreground = UiTheme.SoftPinkBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold
                });
                ageStack.Children.Add(ageRow);
                ageStack.Children.Add(UiTheme.MakeProgressBar("Croissance", _snap.StageProgressPercent, UiTheme.GoldBrush, s));

                var ageCard = UiTheme.MakeCard(ageStack, s);
                ageCard.Margin = new Thickness(0, 0, 0, 7 * s);
                stack.Children.Add(ageCard);
            }

            // Action Grid (2 columns)
            var actions = new Grid();
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6 * s) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            void AddRow(UIElement left, UIElement? right)
            {
                int r = actions.RowDefinitions.Count;
                actions.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                if (left is FrameworkElement fl) fl.Margin = new Thickness(0, 0, 0, 6 * s);
                Grid.SetRow(left, r);
                Grid.SetColumn(left, 0);
                actions.Children.Add(left);

                if (right != null)
                {
                    if (right is FrameworkElement fr) fr.Margin = new Thickness(0, 0, 0, 6 * s);
                    Grid.SetRow(right, r);
                    Grid.SetColumn(right, 2);
                    actions.Children.Add(right);
                }
                else
                {
                    Grid.SetColumnSpan(left, 3);
                }
            }

            AddRow(
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Feed), $"Nourrir ({AxoEconomy.FoodCost} 🐚)", s, () => _cb.OnFeed?.Invoke()),
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Sparkle), "Lancer perle", s, () => _cb.OnLaunchPearl?.Invoke())
            );
            AddRow(
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Bubbles), "Pluie de bulles", s, () => _cb.OnBubbleRain?.Invoke()),
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Follow), "Suivre curseur", s, () => _cb.OnToggleFollow?.Invoke(), active: _snap.IsFollowCursor)
            );
            AddRow(
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Sleep), _snap.IsSleeping ? "Réveiller" : "Sieste", s, () => _cb.OnToggleSleep?.Invoke(), active: _snap.IsSleeping),
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.ClickThrough), "Clic-traversant", s, () => _cb.OnToggleClickThrough?.Invoke(), active: _snap.IsClickThrough)
            );
            AddRow(
                UiTheme.MakeIconActionButton(PixelArtLibrary.Shared.UIIconImage(UIIcon.Visibility), _snap.IsVisible ? "Cacher l'axolotl" : "Afficher l'axolotl", s, () => _cb.OnToggleVisibility?.Invoke(), active: !_snap.IsVisible),
                null
            );

            stack.Children.Add(actions);

            // Mini-game stats
            var statsGrid = new Grid();
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var poppedTxt = new TextBlock
            {
                Text = $"🫧 Bulles : {_snap.TotalBubblesPopped}",
                Foreground = UiTheme.SoftCyanBrush,
                FontSize = 10.5 * s
            };
            var comboTxt = new TextBlock
            {
                Text = $"🔥 Record : x{_snap.BestBubbleCombo}",
                Foreground = UiTheme.GoldBrush,
                FontSize = 10.5 * s,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(poppedTxt, 0);
            Grid.SetColumn(comboTxt, 1);
            statsGrid.Children.Add(poppedTxt);
            statsGrid.Children.Add(comboTxt);
            stack.Children.Add(UiTheme.MakeCard(statsGrid, s));

            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = stack
            };
        }

        // MARK: - Tab 2: Focus & Hydratation

        private UIElement BuildFocusTab(double s)
        {
            var stack = new StackPanel();

            // Pomodoro card
            var pomoStack = new StackPanel();
            string phaseTitle = _snap.PomodoroPhase switch
            {
                PomodoroPhase.Focus => _snap.PomodoroRunning ? "📖 Mode Focus actif" : "⏸️ Focus en pause",
                PomodoroPhase.OnBreak => "☕ Pause détente",
                _ => "⏱️ Pomodoro Focus"
            };
            pomoStack.Children.Add(new TextBlock
            {
                Text = phaseTitle,
                Foreground = UiTheme.SoftPinkBrush,
                FontSize = 11.5 * s,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            pomoStack.Children.Add(new TextBlock
            {
                Text = _snap.FormattedPomodoroTime,
                Foreground = _snap.PomodoroPhase == PomodoroPhase.OnBreak ? UiTheme.SoftCyanBrush : UiTheme.WhiteTextBrush,
                FontFamily = new FontFamily("Consolas, Segoe UI"),
                FontSize = 28 * s,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4 * s, 0, 8 * s)
            });

            // Presets 15m / 25m / 50m
            var presetsRow = new Grid { Margin = new Thickness(0, 0, 0, 6 * s) };
            for (int i = 0; i < PomodoroPresetExtensions.All.Length; i++)
            {
                presetsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var preset = PomodoroPresetExtensions.All[i];
                bool selected = _snap.PomodoroCustomMinutes == (int)preset;
                var btn = UiTheme.MakePillButton(preset.Label(), s, () => _cb.OnSelectPomodoroPreset?.Invoke(preset), active: selected, fontSize: 10.5);
                btn.Margin = new Thickness(i == 0 ? 0 : 2.5 * s, 0, i == 2 ? 0 : 2.5 * s, 0);
                Grid.SetColumn(btn, i);
                presetsRow.Children.Add(btn);
            }
            pomoStack.Children.Add(presetsRow);

            // Custom minutes input
            var customRow = new Grid { Margin = new Thickness(0, 0, 0, 8 * s) };
            customRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            customRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            customRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            customRow.Children.Add(new TextBlock
            {
                Text = "Durée (min) :",
                Foreground = UiTheme.MutedTextBrush,
                FontSize = 10 * s,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6 * s, 0)
            });

            var customBox = new TextBox
            {
                Text = _snap.PomodoroCustomMinutes.ToString(),
                Background = UiTheme.InputBgBrush,
                Foreground = UiTheme.WhiteTextBrush,
                CaretBrush = UiTheme.SoftPinkBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                FontSize = 11 * s,
                Padding = new Thickness(6 * s, 3 * s, 6 * s, 3 * s),
                MaxLength = 3,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            void ApplyCustom()
            {
                if (int.TryParse(customBox.Text.Trim(), out int mins))
                {
                    _cb.OnSetCustomFocusMinutes?.Invoke(Math.Clamp(mins, 1, 180));
                }
            }
            customBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) ApplyCustom(); };
            Grid.SetColumn(customBox, 1);
            customRow.Children.Add(customBox);

            var okBtn = UiTheme.MakePillButton("OK", s, ApplyCustom, customBg: UiTheme.SubCardBrush, fontSize: 10, padding: new Thickness(10 * s, 4 * s, 10 * s, 4 * s));
            okBtn.Margin = new Thickness(5 * s, 0, 0, 0);
            Grid.SetColumn(okBtn, 2);
            customRow.Children.Add(okBtn);
            pomoStack.Children.Add(customRow);

            // Start / Pause / Break / Reset buttons
            var ctrlRow = new Grid();
            ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var mainBtn = UiTheme.MakePillButton(
                _snap.PomodoroRunning ? "⏸ Pause" : "▶ Focus",
                s,
                () => _cb.OnTogglePomodoro?.Invoke(),
                active: _snap.PomodoroRunning
            );
            Grid.SetColumn(mainBtn, 0);
            ctrlRow.Children.Add(mainBtn);

            var breakBtn = UiTheme.MakePillButton(
                "☕",
                s,
                () => _cb.OnStartBreak?.Invoke(),
                active: _snap.PomodoroPhase == PomodoroPhase.OnBreak && _snap.PomodoroRunning
            );
            breakBtn.Margin = new Thickness(5 * s, 0, 5 * s, 0);
            Grid.SetColumn(breakBtn, 1);
            ctrlRow.Children.Add(breakBtn);

            var resetBtn = UiTheme.MakePillButton("↺", s, () => _cb.OnResetPomodoro?.Invoke(), customBg: UiTheme.SubCardBrush);
            Grid.SetColumn(resetBtn, 2);
            ctrlRow.Children.Add(resetBtn);
            pomoStack.Children.Add(ctrlRow);

            var pomoCard = UiTheme.MakeCard(pomoStack, s);
            pomoCard.Margin = new Thickness(0, 0, 0, 8 * s);
            stack.Children.Add(pomoCard);

            // Hydration card
            var hydroStack = new StackPanel();
            hydroStack.Children.Add(UiTheme.MakeToggleRow("💧 Rappel d'hydratation", _snap.HydrationEnabled, s, () => _cb.OnToggleHydration?.Invoke()));

            var intRow = new Grid { Margin = new Thickness(0, 6 * s, 0, 6 * s) };
            for (int i = 0; i < HydrationIntervalExtensions.All.Length; i++)
            {
                intRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var iv = HydrationIntervalExtensions.All[i];
                var btn = UiTheme.MakePillButton(iv.Label(), s, () => _cb.OnSelectHydrationInterval?.Invoke(iv), active: _snap.HydrationInterval == iv, fontSize: 10.5);
                btn.Margin = new Thickness(i == 0 ? 0 : 2.5 * s, 0, i == 2 ? 0 : 2.5 * s, 0);
                Grid.SetColumn(btn, i);
                intRow.Children.Add(btn);
            }
            hydroStack.Children.Add(intRow);
            hydroStack.Children.Add(UiTheme.MakePillButton("Tester le rappel 💧", s, () => _cb.OnTestHydration?.Invoke(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.SoftCyanBrush, fontSize: 10.5));
            stack.Children.Add(UiTheme.MakeCard(hydroStack, s));

            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = stack
            };
        }

        // MARK: - Tab 3: Boutique (14 Cosmétiques)

        private UIElement BuildShopTab(double s)
        {
            var dock = new DockPanel();

            var topBar = new StackPanel { Margin = new Thickness(0, 0, 0, 6 * s) };
            var infoRow = new DockPanel { Margin = new Thickness(0, 0, 0, 5 * s) };
            if (_snap.EquippedCosmetics.Count > 0)
            {
                var unequipBtn = UiTheme.MakePillButton("Tout retirer", s, () => _cb.OnUnequipAllCosmetics?.Invoke(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.MutedTextBrush, fontSize: 9.5, padding: new Thickness(7 * s, 3 * s, 7 * s, 3 * s));
                DockPanel.SetDock(unequipBtn, Dock.Right);
                infoRow.Children.Add(unequipBtn);
            }
            infoRow.Children.Add(new TextBlock
            {
                Text = $"🛍️ {_snap.OwnedCosmetics.Count}/{AxoCosmeticExtensions.All.Length} · 🐚 {_snap.Shells}",
                Foreground = UiTheme.GoldBrush,
                FontSize = 10.8 * s,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            topBar.Children.Add(infoRow);

            // Slot filters
            var filterRow = new WrapPanel();
            void AddFilter(string label, CosmeticSlot? slot)
            {
                var b = UiTheme.MakePillButton(label, s, () => { _shopSlotFilter = slot; RebuildContent(s); }, active: _shopSlotFilter == slot, fontSize: 9.5, padding: new Thickness(7 * s, 3 * s, 7 * s, 3 * s));
                b.Margin = new Thickness(0, 0, 4 * s, 4 * s);
                filterRow.Children.Add(b);
            }
            AddFilter("Tous", null);
            foreach (var slot in CosmeticSlotExtensions.All) AddFilter(slot.ShortLabel(), slot);
            topBar.Children.Add(filterRow);

            DockPanel.SetDock(topBar, Dock.Top);
            dock.Children.Add(topBar);

            var list = new StackPanel();
            var items = _shopSlotFilter.HasValue
                ? AxoCosmeticExtensions.All.Where(c => c.Slot() == _shopSlotFilter.Value)
                : AxoCosmeticExtensions.All;

            foreach (var cos in items)
            {
                bool owned = _snap.OwnedCosmetics.Contains(cos);
                bool equipped = _snap.EquippedCosmetics.TryGetValue(cos.Slot(), out var eq) && eq == cos;
                bool canAfford = _snap.Shells >= cos.Price();

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var thumb = new Border
                {
                    Width = 38 * s,
                    Height = 32 * s,
                    Background = UiTheme.SubCardBrush,
                    CornerRadius = new CornerRadius(8 * s),
                    Child = UiTheme.MakePixelImage(PixelArtLibrary.Shared.CosmeticPreviewImage(cos), 30 * s, 24 * s)
                };
                Grid.SetColumn(thumb, 0);
                row.Children.Add(thumb);

                var meta = new StackPanel { Margin = new Thickness(8 * s, 0, 6 * s, 0), VerticalAlignment = VerticalAlignment.Center };
                meta.Children.Add(new TextBlock
                {
                    Text = $"{cos.Rarity().BadgeIcon()} {cos.DisplayName()}",
                    Foreground = equipped ? UiTheme.WhiteTextBrush : UiTheme.SoftPinkBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                meta.Children.Add(new TextBlock
                {
                    Text = cos.Lore(),
                    Foreground = UiTheme.MutedTextBrush,
                    FontSize = 9 * s,
                    TextWrapping = TextWrapping.Wrap
                });
                Grid.SetColumn(meta, 1);
                row.Children.Add(meta);

                var captured = cos;
                Button actionBtn;
                if (owned)
                {
                    actionBtn = UiTheme.MakePillButton(
                        equipped ? "Équipé ✓" : "Mettre",
                        s,
                        () => _cb.OnToggleEquipCosmetic?.Invoke(captured),
                        active: equipped,
                        customBg: equipped ? UiTheme.AccentPinkBrush : UiTheme.SubCardBrush,
                        fontSize: 9.8,
                        padding: new Thickness(8 * s, 4 * s, 8 * s, 4 * s)
                    );
                }
                else
                {
                    actionBtn = UiTheme.MakePillButton(
                        $"{cos.Price()} 🐚",
                        s,
                        () => _cb.OnBuyCosmetic?.Invoke(captured),
                        active: false,
                        customBg: canAfford ? UiTheme.SubCardBrush : UiTheme.BgBrush,
                        customFg: canAfford ? UiTheme.GoldBrush : UiTheme.MutedTextBrush,
                        fontSize: 9.8,
                        padding: new Thickness(8 * s, 4 * s, 8 * s, 4 * s)
                    );
                }
                actionBtn.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(actionBtn, 2);
                row.Children.Add(actionBtn);

                var card = UiTheme.MakeCard(row, s, active: equipped, padding: new Thickness(7 * s, 6 * s, 7 * s, 6 * s));
                card.Margin = new Thickness(0, 0, 0, 5 * s);
                list.Children.Add(card);
            }

            dock.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = list
            });
            return dock;
        }

        // MARK: - Tab 4: Bestiaire (10 Races)

        private UIElement BuildBestiaryTab(double s)
        {
            var dock = new DockPanel();
            var header = new TextBlock
            {
                Text = $"📖 Bestiaire · {_snap.DiscoveredMorphs.Count}/{AxoMorphExtensions.All.Length} races découvertes",
                Foreground = UiTheme.SoftPinkBrush,
                FontSize = 11 * s,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6 * s)
            };
            DockPanel.SetDock(header, Dock.Top);
            dock.Children.Add(header);

            var list = new StackPanel();
            foreach (var morph in AxoMorphExtensions.All)
            {
                bool discovered = _snap.DiscoveredMorphs.Contains(morph);
                bool active = _snap.CurrentMorph == morph;

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var sprite = discovered
                    ? PixelArtLibrary.Shared.Image(AxoSpriteFrame.Swim0, morph)
                    : PixelArtLibrary.Shared.SilhouetteImage();
                var preview = new Border
                {
                    Width = 46 * s,
                    Height = 32 * s,
                    Background = UiTheme.SubCardBrush,
                    CornerRadius = new CornerRadius(8 * s),
                    Child = UiTheme.MakePixelImage(sprite, 42 * s, 28 * s)
                };
                Grid.SetColumn(preview, 0);
                row.Children.Add(preview);

                var meta = new StackPanel { Margin = new Thickness(8 * s, 0, 6 * s, 0), VerticalAlignment = VerticalAlignment.Center };
                meta.Children.Add(new TextBlock
                {
                    Text = discovered ? $"{morph.Rarity().BadgeIcon()} {morph.DisplayName()}" : $"{morph.Rarity().BadgeIcon()} ??? ({morph.Rarity().Label()})",
                    Foreground = discovered ? UiTheme.RarityBrush(morph.Rarity()) : UiTheme.MutedTextBrush,
                    FontSize = 10.5 * s,
                    FontWeight = FontWeights.SemiBold
                });
                meta.Children.Add(new TextBlock
                {
                    Text = discovered ? morph.Lore() : "Éclos de nouveaux œufs pour découvrir cette race.",
                    Foreground = UiTheme.MutedTextBrush,
                    FontSize = 9 * s,
                    TextWrapping = TextWrapping.Wrap
                });
                Grid.SetColumn(meta, 1);
                row.Children.Add(meta);

                if (discovered)
                {
                    var captured = morph;
                    var equipBtn = UiTheme.MakePillButton(
                        active ? "Actif ✓" : "Choisir",
                        s,
                        () => _cb.OnEquipMorph?.Invoke(captured),
                        active: active,
                        customBg: active ? UiTheme.AccentPinkBrush : UiTheme.SubCardBrush,
                        fontSize: 9.5,
                        padding: new Thickness(8 * s, 4 * s, 8 * s, 4 * s)
                    );
                    equipBtn.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(equipBtn, 2);
                    row.Children.Add(equipBtn);
                }

                var card = UiTheme.MakeCard(row, s, active: active, padding: new Thickness(7 * s, 6 * s, 7 * s, 6 * s));
                card.Margin = new Thickness(0, 0, 0, 5 * s);
                list.Children.Add(card);
            }

            dock.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = list
            });
            return dock;
        }

        // MARK: - Tab 5: Réglages (3 Catégories + Reset + Labo + Quitter)

        private UIElement BuildSettingsTab(double s)
        {
            var stack = new StackPanel();

            void AddSectionTitle(string title)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = title,
                    Foreground = UiTheme.SoftCyanBrush,
                    FontSize = 10 * s,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(2 * s, 6 * s, 0, 4 * s)
                });
            }

            // 1. Apparence & Confort
            AddSectionTitle("✨ APPARENCE & CONFORT");
            var appear = new StackPanel();

            // Pet name editor
            var nameRow = new Grid { Margin = new Thickness(0, 0, 0, 6 * s) };
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nameBox = new TextBox
            {
                Text = _snap.PetName,
                Background = UiTheme.InputBgBrush,
                Foreground = UiTheme.WhiteTextBrush,
                CaretBrush = UiTheme.SoftPinkBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                FontSize = 10.8 * s,
                Padding = new Thickness(6 * s, 3 * s, 6 * s, 3 * s),
                MaxLength = 18
            };
            nameBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) _cb.OnRenamePet?.Invoke(nameBox.Text); };
            Grid.SetColumn(nameBox, 0);
            nameRow.Children.Add(nameBox);
            var renameBtn = UiTheme.MakePillButton("Nommer", s, () => _cb.OnRenamePet?.Invoke(nameBox.Text), customBg: UiTheme.SubCardBrush, fontSize: 9.8, padding: new Thickness(8 * s, 4 * s, 8 * s, 4 * s));
            renameBtn.Margin = new Thickness(5 * s, 0, 0, 0);
            Grid.SetColumn(renameBtn, 1);
            nameRow.Children.Add(renameBtn);
            appear.Children.Add(nameRow);

            // Pet Size
            appear.Children.Add(new TextBlock { Text = "Taille de l'axolotl", Foreground = UiTheme.MutedTextBrush, FontSize = 9.8 * s, Margin = new Thickness(0, 0, 0, 3 * s) });
            var petSizeRow = new Grid { Margin = new Thickness(0, 0, 0, 6 * s) };
            for (int i = 0; i < PetSizeExtensions.All.Length; i++)
            {
                petSizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var ps = PetSizeExtensions.All[i];
                var b = UiTheme.MakePillButton(ps.Label(), s, () => _cb.OnSelectSize?.Invoke(ps), active: _snap.PetSize == ps, fontSize: 10);
                b.Margin = new Thickness(i == 0 ? 0 : 2 * s, 0, i == 2 ? 0 : 2 * s, 0);
                Grid.SetColumn(b, i);
                petSizeRow.Children.Add(b);
            }
            appear.Children.Add(petSizeRow);

            // UI Scale (Native vector scaling: 85% / 100% / 115% / 130%)
            appear.Children.Add(new TextBlock { Text = "Taille de l'interface", Foreground = UiTheme.MutedTextBrush, FontSize = 9.8 * s, Margin = new Thickness(0, 0, 0, 3 * s) });
            var uiScaleRow = new Grid { Margin = new Thickness(0, 0, 0, 6 * s) };
            for (int i = 0; i < UIScalePresetExtensions.All.Length; i++)
            {
                uiScaleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var preset = UIScalePresetExtensions.All[i];
                var b = UiTheme.MakePillButton(preset.Label(), s, () => _cb.OnSelectUIScale?.Invoke(preset), active: _snap.UIScale == preset, fontSize: 9.8, padding: new Thickness(4 * s, 4 * s, 4 * s, 4 * s));
                b.Margin = new Thickness(i == 0 ? 0 : 2 * s, 0, i == 3 ? 0 : 2 * s, 0);
                Grid.SetColumn(b, i);
                uiScaleRow.Children.Add(b);
            }
            appear.Children.Add(uiScaleRow);

            // Speech bubbles
            appear.Children.Add(UiTheme.MakeToggleRow("💬 Bulles de dialogue", _snap.SpeechBubblesEnabled, s, () => _cb.OnToggleSpeechBubbles?.Invoke()));
            if (_snap.SpeechBubblesEnabled)
            {
                var bSizeRow = new Grid { Margin = new Thickness(0, 3 * s, 0, 5 * s) };
                for (int i = 0; i < SpeechBubbleSizeExtensions.All.Length; i++)
                {
                    bSizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    var bsz = SpeechBubbleSizeExtensions.All[i];
                    var b = UiTheme.MakePillButton($"Bulle {bsz.ShortLabel()}", s, () => _cb.OnSelectSpeechBubbleSize?.Invoke(bsz), active: _snap.SpeechBubbleSize == bsz, fontSize: 9.8);
                    b.Margin = new Thickness(i == 0 ? 0 : 2 * s, 0, i == 2 ? 0 : 2 * s, 0);
                    Grid.SetColumn(b, i);
                    bSizeRow.Children.Add(b);
                }
                appear.Children.Add(bSizeRow);
            }

            appear.Children.Add(UiTheme.MakeToggleRow("📐 Rester sur les bords", _snap.EdgeOnlyMode, s, () => _cb.OnToggleEdgeOnly?.Invoke(), "Garde le centre de l'écran libre"));
            appear.Children.Add(UiTheme.MakeToggleRow("🍃 Mode minimaliste (Zen)", _snap.MinimalistMode, s, () => _cb.OnToggleMinimalist?.Invoke(), "Zéro distraction, nage très calme"));
            appear.Children.Add(UiTheme.MakeToggleRow("🔋 Économie d'énergie", _snap.PowerSaverMode, s, () => _cb.OnTogglePowerSaver?.Invoke(), "15/8 FPS, garde soins & croissance"));
            stack.Children.Add(UiTheme.MakeCard(appear, s));

            // 2. Compagnon & Vie
            AddSectionTitle("🧬 COMPAGNON & VIE");
            var life = new StackPanel();
            life.Children.Add(UiTheme.MakeToggleRow("💖 Humeur & soins", _snap.CareSystemEnabled, s, () => _cb.OnToggleCareSystem?.Invoke()));
            life.Children.Add(UiTheme.MakeToggleRow("🥚 Âge & croissance", _snap.AgingEnabled, s, () => _cb.OnToggleAging?.Invoke()));
            life.Children.Add(UiTheme.MakeToggleRow("🖥️ Réactions aux applis", _snap.ActivityReactionsEnabled, s, () => _cb.OnToggleActivityReactions?.Invoke(), "Jeu, Code, Lecture, Musique, Dessin"));
            life.Children.Add(UiTheme.MakeToggleRow("🔊 Bruitages (SFX)", _snap.SoundEnabled, s, () => _cb.OnToggleSound?.Invoke()));
            stack.Children.Add(UiTheme.MakeCard(life, s));

            // 3. Système & Raccourcis
            AddSectionTitle("⌨️ SYSTÈME & RACCOURCIS");
            var sys = new StackPanel();
            sys.Children.Add(UiTheme.MakeToggleRow("Raccourcis clavier (Ctrl+Alt)", _snap.HotKeysEnabled, s, () => _cb.OnToggleHotKeys?.Invoke(), $"{_snap.HotKeysRegisteredCount}/7 actifs"));
            var scBtn = UiTheme.MakePillButton("Afficher les raccourcis ⌨️", s, () => _cb.OnToggleShortcuts?.Invoke(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.SoftCyanBrush, fontSize: 10.2);
            scBtn.Margin = new Thickness(0, 5 * s, 0, 6 * s);
            sys.Children.Add(scBtn);

            if (!_confirmingReset)
            {
                sys.Children.Add(UiTheme.MakePillButton("🗑️ Repartir à zéro", s, () => { _confirmingReset = true; RebuildContent(s); }, customBg: UiTheme.SubCardBrush, customFg: UiTheme.DangerBrush, fontSize: 10.2));
            }
            else
            {
                var confirmRow = new Grid();
                confirmRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                confirmRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var yesBtn = UiTheme.MakePillButton("Confirmer Reset", s, () => { _confirmingReset = false; _cb.OnResetAllProgress?.Invoke(); }, customBg: UiTheme.DangerBrush, customFg: UiTheme.WhiteTextBrush, fontSize: 9.8);
                yesBtn.Margin = new Thickness(0, 0, 3 * s, 0);
                var noBtn = UiTheme.MakePillButton("Annuler", s, () => { _confirmingReset = false; RebuildContent(s); }, customBg: UiTheme.SubCardBrush, fontSize: 9.8);
                noBtn.Margin = new Thickness(3 * s, 0, 0, 0);
                Grid.SetColumn(yesBtn, 0);
                Grid.SetColumn(noBtn, 1);
                confirmRow.Children.Add(yesBtn);
                confirmRow.Children.Add(noBtn);
                sys.Children.Add(confirmRow);
            }
            stack.Children.Add(UiTheme.MakeCard(sys, s));

            // Footer: discreet v6.0 Labo trigger + Quit
            var footer = new DockPanel { Margin = new Thickness(2 * s, 8 * s, 2 * s, 2 * s) };
            var quitBtn = UiTheme.MakePillButton("Quitter", s, () => _cb.OnQuit?.Invoke(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.DangerBrush, fontSize: 10, padding: new Thickness(10 * s, 4 * s, 10 * s, 4 * s));
            DockPanel.SetDock(quitBtn, Dock.Right);
            footer.Children.Add(quitBtn);

            var verBtn = UiTheme.MakePillButton($"v6.0 Windows · {_snap.ScreenCount} écran(s)", s, () => _cb.OnToggleLabo?.Invoke(), customBg: Brushes.Transparent, customFg: UiTheme.MutedTextBrush, fontSize: 9.8, padding: new Thickness(4 * s, 3 * s, 4 * s, 3 * s));
            verBtn.HorizontalAlignment = HorizontalAlignment.Left;
            verBtn.ToolTip = "Cliquer pour ouvrir le Labo de test";
            footer.Children.Add(verBtn);
            stack.Children.Add(footer);

            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = stack
            };
        }
    }
}
