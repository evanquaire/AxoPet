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
    public sealed class ShortcutsWindow : Window
    {
        private const double BaseWidth = 286.0;
        private const double BaseHeight = 330.0;

        public ShortcutsWindow()
        {
            Title = "AxoPet Raccourcis";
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

        public void ApplySnapshot(PetUiSnapshot snap)
        {
            double s = snap.UIScale.Factor();
            Width = Math.Round(BaseWidth * s);
            Height = Math.Round(BaseHeight * s);

            var outer = new Border
            {
                Background = UiTheme.BgBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(16 * s),
                Padding = new Thickness(11 * s, 6 * s, 11 * s, 11 * s)
            };

            var stack = new StackPanel();
            stack.Children.Add(UiTheme.MakeDragGrabBar(this, s));

            var hdr = new DockPanel { Margin = new Thickness(0, 2 * s, 0, 8 * s) };
            var close = UiTheme.MakePillButton("✕", s, () => Hide(), customBg: UiTheme.SubCardBrush, customFg: UiTheme.MutedTextBrush, fontSize: 10, padding: new Thickness(7 * s, 3 * s, 7 * s, 3 * s));
            DockPanel.SetDock(close, Dock.Right);
            hdr.Children.Add(close);
            hdr.Children.Add(new TextBlock
            {
                Text = "⌨️ Raccourcis globaux",
                Foreground = UiTheme.WhiteTextBrush,
                FontSize = 12 * s,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(hdr);

            var listStack = new StackPanel();
            foreach (var action in AxoHotKeyActionExtensions.All)
            {
                var row = new DockPanel { Margin = new Thickness(0, 3 * s, 0, 3 * s) };
                var badge = new Border
                {
                    Background = UiTheme.SubCardBrush,
                    BorderBrush = UiTheme.BorderBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6 * s),
                    Padding = new Thickness(6 * s, 2 * s, 6 * s, 2 * s),
                    Child = new TextBlock
                    {
                        Text = action.ShortcutLabel(),
                        Foreground = UiTheme.SoftCyanBrush,
                        FontFamily = new FontFamily("Consolas, Segoe UI"),
                        FontSize = 9.6 * s,
                        FontWeight = FontWeights.SemiBold
                    }
                };
                DockPanel.SetDock(badge, Dock.Right);
                row.Children.Add(badge);
                row.Children.Add(new TextBlock
                {
                    Text = action.Title(),
                    Foreground = UiTheme.SoftPinkBrush,
                    FontSize = 10.2 * s,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                listStack.Children.Add(row);
            }
            stack.Children.Add(UiTheme.MakeCard(listStack, s));

            string status = snap.HotKeysEnabled
                ? $"✅ Actifs ({snap.HotKeysRegisteredCount}/7) · 0 % CPU · AZERTY/QWERTY"
                : "⏸️ Désactivés dans les Réglages";
            stack.Children.Add(new TextBlock
            {
                Text = status,
                Foreground = snap.HotKeysEnabled ? UiTheme.GreenBrush : UiTheme.MutedTextBrush,
                FontSize = 9.5 * s,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8 * s, 0, 0)
            });

            outer.Child = stack;
            Content = outer;
        }
    }
}
