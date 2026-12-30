using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AxoPet.Models;
using AxoPet.Services;

namespace AxoPet.Views
{
    public sealed class LaboWindow : Window
    {
        private readonly PetUiCallbacks _cb;
        private UIScalePreset? _appliedScale;
        private const double BaseWidth = 292.0;
        private const double BaseHeight = 552.0;

        public LaboWindow(PetUiCallbacks callbacks)
        {
            _cb = callbacks;
            Title = "AxoPet Labo";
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
                    Hide();
                    e.Handled = true;
                }
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            Win32Native.SetToolWindowStyle(new WindowInteropHelper(this).Handle);
        }

        public void ApplyScale(UIScalePreset scale)
        {
            if (_appliedScale == scale && Content != null) return;
            _appliedScale = scale;
            double s = scale.Factor();
            Width = Math.Round(BaseWidth * s);
            Height = Math.Round(BaseHeight * s);
            Rebuild(s);
        }

        private void Rebuild(double s)
        {
            var outer = new Border
            {
                Background = UiTheme.BgBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(16 * s),
                Padding = new Thickness(11 * s, 6 * s, 11 * s, 11 * s)
            };

            var dock = new DockPanel();
            var top = new StackPanel();
            top.Children.Add(UiTheme.MakeDragGrabBar(this, s));

            var hdr = new DockPanel { Margin = new Thickness(0, 2 * s, 0, 8 * s) };
            var close = UiTheme.MakePillButton("✕", s, () => Hide(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.MutedTextBrush, fontSize: 10, padding: new Thickness(7 * s, 3 * s, 7 * s, 3 * s));
            DockPanel.SetDock(close, Dock.Right);
            hdr.Children.Add(close);
            hdr.Children.Add(new TextBlock
            {
                Text = "🧪 Labo d'animations",
                Foreground = UiTheme.WhiteTextBrush,
                FontSize = 12.5 * s,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            top.Children.Add(hdr);
            DockPanel.SetDock(top, Dock.Top);
            dock.Children.Add(top);

            var stack = new StackPanel();

            void AddCategory(string title, (string Label, Action Click)[] buttons)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = title,
                    Foreground = UiTheme.SoftCyanBrush,
                    FontSize = 9.8 * s,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(2 * s, 5 * s, 0, 3 * s)
                });
                var wrap = new WrapPanel();
                foreach (var (label, click) in buttons)
                {
                    var b = UiTheme.MakePillButton(label, s, click, customBg: UiTheme.CardBrush, fontSize: 9.8, padding: new Thickness(7 * s, 4 * s, 7 * s, 4 * s));
                    b.Margin = new Thickness(0, 0, 4 * s, 4 * s);
                    wrap.Children.Add(b);
                }
                stack.Children.Add(wrap);
            }

            AddCategory("🌊 MOUVEMENTS", new (string, Action)[]
            {
                ("Nage", () => _cb.OnTestSwim?.Invoke()),
                ("Flotte", () => _cb.OnTestIdle?.Invoke()),
                ("Demi-tour", () => _cb.OnTestTurn?.Invoke()),
                ("Transition", () => _cb.OnTestTransition?.Invoke()),
                ("Porté", () => _cb.OnTestDragged?.Invoke()),
                ("Normal ↺", () => _cb.OnTestResetNormal?.Invoke())
            });

            AddCategory("💖 INTERACTIONS & FOCUS", new (string, Action)[]
            {
                ("Câlin", () => _cb.OnTestPetted?.Invoke()),
                ("Looping", () => _cb.OnTestSpin?.Invoke()),
                ("Manger", () => _cb.OnTestEat?.Invoke()),
                ("Sieste", () => _cb.OnTestSleep?.Invoke()),
                ("Lire", () => _cb.OnTestFocusRead?.Invoke()),
                ("Page", () => _cb.OnTestPageTurn?.Invoke()),
                ("Pause ☕", () => _cb.OnTestBreakMug?.Invoke()),
                ("Coucou 👋", () => _cb.OnTestWave?.Invoke()),
                ("Autre écran", () => _cb.OnTestScreenHop?.Invoke())
            });

            AddCategory("🖥️ ACTIVITÉS PC (V6)", new (string, Action)[]
            {
                ("🎮 Jeu", () => _cb.OnTestActivityReaction?.Invoke(AppActivityKind.Gaming)),
                ("💻 Code", () => _cb.OnTestActivityReaction?.Invoke(AppActivityKind.Coding)),
                ("📖 Lecture", () => _cb.OnTestActivityReaction?.Invoke(AppActivityKind.Reading)),
                ("🎵 Musique", () => _cb.OnTestActivityReaction?.Invoke(AppActivityKind.Music)),
                ("🎨 Dessin", () => _cb.OnTestActivityReaction?.Invoke(AppActivityKind.Creative))
            });

            AddCategory("😊 HUMEURS & STADES", new (string, Action)[]
            {
                ("Rayonnant", () => _cb.OnTestMood?.Invoke(AxoMood.Ecstatic)),
                ("Petit creux", () => _cb.OnTestMood?.Invoke(AxoMood.Hungry)),
                ("Boudeur", () => _cb.OnTestMood?.Invoke(AxoMood.Sulky)),
                ("Œuf 🥚", () => _cb.OnTestLifeStage?.Invoke(AxoLifeStage.Egg)),
                ("Éclore", () => _cb.OnTestHatch?.Invoke()),
                ("Bébé", () => _cb.OnTestLifeStage?.Invoke(AxoLifeStage.Baby)),
                ("Jeune", () => _cb.OnTestLifeStage?.Invoke(AxoLifeStage.Junior)),
                ("Adulte", () => _cb.OnTestLifeStage?.Invoke(AxoLifeStage.Adult)),
                ("Sage ✨", () => _cb.OnTestLifeStage?.Invoke(AxoLifeStage.Elder)),
                ("Lagon Étoilé", () => _cb.OnTestLagoon?.Invoke())
            });

            AddCategory("🧬 RACES & ÉCONOMIE", new (string, Action)[]
            {
                ("🎲 Aléatoire", () => _cb.OnTestRollMorph?.Invoke(null)),
                ("● Commun", () => _cb.OnTestRollMorph?.Invoke(MorphRarity.Common)),
                ("💎 Rare", () => _cb.OnTestRollMorph?.Invoke(MorphRarity.Rare)),
                ("🌟 Légendaire", () => _cb.OnTestRollMorph?.Invoke(MorphRarity.Legendary)),
                ("+500 🐚", () => _cb.OnLabAddShells?.Invoke(500)),
                ("+2000 🐚", () => _cb.OnLabAddShells?.Invoke(2000))
            });

            dock.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = stack
            });

            outer.Child = dock;
            Content = outer;
        }
    }
}
