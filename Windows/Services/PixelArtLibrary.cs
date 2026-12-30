using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AxoPet.Models;
using SD = System.Drawing;

namespace AxoPet.Services
{
    public enum AxoSpriteFrame
    {
        Swim0 = 0,
        Swim1 = 1,
        Swim2 = 2,
        Swim3 = 3,
        Swim4 = 4,
        Swim5 = 5,
        Idle0 = 6,
        Idle1 = 7,
        Blink = 8,
        Idle3 = 9,
        Happy0 = 10,
        Happy1 = 11,
        Dragged0 = 12,
        Dragged1 = 13,
        Sleep0 = 14,
        Sleep1 = 15,
        Eat0 = 16,
        TurnLeft3Q = 17,
        TurnFront = 18,
        TurnRight3Q = 19,
        Dragged2 = 20,
        Dragged3 = 21,
        Swim6 = 22,
        Swim7 = 23,
        Transition0 = 24,
        Transition1 = 25,
        Read0 = 26,
        Read1 = 27,
        ReadTurn0 = 28,
        ReadTurn1 = 29,
        BreakChill0 = 30,
        BreakChill1 = 31,
        Wave0 = 32,
        Wave1 = 33,
        Egg0 = 34,
        Egg1 = 35,
        EggCrack = 36,
        MoodHungry0 = 37,
        MoodHungry1 = 38,
        MoodSulky0 = 39,
        MoodSulky1 = 40,
        ElderCrown = 41,
        // V6 Contextual PC Activity frames (loaded from assets/activities_spritesheet.png)
        Gaming0 = 42,
        Gaming1 = 43,
        Coding0 = 44,
        Coding1 = 45,
        Music0 = 46,
        Music1 = 47,
        Creative0 = 48,
        Creative1 = 49,
        SleepPop0 = 50,
        SleepPop1 = 51
    }

    public enum ParticleSprite
    {
        BubbleSmall,
        BubbleMedium,
        BubbleLarge,
        PopBurst,
        Heart,
        SleepZ,
        FoodShrimp,
        ToyPearl,
        FocusGlasses,
        SparkleGold,
        SparkleCyan
    }

    public enum UIIcon
    {
        Feed = 0,
        Bubbles = 1,
        Follow = 2,
        Sleep = 3,
        ClickThrough = 4,
        Visibility = 5,
        Settings = 6,
        Sparkle = 7
    }

    public enum NavIcon
    {
        Games = 0,
        Focus = 1,
        Bestiary = 2,
        Settings = 3,
        Shop = 4
    }

    internal readonly record struct Rgb(byte R, byte G, byte B);

    internal sealed class MorphPalette
    {
        public required Rgb Outline { get; init; }
        public required Rgb Body { get; init; }
        public required Rgb Highlight { get; init; }
        public required Rgb Shadow { get; init; }
        public required Rgb DeepShadow { get; init; }
        public required Rgb GillMid { get; init; }
        public required Rgb GillTip { get; init; }
        public required Rgb GillBase { get; init; }
        public required Rgb TailFin { get; init; }
        public required Rgb TailEdge { get; init; }
        public required Rgb Blush { get; init; }
        public required Rgb Mouth { get; init; }
        public Rgb? PatternDotA { get; init; }
        public Rgb? PatternDotB { get; init; }
    }

    public sealed class PixelArtLibrary
    {
        public const int SpriteWidth = 48;
        public const int SpriteHeight = 32;

        // IMPORTANT: Static dictionaries MUST be declared BEFORE LazyInstance/Shared in C#!
        private static readonly Dictionary<char, (byte R, byte G, byte B, byte A)> ParticlePalette = new()
        {
            ['.'] = (0, 0, 0, 0),
            ['o'] = (90, 44, 70, 255),
            ['u'] = (235, 249, 255, 240),
            ['c'] = (166, 222, 250, 195),
            ['B'] = (106, 176, 219, 235),
            ['h'] = (255, 92, 141, 255),
            ['H'] = (255, 166, 193, 255),
            ['z'] = (130, 174, 235, 255),
            ['Z'] = (205, 228, 255, 255),
            ['r'] = (255, 145, 92, 255),
            ['R'] = (255, 194, 150, 255),
            ['k'] = (184, 78, 44, 255),
            ['v'] = (236, 196, 255, 255),
            ['V'] = (174, 126, 214, 255),
            ['g'] = (52, 46, 68, 255),
            ['l'] = (176, 232, 255, 150),
            ['y'] = (255, 224, 102, 255),
            ['Y'] = (255, 250, 214, 255),
            ['C'] = (112, 248, 255, 255)
        };

