using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using AxoPet.Models;

namespace AxoPet.Services
{
    public enum AxoSoundEffect
    {
        BubblePop,
        Eat,
        Pet,
        PearlBoop,
        Grow,
        Rare,
        Legendary,
        Lagoon,
        Chime,
        Water,
        Wave,
        Hungry,
        Sulky,
        EggCrack,
        Buy,
        Equip,
        SleepBubblePop
    }

    public static class AxoSoundEffectExtensions
    {
        public static readonly AxoSoundEffect[] All = Enum.GetValues<AxoSoundEffect>();

        public static string FileName(this AxoSoundEffect sfx) => sfx switch
        {
            AxoSoundEffect.BubblePop => "sfx_bubble_pop",
            AxoSoundEffect.Eat => "sfx_eat",
            AxoSoundEffect.Pet => "sfx_pet",
            AxoSoundEffect.PearlBoop => "sfx_pearl_boop",
            AxoSoundEffect.Grow => "sfx_grow",
            AxoSoundEffect.Rare => "sfx_rare",
            AxoSoundEffect.Legendary => "sfx_legendary",
            AxoSoundEffect.Lagoon => "sfx_lagoon",
            AxoSoundEffect.Chime => "sfx_chime",
            AxoSoundEffect.Water => "sfx_water",
            AxoSoundEffect.Wave => "sfx_wave",
            AxoSoundEffect.Hungry => "sfx_hungry",
            AxoSoundEffect.Sulky => "sfx_sulky",
            AxoSoundEffect.EggCrack => "sfx_egg_crack",
            AxoSoundEffect.Buy => "sfx_buy",
            AxoSoundEffect.Equip => "sfx_equip",
            AxoSoundEffect.SleepBubblePop => "sfx_sleep_bubble_pop",
            _ => "sfx_bubble_pop"
        };

        public static double MinCooldown(this AxoSoundEffect sfx) => sfx switch
        {
            AxoSoundEffect.BubblePop => 0.07,
            AxoSoundEffect.Pet => 0.55,
            AxoSoundEffect.PearlBoop => 0.18,
            AxoSoundEffect.Hungry or AxoSoundEffect.Sulky => 15.0,
            _ => 0.15
        };

        public static double DefaultVolume(this AxoSoundEffect sfx) => sfx switch
        {
            AxoSoundEffect.BubblePop => 0.55,
            AxoSoundEffect.Pet => 0.45,
            AxoSoundEffect.Eat => 0.55,
            AxoSoundEffect.PearlBoop => 0.50,
            AxoSoundEffect.Grow => 0.55,
            AxoSoundEffect.Rare => 0.58,
            AxoSoundEffect.Legendary => 0.72,
            AxoSoundEffect.Lagoon => 0.58,
            AxoSoundEffect.Chime => 0.55,
            AxoSoundEffect.Water => 0.60,
            AxoSoundEffect.Wave => 0.50,
            AxoSoundEffect.Hungry => 0.52,
            AxoSoundEffect.Sulky => 0.50,
            AxoSoundEffect.EggCrack => 0.56,
            AxoSoundEffect.Buy => 0.62,
            AxoSoundEffect.Equip => 0.52,
            AxoSoundEffect.SleepBubblePop => 0.42,
            _ => 0.55
        };
    }

    /// <summary>
    /// Lightweight WPF MediaPlayer sound engine with volume control, cooldowns, overlapping playback,
    /// and instant suspension/stopAll on Windows Sleep / Lock Screen / Screensaver.
    /// </summary>
    public sealed class SoundManager
    {
        private static readonly Lazy<SoundManager> LazyInstance = new(() => new SoundManager());
        public static SoundManager Shared => LazyInstance.Value;

