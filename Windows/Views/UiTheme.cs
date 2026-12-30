using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AxoPet.Models;

namespace AxoPet.Views
{
    public enum ControlTab
    {
        Games,
        Focus,
        Shop,
        Bestiary,
        Settings
    }

    /// <summary>
    /// Shared dark-plum / pastel-pink palette and crisp vector UI builders for AxoPet Windows panels.
    /// </summary>
    internal static class UiTheme
    {
        public static readonly SolidColorBrush BgBrush = Freeze(Color.FromRgb(37, 33, 48));
        public static readonly SolidColorBrush CardBrush = Freeze(Color.FromRgb(49, 43, 63));
        public static readonly SolidColorBrush ActiveCardBrush = Freeze(Color.FromRgb(65, 42, 68));
        public static readonly SolidColorBrush SubCardBrush = Freeze(Color.FromRgb(61, 51, 79));
        public static readonly SolidColorBrush BorderBrush = Freeze(Color.FromRgb(75, 64, 93));
        public static readonly SolidColorBrush AccentPinkBrush = Freeze(Color.FromRgb(225, 89, 140));
        public static readonly SolidColorBrush SoftPinkBrush = Freeze(Color.FromRgb(255, 224, 238));
        public static readonly SolidColorBrush SoftCyanBrush = Freeze(Color.FromRgb(156, 216, 247));
        public static readonly SolidColorBrush MutedTextBrush = Freeze(Color.FromRgb(175, 162, 197));
        public static readonly SolidColorBrush WhiteTextBrush = Freeze(Color.FromRgb(250, 244, 252));
        public static readonly SolidColorBrush GoldBrush = Freeze(Color.FromRgb(255, 214, 102));
        public static readonly SolidColorBrush GreenBrush = Freeze(Color.FromRgb(118, 224, 168));
        public static readonly SolidColorBrush DangerBrush = Freeze(Color.FromRgb(235, 92, 108));
        public static readonly SolidColorBrush GrabHandleBrush = Freeze(Color.FromArgb(80, 255, 255, 255));
        public static readonly SolidColorBrush InputBgBrush = Freeze(Color.FromRgb(30, 26, 41));

        public static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush RarityBrush(MorphRarity rarity) => rarity switch
        {
            MorphRarity.Rare => SoftCyanBrush,
            MorphRarity.Legendary => GoldBrush,
            _ => MutedTextBrush
        };

        public static Image MakePixelImage(BitmapSource source, double width, double height)
        {
            var img = new Image
            {
                Source = source,
                Width = width,
                Height = height,
                Stretch = Stretch.Uniform,
                SnapsToDevicePixels = true
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
            return img;
        }

        public static Border MakeCard(UIElement child, double s, bool active = false, Thickness? padding = null)
        {
            return new Border
            {
                Background = active ? ActiveCardBrush : CardBrush,
                BorderBrush = active ? AccentPinkBrush : BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10 * s),
                Padding = padding ?? new Thickness(9 * s, 7 * s, 9 * s, 7 * s),
                Child = child
            };
        }

        public static Button MakePillButton(
            string text,
            double s,
            Action onClick,
            bool active = false,
            Brush? customBg = null,
            Brush? customFg = null,
            double fontSize = 11.0,
            Thickness? padding = null)
        {
            var border = new Border
            {
                Background = customBg ?? (active ? AccentPinkBrush : CardBrush),
                BorderBrush = active ? AccentPinkBrush : BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8 * s),
                Padding = padding ?? new Thickness(8 * s, 5 * s, 8 * s, 5 * s),
                Child = new TextBlock
                {
                    Text = text,
                    Foreground = customFg ?? (active ? WhiteTextBrush : SoftPinkBrush),
                    FontSize = fontSize * s,
                    FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };

            var btn = new Button
            {
                Content = border,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                Template = CreateBareButtonTemplate()
            };
            btn.Click += (_, _) => onClick();
            return btn;
        }