        private static readonly Lazy<PixelArtLibrary> LazyInstance = new(() => new PixelArtLibrary());
        public static PixelArtLibrary Shared => LazyInstance.Value;

        private readonly Dictionary<AxoSpriteFrame, BitmapSource> _baseAxoCache = new();
        private readonly Dictionary<AxoMorph, Dictionary<AxoSpriteFrame, BitmapSource>> _morphAxoCache = new();
        private BitmapSource? _silhouetteCache;
        private readonly Dictionary<ParticleSprite, BitmapSource> _particleCache = new();
        private readonly Dictionary<UIIcon, BitmapSource> _uiIconCache = new();
        private readonly Dictionary<NavIcon, BitmapSource> _navIconCache = new();
        private readonly Dictionary<AxoCosmetic, BitmapSource> _cosmeticCache = new();
        private readonly Dictionary<AxoCosmetic, BitmapSource> _cosmeticPreviewCache = new();
        private readonly BitmapSource _placeholder;

        private PixelArtLibrary()
        {
            _placeholder = CreateBitmapFromBgra(new byte[4], 1, 1);
            LoadKritaSpritesheet();
            LoadKritaActivitiesSpritesheet();
            LoadKritaUIIcons();
            LoadKritaNavIcons();
            LoadKritaCosmetics();
            PreloadParticles();
        }

        public BitmapSource UIIconImage(UIIcon icon) => _uiIconCache.GetValueOrDefault(icon, _placeholder);
        public BitmapSource NavIconImage(NavIcon icon) => _navIconCache.GetValueOrDefault(icon, _placeholder);
        public BitmapSource CosmeticImage(AxoCosmetic cosmetic) => _cosmeticCache.GetValueOrDefault(cosmetic, _placeholder);
        public BitmapSource CosmeticPreviewImage(AxoCosmetic cosmetic) => _cosmeticPreviewCache.GetValueOrDefault(cosmetic, CosmeticImage(cosmetic));

        public BitmapSource Image(AxoSpriteFrame frame, AxoMorph morph = AxoMorph.Leucistic)
        {
            if (morph == AxoMorph.Leucistic || frame == AxoSpriteFrame.ElderCrown)
            {
                return _baseAxoCache.GetValueOrDefault(frame, _placeholder);
            }
            if (_morphAxoCache.TryGetValue(morph, out var dict) && dict.TryGetValue(frame, out var cached))
            {
                return cached;
            }
            if (!_baseAxoCache.TryGetValue(frame, out var baseImg))
            {
                return _placeholder;
            }

            var recolored = ApplyMorph(morph, baseImg);
            // Cap cached morphs to 2 in RAM so browsing all 10 races keeps memory tiny
            if (!_morphAxoCache.ContainsKey(morph) && _morphAxoCache.Count >= 2)
            {
                _morphAxoCache.Clear();
            }
            if (!_morphAxoCache.TryGetValue(morph, out var targetDict))
            {
                targetDict = new Dictionary<AxoSpriteFrame, BitmapSource>();
                _morphAxoCache[morph] = targetDict;
            }
            targetDict[frame] = recolored;
            return recolored;
        }

        public BitmapSource SilhouetteImage()
        {
            if (_silhouetteCache != null) return _silhouetteCache;
            if (!_baseAxoCache.TryGetValue(AxoSpriteFrame.Swim0, out var baseImg)) return _placeholder;

            int w = baseImg.PixelWidth;
            int h = baseImg.PixelHeight;
            byte[] bgra = ExtractBgra32(baseImg);
            for (int i = 0; i < bgra.Length; i += 4)
            {
                if (bgra[i + 3] > 20)
                {
                    bgra[i + 0] = 74;  // B
                    bgra[i + 1] = 44;  // G
                    bgra[i + 2] = 56;  // R
                    bgra[i + 3] = 225; // A
                }
            }
            _silhouetteCache = CreateBitmapFromBgra(bgra, w, h);
            return _silhouetteCache;
        }

