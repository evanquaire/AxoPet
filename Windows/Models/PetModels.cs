using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;

namespace AxoPet.Models
{
    public enum PetStateKind
    {
        Egg,
        Swimming,
        Floating,
        Sleeping,
        Petted,
        Dragged,
        ChasingFood,
        ChasingToy,
        HappySpin,
        FocusReading,
        BreakRelax,
        AscendingToLagoon,
        ActivityReaction
    }

    public readonly struct PetState : IEquatable<PetState>
    {
        public PetStateKind Kind { get; }
        public AppActivityKind? Activity { get; }

        private PetState(PetStateKind kind, AppActivityKind? activity = null)
        {
            Kind = kind;
            Activity = activity;
        }

        public static PetState Egg => new(PetStateKind.Egg);
        public static PetState Swimming => new(PetStateKind.Swimming);
        public static PetState Floating => new(PetStateKind.Floating);
        public static PetState Sleeping => new(PetStateKind.Sleeping);
        public static PetState Petted => new(PetStateKind.Petted);
        public static PetState Dragged => new(PetStateKind.Dragged);
        public static PetState ChasingFood => new(PetStateKind.ChasingFood);
        public static PetState ChasingToy => new(PetStateKind.ChasingToy);
        public static PetState HappySpin => new(PetStateKind.HappySpin);
        public static PetState FocusReading => new(PetStateKind.FocusReading);
        public static PetState BreakRelax => new(PetStateKind.BreakRelax);
        public static PetState AscendingToLagoon => new(PetStateKind.AscendingToLagoon);
        public static PetState ActivityReaction(AppActivityKind kind) => new(PetStateKind.ActivityReaction, kind);

        public bool Equals(PetState other) => Kind == other.Kind && Activity == other.Activity;
        public override bool Equals(object? obj) => obj is PetState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Kind, Activity);
        public static bool operator ==(PetState left, PetState right) => left.Equals(right);
        public static bool operator !=(PetState left, PetState right) => !left.Equals(right);
    }

    // MARK: - V6 Contextual PC Activity Detection (Windows Process Name)

    public enum AppActivityKind
    {
        Gaming,
        Reading,
        Coding,
        Music,
        Creative
    }

    public static class AppActivityExtensions
    {
        public static readonly AppActivityKind[] All =
        {
            AppActivityKind.Gaming,
            AppActivityKind.Reading,
            AppActivityKind.Coding,
            AppActivityKind.Music,
            AppActivityKind.Creative
        };

        public static string DisplayName(this AppActivityKind kind) => kind switch
        {
            AppActivityKind.Gaming => "Jeu vidéo",
            AppActivityKind.Reading => "Lecture",
            AppActivityKind.Coding => "Code",
            AppActivityKind.Music => "Musique",
            AppActivityKind.Creative => "Créatif",
            _ => "Activité"
        };

        public static string Badge(this AppActivityKind kind) => kind switch
        {
            AppActivityKind.Gaming => "🎮 Jeu",
            AppActivityKind.Reading => "📖 Lecture",
            AppActivityKind.Coding => "💻 Code",
            AppActivityKind.Music => "🎵 Musique",
            AppActivityKind.Creative => "🎨 Dessin",
            _ => "✨"
        };

        public static string StatusText(this AppActivityKind kind) => kind switch
        {
            AppActivityKind.Gaming => "Joue à la manette 🎮",
            AppActivityKind.Reading => "Lit un article 📖",
            AppActivityKind.Coding => "Code sur son mini PC 💻",
            AppActivityKind.Music => "Écoute de la musique 🎵",
            AppActivityKind.Creative => "Peint un chef-d'œuvre 🎨",
            _ => "S'amuse"
        };

        public static string SpeechText(this AppActivityKind kind) => kind switch
        {
            AppActivityKind.Gaming => "🎮 Bonne partie !",
            AppActivityKind.Reading => "📖 Lecture tranquille…",
            AppActivityKind.Coding => "💻 On code ensemble !",
            AppActivityKind.Music => "🎵 Trop bien ce son !",
            AppActivityKind.Creative => "🎨 Un peu d'art !",
            _ => "✨"
        };

        private static readonly string[] GamingTokens =
        {
            "steam", "minecraft", "javaw", "roblox", "leagueoflegends", "leagueclient",
            "riot", "valorant", "epicgames", "fortnite", "blizzard", "battle.net",
            "retroarch", "ryujinx", "dolphin", "pcsx2", "ppsspp", "cemu", "godot",
            "unity", "geforcenow", "prismlauncher", "balatro", "stardew", "hollow_knight",
            "celeste", "hades", "factorio", "terraria", "genshin", "wow", "hearthstone",
            "dota2", "cs2", "csgo", "osu", "eldenring", "cyberpunk", "rocketleague",
            "overwatch", "apex", "xboxapp", "playnite"
        };

        private static readonly string[] CreativeTokens =
        {
            "krita", "photoshop", "illustrator", "indesign", "blender", "figma",
            "affinity", "aseprite", "clipstudio", "ableton", "fl64", "flstudio",
            "resolve", "davinci", "premiere", "afterfx", "gimp", "inkscape",
            "cinema 4d", "maya", "zbrush", "paintdotnet", "mspaint", "medibang",
            "sai2", "reaper", "cubase", "audition"
        };

        private static readonly string[] CodingTokens =
        {
            "code", "devenv", "cursor", "antigravity", "windowsterminal", "wt",
            "powershell", "pwsh", "cmd", "alacritty", "wezterm", "hyper", "mintty",
            "rider", "idea64", "pycharm64", "webstorm64", "clion64", "goland64",
            "studio64", "sublime_text", "zed", "nvim", "vim", "emacs", "notepad++",
            "docker", "postman", "insomnia", "dbeaver", "fork", "sourcetree",
            "githubdesktop", "gitkraken"
        };

        private static readonly string[] MusicTokens =
        {
            "spotify", "applemusic", "itunes", "deezer", "tidal", "soundcloud",
            "vlc", "mpv", "mpc-hc", "potplayer", "plex", "audacity", "foobar2000",
            "musicbee", "winamp", "netflix", "twitch", "wmplayer", "microsoft.media.player"
        };

        private static readonly string[] ReadingTokens =
        {
            "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc", "zen",
            "acrobat", "acrord32", "sumatrapdf", "foxit", "calibre", "kindle",
            "notion", "obsidian", "onenote", "winword", "soffice", "logseq",
            "typora", "evernote", "notepad"
        };

        /// <summary>
        /// Privacy-friendly local classification using ONLY the foreground Windows process name (zero permissions).
        /// </summary>
        public static AppActivityKind? Classify(string? processName, string? windowTitle = null)
        {
            var proc = (processName ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(proc)) return null;

            if (proc.Contains("axopet") || proc == "explorer" || proc == "lockapp" ||
                proc == "shellexperiencehost" || proc == "searchhost" || proc == "startmenuexperiencehost")
            {
                return null;
            }

            if (GamingTokens.Any(t => proc.Contains(t))) return AppActivityKind.Gaming;
            if (CreativeTokens.Any(t => proc.Contains(t))) return AppActivityKind.Creative;
            if (CodingTokens.Any(t => proc == t || (t.Length >= 4 && proc.Contains(t)))) return AppActivityKind.Coding;
            if (MusicTokens.Any(t => proc.Contains(t))) return AppActivityKind.Music;
            if (ReadingTokens.Any(t => proc.Contains(t))) return AppActivityKind.Reading;

            // Optional fallback for browser-based music/video tabs if window title mentions YouTube/Spotify/Netflix
            var title = (windowTitle ?? string.Empty).ToLowerInvariant();
            if (!string.IsNullOrEmpty(title))
            {
                if (title.Contains("spotify") || title.Contains("youtube") || title.Contains("deezer") || title.Contains("twitch"))
                    return AppActivityKind.Music;
            }

            return null;
        }
    }

    public enum AxoPersonality
    {
        Curious,
        Playful,
        Dreamy,
        Foodie,
        Cuddly
    }

    public static class AxoPersonalityExtensions
    {
        public static readonly AxoPersonality[] All =
        {
            AxoPersonality.Curious,
            AxoPersonality.Playful,
            AxoPersonality.Dreamy,
            AxoPersonality.Foodie,
            AxoPersonality.Cuddly
        };

        public static string DisplayName(this AxoPersonality p) => p switch
        {
            AxoPersonality.Curious => "Curieux",
            AxoPersonality.Playful => "Joueur",
            AxoPersonality.Dreamy => "Rêveur",
            AxoPersonality.Foodie => "Gourmand",
            AxoPersonality.Cuddly => "Câlin",
            _ => "Curieux"
        };

        public static string Badge(this AxoPersonality p) => p switch
        {
            AxoPersonality.Curious => "🔍 Curieux",
            AxoPersonality.Playful => "🫧 Joueur",
            AxoPersonality.Dreamy => "🌙 Rêveur",
            AxoPersonality.Foodie => "🦐 Gourmand",
            AxoPersonality.Cuddly => "💖 Câlin",
            _ => "🔍 Curieux"
        };

        public static AxoPersonality Random() => All[System.Random.Shared.Next(All.Length)];
    }

    public enum AxoMood
    {
        Ecstatic,
        Happy,
        Hungry,
        Sulky
    }

    public static class AxoMoodExtensions
    {
        public static string Label(this AxoMood m) => m switch
        {
            AxoMood.Ecstatic => "Rayonnant ✨",
            AxoMood.Happy => "Content 😊",
            AxoMood.Hungry => "Petit creux 🦐",
            AxoMood.Sulky => "Boudeur 🥺",
            _ => "Content 😊"
        };
    }

    public enum AxoLifeStage
    {
        Egg = 0,
        Baby = 1,
        Junior = 2,
        Adult = 3,
        Elder = 4
    }

    public static class AxoLifeStageExtensions
    {
        public static readonly AxoLifeStage[] All =
        {
            AxoLifeStage.Egg,
            AxoLifeStage.Baby,
            AxoLifeStage.Junior,
            AxoLifeStage.Adult,
            AxoLifeStage.Elder
        };

        public static string Label(this AxoLifeStage stage) => stage switch
        {
            AxoLifeStage.Egg => "Œuf 🥚",
            AxoLifeStage.Baby => "Bébé 🐣",
            AxoLifeStage.Junior => "Jeune 🌱",
            AxoLifeStage.Adult => "Adulte 🌸",
            AxoLifeStage.Elder => "Sage ✨",
            _ => "Adulte 🌸"
        };

        public static double ScaleMultiplier(this AxoLifeStage stage) => stage switch
        {
            AxoLifeStage.Egg => 1.0,
            AxoLifeStage.Baby => 0.68,
            AxoLifeStage.Junior => 0.85,
            AxoLifeStage.Adult => 1.0,
            AxoLifeStage.Elder => 1.06,
            _ => 1.0
        };

        /// <summary>
        /// Egg hatches in less than 1 minute (30–55s); all other stages grow randomly between 1 and 2 hours.
        /// </summary>
        public static double RollRandomDurationSeconds(this AxoLifeStage stage)
        {
            var rng = System.Random.Shared;
            return stage == AxoLifeStage.Egg
                ? 30.0 + rng.NextDouble() * 25.0
                : 3600.0 + rng.NextDouble() * 3600.0;
        }
    }

    public enum MorphRarity
    {
        Common = 0,
        Rare = 1,
        Legendary = 2
    }

    public static class MorphRarityExtensions
    {
        public static string Label(this MorphRarity r) => r switch
        {
            MorphRarity.Common => "Commun",
            MorphRarity.Rare => "Rare",
            MorphRarity.Legendary => "Légendaire",
            _ => "Commun"
        };

        public static string BadgeIcon(this MorphRarity r) => r switch
        {
            MorphRarity.Common => "●",
            MorphRarity.Rare => "💎",
            MorphRarity.Legendary => "🌟",
            _ => "●"
        };
    }

    /// <summary>
    /// 10 Collectible Axolotl Races (5 Commun, 3 Rare, 2 Légendaire)
    /// </summary>
    public enum AxoMorph
    {
        // Commun (5)
        Leucistic,
        Golden,
        Mint,
        Pearl,
        Melanoid,
        // Rare (3)
        Sakura,
        Biolum,
        Crystal,
        // Légendaire (2)
        Nebula,
        Phoenix
    }

    public static class AxoMorphExtensions
    {
        public static readonly AxoMorph[] All =
        {
            AxoMorph.Leucistic, AxoMorph.Golden, AxoMorph.Mint, AxoMorph.Pearl, AxoMorph.Melanoid,
            AxoMorph.Sakura, AxoMorph.Biolum, AxoMorph.Crystal,
            AxoMorph.Nebula, AxoMorph.Phoenix
        };

        public static string DisplayName(this AxoMorph morph) => morph switch
        {
            AxoMorph.Leucistic => "Rose Classique",
            AxoMorph.Golden => "Doré Soleil",
            AxoMorph.Mint => "Lagon Menthe",
            AxoMorph.Pearl => "Perle Blanche",
            AxoMorph.Melanoid => "Obsidienne",
            AxoMorph.Sakura => "Cerisier Sakura",
            AxoMorph.Biolum => "Corail Aurore",
            AxoMorph.Crystal => "Cristal Glacé",
            AxoMorph.Nebula => "Nébuleuse Galactique",
            AxoMorph.Phoenix => "Phénix Solaire",
            _ => "Rose Classique"
        };

        public static MorphRarity Rarity(this AxoMorph morph) => morph switch
        {
            AxoMorph.Leucistic or AxoMorph.Golden or AxoMorph.Mint or AxoMorph.Pearl or AxoMorph.Melanoid => MorphRarity.Common,
            AxoMorph.Sakura or AxoMorph.Biolum or AxoMorph.Crystal => MorphRarity.Rare,
            AxoMorph.Nebula or AxoMorph.Phoenix => MorphRarity.Legendary,
            _ => MorphRarity.Common
        };

        public static string Lore(this AxoMorph morph) => morph switch
        {
            AxoMorph.Leucistic => "L'axolotl rose iconique au sourire doux.",
            AxoMorph.Golden => "Brille comme un rayon de soleil dans l'eau.",
            AxoMorph.Mint => "Frais et apaisant comme un lagon tropical.",
            AxoMorph.Pearl => "Blanc nacré aux branchies corail délicates.",
            AxoMorph.Melanoid => "Velouté comme la nuit, aux yeux étoilés.",
            AxoMorph.Sakura => "Parsemé de pétales de cerisier en fleurs.",
            AxoMorph.Biolum => "Pointes bioluminescentes d'un bleu électrique.",
            AxoMorph.Crystal => "Scintille tel un pur cristal de glace.",
            AxoMorph.Nebula => "Porte la poussière d'étoiles d'une galaxie.",
            AxoMorph.Phoenix => "Rayonne d'une aura solaire céleste et dorée.",
            _ => string.Empty
        };

        /// <summary>
        /// Weighted rarity roll: 65% Commun, 27% Rare, 8% Légendaire.
        /// </summary>
        public static AxoMorph RandomForNewEgg()
        {
            double roll = System.Random.Shared.NextDouble() * 100.0;
            MorphRarity target = roll < 65.0 ? MorphRarity.Common : (roll < 92.0 ? MorphRarity.Rare : MorphRarity.Legendary);
            return RandomByRarity(target);
        }

        public static AxoMorph RandomByRarity(MorphRarity rarity)
        {
            var pool = All.Where(m => m.Rarity() == rarity).ToArray();
            return pool.Length > 0 ? pool[System.Random.Shared.Next(pool.Length)] : AxoMorph.Leucistic;
        }
    }

    // MARK: - V5 Economy & Cosmetics

    public enum CosmeticSlot
    {
        Hat,
        Face,
        Neck,
        Accessory
    }

    public static class CosmeticSlotExtensions
    {
        public static readonly CosmeticSlot[] All =
        {
            CosmeticSlot.Hat,
            CosmeticSlot.Face,
            CosmeticSlot.Neck,
            CosmeticSlot.Accessory
        };

        public static string DisplayName(this CosmeticSlot slot) => slot switch
        {
            CosmeticSlot.Hat => "Chapeau",
            CosmeticSlot.Face => "Visage",
            CosmeticSlot.Neck => "Collier",
            CosmeticSlot.Accessory => "Aura / Dos",
            _ => "Accessoire"
        };

        public static string ShortLabel(this CosmeticSlot slot) => slot switch
        {
            CosmeticSlot.Hat => "Chapeaux",
            CosmeticSlot.Face => "Visage",
            CosmeticSlot.Neck => "Colliers",
            CosmeticSlot.Accessory => "Auras",
            _ => "Tous"
        };
    }

    public enum AxoCosmetic
    {
        // Commun (6) — 60 to 90 🐚
        Leaf,
        ShellNecklace,
        RoundGlasses,
        Mustache,
        Beret,
        BowTie,
        // Rare (4) — 240 to 340 🐚
        Sunglasses,
        CrystalPendant,
        WizardHat,
        AngelWings,
        // Légendaire (4) — 880 to 1200 🐚
        StarMask,
        CelestialCrown,
        SolarAmulet,
        CosmicAura
    }

    public static class AxoCosmeticExtensions
    {
        public static readonly AxoCosmetic[] All =
        {
            AxoCosmetic.Leaf, AxoCosmetic.ShellNecklace, AxoCosmetic.RoundGlasses,
            AxoCosmetic.Mustache, AxoCosmetic.Beret, AxoCosmetic.BowTie,
            AxoCosmetic.Sunglasses, AxoCosmetic.CrystalPendant, AxoCosmetic.WizardHat, AxoCosmetic.AngelWings,
            AxoCosmetic.StarMask, AxoCosmetic.CelestialCrown, AxoCosmetic.SolarAmulet, AxoCosmetic.CosmicAura
        };

        public static string DisplayName(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf => "Feuille de Lotus",
            AxoCosmetic.ShellNecklace => "Collier Coquillage",
            AxoCosmetic.RoundGlasses => "Lunettes Rondes",
            AxoCosmetic.Mustache => "Moustache Chic",
            AxoCosmetic.Beret => "Béret d'Artiste",
            AxoCosmetic.BowTie => "Nœud Papillon",
            AxoCosmetic.Sunglasses => "Lunettes Star",
            AxoCosmetic.CrystalPendant => "Pendentif Saphir",
            AxoCosmetic.WizardHat => "Chapeau de Mage",
            AxoCosmetic.AngelWings => "Ailes de Fée",
            AxoCosmetic.StarMask => "Masque Astral",
            AxoCosmetic.CelestialCrown => "Couronne Astrale",
            AxoCosmetic.SolarAmulet => "Amulette Solaire",
            AxoCosmetic.CosmicAura => "Aura Stellaire",
            _ => "Cosmétique"
        };

        public static int FrameIndex(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf => 0,
            AxoCosmetic.Beret => 1,
            AxoCosmetic.WizardHat => 2,
            AxoCosmetic.CelestialCrown => 3,
            AxoCosmetic.RoundGlasses => 4,
            AxoCosmetic.Mustache => 5,
            AxoCosmetic.Sunglasses => 6,
            AxoCosmetic.StarMask => 7,
            AxoCosmetic.BowTie => 8,
            AxoCosmetic.AngelWings => 9,
            AxoCosmetic.CosmicAura => 10,
            AxoCosmetic.ShellNecklace => 11,
            AxoCosmetic.CrystalPendant => 12,
            AxoCosmetic.SolarAmulet => 13,
            _ => 0
        };

        public static CosmeticSlot Slot(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf or AxoCosmetic.Beret or AxoCosmetic.WizardHat or AxoCosmetic.CelestialCrown => CosmeticSlot.Hat,
            AxoCosmetic.RoundGlasses or AxoCosmetic.Mustache or AxoCosmetic.Sunglasses or AxoCosmetic.StarMask => CosmeticSlot.Face,
            AxoCosmetic.BowTie or AxoCosmetic.ShellNecklace or AxoCosmetic.CrystalPendant or AxoCosmetic.SolarAmulet => CosmeticSlot.Neck,
            AxoCosmetic.AngelWings or AxoCosmetic.CosmicAura => CosmeticSlot.Accessory,
            _ => CosmeticSlot.Hat
        };

        public static MorphRarity Rarity(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf or AxoCosmetic.ShellNecklace or AxoCosmetic.RoundGlasses or AxoCosmetic.Mustache or AxoCosmetic.Beret or AxoCosmetic.BowTie => MorphRarity.Common,
            AxoCosmetic.Sunglasses or AxoCosmetic.CrystalPendant or AxoCosmetic.WizardHat or AxoCosmetic.AngelWings => MorphRarity.Rare,
            AxoCosmetic.StarMask or AxoCosmetic.CelestialCrown or AxoCosmetic.SolarAmulet or AxoCosmetic.CosmicAura => MorphRarity.Legendary,
            _ => MorphRarity.Common
        };

        public static int Price(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf => 60,
            AxoCosmetic.ShellNecklace => 70,
            AxoCosmetic.RoundGlasses => 75,
            AxoCosmetic.Mustache => 80,
            AxoCosmetic.Beret => 85,
            AxoCosmetic.BowTie => 90,
            AxoCosmetic.Sunglasses => 240,
            AxoCosmetic.CrystalPendant => 260,
            AxoCosmetic.WizardHat => 280,
            AxoCosmetic.AngelWings => 340,
            AxoCosmetic.StarMask => 880,
            AxoCosmetic.CelestialCrown => 950,
            AxoCosmetic.SolarAmulet => 1050,
            AxoCosmetic.CosmicAura => 1200,
            _ => 60
        };

        public static string Lore(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf => "Feuille fraîche avec goutte de rosée.",
            AxoCosmetic.ShellNecklace => "Cordon turquoise et coquillage nacré.",
            AxoCosmetic.RoundGlasses => "Montures dorées vintage aux verres clairs.",
            AxoCosmetic.Mustache => "Petite moustache bouclée très distinguée.",
            AxoCosmetic.Beret => "Béret framboise chic d'artiste.",
            AxoCosmetic.BowTie => "Nœud papillon satiné à fermoir doré.",
            AxoCosmetic.Sunglasses => "Solaires noires aux reflets néon.",
            AxoCosmetic.CrystalPendant => "Chaîne argentée et cristal saphir brillant.",
            AxoCosmetic.WizardHat => "Chapeau pointu étoilé à boucle d'or.",
            AxoCosmetic.AngelWings => "Ailes irisées féeriques dans le dos.",
            AxoCosmetic.StarMask => "Masque royal bleu cobalt et or ailé.",
            AxoCosmetic.CelestialCrown => "Couronne royale en or et velours pourpre.",
            AxoCosmetic.SolarAmulet => "Collier d'or sculpté à cœur solaire rubis.",
            AxoCosmetic.CosmicAura => "Orbite d'étoiles dorées et cyan autour du corps.",
            _ => string.Empty
        };

        public static Int32Rect PreviewCropRect(this AxoCosmetic c) => c switch
        {
            AxoCosmetic.Leaf => new Int32Rect(9, 2, 12, 9),
            AxoCosmetic.Beret => new Int32Rect(7, 2, 14, 9),
            AxoCosmetic.WizardHat => new Int32Rect(6, 0, 16, 11),
            AxoCosmetic.CelestialCrown => new Int32Rect(6, 0, 16, 10),
            AxoCosmetic.RoundGlasses => new Int32Rect(6, 11, 16, 7),
            AxoCosmetic.Mustache => new Int32Rect(7, 14, 14, 7),
            AxoCosmetic.Sunglasses => new Int32Rect(6, 12, 16, 7),
            AxoCosmetic.StarMask => new Int32Rect(4, 11, 20, 8),
            AxoCosmetic.BowTie => new Int32Rect(8, 18, 13, 7),
            AxoCosmetic.AngelWings => new Int32Rect(19, 5, 18, 13),
            AxoCosmetic.CosmicAura => new Int32Rect(0, 8, 47, 22),
            AxoCosmetic.ShellNecklace => new Int32Rect(8, 18, 13, 8),
            AxoCosmetic.CrystalPendant => new Int32Rect(7, 18, 15, 9),
            AxoCosmetic.SolarAmulet => new Int32Rect(6, 17, 17, 11),
            _ => new Int32Rect(0, 0, 48, 32)
        };
    }

    public static class AxoEconomy
    {
        public const int StartingShells = 25;
        public const int FoodCost = 3;
        public const double PassiveIntervalSeconds = 120.0;
        public const int PassiveReward = 1;
        public const int BestiaryCompletionBonus = 300;

        public static int BestiaryDiscoveryReward(MorphRarity rarity) => rarity switch
        {
            MorphRarity.Common => 35,
            MorphRarity.Rare => 90,
            MorphRarity.Legendary => 220,
            _ => 35
        };

        public static int FeedReward(double hungerGain, double happyGain)
        {
            if (hungerGain < 1.0) return 0;
            double raw = (hungerGain / 35.0) * 6.0 + (Math.Max(0, happyGain) / 20.0) * 2.0;
            return Math.Max(1, (int)Math.Round(raw));
        }

        public static int PetReward(double happyGain)
        {
            if (happyGain < 3.0) return 0;
            double raw = (happyGain / 18.0) * 3.0;
            return Math.Max(1, (int)Math.Round(raw));
        }
    }

    public enum SpeechBubbleSize
    {
        Small,
        Medium,
        Large
    }

    public static class SpeechBubbleSizeExtensions
    {
        public static readonly SpeechBubbleSize[] All = { SpeechBubbleSize.Small, SpeechBubbleSize.Medium, SpeechBubbleSize.Large };

        public static string ShortLabel(this SpeechBubbleSize s) => s switch
        {
            SpeechBubbleSize.Small => "P",
            SpeechBubbleSize.Medium => "M",
            SpeechBubbleSize.Large => "G",
            _ => "M"
        };

        public static double Width(this SpeechBubbleSize s) => s switch
        {
            SpeechBubbleSize.Small => 148,
            SpeechBubbleSize.Medium => 188,
            SpeechBubbleSize.Large => 230,
            _ => 188
        };

        public static double Height(this SpeechBubbleSize s) => s switch
        {
            SpeechBubbleSize.Small => 24,
            SpeechBubbleSize.Medium => 30,
            SpeechBubbleSize.Large => 36,
            _ => 30
        };

        public static double FontSize(this SpeechBubbleSize s) => s switch
        {
            SpeechBubbleSize.Small => 10.0,
            SpeechBubbleSize.Medium => 11.5,
            SpeechBubbleSize.Large => 13.5,
            _ => 11.5
        };
    }

    public enum PetSize
    {
        Small,
        Medium,
        Large
    }

    public static class PetSizeExtensions
    {
        public static readonly PetSize[] All = { PetSize.Small, PetSize.Medium, PetSize.Large };

        public static string Label(this PetSize s) => s switch
        {
            PetSize.Small => "Petit",
            PetSize.Medium => "Moyen",
            PetSize.Large => "Grand",
            _ => "Moyen"
        };

        public static double PixelScale(this PetSize s) => s switch
        {
            PetSize.Small => 2.0,
            PetSize.Medium => 2.8,
            PetSize.Large => 3.8,
            _ => 2.8
        };
    }

    public enum UIScalePreset
    {
        Compact,
        Normal,
        Large,
        ExtraLarge
    }

    public static class UIScalePresetExtensions
    {
        public static readonly UIScalePreset[] All =
        {
            UIScalePreset.Compact,
            UIScalePreset.Normal,
            UIScalePreset.Large,
            UIScalePreset.ExtraLarge
        };

        public static string Label(this UIScalePreset p) => p switch
        {
            UIScalePreset.Compact => "85%",
            UIScalePreset.Normal => "100%",
            UIScalePreset.Large => "115%",
            UIScalePreset.ExtraLarge => "130%",
            _ => "100%"
        };

        public static double Factor(this UIScalePreset p) => p switch
        {
            UIScalePreset.Compact => 0.85,
            UIScalePreset.Normal => 1.0,
            UIScalePreset.Large => 1.15,
            UIScalePreset.ExtraLarge => 1.30,
            _ => 1.0
        };
    }

    public enum PomodoroPreset
    {
        Short15 = 15,
        Classic25 = 25,
        Deep50 = 50
    }

    public static class PomodoroPresetExtensions
    {
        public static readonly PomodoroPreset[] All = { PomodoroPreset.Short15, PomodoroPreset.Classic25, PomodoroPreset.Deep50 };
        public static string Label(this PomodoroPreset p) => $"{(int)p}m";
    }

    public enum PomodoroPhase
    {
        Idle,
        Focus,
        OnBreak
    }

    public enum HydrationInterval
    {
        Min30 = 30,
        Hour1 = 60,
        Hour2 = 120
    }

    public static class HydrationIntervalExtensions
    {
        public static readonly HydrationInterval[] All = { HydrationInterval.Min30, HydrationInterval.Hour1, HydrationInterval.Hour2 };

        public static string Label(this HydrationInterval h) => h switch
        {
            HydrationInterval.Min30 => "30m",
            HydrationInterval.Hour1 => "1h",
            HydrationInterval.Hour2 => "2h",
            _ => "1h"
        };

        public static double Seconds(this HydrationInterval h) => (int)h * 60.0;
    }

    public enum ParticleKind
    {
        Bubble,
        PopBurst,
        Heart,
        SleepZ,
        Sparkle
    }

    public sealed class Particle
    {
        public Guid Id { get; } = Guid.NewGuid();
        public ParticleKind Kind { get; set; }
        public int BubbleSizeIndex { get; set; }
        public bool IsGoldSparkle { get; set; }
        public Point Position { get; set; }
        public Vector Velocity { get; set; }
        public double Age { get; set; }
        public double Lifetime { get; set; }
        public double WobblePhase { get; set; } = System.Random.Shared.NextDouble() * Math.PI * 2.0;

        public bool IsBubble => Kind == ParticleKind.Bubble;

        public double BubbleRadius => Kind == ParticleKind.Bubble
            ? BubbleSizeIndex switch { 0 => 10.0, 1 => 14.0, _ => 18.0 }
            : 0.0;
    }

    public sealed class FoodItem
    {
        public Guid Id { get; } = Guid.NewGuid();
        public Point Position { get; set; }
        public Vector Velocity { get; set; }
        public double WobblePhase { get; set; } = System.Random.Shared.NextDouble() * Math.PI * 2.0;
        public double Age { get; set; }
    }

    public sealed class ToyPearl
    {
        public Guid Id { get; } = Guid.NewGuid();
        public Point Position { get; set; }
        public Vector Velocity { get; set; }
        public double Age { get; set; }
        public int Bounces { get; set; }
        public int HitsByPet { get; set; }
    }

    public sealed class PetSpeechBanner
    {
        public string Text { get; set; } = string.Empty;
        public bool IsHydrationReminder { get; set; }
        public double RemainingTime { get; set; }
    }

    // MARK: - JSON Preferences Store (%APPDATA%\AxoPet\settings.json)

    public sealed class PetSettingsData
    {
        public PetSize PetSize { get; set; } = PetSize.Medium;
        public bool IsClickThrough { get; set; } = false;
        public bool IsFollowCursor { get; set; } = false;
        public bool IsHydrationEnabled { get; set; } = true;
        public HydrationInterval HydrationInterval { get; set; } = HydrationInterval.Hour1;
        public PomodoroPreset PomodoroPreset { get; set; } = PomodoroPreset.Classic25;
        public int PomodoroCustomMinutes { get; set; } = 25;
        public int TotalBubblesPopped { get; set; } = 0;
        public int BestBubbleCombo { get; set; } = 0;
        public bool IsCareSystemEnabled { get; set; } = true;
        public bool IsAgingEnabled { get; set; } = false;
        public AxoPersonality Personality { get; set; } = AxoPersonality.Curious;
        public bool HasInitializedPersonality { get; set; } = false;
        public AxoMorph Morph { get; set; } = AxoMorph.Leucistic;
        public AxoLifeStage LifeStage { get; set; } = AxoLifeStage.Adult;
        public double StageAgeSeconds { get; set; } = 0;
        public double StageThresholdSeconds { get; set; } = 0;
        public int Generation { get; set; } = 1;
        public double Hunger { get; set; } = 85.0;
        public double Happiness { get; set; } = 85.0;
        public bool AreSpeechBubblesEnabled { get; set; } = true;
        public SpeechBubbleSize SpeechBubbleSize { get; set; } = SpeechBubbleSize.Medium;
        public bool IsEdgeOnlyMode { get; set; } = false;
        public bool IsMinimalistMode { get; set; } = false;
        public bool IsPowerSaverMode { get; set; } = false;
        public bool AreHotKeysEnabled { get; set; } = true;
        public UIScalePreset UIScale { get; set; } = UIScalePreset.Normal;
        public List<AxoMorph> DiscoveredMorphs { get; set; } = new() { AxoMorph.Leucistic };
        public bool IsSoundEnabled { get; set; } = true;
        public int Shells { get; set; } = AxoEconomy.StartingShells;
        public List<AxoCosmetic> OwnedCosmetics { get; set; } = new();
        public Dictionary<string, AxoCosmetic> EquippedCosmetics { get; set; } = new();
        public bool BestiaryCompletionClaimed { get; set; } = false;
        public bool IsActivityReactionsEnabled { get; set; } = true;
        public string PetName { get; set; } = "AxoPet";
    }

    public sealed class PetPreferences
    {
        private static readonly Lazy<PetPreferences> LazyInstance = new(() => new PetPreferences());
        public static PetPreferences Shared => LazyInstance.Value;

        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
        private PetSettingsData _data;

        private PetPreferences()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "AxoPet");
            _filePath = Path.Combine(dir, "settings.json");
            _data = LoadFromDisk();

            if (!_data.HasInitializedPersonality)
            {
                _data.Personality = AxoPersonalityExtensions.Random();
                _data.HasInitializedPersonality = true;
            }
            if (_data.StageThresholdSeconds <= 1.0)
            {
                _data.StageThresholdSeconds = _data.LifeStage.RollRandomDurationSeconds();
            }
            if (!_data.DiscoveredMorphs.Contains(AxoMorph.Leucistic))
            {
                _data.DiscoveredMorphs.Add(AxoMorph.Leucistic);
            }
            if (string.IsNullOrWhiteSpace(_data.PetName))
            {
                _data.PetName = "AxoPet";
            }
        }

        private PetSettingsData LoadFromDisk()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    string json = File.ReadAllText(_filePath);
                    var loaded = JsonSerializer.Deserialize<PetSettingsData>(json, _jsonOptions);
                    if (loaded != null) return loaded;
                }
            }
            catch
            {
                // Corrupt or unreadable file: start safely with defaults
            }
            return new PetSettingsData();
        }

        public void Save()
        {
            try
            {
                string? dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string tmp = _filePath + ".tmp";
                string json = JsonSerializer.Serialize(_data, _jsonOptions);
                File.WriteAllText(tmp, json);
                File.Move(tmp, _filePath, overwrite: true);
            }
            catch
            {
                // Ignore transient disk write failures
            }
        }

        public PetSize PetSize { get => _data.PetSize; set => _data.PetSize = value; }
        public bool IsClickThrough { get => _data.IsClickThrough; set => _data.IsClickThrough = value; }
        public bool IsFollowCursor { get => _data.IsFollowCursor; set => _data.IsFollowCursor = value; }
        public bool IsHydrationEnabled { get => _data.IsHydrationEnabled; set => _data.IsHydrationEnabled = value; }
        public HydrationInterval HydrationInterval { get => _data.HydrationInterval; set => _data.HydrationInterval = value; }
        public PomodoroPreset PomodoroPreset { get => _data.PomodoroPreset; set => _data.PomodoroPreset = value; }
        public int PomodoroCustomMinutes
        {
            get => Math.Clamp(_data.PomodoroCustomMinutes, 1, 180);
            set => _data.PomodoroCustomMinutes = Math.Clamp(value, 1, 180);
        }
        public int TotalBubblesPopped { get => _data.TotalBubblesPopped; set => _data.TotalBubblesPopped = Math.Max(0, value); }
        public int BestBubbleCombo { get => _data.BestBubbleCombo; set => _data.BestBubbleCombo = Math.Max(0, value); }
        public bool IsCareSystemEnabled { get => _data.IsCareSystemEnabled; set => _data.IsCareSystemEnabled = value; }
        public bool IsAgingEnabled { get => _data.IsAgingEnabled; set => _data.IsAgingEnabled = value; }
        public AxoPersonality Personality { get => _data.Personality; set => _data.Personality = value; }
        public AxoMorph Morph { get => _data.Morph; set => _data.Morph = value; }
        public AxoLifeStage LifeStage { get => _data.LifeStage; set => _data.LifeStage = value; }
        public double StageAgeSeconds { get => _data.StageAgeSeconds; set => _data.StageAgeSeconds = Math.Max(0, value); }
        public double StageThresholdSeconds
        {
            get => _data.StageThresholdSeconds > 1 ? _data.StageThresholdSeconds : _data.LifeStage.RollRandomDurationSeconds();
            set => _data.StageThresholdSeconds = Math.Max(5, value);
        }
        public int Generation { get => Math.Max(1, _data.Generation); set => _data.Generation = Math.Max(1, value); }
        public double Hunger { get => Math.Clamp(_data.Hunger, 0, 100); set => _data.Hunger = Math.Clamp(value, 0, 100); }
        public double Happiness { get => Math.Clamp(_data.Happiness, 0, 100); set => _data.Happiness = Math.Clamp(value, 0, 100); }
        public bool AreSpeechBubblesEnabled { get => _data.AreSpeechBubblesEnabled; set => _data.AreSpeechBubblesEnabled = value; }
        public SpeechBubbleSize SpeechBubbleSize { get => _data.SpeechBubbleSize; set => _data.SpeechBubbleSize = value; }
        public bool IsEdgeOnlyMode { get => _data.IsEdgeOnlyMode; set => _data.IsEdgeOnlyMode = value; }
        public bool IsMinimalistMode { get => _data.IsMinimalistMode; set => _data.IsMinimalistMode = value; }
        public bool IsPowerSaverMode { get => _data.IsPowerSaverMode; set => _data.IsPowerSaverMode = value; }
        public bool AreHotKeysEnabled { get => _data.AreHotKeysEnabled; set => _data.AreHotKeysEnabled = value; }
        public UIScalePreset UIScale { get => _data.UIScale; set => _data.UIScale = value; }
        public bool IsSoundEnabled { get => _data.IsSoundEnabled; set => _data.IsSoundEnabled = value; }
        public int Shells { get => Math.Max(0, _data.Shells); set => _data.Shells = Math.Max(0, value); }
        public bool BestiaryCompletionClaimed { get => _data.BestiaryCompletionClaimed; set => _data.BestiaryCompletionClaimed = value; }
        public bool IsActivityReactionsEnabled { get => _data.IsActivityReactionsEnabled; set => _data.IsActivityReactionsEnabled = value; }

        public string PetName
        {
            get => string.IsNullOrWhiteSpace(_data.PetName) ? "AxoPet" : _data.PetName;
            set
            {
                string trimmed = (value ?? string.Empty).Trim();
                if (trimmed.Length > 18) trimmed = trimmed[..18];
                _data.PetName = string.IsNullOrWhiteSpace(trimmed) ? "AxoPet" : trimmed;
            }
        }

        public HashSet<AxoMorph> DiscoveredMorphs
        {
            get
            {
                var set = new HashSet<AxoMorph>(_data.DiscoveredMorphs) { AxoMorph.Leucistic };
                return set;
            }
            set
            {
                var set = new HashSet<AxoMorph>(value) { AxoMorph.Leucistic };
                _data.DiscoveredMorphs = set.ToList();
            }
        }

        public bool UnlockMorph(AxoMorph morph)
        {
            var current = DiscoveredMorphs;
            if (current.Add(morph))
            {
                DiscoveredMorphs = current;
                return true;
            }
            return false;
        }

        public HashSet<AxoCosmetic> OwnedCosmetics
        {
            get => new(_data.OwnedCosmetics);
            set => _data.OwnedCosmetics = value.ToList();
        }

        public Dictionary<CosmeticSlot, AxoCosmetic> EquippedCosmetics
        {
            get
            {
                var result = new Dictionary<CosmeticSlot, AxoCosmetic>();
                foreach (var kv in _data.EquippedCosmetics)
                {
                    if (Enum.TryParse<CosmeticSlot>(kv.Key, out var slot) && kv.Value.Slot() == slot)
                    {
                        result[slot] = kv.Value;
                    }
                }
                return result;
            }
            set
            {
                _data.EquippedCosmetics = value.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value);
            }
        }
    }
}