        public static Button MakeIconActionButton(
            BitmapSource icon,
            string label,
            double s,
            Action onClick,
            bool active = false)
        {
            var stack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            var img = MakePixelImage(icon, 15 * s, 15 * s);
            img.Margin = new Thickness(0, 0, 6 * s, 0);
            stack.Children.Add(img);
            stack.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = active ? WhiteTextBrush : SoftPinkBrush,
                FontSize = 10.8 * s,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            var border = new Border
            {
                Background = active ? ActiveCardBrush : CardBrush,
                BorderBrush = active ? AccentPinkBrush : BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9 * s),
                Padding = new Thickness(8 * s, 6 * s, 8 * s, 6 * s),
                Child = stack
            };

            var btn = new Button
            {
                Content = border,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Template = CreateBareButtonTemplate()
            };
            btn.Click += (_, _) => onClick();
            return btn;
        }

        public static Grid MakeToggleRow(string label, bool isOn, double s, Action onToggle, string? subtitle = null)
        {
            var grid = new Grid { Margin = new Thickness(0, 2.5 * s, 0, 2.5 * s) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = SoftPinkBrush,
                FontSize = 11 * s,
                FontWeight = FontWeights.Medium,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (!string.IsNullOrEmpty(subtitle))
            {
                textStack.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Foreground = MutedTextBrush,
                    FontSize = 9.2 * s
                });
            }
            Grid.SetColumn(textStack, 0);
            grid.Children.Add(textStack);

            var pill = MakePillButton(
                isOn ? "ON" : "OFF",
                s,
                onToggle,
                active: isOn,
                customBg: isOn ? AccentPinkBrush : SubCardBrush,
                customFg: isOn ? WhiteTextBrush : MutedTextBrush,
                fontSize: 9.8,
                padding: new Thickness(10 * s, 3 * s, 10 * s, 3 * s)
            );
            pill.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pill, 1);
            grid.Children.Add(pill);

            return grid;
        }

        public static Grid MakeProgressBar(string label, double percent, Brush fillBrush, double s)
        {
            var root = new StackPanel { Margin = new Thickness(0, 2 * s, 0, 2 * s) };
            var header = new DockPanel();
            var pctText = new TextBlock
            {
                Text = $"{Math.Round(percent)}%",
                Foreground = MutedTextBrush,
                FontSize = 10 * s,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(pctText, Dock.Right);
            header.Children.Add(pctText);
            header.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = SoftPinkBrush,
                FontSize = 10 * s
            });
            root.Children.Add(header);

            var track = new Border
            {
                Height = 6 * s,
                Background = SubCardBrush,
                CornerRadius = new CornerRadius(3 * s),
                Margin = new Thickness(0, 2 * s, 0, 0),
                ClipToBounds = true
            };
            var innerGrid = new Grid();
            double clamped = Math.Clamp(percent / 100.0, 0.0, 1.0);
            innerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, clamped), GridUnitType.Star) });
            innerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - clamped), GridUnitType.Star) });
            var fill = new Border
            {
                Background = fillBrush,
                CornerRadius = new CornerRadius(3 * s)
            };
            Grid.SetColumn(fill, 0);
            innerGrid.Children.Add(fill);
            track.Child = innerGrid;
            root.Children.Add(track);

            var wrapper = new Grid();
            wrapper.Children.Add(root);
            return wrapper;
        }

        public static UIElement MakeDragGrabBar(Window window, double s)
        {
            var host = new Grid
            {
                Height = 14 * s,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll
            };
            host.Children.Add(new Border
            {
                Width = 42 * s,
                Height = 4 * s,
                CornerRadius = new CornerRadius(2 * s),
                Background = GrabHandleBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            host.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { window.DragMove(); } catch { }
                }
            };
            return host;
        }

        public static ControlTemplate CreateBareButtonTemplate()
        {
            var template = new ControlTemplate(typeof(Button));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            template.VisualTree = presenter;
            return template;
        }
    }
}
