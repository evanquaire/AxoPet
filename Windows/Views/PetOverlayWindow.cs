using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AxoPet.Models;
using AxoPet.Services;
using AxoPet.Simulation;

namespace AxoPet.Views
{
    public sealed class PetCanvasElement : FrameworkElement
    {
        private readonly PetSimulation _sim;
        private readonly Rect _screenBoundsPx;

        private bool _isDraggingPet;
        private double _lastDragTime;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private bool _hadContentOnLastRender;

        public event Action<Point>? ContextMenuRequested;
        public bool IsCurrentlyDragging => _isDraggingPet;

        // Cached brushes & pens for zero per-frame allocations
        private static readonly Brush HitPadBrush = CreateFrozenBrush(Color.FromArgb(1, 0, 0, 0));
        private static readonly Brush BannerFillBrush = CreateFrozenBrush(Color.FromArgb(235, 37, 33, 50));
        private static readonly Pen BannerStrokePen = CreateFrozenPen(Color.FromArgb(192, 225, 89, 140), 1.2);
        private static readonly Brush BannerTextBrush = CreateFrozenBrush(Color.FromArgb(255, 255, 235, 245));
        private static readonly Typeface BannerTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static SolidColorBrush CreateFrozenBrush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Pen CreateFrozenPen(Color c, double thickness)
        {
            var p = new Pen(CreateFrozenBrush(c), thickness);
            p.Freeze();
            return p;
        }

        public PetCanvasElement(PetSimulation simulation, Rect screenBoundsPx)
        {
            _sim = simulation;
            _screenBoundsPx = screenBoundsPx;
            SnapsToDevicePixels = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            Focusable = false;
        }