        public BitmapSource Image(ParticleSprite particle)
        {
            if (_particleCache.TryGetValue(particle, out var cached)) return cached;
            var img = RenderParticle(ParticleGrid(particle));
            _particleCache[particle] = img;
            return img;
        }

        /// <summary>
        /// Crisp pink axolotl tray icon for Windows System Tray (NotifyIcon).
        /// </summary>
        public SD.Icon CreateTrayIcon()
        {
            string[] grid =
            {
                "................",
                ".g............g.",
                "..g..oooooo..g..",
                "g..ooPPPPPPoo..g",
                ".ooPPPPPPPPPPoo.",
                "g.oPPPPPPPPPPo.g",
                ".ooPPooPPooPPoo.",
                "..oPPooPPooPPo..",
                "...oPPPPPPPPo...",
                "...oPPoPPoPPo...",
                "....oPPooPPo....",
                ".....oooooo.....",
                "....oPPPPPPo....",
                "...o.oPPPPo.o...",
                "................",
                "................"
            };

            using var bmp = new SD.Bitmap(16, 16, SD.Imaging.PixelFormat.Format32bppArgb);
            for (int y = 0; y < 16; y++)
            {
                string row = grid[y];
                for (int x = 0; x < 16; x++)
                {
                    SD.Color col = row[x] switch
                    {
                        'o' => SD.Color.FromArgb(255, 90, 44, 70),
                        'P' => SD.Color.FromArgb(255, 250, 185, 209),
                        'g' => SD.Color.FromArgb(255, 225, 89, 140),
                        _ => SD.Color.Transparent
                    };
                    bmp.SetPixel(x, y, col);
                }
            }
            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var temp = SD.Icon.FromHandle(hIcon);
                return (SD.Icon)temp.Clone();
            }
            finally
            {
                Win32Native.DestroyIcon(hIcon);
            }
        }

        // MARK: - Asset Loading