        private bool _isEnabled = PetPreferences.Shared.IsSoundEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                PetPreferences.Shared.IsSoundEnabled = value;
                if (!value) StopAll();
            }
        }

        private bool _isSuspended;
        public bool IsSuspended
        {
            get => _isSuspended;
            set
            {
                _isSuspended = value;
                if (value) StopAll();
            }
        }

        private readonly Dictionary<AxoSoundEffect, Uri> _soundUris = new();
        private readonly Dictionary<AxoSoundEffect, double> _lastPlayedAt = new();
        private readonly List<MediaPlayer> _activePlayers = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private SoundManager()
        {
            LocateSoundFiles();
        }

        private static Stream? OpenEmbeddedWav(Assembly asm, string wavName)
        {
            var direct = asm.GetManifestResourceStream($"assets/sfx/{wavName}");
            if (direct != null) return direct;

            foreach (var name in asm.GetManifestResourceNames())
            {
                if (name.EndsWith(wavName, StringComparison.OrdinalIgnoreCase))
                {
                    return asm.GetManifestResourceStream(name);
                }
            }
            return null;
        }

        private void LocateSoundFiles()
        {
            var asm = Assembly.GetExecutingAssembly();
            string cacheDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AxoPet",
                "sfx_v6"
            );

            try
            {
                Directory.CreateDirectory(cacheDir);
            }
            catch
            {
                // Fallback to temp directory if LocalApplicationData is unavailable
                cacheDir = Path.Combine(Path.GetTempPath(), "AxoPet_sfx_v6");
                try { Directory.CreateDirectory(cacheDir); } catch { }
            }

            string baseDir = AppContext.BaseDirectory;
            string[] candidateDirs =
            {
                Path.Combine(baseDir, "assets", "sfx"),
                Path.Combine(Directory.GetCurrentDirectory(), "assets", "sfx"),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "assets", "sfx"))
            };

            foreach (var effect in AxoSoundEffectExtensions.All)
            {
                string wavName = $"{effect.FileName()}.wav";

                // 1. Extract embedded WAV resource once so single-file AxoPet.exe needs zero external folders!
                using var resStream = OpenEmbeddedWav(asm, wavName);
                if (resStream != null)
                {
                    try
                    {
                        string cachedPath = Path.Combine(cacheDir, wavName);
                        if (!File.Exists(cachedPath) || new FileInfo(cachedPath).Length != resStream.Length)
                        {
                            using var fs = File.Create(cachedPath);
                            resStream.CopyTo(fs);
                        }
                        _soundUris[effect] = new Uri(cachedPath, UriKind.Absolute);
                        continue;
                    }
                    catch
                    {
                        // Fall through to disk search
                    }
                }

                // 2. Fallback to disk file during local dev
                foreach (var dir in candidateDirs)
                {
                    string path = Path.Combine(dir, wavName);
                    if (File.Exists(path))
                    {
                        _soundUris[effect] = new Uri(path, UriKind.Absolute);
                        break;
                    }
                }
            }
        }

        public void StopAll()
        {
            foreach (var player in _activePlayers.ToArray())
            {
                try
                {
                    player.Stop();
                    player.Close();
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
            _activePlayers.Clear();
        }

        public void Play(AxoSoundEffect effect)
        {
            if (!_isEnabled || _isSuspended) return;

            double now = _clock.Elapsed.TotalSeconds;
            if (_lastPlayedAt.TryGetValue(effect, out double last) && (now - last) < effect.MinCooldown())
            {
                return;
            }
            _lastPlayedAt[effect] = now;

            if (!_soundUris.TryGetValue(effect, out var uri)) return;

            try
            {
                // Cap simultaneous players so rapid bubble pops stay light on RAM
                while (_activePlayers.Count >= 8)
                {
                    var oldest = _activePlayers[0];
                    _activePlayers.RemoveAt(0);
                    oldest.Stop();
                    oldest.Close();
                }

                var player = new MediaPlayer
                {
                    Volume = effect.DefaultVolume()
                };
                player.MediaEnded += (_, _) =>
                {
                    player.Close();
                    _activePlayers.Remove(player);
                };
                player.MediaFailed += (_, _) =>
                {
                    player.Close();
                    _activePlayers.Remove(player);
                };
                _activePlayers.Add(player);
                player.Open(uri);
                player.Play();
            }
            catch
            {
                // Ignore audio device errors (e.g. headless or muted session)
            }
        }
    }
}