        /// <summary>
        /// Only triggers WPF redraw on monitors that intersect the pet/particles or just became empty!
        /// </summary>
        public void RefreshIfActive(Rect globalContentRectPx)
        {
            bool hasNow = _screenBoundsPx.IntersectsWith(globalContentRectPx);
            if (!hasNow && !_hadContentOnLastRender) return;
            _hadContentOnLastRender = hasNow;
            InvalidateVisual();
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            return new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        protected override void OnRender(DrawingContext dc)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            double invScaleX = dpi.DpiScaleX > 0 ? (1.0 / dpi.DpiScaleX) : 1.0;
            double invScaleY = dpi.DpiScaleY > 0 ? (1.0 / dpi.DpiScaleY) : 1.0;

            // Map virtual physical pixel coordinates directly to this monitor's WPF DIPs
            dc.PushTransform(new ScaleTransform(invScaleX, invScaleY));
            dc.PushTransform(new TranslateTransform(-_screenBoundsPx.Left, -_screenBoundsPx.Top));

            double dScale = _sim.DisplayScale;

            // 1. Floating food items & bouncy pearl toy
            if (_sim.Foods.Count > 0)
            {
                var foodImg = PixelArtLibrary.Shared.Image(ParticleSprite.FoodShrimp);
                double fw = foodImg.PixelWidth * 3.0 * dScale;
                double fh = foodImg.PixelHeight * 3.0 * dScale;
                foreach (var food in _sim.Foods)
                {
                    var rect = new Rect(food.Position.X - fw * 0.5, food.Position.Y - fh * 0.5, fw, fh);
                    if (_screenBoundsPx.IntersectsWith(rect))
                    {
                        dc.DrawImage(foodImg, rect);
                    }
                }
            }

            if (_sim.ToyPearl is ToyPearl pearl)
            {
                var pearlImg = PixelArtLibrary.Shared.Image(ParticleSprite.ToyPearl);
                double pw = pearlImg.PixelWidth * 2.8 * dScale;
                double ph = pearlImg.PixelHeight * 2.8 * dScale;
                var rect = new Rect(pearl.Position.X - pw * 0.5, pearl.Position.Y - ph * 0.5, pw, ph);
                if (_screenBoundsPx.IntersectsWith(rect))
                {
                    dc.DrawImage(pearlImg, rect);
                }
            }

            // 2. Axolotl sprite + 2-layer Cosmetics + Elder Crown
            var sz = _sim.PetFrameSize;
            var petBoundsApprox = new Rect(
                _sim.Position.X - sz.Width,
                _sim.Position.Y - sz.Height,
                sz.Width * 2,
                sz.Height * 2
            );

            if (_screenBoundsPx.IntersectsWith(petBoundsApprox))
            {
                // Sub-perceptual 1/255 alpha hit-pad over the pet hitbox so Win32 layered window alpha testing
                // never drops clicks or drags between gills/legs!
                var hitPad = _sim.PetHitRect;
                hitPad.Inflate(6 * dScale, 6 * dScale);
                dc.DrawRoundedRectangle(HitPadBrush, null, hitPad, 12 * dScale, 12 * dScale);

                var currentFrame = _sim.CurrentSpriteFrame;
                var axoImg = PixelArtLibrary.Shared.Image(currentFrame, _sim.Morph);
                double flipX = _sim.ShouldFlipHorizontally ? -1.0 : 1.0;

                dc.PushTransform(new TranslateTransform(_sim.Position.X, _sim.Position.Y));
                bool pushedRotate = Math.Abs(_sim.RotationAngle) > 0.0001;
                if (pushedRotate)
                {
                    dc.PushTransform(new RotateTransform(_sim.RotationAngle * (180.0 / Math.PI)));
                }
                dc.PushTransform(new ScaleTransform(flipX * _sim.VisualScaleX, _sim.VisualScaleY));

                var drawRect = new Rect(-sz.Width * 0.5, -sz.Height * 0.5, sz.Width, sz.Height);
                double pxScale = sz.Width / PixelArtLibrary.SpriteWidth;
                var headDelta = HeadPixelOffset(currentFrame);
                double t = _sim.ElapsedTime;

                void DrawCosmetic(AxoCosmetic cosmetic)
                {
                    var cosImg = PixelArtLibrary.Shared.CosmeticImage(cosmetic);
                    double dxPx = headDelta.X;
                    double dyPx = headDelta.Y;
                    double extraAlpha = 1.0;
                    double extraScaleY = 1.0;

                    switch (cosmetic)
                    {
                        case AxoCosmetic.AngelWings:
                            switch (currentFrame)
                            {
                                case AxoSpriteFrame.TurnFront:
                                case AxoSpriteFrame.Wave0:
                                case AxoSpriteFrame.Wave1:
                                case AxoSpriteFrame.Coding0:
                                case AxoSpriteFrame.Coding1:
                                case AxoSpriteFrame.Gaming0:
                                case AxoSpriteFrame.Gaming1:
                                    dxPx = -3.0; dyPx = headDelta.Y * 0.5;
                                    break;
                                case AxoSpriteFrame.TurnLeft3Q:
                                    dxPx = 2.0; dyPx = 0;
                                    break;
                                case AxoSpriteFrame.TurnRight3Q:
                                    dxPx = -6.0; dyPx = 0;
                                    break;
                                case AxoSpriteFrame.Read0:
                                case AxoSpriteFrame.Read1:
                                case AxoSpriteFrame.ReadTurn0:
                                case AxoSpriteFrame.ReadTurn1:
                                    dxPx = 2.5; dyPx = 2.5;
                                    break;
                                case AxoSpriteFrame.Sleep0:
                                case AxoSpriteFrame.Sleep1:
                                case AxoSpriteFrame.SleepPop0:
                                    dxPx = 0.5; dyPx = 2.5;
                                    break;
                                case AxoSpriteFrame.SleepPop1:
                                    dxPx = 0.5; dyPx = 1.5;
                                    break;
                                case AxoSpriteFrame.Creative0:
                                case AxoSpriteFrame.Creative1:
                                    dxPx = 7.0; dyPx = -2.0;
                                    break;
                                default:
                                    dxPx = 2.0; dyPx = headDelta.Y * 0.7;
                                    break;
                            }
                            bool isCalm = _sim.State == PetState.Sleeping || _sim.State == PetState.FocusReading ||
                                          _sim.IsMinimalistMode || _sim.IsPowerSaverMode;
                            if (!_sim.IsPowerSaverMode)
                            {
                                double flapSpeed = isCalm ? 1.5 : 7.5;
                                double flapAmp = isCalm ? 0.02 : 0.08;
                                extraScaleY = 1.0 + Math.Sin(t * flapSpeed) * flapAmp;
                                dyPx += Math.Sin(t * flapSpeed) * (isCalm ? 0.1 : 0.45);
                            }
                            break;

                        case AxoCosmetic.CosmicAura:
                            if (currentFrame is AxoSpriteFrame.Read0 or AxoSpriteFrame.Read1 or AxoSpriteFrame.ReadTurn0 or AxoSpriteFrame.ReadTurn1 or AxoSpriteFrame.Sleep0 or AxoSpriteFrame.Sleep1)
                            {
                                dxPx = 1.0; dyPx = 1.5;
                            }
                            else
                            {
                                dxPx = 0; dyPx = 0;
                            }
                            if (!_sim.IsMinimalistMode && !_sim.IsPowerSaverMode)
                            {
                                dyPx += Math.Sin(t * 2.4) * 0.85;
                                extraAlpha = 0.86 + 0.14 * (0.5 + 0.5 * Math.Sin(t * 3.6));
                            }
                            else
                            {
                                extraAlpha = 0.82;
                            }
                            break;

                        case AxoCosmetic.SolarAmulet:
                            extraAlpha = (_sim.IsMinimalistMode || _sim.IsPowerSaverMode)
                                ? 0.95
                                : (0.90 + 0.10 * (0.5 + 0.5 * Math.Sin(t * 4.2)));
                            break;
                    }

                    // WPF Y points DOWN (same as PNG pixels!) -> apply +dyPx directly
                    dc.PushTransform(new TranslateTransform(dxPx * pxScale, dyPx * pxScale));
                    bool pushedScale = Math.Abs(extraScaleY - 1.0) > 0.0001;
                    if (pushedScale) dc.PushTransform(new ScaleTransform(1.0, extraScaleY));
                    bool pushedOpacity = extraAlpha < 0.999;
                    if (pushedOpacity) dc.PushOpacity(extraAlpha);

                    dc.DrawImage(cosImg, drawRect);

                    if (pushedOpacity) dc.Pop();
                    if (pushedScale) dc.Pop();
                    dc.Pop();
                }

                // 2a. Back-layer cosmetics (behind gills & body)
                if (_sim.State != PetState.Egg && _sim.EquippedCosmetics.TryGetValue(CosmeticSlot.Accessory, out var acc))
                {
                    DrawCosmetic(acc);
                }

                // 2b. Axolotl sprite
                dc.DrawImage(axoImg, drawRect);

                // 2c. Front-layer cosmetics (neck, face, hat)
                if (_sim.State != PetState.Egg)
                {
                    bool propBlockingNeck = currentFrame is AxoSpriteFrame.Coding0 or AxoSpriteFrame.Coding1 or AxoSpriteFrame.Gaming0 or AxoSpriteFrame.Gaming1;
                    if (!propBlockingNeck && _sim.EquippedCosmetics.TryGetValue(CosmeticSlot.Neck, out var neck))
                    {
                        DrawCosmetic(neck);
                    }
                    if (_sim.EquippedCosmetics.TryGetValue(CosmeticSlot.Face, out var face))
                    {
                        DrawCosmetic(face);
                    }
                    if (_sim.State != PetState.Sleeping && _sim.EquippedCosmetics.TryGetValue(CosmeticSlot.Hat, out var hat))
                    {
                        DrawCosmetic(hat);
                    }
                }

                // 2d. Wise Elder golden crown (shifted UP -> negative Y in Windows Y-down!)
                if (_sim.IsElderCrownVisible)
                {
                    var crownImg = PixelArtLibrary.Shared.Image(AxoSpriteFrame.ElderCrown);
                    var crownRect = new Rect(
                        -sz.Width * 0.5 - sz.Width * 0.19,
                        -sz.Height * 0.5 - sz.Height * 0.28,
                        sz.Width,
                        sz.Height
                    );
                    dc.PushTransform(new TranslateTransform(headDelta.X * pxScale, headDelta.Y * pxScale));
                    dc.DrawImage(crownImg, crownRect);
                    dc.Pop();
                }

                dc.Pop(); // Scale
                if (pushedRotate) dc.Pop(); // Rotate
                dc.Pop(); // Translate
            }

            // 3. Particles (bubbles, pop bursts, hearts, sleep Z, sparkles)
            foreach (var p in _sim.Particles)
            {
                ParticleSprite sprite;
                double scale;
                double alpha = 1.0;

                switch (p.Kind)
                {
                    case ParticleKind.Bubble:
                        sprite = p.BubbleSizeIndex switch
                        {
                            0 => ParticleSprite.BubbleSmall,
                            1 => ParticleSprite.BubbleMedium,
                            _ => ParticleSprite.BubbleLarge
                        };
                        scale = 2.6;
                        if (p.Age > p.Lifetime - 0.6) alpha = Math.Max(0, (p.Lifetime - p.Age) / 0.6);
                        break;
                    case ParticleKind.PopBurst:
                        sprite = ParticleSprite.PopBurst;
                        scale = 2.8;
                        alpha = Math.Max(0, 1.0 - p.Age / p.Lifetime);
                        break;
                    case ParticleKind.Heart:
                        sprite = ParticleSprite.Heart;
                        scale = 2.4;
                        alpha = Math.Max(0, 1.0 - (p.Age / p.Lifetime) * 0.9);
                        break;
                    case ParticleKind.SleepZ:
                        sprite = ParticleSprite.SleepZ;
                        scale = 2.5;
                        alpha = Math.Max(0, 1.0 - p.Age / p.Lifetime);
                        break;
                    default:
                        sprite = p.IsGoldSparkle ? ParticleSprite.SparkleGold : ParticleSprite.SparkleCyan;
                        scale = 2.2;
                        alpha = Math.Max(0, Math.Sin((p.Age / p.Lifetime) * Math.PI));
                        break;
                }

                var img = PixelArtLibrary.Shared.Image(sprite);
                double w = img.PixelWidth * scale * dScale;
                double h = img.PixelHeight * scale * dScale;
                var rect = new Rect(p.Position.X - w * 0.5, p.Position.Y - h * 0.5, w, h);
                if (!_screenBoundsPx.IntersectsWith(rect)) continue;

                dc.PushOpacity(alpha);
                dc.DrawImage(img, rect);
                dc.Pop();
            }

            // 4. Discreet floating speech banner
            if (_sim.AreSpeechBubblesEnabled && _sim.SpeechBanner is PetSpeechBanner banner &&
                _sim.SpeechBannerHitRect is Rect bannerRect && _screenBoundsPx.IntersectsWith(bannerRect))
            {
                double radius = bannerRect.Height * 0.42;
                dc.DrawRoundedRectangle(BannerFillBrush, BannerStrokePen, bannerRect, radius, radius);

                var ft = new FormattedText(
                    banner.Text,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    BannerTypeface,
                    _sim.SpeechBubbleSize.FontSize() * dScale,
                    BannerTextBrush,
                    1.0
                );
                var textPos = new Point(
                    bannerRect.Left + (bannerRect.Width - ft.Width) * 0.5,
                    bannerRect.Top + (bannerRect.Height - ft.Height) * 0.5
                );
                dc.DrawText(ft, textPos);
            }

            dc.Pop(); // Translate (-screenOrigin)
            dc.Pop(); // Scale (1/dpi)
        }