        private static string? LocateAssetFile(string fileName)
        {
            string baseDir = AppContext.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "assets", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "assets", fileName),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "assets", fileName))
            };
            foreach (var path in candidates)
            {
                if (File.Exists(path)) return path;
            }
            return null;
        }

        private static Stream? OpenEmbeddedAsset(string fileName)
        {
            var asm = Assembly.GetExecutingAssembly();
            var direct = asm.GetManifestResourceStream($"assets/{fileName}");
            if (direct != null) return direct;

            foreach (var name in asm.GetManifestResourceNames())
            {
                if (name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    return asm.GetManifestResourceStream(name);
                }
            }
            return null;
        }

        private static BitmapSource? LoadPngBgra32(string fileName)
        {
            // 1. Prefer embedded resource inside AxoPet.exe (zero external files required!)
            using var resStream = OpenEmbeddedAsset(fileName);
            if (resStream != null)
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.StreamSource = resStream;
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                bi.Freeze();

                var converted = new FormatConvertedBitmap(bi, PixelFormats.Bgra32, null, 0);
                converted.Freeze();
                return converted;
            }

            // 2. Fallback to disk file during local dev
            string? path = LocateAssetFile(fileName);
            if (path == null) return null;

            var diskBi = new BitmapImage();
            diskBi.BeginInit();
            diskBi.UriSource = new Uri(path, UriKind.Absolute);
            diskBi.CacheOption = BitmapCacheOption.OnLoad;
            diskBi.EndInit();
            diskBi.Freeze();

            var diskConverted = new FormatConvertedBitmap(diskBi, PixelFormats.Bgra32, null, 0);
            diskConverted.Freeze();
            return diskConverted;
        }

        private static BitmapSource CropFrozen(BitmapSource sheet, Int32Rect rect)
        {
            int x = Math.Clamp(rect.X, 0, Math.Max(0, sheet.PixelWidth - 1));
            int y = Math.Clamp(rect.Y, 0, Math.Max(0, sheet.PixelHeight - 1));
            int w = Math.Clamp(rect.Width, 1, Math.Max(1, sheet.PixelWidth - x));
            int h = Math.Clamp(rect.Height, 1, Math.Max(1, sheet.PixelHeight - y));
            var cropped = new CroppedBitmap(sheet, new Int32Rect(x, y, w, h));
            cropped.Freeze();
            return cropped;
        }

        private void LoadKritaSpritesheet()
        {
            var sheet = LoadPngBgra32("axolotl_spritesheet.png");
            if (sheet == null) return;

            foreach (AxoSpriteFrame frame in Enum.GetValues<AxoSpriteFrame>())
            {
                int idx = (int)frame;
                if (idx > 41) continue;
                int x = idx * SpriteWidth;
                if (x + SpriteWidth <= sheet.PixelWidth && SpriteHeight <= sheet.PixelHeight)
                {
                    _baseAxoCache[frame] = CropFrozen(sheet, new Int32Rect(x, 0, SpriteWidth, SpriteHeight));
                }
            }
        }

        private void LoadKritaActivitiesSpritesheet()
        {
            var sheet = LoadPngBgra32("activities_spritesheet.png");
            if (sheet == null) return;

            AxoSpriteFrame[] frames =
            {
                AxoSpriteFrame.Gaming0, AxoSpriteFrame.Gaming1,
                AxoSpriteFrame.Coding0, AxoSpriteFrame.Coding1,
                AxoSpriteFrame.Music0, AxoSpriteFrame.Music1,
                AxoSpriteFrame.Creative0, AxoSpriteFrame.Creative1,
                AxoSpriteFrame.SleepPop0, AxoSpriteFrame.SleepPop1
            };
            for (int i = 0; i < frames.Length; i++)
            {
                int x = i * SpriteWidth;
                if (x + SpriteWidth <= sheet.PixelWidth && SpriteHeight <= sheet.PixelHeight)
                {
                    _baseAxoCache[frames[i]] = CropFrozen(sheet, new Int32Rect(x, 0, SpriteWidth, SpriteHeight));
                }
            }
        }

        private void LoadKritaCosmetics()
        {
            var sheet = LoadPngBgra32("cosmetics.png");
            if (sheet == null) return;

            foreach (var cos in AxoCosmeticExtensions.All)
            {
                int x = cos.FrameIndex() * SpriteWidth;
                if (x + SpriteWidth <= sheet.PixelWidth && SpriteHeight <= sheet.PixelHeight)
                {
                    var full = CropFrozen(sheet, new Int32Rect(x, 0, SpriteWidth, SpriteHeight));
                    _cosmeticCache[cos] = full;
                    _cosmeticPreviewCache[cos] = CropFrozen(full, cos.PreviewCropRect());
                }
            }
        }

        private void LoadKritaUIIcons()
        {
            var sheet = LoadPngBgra32("ui_icons.png");
            if (sheet == null) return;

            foreach (UIIcon icon in Enum.GetValues<UIIcon>())
            {
                int x = (int)icon * 16;
                if (x + 16 <= sheet.PixelWidth && 16 <= sheet.PixelHeight)
                {
                    _uiIconCache[icon] = CropFrozen(sheet, new Int32Rect(x, 0, 16, 16));
                }
            }
        }

        private void LoadKritaNavIcons()
        {
            var sheet = LoadPngBgra32("nav_icons.png");
            if (sheet == null) return;

            foreach (NavIcon icon in Enum.GetValues<NavIcon>())
            {
                int x = (int)icon * 16;
                if (x + 16 <= sheet.PixelWidth && 16 <= sheet.PixelHeight)
                {
                    _navIconCache[icon] = CropFrozen(sheet, new Int32Rect(x, 0, 16, 16));
                }
            }
        }

        // MARK: - V4 Morph Palette Remapping (Exact 10 Races)

        private static MorphPalette PaletteFor(AxoMorph morph) => morph switch
        {
            AxoMorph.Golden => new MorphPalette
            {
                Outline = new(110, 69, 24), Body = new(255, 224, 122), Highlight = new(255, 246, 196),
                Shadow = new(232, 178, 67), DeepShadow = new(204, 145, 42),
                GillMid = new(255, 134, 54), GillTip = new(255, 182, 92), GillBase = new(201, 82, 27),
                TailFin = new(255, 243, 188), TailEdge = new(245, 196, 86),
                Blush = new(255, 142, 102), Mouth = new(150, 82, 32)
            },
            AxoMorph.Mint => new MorphPalette
            {
                Outline = new(29, 84, 89), Body = new(168, 240, 219), Highlight = new(219, 255, 243),
                Shadow = new(110, 201, 178), DeepShadow = new(82, 171, 152),
                GillMid = new(38, 181, 168), GillTip = new(102, 232, 216), GillBase = new(22, 125, 120),
                TailFin = new(216, 252, 244), TailEdge = new(126, 217, 196),
                Blush = new(255, 158, 182), Mouth = new(42, 118, 116)
            },
            AxoMorph.Pearl => new MorphPalette
            {
                Outline = new(92, 73, 97), Body = new(250, 246, 250), Highlight = new(255, 255, 255),
                Shadow = new(221, 210, 227), DeepShadow = new(196, 182, 204),
                GillMid = new(242, 114, 143), GillTip = new(255, 170, 190), GillBase = new(191, 69, 101),
                TailFin = new(255, 252, 255), TailEdge = new(227, 212, 232),
                Blush = new(255, 150, 172), Mouth = new(148, 86, 118)
            },
            AxoMorph.Melanoid => new MorphPalette
            {
                Outline = new(26, 22, 38), Body = new(78, 70, 102), Highlight = new(118, 108, 148),
                Shadow = new(54, 48, 74), DeepShadow = new(40, 35, 56),
                GillMid = new(133, 82, 217), GillTip = new(182, 138, 255), GillBase = new(83, 43, 153),
                TailFin = new(110, 96, 145), TailEdge = new(70, 58, 99),
                Blush = new(188, 110, 180), Mouth = new(175, 156, 214)
            },
            AxoMorph.Sakura => new MorphPalette
            {
                Outline = new(102, 34, 68), Body = new(255, 212, 229), Highlight = new(255, 242, 248),
                Shadow = new(242, 162, 194), DeepShadow = new(224, 128, 168),
                GillMid = new(214, 51, 108), GillTip = new(255, 128, 172), GillBase = new(150, 25, 71),
                TailFin = new(255, 236, 244), TailEdge = new(245, 142, 184),
                Blush = new(255, 98, 152), Mouth = new(145, 42, 86),
                PatternDotA = new(235, 72, 132), PatternDotB = new(255, 248, 252)
            },
            AxoMorph.Biolum => new MorphPalette
            {
                Outline = new(62, 42, 82), Body = new(255, 174, 148), Highlight = new(255, 225, 204),
                Shadow = new(232, 126, 108), DeepShadow = new(204, 96, 86),
                GillMid = new(34, 216, 245), GillTip = new(168, 248, 255), GillBase = new(0, 148, 194),
                TailFin = new(178, 246, 255), TailEdge = new(54, 220, 248),
                Blush = new(255, 122, 122), Mouth = new(148, 62, 74),
                PatternDotA = new(92, 244, 255), PatternDotB = new(255, 242, 196)
            },
            AxoMorph.Crystal => new MorphPalette
            {
                Outline = new(34, 72, 118), Body = new(174, 226, 255), Highlight = new(237, 250, 255),
                Shadow = new(117, 188, 235), DeepShadow = new(82, 152, 212),
                GillMid = new(61, 154, 240), GillTip = new(222, 248, 255), GillBase = new(29, 95, 168),
                TailFin = new(228, 248, 255), TailEdge = new(126, 206, 252),
                Blush = new(180, 168, 255), Mouth = new(56, 104, 158),
                PatternDotA = new(255, 255, 255), PatternDotB = new(120, 236, 255)
            },
            AxoMorph.Nebula => new MorphPalette
            {
                Outline = new(22, 14, 48), Body = new(54, 38, 106), Highlight = new(126, 86, 224),
                Shadow = new(34, 22, 74), DeepShadow = new(24, 16, 56),
                GillMid = new(240, 70, 200), GillTip = new(112, 248, 255), GillBase = new(133, 33, 156),
                TailFin = new(176, 122, 255), TailEdge = new(102, 236, 255),
                Blush = new(255, 102, 214), Mouth = new(178, 240, 255),
                PatternDotA = new(255, 236, 130), PatternDotB = new(112, 248, 255)
            },
            AxoMorph.Phoenix => new MorphPalette
            {
                Outline = new(104, 26, 18), Body = new(255, 204, 77), Highlight = new(255, 247, 184),
                Shadow = new(235, 130, 38), DeepShadow = new(196, 84, 22),
                GillMid = new(255, 68, 48), GillTip = new(255, 234, 102), GillBase = new(184, 24, 24),
                TailFin = new(255, 234, 120), TailEdge = new(255, 86, 48),
                Blush = new(255, 104, 68), Mouth = new(168, 42, 24),
                PatternDotA = new(255, 252, 210), PatternDotB = new(255, 76, 42)
            },
            _ => new MorphPalette
            {
                Outline = new(90, 44, 70), Body = new(250, 185, 209), Highlight = new(255, 224, 238),
                Shadow = new(231, 144, 178), DeepShadow = new(214, 119, 157),
                GillMid = new(225, 89, 140), GillTip = new(248, 134, 177), GillBase = new(178, 56, 102),
                TailFin = new(252, 230, 240), TailEdge = new(237, 164, 193),
                Blush = new(244, 120, 164), Mouth = new(135, 56, 95)
            }
        };

        private static BitmapSource ApplyMorph(AxoMorph morph, BitmapSource baseImg)
        {
            int w = baseImg.PixelWidth;
            int h = baseImg.PixelHeight;
            byte[] bgra = ExtractBgra32(baseImg);
            var target = PaletteFor(morph);

            (int R, int G, int B, Rgb Dst)[] map =
            {
                (90, 44, 70, target.Outline),
                (250, 185, 209, target.Body),
                (255, 224, 238, target.Highlight),
                (231, 144, 178, target.Shadow),
                (214, 119, 157, target.DeepShadow),
                (225, 89, 140, target.GillMid),
                (248, 134, 177, target.GillTip),
                (178, 56, 102, target.GillBase),
                (252, 230, 240, target.TailFin),
                (237, 164, 193, target.TailEdge),
                (244, 120, 164, target.Blush),
                (135, 56, 95, target.Mouth)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    byte a = bgra[i + 3];
                    if (a < 10) continue;

                    int b = bgra[i + 0];
                    int g = bgra[i + 1];
                    int r = bgra[i + 2];

                    for (int m = 0; m < map.Length; m++)
                    {
                        var (br, bg, bb, dst) = map[m];
                        if (Math.Abs(r - br) <= 14 && Math.Abs(g - bg) <= 14 && Math.Abs(b - bb) <= 14)
                        {
                            Rgb finalCol = dst;
                            if ((br == 250 && bg == 185 && bb == 209) || (br == 252 && bg == 230 && bb == 240))
                            {
                                if (target.PatternDotA is Rgb dotA && ((x * 7 + y * 13) % 23 == 0) && x > 18 && x < 42 && y > 10 && y < 23)
                                {
                                    finalCol = dotA;
                                }
                                else if (target.PatternDotB is Rgb dotB && ((x * 11 + y * 5) % 29 == 0) && x > 16 && x < 43 && y > 11 && y < 22)
                                {
                                    finalCol = dotB;
                                }
                            }
                            bgra[i + 0] = finalCol.B;
                            bgra[i + 1] = finalCol.G;
                            bgra[i + 2] = finalCol.R;
                            break;
                        }
                    }
                }
            }

            return CreateBitmapFromBgra(bgra, w, h);
        }

        private static byte[] ExtractBgra32(BitmapSource source)
        {
            BitmapSource bgraSource = source.Format == PixelFormats.Bgra32
                ? source
                : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            int stride = bgraSource.PixelWidth * 4;
            byte[] pixels = new byte[stride * bgraSource.PixelHeight];
            bgraSource.CopyPixels(pixels, stride, 0);
            return pixels;
        }

        private static BitmapSource CreateBitmapFromBgra(byte[] bgra, int width, int height)
        {
            var wb = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            wb.WritePixels(new Int32Rect(0, 0, width, height), bgra, width * 4, 0);
            wb.Freeze();
            return wb;
        }

        // MARK: - Procedural Pixel Particles

        private void PreloadParticles()
        {
            foreach (ParticleSprite p in Enum.GetValues<ParticleSprite>())
            {
                _particleCache[p] = RenderParticle(ParticleGrid(p));
            }
        }

        private static BitmapSource RenderParticle(string[] grid)
        {
            int height = grid.Length;
            int width = height > 0 ? grid[0].Length : 1;
            byte[] bgra = new byte[width * height * 4];

            for (int y = 0; y < height; y++)
            {
                string row = grid[y];
                for (int x = 0; x < Math.Min(width, row.Length); x++)
                {
                    if (!ParticlePalette.TryGetValue(row[x], out var col)) continue;
                    int idx = (y * width + x) * 4;
                    bgra[idx + 0] = col.B;
                    bgra[idx + 1] = col.G;
                    bgra[idx + 2] = col.R;
                    bgra[idx + 3] = col.A;
                }
            }
            return CreateBitmapFromBgra(bgra, width, height);
        }

        private static string[] ParticleGrid(ParticleSprite particle) => particle switch
        {
            ParticleSprite.BubbleSmall => new[]
            {
                ".BBB.",
                "BuccB",
                "BcccB",
                "BcccB",
                ".BBB."
            },
            ParticleSprite.BubbleMedium => new[]
            {
                "..BBBB..",
                ".BucccB.",
                "BuccccB.",
                "BccccccB",
                "BccccccB",
                "BcccccuB",
                ".BccccB.",
                "..BBBB.."
            },
            ParticleSprite.BubbleLarge => new[]
            {
                "...BBBB...",
                ".BBucccBB.",
                ".BucccccB.",
                "BuccccccB.",
                "BccccccccB",
                "BccccccccB",
                "BccccccccB",
                ".BcccccuB.",
                ".BBccccBB.",
                "...BBBB..."
            },
            ParticleSprite.PopBurst => new[]
            {
                "u...B...u",
                ".B.....B.",
                ".........",
                "B..u.u..B",
                ".........",
                ".B.....B.",
                "u...B...u"
            },
            ParticleSprite.Heart => new[]
            {
                ".oo...oo.",
                "oHho.ohho",
                "oHhhohhho",
                "ohhhhhhho",
                ".ohhhhho.",
                "..ohhho..",
                "...oho...",
                "....o...."
            },
            ParticleSprite.SleepZ => new[]
            {
                "zzzzzz",
                "ZZ..zz",
                "...zz.",
                "..zz..",
                ".zz...",
                "zzzzzz"
            },
            ParticleSprite.FoodShrimp => new[]
            {
                "..kkkk..",
                ".kRRrrk.",
                "kRrrrkkk",
                "krrrk...",
                ".krrk...",
                "..kk...."
            },
            ParticleSprite.ToyPearl => new[]
            {
                "...VVVV...",
                ".VVuvvvVV.",
                ".VuuvvvvV.",
                "VuvvvccvvV",
                "VvvvvccvvV",
                "VvvvcccvvV",
                "VvvccvvuvV",
                ".VvvvvvvV.",
                ".VVvvvvVV.",
                "...VVVV..."
            },
            ParticleSprite.FocusGlasses => new[]
            {
                ".gggg...gggg.",
                "gullgg.gullgg",
                "glllgggglllgg",
                ".gggg...gggg."
            },
            ParticleSprite.SparkleGold => new[]
            {
                "..y..",
                ".yYy.",
                "yYYYy",
                ".yYy.",
                "..y.."
            },
            ParticleSprite.SparkleCyan => new[]
            {
                "..C..",
                ".CYC.",
                "CYYYC",
                ".CYC.",
                "..C.."
            },
            _ => new[] { "." }
        };
    }
}
