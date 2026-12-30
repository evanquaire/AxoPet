using System;
using System.Collections.Generic;
using System.Windows.Interop;

namespace AxoPet.Services
{
    public enum AxoHotKeyAction
    {
        TogglePanel = 1,
        FeedPet = 2,
        TogglePomodoro = 3,
        ToggleClickThrough = 4,
        ToggleEdgeOnly = 5,
        ToggleMinimalist = 6,
        TogglePetVisibility = 7
    }

    public static class AxoHotKeyActionExtensions
    {
        public static readonly AxoHotKeyAction[] All =
        {
            AxoHotKeyAction.TogglePanel,
            AxoHotKeyAction.FeedPet,
            AxoHotKeyAction.TogglePomodoro,
            AxoHotKeyAction.ToggleClickThrough,
            AxoHotKeyAction.ToggleEdgeOnly,
            AxoHotKeyAction.ToggleMinimalist,
            AxoHotKeyAction.TogglePetVisibility
        };

        public static string Title(this AxoHotKeyAction action) => action switch
        {
            AxoHotKeyAction.TogglePanel => "Ouvrir / Fermer le panneau",
            AxoHotKeyAction.FeedPet => "Nourrir l'axolotl (3 🐚)",
            AxoHotKeyAction.TogglePomodoro => "Démarrer / Pause Focus",
            AxoHotKeyAction.ToggleClickThrough => "Mode clic-traversant",
            AxoHotKeyAction.ToggleEdgeOnly => "Rester sur les bords",
            AxoHotKeyAction.ToggleMinimalist => "Mode minimaliste (Zen)",
            AxoHotKeyAction.TogglePetVisibility => "Afficher / Cacher l'axolotl",
            _ => string.Empty
        };

        public static string ShortcutLabel(this AxoHotKeyAction action) => action switch
        {
            AxoHotKeyAction.TogglePanel => "Ctrl+Alt+A",
            AxoHotKeyAction.FeedPet => "Ctrl+Alt+F",
            AxoHotKeyAction.TogglePomodoro => "Ctrl+Alt+P",
            AxoHotKeyAction.ToggleClickThrough => "Ctrl+Alt+C",
            AxoHotKeyAction.ToggleEdgeOnly => "Ctrl+Alt+B",
            AxoHotKeyAction.ToggleMinimalist => "Ctrl+Alt+Z",
            AxoHotKeyAction.TogglePetVisibility => "Ctrl+Alt+H",
            _ => string.Empty
        };

        /// <summary>
        /// Windows Virtual-Key codes (automatically layout-aware on AZERTY / QWERTY / QWERTZ).
        /// None of A, F, P, C, B, Z, H conflict with French AZERTY AltGr symbols.
        /// </summary>
        public static uint VirtualKey(this AxoHotKeyAction action) => action switch
        {
            AxoHotKeyAction.TogglePanel => 0x41,         // 'A'
            AxoHotKeyAction.FeedPet => 0x46,             // 'F'
            AxoHotKeyAction.TogglePomodoro => 0x50,      // 'P'
            AxoHotKeyAction.ToggleClickThrough => 0x43,  // 'C'
            AxoHotKeyAction.ToggleEdgeOnly => 0x42,      // 'B'
            AxoHotKeyAction.ToggleMinimalist => 0x5A,    // 'Z'
            AxoHotKeyAction.TogglePetVisibility => 0x48, // 'H'
            _ => 0x41
        };
    }

    /// <summary>
    /// Zero-CPU, event-driven Windows global hotkeys via Win32 RegisterHotKey on a hidden message-only window.
    /// Requires ZERO administrator permissions.
    /// </summary>
    public sealed class HotKeyManager : IDisposable
    {
        private static readonly Lazy<HotKeyManager> LazyInstance = new(() => new HotKeyManager());
        public static HotKeyManager Shared => LazyInstance.Value;

        public event Action<AxoHotKeyAction>? ActionTriggered;
        public int RegisteredCount { get; private set; }

        private HwndSource? _messageWindow;
        private readonly HashSet<int> _registeredIds = new();
        private bool _isRegistered;

        private HotKeyManager() { }

        public void SetEnabled(bool enabled)
        {
            if (enabled) RegisterAll();
            else UnregisterAll();
        }

        private void EnsureMessageWindow()
        {
            if (_messageWindow != null) return;
            try
            {
                var parameters = new HwndSourceParameters("AxoPetHotKeySink")
                {
                    Width = 0,
                    Height = 0,
                    WindowStyle = 0,
                    ParentWindow = new IntPtr(-3) // HWND_MESSAGE
                };
                _messageWindow = new HwndSource(parameters);
                _messageWindow.AddHook(WndProc);
            }
            catch
            {
                _messageWindow = null;
            }
        }

        public void RegisterAll()
        {
            if (_isRegistered) return;
            EnsureMessageWindow();
            if (_messageWindow == null) return;

            IntPtr hwnd = _messageWindow.Handle;
            uint modifiers = Win32Native.MOD_CONTROL | Win32Native.MOD_ALT | Win32Native.MOD_NOREPEAT;

            foreach (var action in AxoHotKeyActionExtensions.All)
            {
                int id = (int)action;
                if (Win32Native.RegisterHotKey(hwnd, id, modifiers, action.VirtualKey()))
                {
                    _registeredIds.Add(id);
                }
            }
            RegisteredCount = _registeredIds.Count;
            _isRegistered = true;
        }

        public void UnregisterAll()
        {
            if (_messageWindow != null)
            {
                IntPtr hwnd = _messageWindow.Handle;
                foreach (int id in _registeredIds)
                {
                    Win32Native.UnregisterHotKey(hwnd, id);
                }
            }
            _registeredIds.Clear();
            RegisteredCount = 0;
            _isRegistered = false;
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Native.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (Enum.IsDefined(typeof(AxoHotKeyAction), id))
                {
                    handled = true;
                    ActionTriggered?.Invoke((AxoHotKeyAction)id);
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            UnregisterAll();
            if (_messageWindow != null)
            {
                _messageWindow.RemoveHook(WndProc);
                _messageWindow.Dispose();
                _messageWindow = null;
            }
        }
    }
}