        // MARK: - Mouse Events (Global Virtual Physical Pixels for Seamless Multi-Monitor Dragging)

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var point = Win32Native.GetCursorPositionPx();

            if (_sim.TryDismissSpeechBanner(point))
            {
                e.Handled = true;
                return;
            }
            if (_sim.TryPopBubble(point))
            {
                e.Handled = true;
                return;
            }

            var hit = _sim.PetHitRect;
            hit.Inflate(8 * _sim.DisplayScale, 8 * _sim.DisplayScale);
            if (hit.Contains(point))
            {
                if (e.ClickCount == 2)
                {
                    _sim.TriggerHappySpin();
                    e.Handled = true;
                    return;
                }
                _isDraggingPet = true;
                _lastDragTime = _clock.Elapsed.TotalSeconds;
                _sim.BeginDrag(point);
                CaptureMouse();
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDraggingPet) return;
            var point = Win32Native.GetCursorPositionPx();
            double now = _clock.Elapsed.TotalSeconds;
            double dt = Math.Max(0.008, now - _lastDragTime);
            _lastDragTime = now;
            _sim.UpdateDrag(point, dt);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_isDraggingPet)
            {
                _isDraggingPet = false;
                ReleaseMouseCapture();
                _sim.EndDrag();
                e.Handled = true;
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_isDraggingPet)
            {
                _isDraggingPet = false;
                _sim.EndDrag();
            }
        }

        protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonDown(e);
            var point = Win32Native.GetCursorPositionPx();
            var hit = _sim.PetHitRect;
            hit.Inflate(10 * _sim.DisplayScale, 10 * _sim.DisplayScale);
            if (hit.Contains(point))
            {
                ContextMenuRequested?.Invoke(point);
                e.Handled = true;
            }
        }

        /// <summary>
        /// Exact per-frame head anchor offset (in 48x32 art pixels, +x right, +y down) relative to Idle0.
        /// Keeps hats, glasses, masks, mustaches and necklaces locked to the axolotl's head in EVERY animation!
        /// </summary>
        public static Point HeadPixelOffset(AxoSpriteFrame frame) => frame switch
        {
            AxoSpriteFrame.Swim2 => new Point(0, 0.5),
            AxoSpriteFrame.Idle1 => new Point(0, 1.0),
            AxoSpriteFrame.Idle3 => new Point(0, -1.0),
            AxoSpriteFrame.Happy0 => new Point(0, -1.0),
            AxoSpriteFrame.Happy1 => new Point(0, 1.0),
            AxoSpriteFrame.Dragged0 or AxoSpriteFrame.Dragged1 or AxoSpriteFrame.Dragged2 or AxoSpriteFrame.Dragged3 => new Point(0, -1.0),
            AxoSpriteFrame.Sleep0 or AxoSpriteFrame.Sleep1 or AxoSpriteFrame.SleepPop0 => new Point(0.5, 2.5),
            AxoSpriteFrame.SleepPop1 => new Point(0.5, 1.5),
            AxoSpriteFrame.TurnLeft3Q => new Point(5.5, 0),
            AxoSpriteFrame.TurnFront => new Point(10.0, 0),
            AxoSpriteFrame.TurnRight3Q => new Point(14.0, 0),
            AxoSpriteFrame.Read0 or AxoSpriteFrame.ReadTurn0 or AxoSpriteFrame.ReadTurn1 => new Point(3.5, 3.0),
            AxoSpriteFrame.Read1 => new Point(3.5, 3.5),
            AxoSpriteFrame.BreakChill0 => new Point(1.0, -0.5),
            AxoSpriteFrame.BreakChill1 => new Point(2.0, 0.5),
            AxoSpriteFrame.Wave0 => new Point(9.8, 0),
            AxoSpriteFrame.Wave1 => new Point(9.8, 1.0),
            AxoSpriteFrame.MoodHungry0 or AxoSpriteFrame.MoodHungry1 => new Point(-0.5, -0.5),
            AxoSpriteFrame.Gaming0 or AxoSpriteFrame.Gaming1 or AxoSpriteFrame.Coding0 or AxoSpriteFrame.Coding1 => new Point(10.0, 0),
            AxoSpriteFrame.Creative0 or AxoSpriteFrame.Creative1 => new Point(11.0, -3.0),
            AxoSpriteFrame.Music0 => new Point(0, -1.0),
            AxoSpriteFrame.Music1 => new Point(0, 1.0),
            _ => new Point(0, 0)
        };
    }

    public sealed class PetOverlayWindow : Window
    {
        public Rect ScreenBoundsPx { get; }
        public PetCanvasElement CanvasElement { get; }

        private IntPtr _hwnd;
        private bool _isClickThrough = true;

        public PetOverlayWindow(Rect screenBoundsPx, PetSimulation simulation)
        {
            ScreenBoundsPx = screenBoundsPx;
            Title = "AxoPet Overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;

            // Initial approximate DIP size (refined to exact physical pixels in OnSourceInitialized)
            double scale = Math.Max(0.75, simulation.DisplayScale);
            Left = screenBoundsPx.Left / scale;
            Top = screenBoundsPx.Top / scale;
            Width = screenBoundsPx.Width / scale;
            Height = screenBoundsPx.Height / scale;

            CanvasElement = new PetCanvasElement(simulation, screenBoundsPx);
            Content = CanvasElement;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _hwnd = new WindowInteropHelper(this).Handle;
            Win32Native.ConfigureOverlayWindowStyles(_hwnd, clickThrough: true);
            _isClickThrough = true;
            PositionToExactMonitorPixels();
        }

        public void PositionToExactMonitorPixels()
        {
            if (_hwnd == IntPtr.Zero) return;
            Win32Native.SetWindowPos(
                _hwnd,
                Win32Native.HWND_TOPMOST,
                (int)Math.Round(ScreenBoundsPx.Left),
                (int)Math.Round(ScreenBoundsPx.Top),
                (int)Math.Round(ScreenBoundsPx.Width),
                (int)Math.Round(ScreenBoundsPx.Height),
                Win32Native.SWP_NOACTIVATE
            );
        }

        public void SetClickThrough(bool clickThrough)
        {
            if (_hwnd == IntPtr.Zero || _isClickThrough == clickThrough) return;
            _isClickThrough = clickThrough;
            Win32Native.SetClickThrough(_hwnd, clickThrough);
        }
    }
}
