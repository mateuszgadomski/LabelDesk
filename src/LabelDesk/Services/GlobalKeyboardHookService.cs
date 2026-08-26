using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace LabelDesk.Services;

public interface IGlobalKeyboardHookService : IDisposable
{
    bool IsActive { get; }
    bool IsAltPressed { get; }
    bool IsKeyLockActive { get; set; }
    event Action<bool>? AltStateChanged;
    event Action<string>? BarcodeScanned;
    event Action? ToggleCompactRequested;
    event Action? ToggleEditRequested;
    void Start();
    void Stop();
}

public sealed class GlobalKeyboardHookService : IGlobalKeyboardHookService
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private const int VK_RETURN = 0x0D;
    private const int VK_B = 0x42;
    private const int VK_E = 0x45;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12; // Alt key
    private const int VK_LMENU = 0xA4;
    private const int VK_RMENU = 0xA5;

    private readonly IAppLog _log;
    private IntPtr _hookId = IntPtr.Zero;
    private LowLevelKeyboardProc? _proc;

    private readonly StringBuilder _wedgeBuffer = new();
    private DateTime _lastCharTime = DateTime.MinValue;
    private const double ScannerMaxGapMs = 55.0;
    private const int ScannerMinLength = 3;
    private bool _isAltPressed;

    public bool IsActive => _hookId != IntPtr.Zero;
    public bool IsAltPressed => _isAltPressed;
    public bool IsKeyLockActive { get; set; }

    public event Action<bool>? AltStateChanged;
    public event Action<string>? BarcodeScanned;
    public event Action? ToggleCompactRequested;
    public event Action? ToggleEditRequested;

    public GlobalKeyboardHookService(IAppLog log)
    {
        _log = log;
    }

    public void Start()
    {
        if (IsActive) return;

        _proc = HookCallback;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        if (curModule != null)
        {
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
        }
    }

    public void Stop()
    {
        if (!IsActive) return;

        UnhookWindowsHookEx(_hookId);
        _hookId = IntPtr.Zero;
        _proc = null;
        _wedgeBuffer.Clear();
        if (_isAltPressed)
        {
            _isAltPressed = false;
            AltStateChanged?.Invoke(false);
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var vkCode = Marshal.ReadInt32(lParam);
            var isDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
            var isUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

            // Track Left Alt key press / release (specifically Left Alt, excluding Right Alt / AltGr)
            var isRightAlt = (GetKeyState(VK_RMENU) & 0x8000) != 0 || vkCode == VK_RMENU;
            var isLeftAlt = !isRightAlt && (vkCode == VK_LMENU || (vkCode == VK_MENU && (GetKeyState(VK_LMENU) & 0x8000) != 0));

            if (isLeftAlt || vkCode == VK_LMENU)
            {
                if (isDown && !_isAltPressed && !isRightAlt)
                {
                    _isAltPressed = true;
                    AltStateChanged?.Invoke(true);
                }
                else if (isUp && _isAltPressed)
                {
                    _isAltPressed = false;
                    AltStateChanged?.Invoke(false);
                }
            }
            else if (isRightAlt && _isAltPressed)
            {
                _isAltPressed = false;
                AltStateChanged?.Invoke(false);
            }

            if (isDown)
            {
                var now = DateTime.UtcNow;
                var isLAlt = !isRightAlt && (_isAltPressed || (GetKeyState(VK_LMENU) & 0x8000) != 0);

                // 1. Hotkey: Left Alt+B -> Toggle Compact Mode
                if (vkCode == VK_B && isLAlt)
                {
                    _wedgeBuffer.Clear();
                    ToggleCompactRequested?.Invoke();
                    return (IntPtr)1; // Suppress key event
                }

                // 2. Hotkey: Left Alt+E -> Toggle Edit Mode
                if (vkCode == VK_E && isLAlt)
                {
                    _wedgeBuffer.Clear();
                    ToggleEditRequested?.Invoke();
                    return (IntPtr)1; // Suppress key event
                }

                // 3. Scanner Wedge rapid-fire detection
                if (vkCode == VK_RETURN)
                {
                    var gap = (now - _lastCharTime).TotalMilliseconds;
                    if (_wedgeBuffer.Length >= ScannerMinLength && gap <= ScannerMaxGapMs * 2)
                    {
                        var barcode = _wedgeBuffer.ToString();
                        _wedgeBuffer.Clear();
                        BarcodeScanned?.Invoke(barcode);
                        return (IntPtr)1; // Suppress scanner Enter key in active app
                    }
                    _wedgeBuffer.Clear();
                }
                else
                {
                    var ch = ConvertVkCodeToChar(vkCode);
                    if (ch.HasValue)
                    {
                        var gap = (now - _lastCharTime).TotalMilliseconds;
                        _lastCharTime = now;

                        if (gap <= ScannerMaxGapMs)
                        {
                            _wedgeBuffer.Append(ch.Value);
                        }
                        else
                        {
                            _wedgeBuffer.Clear();
                            _wedgeBuffer.Append(ch.Value);
                        }
                    }
                    else
                    {
                        _wedgeBuffer.Clear();
                    }
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private static char? ConvertVkCodeToChar(int vkCode)
    {
        if (vkCode >= 0x30 && vkCode <= 0x39) // 0-9
            return (char)('0' + (vkCode - 0x30));

        if (vkCode >= 0x60 && выгод(vkCode)) // NumPad 0-9
            return (char)('0' + (vkCode - 0x60));

        if (vkCode >= 0x41 && vkCode <= 0x5A) // A-Z
            return (char)('A' + (vkCode - 0x41));

        if (vkCode == 0xBD || vkCode == 0x6D) // -
            return '-';

        return null;
    }

    private static bool выгод(int vkCode) => vkCode <= 0x69;

    public void Dispose()
    {
        Stop();
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
    private static extern short GetKeyState(int keyCode);
}
