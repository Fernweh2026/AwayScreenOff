using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Devices.Radios;
using Windows.Foundation;

namespace AwayScreenOff
{
    internal static class NativeMethods
    {
        public const uint WM_SYSCOMMAND = 0x0112;
        public static readonly IntPtr SC_MONITORPOWER = new IntPtr(0xF170);
        public static readonly IntPtr MONITOR_OFF = new IntPtr(2);

        public const uint WM_POWERBROADCAST = 0x0218;
        public const long PBT_APMSUSPEND = 0x0004;
        public const long PBT_APMRESUMESUSPEND = 0x0007;
        public const long PBT_APMRESUMEAUTOMATIC = 0x0012;
        public const long PBT_POWERSETTINGCHANGE = 0x8013;

        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int VK_ESCAPE = 0x1B;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MOUSEWHEEL = 0x020A;

        public const uint DESKTOP_READOBJECTS = 0x0001;
        public const int UOI_NAME = 2;

        public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const uint MOVEFILE_REPLACE_EXISTING = 0x00000001;
        public const uint MOVEFILE_WRITE_THROUGH = 0x00000008;

        public const uint POWER_REQUEST_CONTEXT_VERSION = 0;
        public const uint POWER_REQUEST_CONTEXT_SIMPLE_STRING = 0x00000001;

        public enum POWER_REQUEST_TYPE
        {
            PowerRequestDisplayRequired = 0,
            PowerRequestSystemRequired = 1,
            PowerRequestAwayModeRequired = 2,
            PowerRequestExecutionRequired = 3
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct REASON_CONTEXT
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string SimpleReasonString;
            private IntPtr _unionPad1;
            private IntPtr _unionPad2;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POWERBROADCAST_SETTING
        {
            public Guid PowerSetting;
            public uint DataLength;
            public uint Data;
        }

        public static Guid GUID_CONSOLE_DISPLAY_STATE = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        public static Guid GUID_SUB_BUTTONS = new Guid("4f971e89-eebd-4455-a8de-9e59040e7347");
        public static Guid GUID_LIDACTION = new Guid("5ca83367-6e45-459f-a27b-476b1d01c936");

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("powrprof.dll")]
        public static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerReadACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint AcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerReadDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint DcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint AcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint DcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr PowerCreateRequest(ref REASON_CONTEXT Context);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PowerSetRequest(IntPtr PowerRequestHandle, POWER_REQUEST_TYPE RequestType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PowerClearRequest(IntPtr PowerRequestHandle, POWER_REQUEST_TYPE RequestType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool LockWorkStation();

        [DllImport("powrprof.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetSuspendState(
            [MarshalAs(UnmanagedType.Bool)] bool Hibernate,
            [MarshalAs(UnmanagedType.Bool)] bool ForceCritical,
            [MarshalAs(UnmanagedType.Bool)] bool DisableWakeEvent);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool MoveFileEx(string lpExistingFileName, string lpNewFileName, uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid PowerSettingGuid, uint Flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterPowerSettingNotification(IntPtr Handle);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, [MarshalAs(UnmanagedType.Bool)] bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetUserObjectInformation(IntPtr hObj, int nIndex, StringBuilder pvInfo, uint nLength, out uint lpnLengthNeeded);

        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public const int WTS_CURRENT_SESSION = -1;
        public const int WTSSessionInfoEx = 25;
        public const int WTS_SESSIONSTATE_LOCK = 0;

        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WTSQuerySessionInformation(
            IntPtr hServer,
            int sessionId,
            int wtsInfoClass,
            out IntPtr ppBuffer,
            out uint pBytesReturned);

        [DllImport("wtsapi32.dll")]
        public static extern void WTSFreeMemory(IntPtr pMemory);

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();
    }

    internal sealed class InputBlocker : IDisposable
    {
        private IntPtr _keyboardHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private NativeMethods.LowLevelHookProc _keyboardProc;
        private NativeMethods.LowLevelHookProc _mouseProc;
        private Action<int> _onWakeHint;
        private Action _onTripleEscExit;
        private Action _onRightClick;
        private Action _onMiddleClick;
        private bool _blocking;
        private bool _escDown;
        private int _escPressCount;
        private int _escWindowStartTick;
        private int _lastWakeTick;
        private bool _hasMousePos;
        private int _lastMouseX;
        private int _lastMouseY;
        private int _mouseAccumDist;
        private int _mouseDistWindowTick;
        private long _blockedKeyboardCount;
        private long _blockedMouseCount;

        private const int EscSequenceWindowMs = 2500;
        private const int WakeNotifyThrottleMs = 150;
        private const int MouseWakeDistanceThresholdPx = 60;
        private const int MouseDistanceWindowMs = 1500;

        public bool IsKeyboardHooked { get { return _keyboardHook != IntPtr.Zero; } }
        public bool IsMouseHooked { get { return _mouseHook != IntPtr.Zero; } }
        public bool IsActive { get { return _blocking && (_keyboardHook != IntPtr.Zero || _mouseHook != IntPtr.Zero); } }
        public long BlockedKeyboardCount { get { return Interlocked.Read(ref _blockedKeyboardCount); } }
        public long BlockedMouseCount { get { return Interlocked.Read(ref _blockedMouseCount); } }
        public string DiagnosticNote { get; private set; }

        public bool Install(Action<int> onWakeHint, Action onTripleEscExit, Action onRightClick = null, Action onMiddleClick = null)
        {
            Uninstall();
            _onWakeHint = onWakeHint;
            _onTripleEscExit = onTripleEscExit;
            _onRightClick = onRightClick;
            _onMiddleClick = onMiddleClick;
            _escDown = false;
            _escPressCount = 0;
            _escWindowStartTick = 0;
            _lastWakeTick = 0;
            _hasMousePos = false;
            _mouseAccumDist = 0;
            _mouseDistWindowTick = 0;
            _blockedKeyboardCount = 0;
            _blockedMouseCount = 0;
            _blocking = true;

            IntPtr moduleHandle = IntPtr.Zero;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    if (curModule != null)
                    {
                        moduleHandle = NativeMethods.GetModuleHandle(curModule.ModuleName);
                    }
                }
            }
            catch { }

            _keyboardProc = KeyboardHookCallback;
            _mouseProc = MouseHookCallback;

            var notes = new List<string>();
            _keyboardHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _keyboardProc, moduleHandle, 0);
            if (_keyboardHook == IntPtr.Zero)
            {
                notes.Add("kb_err=" + Marshal.GetLastWin32Error());
            }

            _mouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _mouseProc, moduleHandle, 0);
            if (_mouseHook == IntPtr.Zero)
            {
                notes.Add("mouse_err=" + Marshal.GetLastWin32Error());
            }

            DiagnosticNote = notes.Count == 0 ? "OK" : string.Join("; ", notes.ToArray());
            return _keyboardHook != IntPtr.Zero && _mouseHook != IntPtr.Zero;
        }

        public void Uninstall()
        {
            _blocking = false;
            _onWakeHint = null;
            _onTripleEscExit = null;
            _onRightClick = null;
            _onMiddleClick = null;
            _escDown = false;
            _escPressCount = 0;

            if (_keyboardHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_keyboardHook);
                _keyboardHook = IntPtr.Zero;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            _keyboardProc = null;
            _mouseProc = null;
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _blocking)
            {
                Interlocked.Increment(ref _blockedKeyboardCount);
                int msg = wParam.ToInt32();
                int vkCode = lParam != IntPtr.Zero ? Marshal.ReadInt32(lParam) : 0;

                if (vkCode == NativeMethods.VK_ESCAPE)
                {
                    if (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP)
                    {
                        _escDown = false;
                    }
                    else if ((msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN) && !_escDown)
                    {
                        _escDown = true;
                        int now = Environment.TickCount;
                        if (_escPressCount == 0 || unchecked((uint)now - (uint)_escWindowStartTick) > EscSequenceWindowMs)
                        {
                            _escPressCount = 1;
                            _escWindowStartTick = now;
                        }
                        else
                        {
                            _escPressCount++;
                        }

                        if (_escPressCount >= 3)
                        {
                            _escPressCount = 0;
                            NotifyWakeHint(3, true);
                            NotifyTripleEscExit();
                        }
                        else
                        {
                            NotifyWakeHint(_escPressCount, true);
                        }
                    }
                }
                else if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    _escPressCount = 0;
                    NotifyWakeHint(0, false);
                }

                return new IntPtr(1);
            }
            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _blocking)
            {
                Interlocked.Increment(ref _blockedMouseCount);
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_RBUTTONDOWN)
                {
                    NotifyRightClick();
                    NotifyWakeHint(GetCurrentEscCountIfFresh(), true);
                }
                else if (msg == NativeMethods.WM_MBUTTONDOWN)
                {
                    NotifyMiddleClick();
                    NotifyWakeHint(GetCurrentEscCountIfFresh(), true);
                }
                else if (msg == NativeMethods.WM_LBUTTONDOWN)
                {
                    NotifyWakeHint(GetCurrentEscCountIfFresh(), true);
                }
                else if (msg == NativeMethods.WM_MOUSEWHEEL)
                {
                    NotifyWakeHint(GetCurrentEscCountIfFresh(), false);
                }
                else if (msg == NativeMethods.WM_MOUSEMOVE && lParam != IntPtr.Zero)
                {
                    int x = Marshal.ReadInt32(lParam, 0);
                    int y = Marshal.ReadInt32(lParam, 4);
                    int now = Environment.TickCount;
                    if (!_hasMousePos || unchecked((uint)now - (uint)_mouseDistWindowTick) > MouseDistanceWindowMs)
                    {
                        _hasMousePos = true;
                        _lastMouseX = x;
                        _lastMouseY = y;
                        _mouseAccumDist = 0;
                        _mouseDistWindowTick = now;
                    }
                    else
                    {
                        int dx = Math.Abs(x - _lastMouseX);
                        int dy = Math.Abs(y - _lastMouseY);
                        _lastMouseX = x;
                        _lastMouseY = y;
                        _mouseAccumDist += dx + dy;
                        if (_mouseAccumDist >= MouseWakeDistanceThresholdPx)
                        {
                            _mouseAccumDist = 0;
                            _mouseDistWindowTick = now;
                            NotifyWakeHint(GetCurrentEscCountIfFresh(), false);
                        }
                    }
                }
                return new IntPtr(1);
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private int GetCurrentEscCountIfFresh()
        {
            if (_escPressCount <= 0) return 0;
            int now = Environment.TickCount;
            return unchecked((uint)now - (uint)_escWindowStartTick) <= EscSequenceWindowMs ? _escPressCount : 0;
        }

        private void NotifyWakeHint(int escCount, bool force)
        {
            int now = Environment.TickCount;
            if (!force && unchecked((uint)now - (uint)_lastWakeTick) < WakeNotifyThrottleMs)
            {
                return;
            }
            _lastWakeTick = now;
            Action<int> cb = _onWakeHint;
            if (cb != null)
            {
                try { cb(escCount); } catch { }
            }
        }

        private void NotifyTripleEscExit()
        {
            Action cb = _onTripleEscExit;
            if (cb != null)
            {
                try { cb(); } catch { }
            }
        }

        private void NotifyRightClick()
        {
            Action cb = _onRightClick;
            if (cb != null)
            {
                try { cb(); } catch { }
            }
        }

        private void NotifyMiddleClick()
        {
            Action cb = _onMiddleClick;
            if (cb != null)
            {
                try { cb(); } catch { }
            }
        }

        public void Dispose()
        {
            Uninstall();
        }
    }

    internal static class DesktopHelper
    {
        public static bool IsInputDesktopDefault(out string desktopName)
        {
            desktopName = null;
            IntPtr hDesktop = IntPtr.Zero;
            try
            {
                hDesktop = NativeMethods.OpenInputDesktop(0, false, NativeMethods.DESKTOP_READOBJECTS);
                if (hDesktop == IntPtr.Zero)
                {
                    return false;
                }
                var sb = new StringBuilder(128);
                uint needed;
                if (!NativeMethods.GetUserObjectInformation(hDesktop, NativeMethods.UOI_NAME, sb, (uint)(sb.Capacity * 2), out needed))
                {
                    return false;
                }
                desktopName = sb.ToString();
                return string.Equals(desktopName, "Default", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hDesktop != IntPtr.Zero)
                {
                    NativeMethods.CloseDesktop(hDesktop);
                }
            }
        }

        public static uint GetIdleTimeMs()
        {
            try
            {
                var lii = new NativeMethods.LASTINPUTINFO();
                lii.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.LASTINPUTINFO));
                if (!NativeMethods.GetLastInputInfo(ref lii))
                {
                    return uint.MaxValue;
                }
                return unchecked((uint)Environment.TickCount - lii.dwTime);
            }
            catch
            {
                return uint.MaxValue;
            }
        }

        public static bool IsSessionLocked()
        {
            IntPtr buf = IntPtr.Zero;
            uint bytes = 0;
            try
            {
                if (!NativeMethods.WTSQuerySessionInformation(
                    IntPtr.Zero,
                    NativeMethods.WTS_CURRENT_SESSION,
                    NativeMethods.WTSSessionInfoEx,
                    out buf,
                    out bytes))
                {
                    return false;
                }
                if (buf == IntPtr.Zero || bytes < 20)
                {
                    return false;
                }
                int level = Marshal.ReadInt32(buf, 0);
                if (level != 1)
                {
                    return false;
                }
                int sessionFlags = Marshal.ReadInt32(buf, 16);
                return sessionFlags == NativeMethods.WTS_SESSIONSTATE_LOCK;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (buf != IntPtr.Zero)
                {
                    NativeMethods.WTSFreeMemory(buf);
                }
            }
        }

        public static void EnableDpiAwareness()
        {
            try
            {
                if (NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                {
                    return;
                }
            }
            catch { }
            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch { }
        }
    }

    internal sealed class PowerKeepAlive : IDisposable
    {
        private IntPtr _handle = IntPtr.Zero;
        private bool _hasDisplayRequest;
        private bool _hasSystemRequest;
        private bool _hasExecutionRequest;
        private bool _requireDisplay;
        private bool _disposed;

        public bool DisplayRequestActive { get { return _hasDisplayRequest; } }
        public bool SystemRequestActive { get { return _hasSystemRequest; } }
        public bool ExecutionRequestActive { get { return _hasExecutionRequest; } }
        public bool LegacyExecutionStateActive { get; private set; }
        public string DiagnosticNote { get; private set; }

        public void Activate(string reason, bool requireDisplay)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("PowerKeepAlive");
            }
            if (_handle != IntPtr.Zero)
            {
                ReleaseHandleOnly();
            }

            _requireDisplay = requireDisplay;
            var notes = new List<string>();

            var context = new NativeMethods.REASON_CONTEXT();
            context.Version = NativeMethods.POWER_REQUEST_CONTEXT_VERSION;
            context.Flags = NativeMethods.POWER_REQUEST_CONTEXT_SIMPLE_STRING;
            context.SimpleReasonString = reason;

            _handle = NativeMethods.PowerCreateRequest(ref context);
            if (_handle == IntPtr.Zero || _handle == new IntPtr(-1))
            {
                int err = Marshal.GetLastWin32Error();
                notes.Add("PowerCreateRequest failed err=" + err);
                _handle = IntPtr.Zero;
            }
            else
            {
                if (requireDisplay)
                {
                    _hasDisplayRequest = NativeMethods.PowerSetRequest(
                        _handle,
                        NativeMethods.POWER_REQUEST_TYPE.PowerRequestDisplayRequired);
                    if (!_hasDisplayRequest)
                    {
                        notes.Add("PowerSetRequest(Display) err=" + Marshal.GetLastWin32Error());
                    }
                }

                _hasSystemRequest = NativeMethods.PowerSetRequest(
                    _handle,
                    NativeMethods.POWER_REQUEST_TYPE.PowerRequestSystemRequired);
                if (!_hasSystemRequest)
                {
                    notes.Add("PowerSetRequest(System) err=" + Marshal.GetLastWin32Error());
                }

                _hasExecutionRequest = NativeMethods.PowerSetRequest(
                    _handle,
                    NativeMethods.POWER_REQUEST_TYPE.PowerRequestExecutionRequired);
                if (!_hasExecutionRequest)
                {
                    notes.Add("PowerSetRequest(Execution) err=" + Marshal.GetLastWin32Error());
                }
            }

            uint legacyFlags = NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED;
            if (requireDisplay)
            {
                legacyFlags |= NativeMethods.ES_DISPLAY_REQUIRED;
            }
            uint prev = NativeMethods.SetThreadExecutionState(legacyFlags);
            LegacyExecutionStateActive = (prev != 0);
            if (!LegacyExecutionStateActive)
            {
                notes.Add("SetThreadExecutionState err=" + Marshal.GetLastWin32Error());
            }

            DiagnosticNote = notes.Count == 0 ? "OK" : string.Join("; ", notes.ToArray());
        }

        public void ReassertLegacy()
        {
            if (_disposed) return;
            uint legacyFlags = NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED;
            if (_requireDisplay)
            {
                legacyFlags |= NativeMethods.ES_DISPLAY_REQUIRED;
            }
            NativeMethods.SetThreadExecutionState(legacyFlags);
        }

        private void ReleaseHandleOnly()
        {
            if (_handle != IntPtr.Zero)
            {
                if (_hasExecutionRequest)
                {
                    NativeMethods.PowerClearRequest(
                        _handle,
                        NativeMethods.POWER_REQUEST_TYPE.PowerRequestExecutionRequired);
                    _hasExecutionRequest = false;
                }
                if (_hasSystemRequest)
                {
                    NativeMethods.PowerClearRequest(
                        _handle,
                        NativeMethods.POWER_REQUEST_TYPE.PowerRequestSystemRequired);
                    _hasSystemRequest = false;
                }
                if (_hasDisplayRequest)
                {
                    NativeMethods.PowerClearRequest(
                        _handle,
                        NativeMethods.POWER_REQUEST_TYPE.PowerRequestDisplayRequired);
                    _hasDisplayRequest = false;
                }
                NativeMethods.CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _requireDisplay = false;

            ReleaseHandleOnly();
            NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
            LegacyExecutionStateActive = false;
        }
    }

    internal sealed class BrightnessGuard : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Dictionary<string, byte> _savedLevels = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        private bool _dimmed;
        private bool _restored;
        private bool _disposed;

        public string DiagnosticNote { get; private set; }

        public static string InspectCurrent()
        {
            try
            {
                Assembly sm;
                object scope;
                if (!TryConnectWmi(out sm, out scope))
                {
                    return "unavailable(System.Management)";
                }
                Dictionary<string, byte> levels = ReadLevels(sm, scope);
                if (levels.Count == 0)
                {
                    return "unsupported(no_wmi_brightness_instances)";
                }
                var parts = new List<string>();
                foreach (KeyValuePair<string, byte> kv in levels)
                {
                    parts.Add(kv.Key + "=" + kv.Value);
                }
                return string.Format("instances={0} [{1}]", levels.Count, string.Join(", ", parts.ToArray()));
            }
            catch (Exception ex)
            {
                return "error(" + FormatError(ex) + ")";
            }
        }

        public bool DimToZero()
        {
            return DimToLevel(0);
        }

        public bool DimToLevel(byte level)
        {
            lock (_sync)
            {
                if (_disposed || _restored) return false;

                try
                {
                    Assembly sm;
                    object scope;
                    if (!TryConnectWmi(out sm, out scope))
                    {
                        DiagnosticNote = "unavailable(System.Management)";
                        return false;
                    }

                    if (!_dimmed)
                    {
                        _savedLevels.Clear();
                        Dictionary<string, byte> current = ReadLevels(sm, scope);
                        foreach (KeyValuePair<string, byte> kv in current)
                        {
                            _savedLevels[kv.Key] = kv.Value;
                        }
                    }

                    int applied = SetBrightnessForAll(sm, scope, delegate(string instanceName) { return level; }, 1);
                    if (!_dimmed)
                    {
                        _dimmed = applied > 0;
                    }
                    DiagnosticNote = string.Format("snapshot={0}, level={1}, applied={2}", _savedLevels.Count, level, applied);
                    return _dimmed || applied > 0;
                }
                catch (Exception ex)
                {
                    DiagnosticNote = "dim_skipped(" + FormatError(ex) + ")";
                    return false;
                }
            }
        }

        public void PulseWakeLevel(byte minLevel)
        {
            lock (_sync)
            {
                if (_disposed || !_dimmed || _restored) return;
                try
                {
                    Assembly sm;
                    object scope;
                    if (!TryConnectWmi(out sm, out scope)) return;
                    SetBrightnessForAll(sm, scope, delegate(string instanceName)
                    {
                        byte saved;
                        if (_savedLevels.TryGetValue(instanceName, out saved) && saved > minLevel)
                        {
                            return saved;
                        }
                        return minLevel;
                    }, 1);
                }
                catch { }
            }
        }

        public void ReDimToZero()
        {
            ReDimToLevel(0);
        }

        public void ReDimToLevel(byte level)
        {
            lock (_sync)
            {
                if (_disposed || !_dimmed || _restored) return;
                try
                {
                    Assembly sm;
                    object scope;
                    if (!TryConnectWmi(out sm, out scope)) return;
                    SetBrightnessForAll(sm, scope, delegate(string instanceName) { return level; }, 1);
                }
                catch { }
            }
        }

        public void Restore()
        {
            lock (_sync)
            {
                if (_disposed || _restored) return;
                _restored = true;
                if (!_dimmed) return;
                _dimmed = false;

                try
                {
                    Assembly sm;
                    object scope;
                    if (!TryConnectWmi(out sm, out scope))
                    {
                        Logger.Log("Brightness restore skipped: System.Management unavailable.");
                        return;
                    }

                    int restoredCount = RestoreBrightnessForAll(sm, scope, _savedLevels);
                    Logger.Log(string.Format("Brightness restored: snapshot={0}, restored={1}", _savedLevels.Count, restoredCount));
                }
                catch (Exception ex)
                {
                    Logger.Log("Brightness restore failed: " + FormatError(ex));
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            Restore();
            _disposed = true;
        }

        private static bool TryConnectWmi(out Assembly sm, out object scope)
        {
            sm = Assembly.Load("System.Management, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");
            Type scopeType = sm.GetType("System.Management.ManagementScope", true);
            scope = Activator.CreateInstance(scopeType, new object[] { @"\\.\root\WMI" });
            scopeType.GetMethod("Connect", Type.EmptyTypes).Invoke(scope, null);
            return true;
        }

        private static Dictionary<string, byte> ReadLevels(Assembly sm, object scope)
        {
            var result = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
            Type searcherType = sm.GetType("System.Management.ManagementObjectSearcher", true);
            Type queryType = sm.GetType("System.Management.ObjectQuery", true);
            Type mboType = sm.GetType("System.Management.ManagementBaseObject", true);
            PropertyInfo itemProp = mboType.GetProperty("Item", new Type[] { typeof(string) });

            object query = Activator.CreateInstance(queryType, new object[] { "SELECT InstanceName, CurrentBrightness FROM WmiMonitorBrightness" });
            object searcher = Activator.CreateInstance(searcherType, new object[] { scope, query });
            try
            {
                object col = searcherType.GetMethod("Get", Type.EmptyTypes).Invoke(searcher, null);
                try
                {
                    foreach (object obj in (IEnumerable)col)
                    {
                        try
                        {
                            object nameObj = itemProp.GetValue(obj, new object[] { "InstanceName" });
                            object valObj = itemProp.GetValue(obj, new object[] { "CurrentBrightness" });
                            string name = nameObj as string;
                            if (!string.IsNullOrEmpty(name) && valObj != null)
                            {
                                result[name] = Convert.ToByte(valObj);
                            }
                        }
                        finally
                        {
                            DisposeSafe(obj);
                        }
                    }
                }
                finally
                {
                    DisposeSafe(col);
                }
            }
            finally
            {
                DisposeSafe(searcher);
            }
            return result;
        }

        private static int SetBrightnessForAll(Assembly sm, object scope, Func<string, byte?> targetSelector, uint timeoutSeconds)
        {
            return ForEachBrightnessMethod(sm, scope, delegate(object obj, string name, PropertyInfo itemProp, MethodInfo getMethodParams, MethodInfo invokeMethod)
            {
                byte? target = targetSelector(name);
                if (!target.HasValue) return false;
                return TryInvokeSetBrightness(obj, itemProp, getMethodParams, invokeMethod, timeoutSeconds, target.Value);
            });
        }

        private static int RestoreBrightnessForAll(Assembly sm, object scope, Dictionary<string, byte> savedLevels)
        {
            return ForEachBrightnessMethod(sm, scope, delegate(object obj, string name, PropertyInfo itemProp, MethodInfo getMethodParams, MethodInfo invokeMethod)
            {
                byte saved;
                if (savedLevels.TryGetValue(name, out saved) &&
                    TryInvokeSetBrightness(obj, itemProp, getMethodParams, invokeMethod, 0, saved))
                {
                    return true;
                }
                try
                {
                    invokeMethod.Invoke(obj, new object[] { "WmiRevertToPolicyBrightness", null, null });
                    return true;
                }
                catch
                {
                    return false;
                }
            });
        }

        private static bool TryInvokeSetBrightness(
            object obj,
            PropertyInfo itemProp,
            MethodInfo getMethodParams,
            MethodInfo invokeMethod,
            uint timeoutSeconds,
            byte brightness)
        {
            try
            {
                object inParams = getMethodParams.Invoke(obj, new object[] { "WmiSetBrightness" });
                try
                {
                    itemProp.SetValue(inParams, timeoutSeconds, new object[] { "Timeout" });
                    itemProp.SetValue(inParams, brightness, new object[] { "Brightness" });
                    invokeMethod.Invoke(obj, new object[] { "WmiSetBrightness", inParams, null });
                    return true;
                }
                finally
                {
                    DisposeSafe(inParams);
                }
            }
            catch
            {
                return false;
            }
        }

        private delegate bool BrightnessMethodVisitor(
            object obj,
            string instanceName,
            PropertyInfo itemProp,
            MethodInfo getMethodParams,
            MethodInfo invokeMethod);

        private static int ForEachBrightnessMethod(Assembly sm, object scope, BrightnessMethodVisitor visitor)
        {
            Type searcherType = sm.GetType("System.Management.ManagementObjectSearcher", true);
            Type queryType = sm.GetType("System.Management.ObjectQuery", true);
            Type moType = sm.GetType("System.Management.ManagementObject", true);
            Type mboType = sm.GetType("System.Management.ManagementBaseObject", true);
            Type optionsType = sm.GetType("System.Management.InvokeMethodOptions", true);
            PropertyInfo itemProp = mboType.GetProperty("Item", new Type[] { typeof(string) });
            MethodInfo getMethodParams = moType.GetMethod("GetMethodParameters", new Type[] { typeof(string) });
            MethodInfo invokeMethod = moType.GetMethod("InvokeMethod", new Type[] { typeof(string), mboType, optionsType });

            int count = 0;
            object query = Activator.CreateInstance(queryType, new object[] { "SELECT * FROM WmiMonitorBrightnessMethods" });
            object searcher = Activator.CreateInstance(searcherType, new object[] { scope, query });
            try
            {
                object col = searcherType.GetMethod("Get", Type.EmptyTypes).Invoke(searcher, null);
                try
                {
                    foreach (object obj in (IEnumerable)col)
                    {
                        try
                        {
                            string name = itemProp.GetValue(obj, new object[] { "InstanceName" }) as string ?? "";
                            if (visitor(obj, name, itemProp, getMethodParams, invokeMethod))
                            {
                                count++;
                            }
                        }
                        finally
                        {
                            DisposeSafe(obj);
                        }
                    }
                }
                finally
                {
                    DisposeSafe(col);
                }
            }
            finally
            {
                DisposeSafe(searcher);
            }
            return count;
        }

        private static string FormatError(Exception ex)
        {
            string msg = UnwrapException(ex).Message ?? "";
            return msg.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static Exception UnwrapException(Exception ex)
        {
            var tie = ex as TargetInvocationException;
            return (tie != null && tie.InnerException != null) ? tie.InnerException : ex;
        }

        private static void DisposeSafe(object obj)
        {
            var d = obj as IDisposable;
            if (d != null)
            {
                try { d.Dispose(); } catch { }
            }
        }
    }

    internal sealed class BlackoutForm : Form
    {
        private readonly bool _isPrimary;
        private PrtsTerminalPanel _hudPanel;

        public BlackoutForm(Rectangle bounds, bool isPrimary)
        {
            _isPrimary = isPrimary;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            TopMost = true;
            Bounds = bounds;

            if (_isPrimary)
            {
                InitializeStatusOverlay();
            }
        }

        private void InitializeStatusOverlay()
        {
            // Idle screen stays 100% pitch black; only the PRTS tactical card appears briefly on touch.
            _hudPanel = new PrtsTerminalPanel();
            _hudPanel.Visible = false;
            Controls.Add(_hudPanel);
            LayoutOverlay();
        }

        private void LayoutOverlay()
        {
            if (!_isPrimary || _hudPanel == null) return;
            _hudPanel.SyncDpiScale();
            _hudPanel.Location = new System.Drawing.Point(
                Math.Max(12, (ClientSize.Width - _hudPanel.Width) / 2),
                Math.Max(12, (ClientSize.Height - _hudPanel.Height) / 2));
        }

        public void ShowHud(string uptimeText, string clockText, string footerStatusText = null, bool dimOnlyTheme = false)
        {
            if (!_isPrimary || _hudPanel == null || IsDisposed) return;
            LayoutOverlay();
            _hudPanel.UpdateTelemetry(uptimeText, clockText, footerStatusText, dimOnlyTheme);
            _hudPanel.Visible = true;
            _hudPanel.BringToFront();
        }

        public void HideHud()
        {
            if (!_isPrimary || _hudPanel == null || IsDisposed) return;
            _hudPanel.Visible = false;
        }

        internal sealed class PrtsTerminalPanel : Panel
        {
            public const int LogicalWidth = 560;
            public const int LogicalHeight = 236;
            public const int Chamfer = 16;
            private float _dpiScale = 1f;
            private string _uptimeText = "00:00:00";
            private string _clockText = "--:--:--";
            private string _footerText = "RHODES // NO-SLEEP";
            private bool _dimOnlyTheme;

            public PrtsTerminalPanel()
            {
                Size = new System.Drawing.Size(LogicalWidth, LogicalHeight);
                BackColor = Color.Black;
                DoubleBuffered = true;
                ResizeRedraw = true;
                SyncDpiScale();
            }

            public string UptimeText { get { return _uptimeText; } }
            public string ClockText { get { return _clockText; } }
            public string FooterText { get { return _footerText; } }
            public float DpiScale { get { return _dpiScale; } }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                SyncDpiScale();
            }

            public void SyncDpiScale()
            {
                float nextScale = 1f;
                try
                {
                    using (Graphics g = CreateGraphics())
                    {
                        nextScale = Math.Max(1f, g.DpiX / 96f);
                    }
                }
                catch { }
                if (Math.Abs(nextScale - _dpiScale) > 0.01f)
                {
                    _dpiScale = nextScale;
                }
                int targetW = (int)Math.Round(LogicalWidth * _dpiScale);
                int targetH = (int)Math.Round(LogicalHeight * _dpiScale);
                if (Size.Width != targetW || Size.Height != targetH)
                {
                    Size = new System.Drawing.Size(targetW, targetH);
                    Invalidate();
                }
            }

            public void UpdateTelemetry(string uptimeText, string clockText, string footerStatusText = null, bool dimOnlyTheme = false)
            {
                string nextUptime = string.IsNullOrEmpty(uptimeText) ? "00:00:00" : uptimeText;
                string nextClock = string.IsNullOrEmpty(clockText) ? DateTime.Now.ToString("HH:mm:ss") : clockText;
                string nextFooter = string.IsNullOrEmpty(footerStatusText) ? "RHODES // NO-SLEEP" : footerStatusText;
                if (nextUptime == _uptimeText && nextClock == _clockText && nextFooter == _footerText && dimOnlyTheme == _dimOnlyTheme && Visible) return;
                _uptimeText = nextUptime;
                _clockText = nextClock;
                _footerText = nextFooter;
                _dimOnlyTheme = dimOnlyTheme;
                Invalidate();
            }

            public static GraphicsPath BuildChamferedRect(RectangleF rect, float cutTopRight, float cutBottomLeft)
            {
                var path = new GraphicsPath();
                float l = rect.Left;
                float t = rect.Top;
                float r = rect.Right;
                float b = rect.Bottom;
                path.AddPolygon(new PointF[]
                {
                    new PointF(l, t),
                    new PointF(r - cutTopRight, t),
                    new PointF(r, t + cutTopRight),
                    new PointF(r, b),
                    new PointF(l + cutBottomLeft, b),
                    new PointF(l, b - cutBottomLeft),
                });
                return path;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Color.Black);
                float scale = Math.Max(1f, g.DpiX / 96f);
                g.ScaleTransform(scale, scale);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Color cardBg = Color.FromArgb(11, 15, 20);
                Color headerBg = Color.FromArgb(16, 22, 30);
                Color moduleBg = Color.FromArgb(15, 22, 32);
                Color borderSlate = _dimOnlyTheme ? Color.FromArgb(78, 92, 108) : Color.FromArgb(42, 58, 75);
                Color moduleBorder = _dimOnlyTheme ? Color.FromArgb(48, 58, 70) : Color.FromArgb(28, 40, 54);
                Color accent = _dimOnlyTheme ? Color.FromArgb(241, 245, 249) : Color.FromArgb(34, 211, 238);
                Color accentDim = _dimOnlyTheme ? Color.FromArgb(148, 163, 184) : Color.FromArgb(20, 108, 126);
                Color stripeColor = _dimOnlyTheme ? Color.FromArgb(72, 241, 245, 249) : Color.FromArgb(65, 34, 211, 238);
                Color pillFillColor = _dimOnlyTheme ? Color.FromArgb(30, 241, 245, 249) : Color.FromArgb(24, 34, 211, 238);
                Color whiteBright = Color.FromArgb(248, 250, 252);
                Color whiteSoft = Color.FromArgb(226, 232, 240);
                Color textSlate = Color.FromArgb(148, 163, 184);
                Color textMuted = Color.FromArgb(92, 108, 126);

                string headerTitle = _dimOnlyTheme ? "PRTS // LOW-LIGHT TERMINAL" : "PRTS // STANDBY TERMINAL";
                string pillText = _dimOnlyTheme ? "DIM 5%" : "ONLINE";
                string statusText = _dimOnlyTheme ? "低亮防误触中 · 桌面保持可见" : "后台运行中 · 任务照常执行";

                var cardRect = new RectangleF(1f, 1f, LogicalWidth - 3f, LogicalHeight - 3f);
                using (GraphicsPath outerPath = BuildChamferedRect(cardRect, Chamfer, Chamfer))
                {
                    using (var bgBrush = new SolidBrush(cardBg))
                    {
                        g.FillPath(bgBrush, outerPath);
                    }

                    // Header strip clipped neatly to the outer chamfered silhouette.
                    Region prevClip = g.Clip;
                    using (var clipRegion = new Region(outerPath))
                    {
                        g.SetClip(clipRegion, CombineMode.Intersect);
                        using (var hdrBrush = new SolidBrush(headerBg))
                        {
                            g.FillRectangle(hdrBrush, 0, 0, LogicalWidth, 44);
                        }
                        using (var stripePen = new Pen(stripeColor, 2f))
                        {
                            for (int sx = LogicalWidth - 96; sx < LogicalWidth - 20; sx += 9)
                            {
                                g.DrawLine(stripePen, sx, 34, sx + 10, 14);
                            }
                        }
                    }
                    g.Clip = prevClip;

                    using (var borderPen = new Pen(borderSlate, 1.2f))
                    {
                        g.DrawPath(borderPen, outerPath);
                    }
                }

                // Left vertical status strip & header divider.
                using (var leftBarBrush = new SolidBrush(accent))
                {
                    g.FillRectangle(leftBarBrush, 1f, 52f, 3f, 118f);
                }
                using (var divPen = new Pen(moduleBorder, 1f))
                {
                    g.DrawLine(divPen, 16f, 44f, LogicalWidth - 16f, 44f);
                    g.DrawLine(divPen, 16f, LogicalHeight - 48f, LogicalWidth - 16f, LogicalHeight - 48f);
                }
                using (var accentPen = new Pen(accent, 2f))
                {
                    g.DrawLine(accentPen, 16f, 44f, 88f, 44f);
                    // Top-left & Bottom-right tactical corner L-brackets.
                    g.DrawLine(accentPen, 1f, 16f, 1f, 1f);
                    g.DrawLine(accentPen, 1f, 1f, 22f, 1f);
                    g.DrawLine(accentPen, LogicalWidth - 22f, LogicalHeight - 2f, LogicalWidth - 2f, LogicalHeight - 2f);
                    g.DrawLine(accentPen, LogicalWidth - 2f, LogicalHeight - 18f, LogicalWidth - 2f, LogicalHeight - 2f);
                }

                // Header brand & badge.
                using (var badgeBrush = new SolidBrush(accent))
                {
                    g.FillRectangle(badgeBrush, 18f, 18f, 8f, 8f);
                }
                using (var hdrFont = new Font("Consolas", 12.7f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var pillFont = new Font("Consolas", 11.3f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tagFont = new Font("Microsoft YaHei UI", 11.3f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var numFont = new Font("Consolas", 36f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var statusFont = new Font("Microsoft YaHei UI", 13.3f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var footerFont = new Font("Microsoft YaHei UI", 11.0f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var accentBrush = new SolidBrush(accent))
                using (var whiteBrush = new SolidBrush(whiteBright))
                using (var softBrush = new SolidBrush(whiteSoft))
                using (var slateBrush = new SolidBrush(textSlate))
                using (var mutedBrush = new SolidBrush(textMuted))
                {
                    g.DrawString(headerTitle, hdrFont, accentBrush, 34f, 14f);

                    var pillRect = new Rectangle(LogicalWidth - 180, 13, 70, 19);
                    using (var pillFill = new SolidBrush(pillFillColor))
                    using (var pillPen = new Pen(accentDim, 1f))
                    {
                        g.FillRectangle(pillFill, pillRect);
                        g.DrawRectangle(pillPen, pillRect);
                    }
                    using (var centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(pillText, pillFont, accentBrush, pillRect, centerFmt);
                    }

                    // Two telemetry sub-cards: UPTIME & LOCAL TIME.
                    var leftMod = new RectangleF(20f, 58f, 252f, 114f);
                    var rightMod = new RectangleF(288f, 58f, 252f, 114f);
                    DrawModuleCard(g, leftMod, 10f, 0f, moduleBg, moduleBorder, accent, "// 已运行时长 · UPTIME", _uptimeText, tagFont, numFont, slateBrush, whiteBrush);
                    DrawModuleCard(g, rightMod, 10f, 0f, moduleBg, moduleBorder, Color.FromArgb(71, 85, 105), "// 当前时间 · CLOCK", _clockText, tagFont, numFont, slateBrush, softBrush);

                    // Bottom status line (strictly no unlock-key hints).
                    g.FillEllipse(accentBrush, 20f, LogicalHeight - 30f, 7f, 7f);
                    g.DrawString(statusText, statusFont, softBrush, 34f, LogicalHeight - 35f);

                    using (var rightFmt = new StringFormat { Alignment = StringAlignment.Far })
                    {
                        g.DrawString(_footerText, footerFont, slateBrush, new RectangleF(240f, LogicalHeight - 34f, LogicalWidth - 260f, 20f), rightFmt);
                    }
                }
            }

            private static void DrawModuleCard(
                Graphics g,
                RectangleF rect,
                float cutTopRight,
                float cutBottomLeft,
                Color bg,
                Color border,
                Color accent,
                string label,
                string value,
                Font labelFont,
                Font valueFont,
                Brush labelBrush,
                Brush valueBrush)
            {
                using (GraphicsPath path = BuildChamferedRect(rect, cutTopRight, cutBottomLeft))
                {
                    using (var bgBrush = new SolidBrush(bg))
                    {
                        g.FillPath(bgBrush, path);
                    }
                    using (var borderPen = new Pen(border, 1f))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
                using (var topTick = new Pen(accent, 2f))
                {
                    g.DrawLine(topTick, rect.Left + 12f, rect.Top, rect.Left + 44f, rect.Top);
                }
                g.DrawString(label, labelFont, labelBrush, rect.Left + 16f, rect.Top + 14f);
                g.DrawString(value, valueFont, valueBrush, rect.Left + 14f, rect.Top + 44f);
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // WS_EX_TOOLWINDOW (0x80) hides from Alt+Tab; WS_EX_NOACTIVATE (0x08000000) keeps foreground focus undisturbed.
                cp.ExStyle |= 0x80 | 0x08000000;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void EnsureBoundsTopMost(Rectangle bounds)
        {
            Bounds = bounds;
            LayoutOverlay();
            if (IsHandleCreated)
            {
                NativeMethods.SetWindowPos(
                    Handle,
                    NativeMethods.HWND_TOPMOST,
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height,
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
        }

        public void ReinforceTopMost()
        {
            if (!IsHandleCreated || IsDisposed) return;
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
    }

    internal sealed class PrtsHudForm : Form
    {
        private readonly BlackoutForm.PrtsTerminalPanel _hudPanel;

        public PrtsHudForm()
        {
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(11, 15, 20);
            TopMost = true;

            _hudPanel = new BlackoutForm.PrtsTerminalPanel();
            _hudPanel.Location = new System.Drawing.Point(0, 0);
            Controls.Add(_hudPanel);
            SyncSizeAndPosition(Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x08000000;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void SyncSizeAndPosition(Rectangle primaryBounds)
        {
            if (IsDisposed) return;
            _hudPanel.SyncDpiScale();
            int w = _hudPanel.Width;
            int h = _hudPanel.Height;
            int x = primaryBounds.X + Math.Max(0, (primaryBounds.Width - w) / 2);
            int y = primaryBounds.Y + Math.Max(0, (primaryBounds.Height - h) / 2);

            if (ClientSize.Width != w || ClientSize.Height != h)
            {
                ClientSize = new System.Drawing.Size(w, h);
                float scale = Math.Max(1f, _hudPanel.DpiScale);
                float cut = BlackoutForm.PrtsTerminalPanel.Chamfer * scale;
                using (GraphicsPath clipPath = BlackoutForm.PrtsTerminalPanel.BuildChamferedRect(
                    new RectangleF(0f, 0f, w, h),
                    cut + scale,
                    cut + scale))
                {
                    Region prev = Region;
                    Region = new Region(clipPath);
                    if (prev != null) prev.Dispose();
                }
            }

            Bounds = new Rectangle(x, y, w, h);
            if (IsHandleCreated)
            {
                NativeMethods.SetWindowPos(
                    Handle,
                    NativeMethods.HWND_TOPMOST,
                    x,
                    y,
                    w,
                    h,
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
        }

        public void ShowHud(string uptimeText, string clockText, string footerStatusText, bool dimOnlyTheme)
        {
            if (IsDisposed) return;
            Rectangle primaryBounds = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
            _hudPanel.UpdateTelemetry(uptimeText, clockText, footerStatusText, dimOnlyTheme);
            _hudPanel.Visible = true;
            if (!Visible)
            {
                Show();
            }
            SyncSizeAndPosition(primaryBounds);
        }

        public void ReinforceTopMost()
        {
            if (!IsHandleCreated || IsDisposed) return;
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
    }

    internal sealed class LidActionGuard : IDisposable
    {
        private static readonly string BackupPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "lid_backup.txt");

        private Guid _schemeGuid;
        private uint _origAc = 1;
        private uint _origDc = 1;
        private bool _active;
        private bool _restored;

        public string DiagnosticNote { get; private set; }

        public static string InspectCurrent(bool verifyWriteCurrent)
        {
            Guid scheme;
            uint ac, dc;
            string err;
            if (!TryReadCurrent(out scheme, out ac, out dc, out err))
            {
                return "read_failed: " + err;
            }
            string status = string.Format("scheme={0}, ac={1}, dc={2}", scheme, ac, dc);
            if (verifyWriteCurrent)
            {
                uint wAc = NativeMethods.PowerWriteACValueIndex(
                    IntPtr.Zero, ref scheme, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, ac);
                uint wDc = NativeMethods.PowerWriteDCValueIndex(
                    IntPtr.Zero, ref scheme, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, dc);
                uint act = NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref scheme);
                status += string.Format(", rw_check=(wAc={0}, wDc={1}, active={2})", wAc, wDc, act);
            }
            return status;
        }

        public bool EnableDoNothingOnLidClose()
        {
            if (_active) return true;

            Guid scheme;
            uint ac, dc;
            string err;

            if (TryLoadBackup(out scheme, out ac, out dc))
            {
                _schemeGuid = scheme;
                _origAc = ac;
                _origDc = dc;
                Logger.Log(string.Format("Loaded existing lid_backup.txt (scheme={0}, ac={1}, dc={2}).", scheme, ac, dc));
            }
            else if (TryReadCurrent(out scheme, out ac, out dc, out err))
            {
                _schemeGuid = scheme;
                _origAc = ac;
                _origDc = dc;
                TrySaveBackup(scheme, ac, dc);
            }
            else
            {
                DiagnosticNote = "read_failed: " + err;
                return false;
            }

            uint wAc = NativeMethods.PowerWriteACValueIndex(
                IntPtr.Zero, ref _schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, 0);
            uint wDc = NativeMethods.PowerWriteDCValueIndex(
                IntPtr.Zero, ref _schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, 0);
            uint act = NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref _schemeGuid);

            _active = (wAc == 0 || wDc == 0) && act == 0;
            _restored = false;
            DiagnosticNote = string.Format(
                "orig=(ac={0},dc={1}) -> set0=(wAc={2},wDc={3},act={4})",
                _origAc, _origDc, wAc, wDc, act);

            if (!_active)
            {
                Restore();
            }
            return _active;
        }

        public static string RestoreFromBackupFileIfPresent()
        {
            Guid scheme;
            uint ac, dc;
            if (!TryLoadBackup(out scheme, out ac, out dc))
            {
                return "no_backup";
            }
            uint wAc = NativeMethods.PowerWriteACValueIndex(
                IntPtr.Zero, ref scheme, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, ac);
            uint wDc = NativeMethods.PowerWriteDCValueIndex(
                IntPtr.Zero, ref scheme, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, dc);
            uint act = NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref scheme);
            if (wAc == 0 && wDc == 0 && act == 0)
            {
                TryDeleteBackup();
            }
            return string.Format("restored(ac={0},dc={1},wAc={2},wDc={3},act={4})", ac, dc, wAc, wDc, act);
        }

        public void Restore()
        {
            if (_restored || !_active) return;
            _restored = true;

            try
            {
                uint wAc = NativeMethods.PowerWriteACValueIndex(
                    IntPtr.Zero, ref _schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, _origAc);
                uint wDc = NativeMethods.PowerWriteDCValueIndex(
                    IntPtr.Zero, ref _schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, _origDc);
                uint act = NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref _schemeGuid);
                Logger.Log(string.Format(
                    "LidAction restored: ac={0}, dc={1}, wAc={2}, wDc={3}, act={4}",
                    _origAc, _origDc, wAc, wDc, act));
                if (wAc == 0 && wDc == 0 && act == 0)
                {
                    TryDeleteBackup();
                }
            }
            catch (Exception ex)
            {
                Logger.Log("LidAction restore failed: " + ex.Message);
            }
        }

        public void Dispose()
        {
            Restore();
        }

        private static bool TryReadCurrent(out Guid schemeGuid, out uint ac, out uint dc, out string err)
        {
            schemeGuid = Guid.Empty;
            ac = 1;
            dc = 1;
            err = null;
            IntPtr pScheme = IntPtr.Zero;
            try
            {
                uint rc = NativeMethods.PowerGetActiveScheme(IntPtr.Zero, out pScheme);
                if (rc != 0 || pScheme == IntPtr.Zero)
                {
                    err = "PowerGetActiveScheme=" + rc;
                    return false;
                }
                schemeGuid = (Guid)Marshal.PtrToStructure(pScheme, typeof(Guid));
                uint rAc = NativeMethods.PowerReadACValueIndex(
                    IntPtr.Zero, ref schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, out ac);
                uint rDc = NativeMethods.PowerReadDCValueIndex(
                    IntPtr.Zero, ref schemeGuid, ref NativeMethods.GUID_SUB_BUTTONS, ref NativeMethods.GUID_LIDACTION, out dc);
                if (rAc != 0 || rDc != 0)
                {
                    err = string.Format("ReadAC={0},ReadDC={1}", rAc, rDc);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                return false;
            }
            finally
            {
                if (pScheme != IntPtr.Zero)
                {
                    NativeMethods.LocalFree(pScheme);
                }
            }
        }

        private static bool TryLoadBackup(out Guid schemeGuid, out uint ac, out uint dc)
        {
            schemeGuid = Guid.Empty;
            ac = 1;
            dc = 1;
            try
            {
                if (!File.Exists(BackupPath)) return false;
                string[] parts = File.ReadAllText(BackupPath, Encoding.UTF8).Trim().Split('|');
                if (parts.Length != 3) return false;
                return Guid.TryParse(parts[0], out schemeGuid) &&
                       uint.TryParse(parts[1], out ac) &&
                       uint.TryParse(parts[2], out dc);
            }
            catch
            {
                return false;
            }
        }

        private static void TrySaveBackup(Guid schemeGuid, uint ac, uint dc)
        {
            try
            {
                File.WriteAllText(BackupPath, string.Format("{0}|{1}|{2}", schemeGuid, ac, dc), Encoding.UTF8);
            }
            catch { }
        }

        private static void TryDeleteBackup()
        {
            try
            {
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
            }
            catch { }
        }
    }

    internal static class BluetoothHelper
    {
        private static T WaitWinRt<T>(IAsyncOperation<T> operation, int timeoutMs)
        {
            // TaskCompletionSource avoids disposing an OS wait handle while a late WinRT callback may still fire.
            var tcs = new TaskCompletionSource<T>();

            operation.Completed = delegate(IAsyncOperation<T> op, AsyncStatus status)
            {
                try
                {
                    if (status == AsyncStatus.Completed)
                    {
                        tcs.TrySetResult(op.GetResults());
                    }
                    else if (status == AsyncStatus.Canceled)
                    {
                        tcs.TrySetCanceled();
                    }
                    else
                    {
                        Exception err = op.ErrorCode;
                        tcs.TrySetException(err ?? new InvalidOperationException("WinRT async operation failed."));
                    }
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            };

            if (!tcs.Task.Wait(timeoutMs))
            {
                try { operation.Cancel(); } catch { }
                throw new TimeoutException("WinRT async operation timed out.");
            }

            try
            {
                return tcs.Task.Result;
            }
            catch (AggregateException aex)
            {
                if (aex.InnerException != null) throw aex.InnerException;
                throw;
            }
        }

        public static string InspectRadios()
        {
            try
            {
                var radios = WaitWinRt(Radio.GetRadiosAsync(), 4000);
                var sb = new StringBuilder();
                foreach (Radio r in radios)
                {
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append(string.Format("{0}({1})={2}", r.Name, r.Kind, r.State));
                }
                return sb.Length == 0 ? "none" : sb.ToString();
            }
            catch (Exception ex)
            {
                return "error: " + ex.Message;
            }
        }

        public static string DisableBluetoothRadios()
        {
            try
            {
                RadioAccessStatus access = WaitWinRt(Radio.RequestAccessAsync(), 4000);
                if (access != RadioAccessStatus.Allowed)
                {
                    return "denied(" + access + ")";
                }

                var radios = WaitWinRt(Radio.GetRadiosAsync(), 4000);
                int count = 0;
                int disabled = 0;
                var details = new List<string>();

                foreach (Radio r in radios)
                {
                    if (r.Kind != RadioKind.Bluetooth) continue;
                    count++;
                    if (r.State == RadioState.Off)
                    {
                        details.Add(r.Name + ":already_off");
                        continue;
                    }
                    RadioAccessStatus res = WaitWinRt(r.SetStateAsync(RadioState.Off), 5000);
                    if (res == RadioAccessStatus.Allowed)
                    {
                        disabled++;
                        details.Add(r.Name + ":turned_off");
                    }
                    else
                    {
                        details.Add(r.Name + ":failed(" + res + ")");
                    }
                }

                if (count == 0) return "no_bluetooth_radio";
                return string.Format("disabled={0}/{1} [{2}]", disabled, count, string.Join(", ", details.ToArray()));
            }
            catch (Exception ex)
            {
                return "error: " + ex.Message;
            }
        }
    }

    internal sealed class AwayWatcherForm : Form
    {
        public const string AwayActiveMutexName = @"Local\AwayScreenOff_AwayActive_Mutex";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private readonly PowerKeepAlive _keepAlive = new PowerKeepAlive();
        private readonly LidActionGuard _lidGuard = new LidActionGuard();
        private readonly BrightnessGuard _brightnessGuard = new BrightnessGuard();
        private readonly InputBlocker _inputBlocker = new InputBlocker();
        private readonly List<BlackoutForm> _blackoutForms = new List<BlackoutForm>();
        private PrtsHudForm _floatingHudForm;
        private readonly Action _releaseSingleInstanceLock;
        private readonly bool _hardwareOff;
        private bool _dimOnly;
        private readonly Icon _appIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly NotifyIcon _trayIcon;
        private ToolStripMenuItem _modeBlackoutMenuItem;
        private ToolStripMenuItem _modeDimOnlyMenuItem;
        private readonly System.Windows.Forms.Timer _graceTimer;
        private readonly System.Windows.Forms.Timer _batteryTimer;
        private readonly System.Windows.Forms.Timer _maxDurationTimer;
        private readonly System.Windows.Forms.Timer _keepScreenOffTimer;
        private readonly System.Windows.Forms.Timer _desktopWatchTimer;
        private readonly System.Windows.Forms.Timer _hudTimer;
        private readonly System.Windows.Forms.Timer _hudLiveTimer;
        private readonly System.Windows.Forms.Timer _standbyTimer;
        private readonly System.Windows.Forms.Timer _exitTimer;
        private readonly List<ToolStripMenuItem> _durationMenuItems = new List<ToolStripMenuItem>();

        private static readonly int[] MaintainPresetMinutes = new int[] { 30, 60, 90, 120, 150, 180 };
        private static readonly string[] MaintainPresetLabels = new string[] { "0.5 小时", "1 小时", "1.5 小时（默认）", "2 小时", "2.5 小时", "3 小时" };
        private const int DefaultPresetIndex = 2; // 90 minutes = 1.5 hours
        private const int MinPresetCycleSafetyMarginSeconds = 60;

        private Mutex _awayActiveMutex;
        private IntPtr _powerNotifyHandle = IntPtr.Zero;
        private DateTime _graceStartUtc;
        private DateTime _startedUtc;
        private DateTime _maintainEndsUtc = DateTime.MinValue;
        private TimeSpan _maintainDuration = TimeSpan.FromMinutes(90);
        private string _activePresetShortLabel = "1.5h";
        private int _selectedPresetIndex = DefaultPresetIndex;
        private DateTime _sessionLockedUtc = DateTime.MinValue;
        private DateTime _lastMonitorOffSentUtc = DateTime.MinValue;
        private bool _awayActive;
        private bool _suspended;
        private bool _sessionLocked;
        private bool _sessionLockedObserved;
        private bool _cursorHidden;
        private bool _hudAwake;
        private bool _exiting;
        private bool _awaitingDisplayOffBeforeClose;
        private int _standbySettleRetries;
        private int _lastDisplayState = -1;
        private int _nonDefaultDesktopCount;
        private int _monitorReOffCount;
        private int _lockedSettleReOffCount;

        private const int GraceDelayMs = 1500;
        private const int GracePollIntervalMs = 250;
        private const int InputQuietThresholdMs = 1500;
        private const int MaxGraceWaitMs = 6000;
        private const int BatteryPollIntervalMs = 5000;
        private const int DesktopWatchIntervalMs = 400;
        private const int HudRevealDurationMs = 5000;
        private const int MonitorReOffDebounceMs = 250;
        private const int LockedSettleReOffDebounceMs = 400;
        private const int LockedIdleReOffDelayMs = 12000;
        private const int LockedSettleWindowMs = 10000;
        private const int PostLockSettleWindowMs = 5000;
        private const int MaxLockedSettleReOffAttempts = 5;
        private const int MonitorReOffCooldownMs = 1200;
        public const double DefaultMaintainHours = 1.5;
        public const int LowBatteryPercentThreshold = 20;
        private const byte BlackoutWakeBrightnessLevel = 22;
        private const byte DimOnlyBrightnessLevel = 5;

        public AwayWatcherForm(Action releaseSingleInstanceLock, bool hardwareOff, double? initialHoursOverride = null)
        {
            _releaseSingleInstanceLock = releaseSingleInstanceLock;
            _hardwareOff = hardwareOff;
            InitializeMaintainDuration(initialHoursOverride);

            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Minimized;
            Opacity = 0;
            Size = new System.Drawing.Size(1, 1);
            Location = new System.Drawing.Point(-32000, -32000);

            _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon ?? SystemIcons.Information;
            UpdateTrayIconText();
            _trayIcon.Visible = true;

            _trayMenu = new ContextMenuStrip();
            var durationMenu = new ToolStripMenuItem("维持时长");
            for (int i = 0; i < MaintainPresetMinutes.Length; i++)
            {
                int idx = i;
                var presetItem = new ToolStripMenuItem(MaintainPresetLabels[i]);
                presetItem.Checked = (i == _selectedPresetIndex);
                presetItem.Click += delegate { SelectMaintainPreset(idx, "tray-menu"); };
                durationMenu.DropDownItems.Add(presetItem);
                _durationMenuItems.Add(presetItem);
            }
            _trayMenu.Items.Add(durationMenu);
            if (!_hardwareOff)
            {
                var modeMenu = new ToolStripMenuItem("显示模式");
                _modeBlackoutMenuItem = new ToolStripMenuItem("黑屏遮罩（默认）");
                _modeBlackoutMenuItem.Checked = !_dimOnly;
                _modeBlackoutMenuItem.Click += delegate { SetDisplayMode(false, "tray-menu"); };
                modeMenu.DropDownItems.Add(_modeBlackoutMenuItem);

                _modeDimOnlyMenuItem = new ToolStripMenuItem("仅最低亮度（5%）");
                _modeDimOnlyMenuItem.Checked = _dimOnly;
                _modeDimOnlyMenuItem.Click += delegate { SetDisplayMode(true, "tray-menu"); };
                modeMenu.DropDownItems.Add(_modeDimOnlyMenuItem);

                _trayMenu.Items.Add(modeMenu);
            }
            _trayMenu.Items.Add(new ToolStripSeparator());
            var stopItem = new ToolStripMenuItem("立即结束维持并恢复正常");
            stopItem.Click += delegate { FinishAndRestore("手动恢复正常睡眠模式"); };
            _trayMenu.Items.Add(stopItem);
            _trayIcon.ContextMenuStrip = _trayMenu;

            _graceTimer = new System.Windows.Forms.Timer();
            _graceTimer.Interval = GraceDelayMs;
            _graceTimer.Tick += OnGraceTimerTick;

            _batteryTimer = new System.Windows.Forms.Timer();
            _batteryTimer.Interval = BatteryPollIntervalMs;
            _batteryTimer.Tick += OnBatteryAndKeepAliveTick;

            _maxDurationTimer = new System.Windows.Forms.Timer();
            _maxDurationTimer.Interval = Math.Max(1000, (int)Math.Min(int.MaxValue, _maintainDuration.TotalMilliseconds));
            _maxDurationTimer.Tick += delegate
            {
                EnterRealStandbyAndExit(string.Format(
                    "Maintain timer reached ({0}). Releasing guards, restoring brightness/lid, locking and entering real sleep.",
                    _activePresetShortLabel));
            };

            _standbyTimer = new System.Windows.Forms.Timer();
            _standbyTimer.Interval = 550;
            _standbyTimer.Tick += delegate
            {
                _standbyTimer.Stop();
                TriggerSystemStandbyAndClose();
            };

            _keepScreenOffTimer = new System.Windows.Forms.Timer();
            _keepScreenOffTimer.Interval = MonitorReOffDebounceMs;
            _keepScreenOffTimer.Tick += OnKeepScreenOffTick;

            _desktopWatchTimer = new System.Windows.Forms.Timer();
            _desktopWatchTimer.Interval = DesktopWatchIntervalMs;
            _desktopWatchTimer.Tick += OnDesktopWatchTick;

            _hudTimer = new System.Windows.Forms.Timer();
            _hudTimer.Interval = HudRevealDurationMs;
            _hudTimer.Tick += OnHudTimerTick;

            _hudLiveTimer = new System.Windows.Forms.Timer();
            _hudLiveTimer.Interval = 1000;
            _hudLiveTimer.Tick += delegate
            {
                if (_hardwareOff || !_awayActive || _exiting || _suspended || _sessionLocked || !_hudAwake)
                {
                    _hudLiveTimer.Stop();
                    return;
                }
                UpdateHudDisplay();
            };

            _exitTimer = new System.Windows.Forms.Timer();
            _exitTimer.Interval = 5500;
            _exitTimer.Tick += delegate
            {
                _exitTimer.Stop();
                Close();
            };

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // WS_EX_TOOLWINDOW so it never shows in Alt+Tab
                cp.ExStyle |= 0x80;
                return cp;
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _powerNotifyHandle = NativeMethods.RegisterPowerSettingNotification(
                Handle,
                ref NativeMethods.GUID_CONSOLE_DISPLAY_STATE,
                0);
        }

        private static readonly string AwayActiveMarkerPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "away_active.json");

        private static void WriteAwayActiveMarker(DateTime startedUtc, bool hardwareOff, bool dimOnly)
        {
            string tmpPath = AwayActiveMarkerPath + ".tmp";
            try
            {
                int pid = Process.GetCurrentProcess().Id;
                string mode = hardwareOff ? "hardware-off" : (dimOnly ? "dim-only" : "active-blackout");
                string json = string.Format(
                    "{{\"pid\":{0},\"startedUtc\":\"{1:O}\",\"notifyWeChatOnSessionDone\":true,\"mode\":\"{2}\"}}",
                    pid,
                    startedUtc,
                    mode);
                File.WriteAllText(tmpPath, json, Utf8NoBom);
                if (!NativeMethods.MoveFileEx(
                    tmpPath,
                    AwayActiveMarkerPath,
                    NativeMethods.MOVEFILE_REPLACE_EXISTING | NativeMethods.MOVEFILE_WRITE_THROUGH))
                {
                    if (File.Exists(AwayActiveMarkerPath))
                    {
                        File.Delete(AwayActiveMarkerPath);
                    }
                    File.Move(tmpPath, AwayActiveMarkerPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("WriteAwayActiveMarker failed: " + ex.Message);
                try
                {
                    if (File.Exists(tmpPath)) File.Delete(tmpPath);
                }
                catch { }
            }
        }

        private static void ClearAwayActiveMarker()
        {
            string tmpPath = AwayActiveMarkerPath + ".tmp";
            try
            {
                if (File.Exists(AwayActiveMarkerPath))
                {
                    File.Delete(AwayActiveMarkerPath);
                }
                if (File.Exists(tmpPath))
                {
                    File.Delete(tmpPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("ClearAwayActiveMarker failed: " + ex.Message);
            }
        }

        private void AcquireAwayActiveMutex()
        {
            ReleaseAwayActiveMutex();
            try
            {
                bool createdNew;
                _awayActiveMutex = new Mutex(true, AwayActiveMutexName, out createdNew);
                Logger.Log("AwayActiveMutex acquired: createdNew=" + createdNew);
            }
            catch (Exception ex)
            {
                Logger.Log("AcquireAwayActiveMutex failed: " + ex.Message);
            }
        }

        private void ReleaseAwayActiveMutex()
        {
            if (_awayActiveMutex == null) return;
            try { _awayActiveMutex.ReleaseMutex(); } catch { }
            try { _awayActiveMutex.Close(); } catch { }
            _awayActiveMutex = null;
        }

        private void ShowBlackoutAndHideCursor()
        {
            SyncBlackoutForms();
            if (_blackoutForms.Count > 0 && !_cursorHidden)
            {
                Cursor.Hide();
                _cursorHidden = true;
            }
        }

        private void SyncBlackoutForms()
        {
            Screen[] screens = Screen.AllScreens;
            while (_blackoutForms.Count > screens.Length)
            {
                int last = _blackoutForms.Count - 1;
                BlackoutForm extra = _blackoutForms[last];
                _blackoutForms.RemoveAt(last);
                DisposeBlackoutForm(extra);
            }
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle bounds = screens[i].Bounds;
                bool isPrimary = screens[i].Primary || i == 0;
                if (i < _blackoutForms.Count)
                {
                    BlackoutForm existing = _blackoutForms[i];
                    if (existing != null && !existing.IsDisposed)
                    {
                        existing.EnsureBoundsTopMost(bounds);
                        continue;
                    }
                    _blackoutForms[i] = CreateAndShowBlackoutForm(bounds, isPrimary);
                }
                else
                {
                    _blackoutForms.Add(CreateAndShowBlackoutForm(bounds, isPrimary));
                }
            }
        }

        private static BlackoutForm CreateAndShowBlackoutForm(Rectangle bounds, bool isPrimary)
        {
            var form = new BlackoutForm(bounds, isPrimary);
            form.Show();
            form.EnsureBoundsTopMost(bounds);
            return form;
        }

        private static string FormatPresetHoursShort(double hours)
        {
            if (Math.Abs(hours - Math.Round(hours, 1)) < 0.02)
            {
                return hours.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "h";
            }
            return hours.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "h";
        }

        private void InitializeMaintainDuration(double? initialHoursOverride)
        {
            if (initialHoursOverride.HasValue && initialHoursOverride.Value > 0)
            {
                double minutes = initialHoursOverride.Value * 60.0;
                int matched = -1;
                for (int i = 0; i < MaintainPresetMinutes.Length; i++)
                {
                    if (Math.Abs(MaintainPresetMinutes[i] - minutes) < 0.25)
                    {
                        matched = i;
                        break;
                    }
                }
                if (matched >= 0)
                {
                    _selectedPresetIndex = matched;
                    _maintainDuration = TimeSpan.FromMinutes(MaintainPresetMinutes[matched]);
                    _activePresetShortLabel = FormatPresetHoursShort(MaintainPresetMinutes[matched] / 60.0);
                }
                else
                {
                    _selectedPresetIndex = -1;
                    _maintainDuration = TimeSpan.FromMinutes(Math.Max(0.05, minutes));
                    _activePresetShortLabel = FormatPresetHoursShort(initialHoursOverride.Value);
                }
                return;
            }

            _selectedPresetIndex = DefaultPresetIndex;
            _maintainDuration = TimeSpan.FromMinutes(MaintainPresetMinutes[DefaultPresetIndex]);
            _activePresetShortLabel = FormatPresetHoursShort(MaintainPresetMinutes[DefaultPresetIndex] / 60.0);
        }

        private void UpdateTrayIconText()
        {
            try
            {
                string modeTag = _hardwareOff
                    ? "硬件息屏"
                    : (_dimOnly ? "低亮5% " + _activePresetShortLabel : "维持 " + _activePresetShortLabel);
                string txt = string.Format("息屏工作（{0} · 连按3次Esc退出）", modeTag);
                if (txt.Length >= 64) txt = txt.Substring(0, 63);
                _trayIcon.Text = txt;
            }
            catch { }
        }

        private void UpdateModeMenuChecks()
        {
            if (_modeBlackoutMenuItem != null) _modeBlackoutMenuItem.Checked = !_dimOnly;
            if (_modeDimOnlyMenuItem != null) _modeDimOnlyMenuItem.Checked = _dimOnly;
        }

        private void SetDisplayMode(bool dimOnly, string triggerSource)
        {
            if (_hardwareOff || _exiting || _suspended || _dimOnly == dimOnly) return;
            _dimOnly = dimOnly;
            UpdateModeMenuChecks();
            UpdateTrayIconText();

            if (!_awayActive)
            {
                Logger.Log(string.Format("Display mode pre-selected via {0}: dimOnly={1}", triggerSource, _dimOnly));
                return;
            }

            WriteAwayActiveMarker(_startedUtc, _hardwareOff, _dimOnly);
            if (_sessionLocked)
            {
                Logger.Log(string.Format("Display mode updated while locked via {0}: dimOnly={1}", triggerSource, _dimOnly));
                return;
            }

            if (_dimOnly)
            {
                DisposeBlackoutFormsOnly();
                if (!_cursorHidden)
                {
                    try { Cursor.Hide(); _cursorHidden = true; } catch { }
                }
                _hudAwake = true;
                UpdateHudDisplay();
                _hudTimer.Stop();
                _hudTimer.Start();
                _hudLiveTimer.Start();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    _brightnessGuard.DimToLevel(DimOnlyBrightnessLevel);
                    Logger.Log(string.Format(
                        "Display mode switched via {0} -> dim-only (level={1}, brightness={2})",
                        triggerSource,
                        DimOnlyBrightnessLevel,
                        _brightnessGuard.DiagnosticNote ?? "none"));
                });
            }
            else
            {
                HideFloatingHudForm();
                ShowBlackoutAndHideCursor();
                _hudAwake = true;
                UpdateHudDisplay();
                _hudTimer.Stop();
                _hudTimer.Start();
                _hudLiveTimer.Start();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    _brightnessGuard.PulseWakeLevel(BlackoutWakeBrightnessLevel);
                    Logger.Log(string.Format(
                        "Display mode switched via {0} -> active-blackout (wakePulse={1})",
                        triggerSource,
                        BlackoutWakeBrightnessLevel));
                });
            }
        }

        private void SelectMaintainPreset(int index, string triggerSource)
        {
            if (index < 0 || index >= MaintainPresetMinutes.Length || _exiting) return;
            _selectedPresetIndex = index;
            _maintainDuration = TimeSpan.FromMinutes(MaintainPresetMinutes[index]);
            _activePresetShortLabel = FormatPresetHoursShort(MaintainPresetMinutes[index] / 60.0);

            for (int i = 0; i < _durationMenuItems.Count; i++)
            {
                _durationMenuItems[i].Checked = (i == index);
            }
            UpdateTrayIconText();

            if (_startedUtc != DateTime.MinValue)
            {
                DateTime now = DateTime.UtcNow;
                DateTime targetEnd = _startedUtc + _maintainDuration;
                DateTime minSafeEnd = now.AddSeconds(MinPresetCycleSafetyMarginSeconds);
                _maintainEndsUtc = targetEnd > minSafeEnd ? targetEnd : minSafeEnd;
                ResyncMaxDurationTimer();
                Logger.Log(string.Format(
                    "Maintain duration switched via {0}: preset={1}, endsUtc={2:O}",
                    triggerSource,
                    _activePresetShortLabel,
                    _maintainEndsUtc));
            }
            else
            {
                Logger.Log(string.Format("Maintain duration pre-selected via {0}: preset={1}", triggerSource, _activePresetShortLabel));
            }

            if (_hudAwake)
            {
                UpdateHudDisplay();
                _hudTimer.Stop();
                _hudTimer.Start();
            }
        }

        private void CycleMaintainDurationPreset()
        {
            int nextIndex = _selectedPresetIndex >= 0
                ? (_selectedPresetIndex + 1) % MaintainPresetMinutes.Length
                : DefaultPresetIndex;
            SelectMaintainPreset(nextIndex, "prts-right-click");
        }

        private void ResyncMaxDurationTimer()
        {
            if (_maintainEndsUtc == DateTime.MinValue || _exiting) return;
            double remainingMs = (_maintainEndsUtc - DateTime.UtcNow).TotalMilliseconds;
            if (remainingMs < 1000) remainingMs = 1000;
            if (remainingMs > int.MaxValue) remainingMs = int.MaxValue;
            _maxDurationTimer.Stop();
            _maxDurationTimer.Interval = (int)Math.Ceiling(remainingMs);
            _maxDurationTimer.Start();
        }

        private void OnRightClickInput()
        {
            PostToUiThread(delegate
            {
                if (_hardwareOff || !_awayActive || _exiting || _suspended || _sessionLocked) return;
                // Only cycle duration once the PRTS card is already visible so the first blind click only wakes the card.
                if (!_hudAwake) return;
                CycleMaintainDurationPreset();
            });
        }

        private void OnMiddleClickInput()
        {
            PostToUiThread(delegate
            {
                if (_hardwareOff || !_awayActive || _exiting || _suspended || _sessionLocked) return;
                // Only toggle display mode once the PRTS card is already visible so the first blind click only wakes the card.
                if (!_hudAwake) return;
                SetDisplayMode(!_dimOnly, "prts-middle-click");
            });
        }

        private void OnWakeHint(int escCount)
        {
            PostToUiThread(delegate
            {
                if (_hardwareOff || !_awayActive || _exiting || _suspended || _sessionLocked) return;
                UpdateHudDisplay();
                _hudTimer.Stop();
                _hudTimer.Start();
                _hudLiveTimer.Start();

                if (!_hudAwake)
                {
                    _hudAwake = true;
                    if (!_dimOnly)
                    {
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            _brightnessGuard.PulseWakeLevel(BlackoutWakeBrightnessLevel);
                        });
                    }
                }
            });
        }

        private void UpdateHudDisplay()
        {
            DateTime nowUtc = DateTime.UtcNow;
            TimeSpan elapsed = _startedUtc == DateTime.MinValue ? TimeSpan.Zero : nowUtc - _startedUtc;
            if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
            TimeSpan remaining = _maintainEndsUtc == DateTime.MinValue ? _maintainDuration : _maintainEndsUtc - nowUtc;
            if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;

            string uptimeText = FormatHmsDuration(elapsed);
            string clockText = DateTime.Now.ToString("HH:mm:ss");
            string footerText = string.Format("{0} · 剩余 {1}", _activePresetShortLabel, FormatHmsDuration(remaining));
            if (_dimOnly)
            {
                if (_floatingHudForm == null || _floatingHudForm.IsDisposed)
                {
                    _floatingHudForm = new PrtsHudForm();
                }
                _floatingHudForm.ShowHud(uptimeText, clockText, footerText, true);
            }
            else
            {
                for (int i = 0; i < _blackoutForms.Count; i++)
                {
                    _blackoutForms[i].ShowHud(uptimeText, clockText, footerText, false);
                }
            }
        }

        private static string FormatHmsDuration(TimeSpan elapsed)
        {
            int totalHours = (int)Math.Floor(elapsed.TotalHours);
            return string.Format("{0:D2}:{1:D2}:{2:D2}", totalHours, elapsed.Minutes, elapsed.Seconds);
        }

        private void OnHudTimerTick(object sender, EventArgs e)
        {
            _hudTimer.Stop();
            HideHudAndReDim();
        }

        private void HideHudAndReDim()
        {
            _hudLiveTimer.Stop();
            for (int i = 0; i < _blackoutForms.Count; i++)
            {
                _blackoutForms[i].HideHud();
            }
            if (_floatingHudForm != null && !_floatingHudForm.IsDisposed)
            {
                _floatingHudForm.Hide();
            }
            if (_hudAwake)
            {
                _hudAwake = false;
                if (!_hardwareOff && !_dimOnly && _awayActive && !_exiting && !_suspended && !_sessionLocked)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        _brightnessGuard.ReDimToZero();
                    });
                }
            }
        }

        private void OnTripleEscExit()
        {
            PostToUiThread(delegate
            {
                if (_exiting || _suspended) return;
                Logger.Log("Triple-Esc exit sequence detected; restoring desktop.");
                FinishAndRestore("检测到连按 3 次 Esc，已退出息屏保活并恢复正常睡眠与合盖休眠。");
            });
        }

        private void DisposeBlackoutFormsOnly()
        {
            for (int i = 0; i < _blackoutForms.Count; i++)
            {
                DisposeBlackoutForm(_blackoutForms[i]);
            }
            _blackoutForms.Clear();
        }

        private void HideFloatingHudForm()
        {
            if (_floatingHudForm != null)
            {
                try
                {
                    if (!_floatingHudForm.IsDisposed)
                    {
                        _floatingHudForm.Close();
                        _floatingHudForm.Dispose();
                    }
                }
                catch { }
                _floatingHudForm = null;
            }
        }

        private void HideBlackoutAndRestoreCursor()
        {
            _hudTimer.Stop();
            _hudLiveTimer.Stop();
            _hudAwake = false;
            if (_cursorHidden)
            {
                try { Cursor.Show(); } catch { }
                _cursorHidden = false;
            }
            HideFloatingHudForm();
            DisposeBlackoutFormsOnly();
        }

        private static void DisposeBlackoutForm(BlackoutForm form)
        {
            if (form == null || form.IsDisposed) return;
            try { form.Close(); } catch { }
            try { form.Dispose(); } catch { }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            RunOnUiThread(delegate
            {
                if (!_hardwareOff && _awayActive && !_exiting && !_suspended && !_sessionLocked)
                {
                    if (_dimOnly)
                    {
                        if (_hudAwake && _floatingHudForm != null && !_floatingHudForm.IsDisposed)
                        {
                            Rectangle primaryBounds = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
                            _floatingHudForm.SyncSizeAndPosition(primaryBounds);
                        }
                    }
                    else
                    {
                        Logger.Log("DisplaySettingsChanged detected; syncing blackout forms.");
                        SyncBlackoutForms();
                    }
                }
            });
        }

        public void BeginAwaySequence()
        {
            ClearAwayActiveMarker();
            int pct;
            if (IsLowBattery(out pct))
            {
                Logger.Log(string.Format("Low battery pre-check triggered ({0}% on battery). Aborting away mode.", pct));
                ReleaseSingleInstanceLockSafe();
                ShowNotificationAndExit(
                    "未启动息屏保活",
                    string.Format("当前未插电且电量仅 {0}%（低于{1}%），为避免耗尽已跳过保活。", pct, LowBatteryPercentThreshold),
                    ToolTipIcon.Warning);
                return;
            }

            // Set LIDACTION=0 immediately so closing the lid during the grace delay won't sleep.
            bool lidOk = _lidGuard.EnableDoNothingOnLidClose();
            Logger.Log(string.Format("LidActionGuard: ok={0}, {1}", lidOk, _lidGuard.DiagnosticNote));

            _graceStartUtc = DateTime.UtcNow;
            Logger.Log("Away sequence started; waiting " + GraceDelayMs + "ms grace delay and quiet input.");
            _graceTimer.Interval = GraceDelayMs;
            _graceTimer.Start();
        }

        private void OnGraceTimerTick(object sender, EventArgs e)
        {
            _graceTimer.Stop();
            if (_exiting) return;

            if (_trayMenu != null && _trayMenu.Visible)
            {
                _graceStartUtc = DateTime.UtcNow;
                _graceTimer.Interval = GracePollIntervalMs;
                _graceTimer.Start();
                return;
            }

            double elapsedMs = (DateTime.UtcNow - _graceStartUtc).TotalMilliseconds;
            uint idleMs = DesktopHelper.GetIdleTimeMs();
            if (idleMs < InputQuietThresholdMs && elapsedMs < MaxGraceWaitMs)
            {
                _graceTimer.Interval = GracePollIntervalMs;
                _graceTimer.Start();
                return;
            }

            Logger.Log(string.Format("Grace wait finished (elapsed={0:F0}ms, inputIdle={1}ms).", elapsedMs, idleMs));

            // Run WinRT Bluetooth toggle off the STA UI thread before final screen-off.
            ThreadPool.QueueUserWorkItem(delegate
            {
                string btResult = BluetoothHelper.DisableBluetoothRadios();
                Logger.Log("Bluetooth: " + btResult);

                RunOnUiThread(delegate
                {
                    EnterAwayState();
                });
            });
        }

        private void EnterAwayState()
        {
            if (_exiting) return;

            int pct;
            if (IsLowBattery(out pct))
            {
                Logger.Log(string.Format("Low battery detected before away entry ({0}% on battery). Aborting.", pct));
                _lidGuard.Restore();
                ReleaseSingleInstanceLockSafe();
                ShowNotificationAndExit(
                    "未启动息屏保活",
                    string.Format("当前未插电且电量仅 {0}%（低于{1}%），为避免耗尽已取消息屏。", pct, LowBatteryPercentThreshold),
                    ToolTipIcon.Warning);
                return;
            }

            bool alreadyLocked = DesktopHelper.IsSessionLocked();
            if (!alreadyLocked)
            {
                bool hooksOk = _inputBlocker.Install(OnWakeHint, OnTripleEscExit, OnRightClickInput, OnMiddleClickInput);
                Logger.Log(string.Format(
                    "InputBlocker installed: ok={0}, kb={1}, mouse={2}, note={3}",
                    hooksOk,
                    _inputBlocker.IsKeyboardHooked,
                    _inputBlocker.IsMouseHooked,
                    _inputBlocker.DiagnosticNote));

                if (!hooksOk)
                {
                    _inputBlocker.Uninstall();
                    _lidGuard.Restore();
                    ReleaseSingleInstanceLockSafe();
                    ShowNotificationAndExit("息屏保活启动失败", "未能挂载键鼠截断钩子，已自动恢复正常。", ToolTipIcon.Warning);
                    return;
                }
            }
            else
            {
                _sessionLocked = true;
                _sessionLockedUtc = DateTime.UtcNow;
                _sessionLockedObserved = true;
                Logger.Log("Session is already locked at away entry; skipping InputBlocker hooks.");
            }

            _keepAlive.Activate(
                "AwayScreenOff keeping agent and downloads awake while screen is off",
                !_hardwareOff);
            Logger.Log(string.Format(
                "PowerKeepAlive: mode={0}, system={1}, execution={2}, display={3}, legacy={4}, note={5}",
                _hardwareOff ? "hardware-off" : (_dimOnly ? "dim-only" : "active-blackout"),
                _keepAlive.SystemRequestActive,
                _keepAlive.ExecutionRequestActive,
                _keepAlive.DisplayRequestActive,
                _keepAlive.LegacyExecutionStateActive,
                _keepAlive.DiagnosticNote));

            _startedUtc = DateTime.UtcNow;
            _maintainEndsUtc = _startedUtc + _maintainDuration;
            _awayActive = true;
            _suspended = false;
            _nonDefaultDesktopCount = 0;
            _lockedSettleReOffCount = 0;

            AcquireAwayActiveMutex();
            WriteAwayActiveMarker(_startedUtc, _hardwareOff, _dimOnly);

            _batteryTimer.Start();
            ResyncMaxDurationTimer();
            _desktopWatchTimer.Start();

            if (_hardwareOff)
            {
                // Execute monitor off strictly LAST after all guards, hooks, radios and timers are ready.
                TurnOffDisplaySync();

                // Fallback check in case display didn't turn off or bounced back on during Modern Standby transition.
                ScheduleKeepScreenOff(1500);
            }
            else if (!alreadyLocked)
            {
                if (_trayMenu != null && _trayMenu.Visible)
                {
                    try { _trayMenu.Close(); } catch { }
                }
                if (_dimOnly)
                {
                    if (!_cursorHidden)
                    {
                        try { Cursor.Hide(); _cursorHidden = true; } catch { }
                    }
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        _brightnessGuard.DimToLevel(DimOnlyBrightnessLevel);
                        Logger.Log(string.Format(
                            "DimOnly engaged: level={0}, brightness={1}",
                            DimOnlyBrightnessLevel,
                            _brightnessGuard.DiagnosticNote ?? "none"));
                    });
                }
                else
                {
                    ShowBlackoutAndHideCursor();
                    int screenCount = _blackoutForms.Count;
                    // Run WMI brightness dimming off the UI thread so WH_KEYBOARD_LL / WH_MOUSE_LL hooks stay lock-free.
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        _brightnessGuard.DimToZero();
                        Logger.Log(string.Format(
                            "ActiveBlackout engaged: screens={0}, brightness={1}",
                            screenCount,
                            _brightnessGuard.DiagnosticNote ?? "none"));
                    });
                }
            }
            else
            {
                Logger.Log("ActiveBlackout UI/brightness dim skipped because session is already locked.");
            }
        }

        private bool IsInLockedSettleWindow()
        {
            if (!_sessionLocked) return false;
            if (_lockedSettleReOffCount >= MaxLockedSettleReOffAttempts) return false;
            DateTime now = DateTime.UtcNow;
            bool nearStart = _startedUtc != DateTime.MinValue && (now - _startedUtc).TotalMilliseconds < LockedSettleWindowMs;
            bool nearLock = _sessionLockedUtc != DateTime.MinValue && (now - _sessionLockedUtc).TotalMilliseconds < PostLockSettleWindowMs;
            return nearStart || nearLock;
        }

        private int GetDisplayReOffDelayMs()
        {
            if (!_sessionLocked)
            {
                return MonitorReOffDebounceMs;
            }
            return IsInLockedSettleWindow() ? LockedSettleReOffDebounceMs : LockedIdleReOffDelayMs;
        }

        private void HandleSessionLocked(string source)
        {
            if (_exiting || _suspended || !_awayActive) return;

            if (!_sessionLocked)
            {
                _sessionLocked = true;
                _sessionLockedUtc = DateTime.UtcNow;
                _sessionLockedObserved = true;
                _nonDefaultDesktopCount = 0;
                _inputBlocker.Uninstall();
                if (!_hardwareOff)
                {
                    HideBlackoutAndRestoreCursor();
                    _brightnessGuard.Restore();
                }
                try
                {
                    _trayIcon.Text = "息屏保活运行中（已锁屏保活，解锁后自动恢复）";
                }
                catch { }
                Logger.Log("Session locked (" + source + "); releasing LL hooks while keeping power/lid guards active.");
            }

            if (_hardwareOff)
            {
                // Re-check display state shortly after lock because SessionLock/Modern Standby often lights up the lock screen.
                ScheduleKeepScreenOff(500);
            }
        }

        private void ScheduleKeepScreenOff(int delayMs)
        {
            if (!_hardwareOff || !_awayActive || _exiting || _suspended) return;
            _keepScreenOffTimer.Stop();
            _keepScreenOffTimer.Interval = delayMs;
            _keepScreenOffTimer.Start();
        }

        private void OnKeepScreenOffTick(object sender, EventArgs e)
        {
            _keepScreenOffTimer.Stop();
            if (_awaitingDisplayOffBeforeClose)
            {
                if (_lastDisplayState != 0 && _standbySettleRetries < 3)
                {
                    _standbySettleRetries++;
                    Logger.Log("Standby fallback re-sending SC_MONITORPOWER=2 (attempt=" + _standbySettleRetries + ").");
                    TurnOffDisplaySync();
                    _keepScreenOffTimer.Interval = 1200;
                    _keepScreenOffTimer.Start();
                    return;
                }
                _awaitingDisplayOffBeforeClose = false;
                Close();
                return;
            }
            if (!_hardwareOff || !_awayActive || _exiting || _suspended) return;

            if (!_sessionLocked)
            {
                string desktopName;
                if (!DesktopHelper.IsInputDesktopDefault(out desktopName))
                {
                    if (DesktopHelper.IsSessionLocked())
                    {
                        HandleSessionLocked("KeepScreenOff/WTS");
                        return;
                    }
                    Logger.Log("Input desktop is not Default (" + (desktopName ?? "inaccessible") + ") while unlocked; aborting monitor re-off and restoring.");
                    FinishAndRestore("检测到安全桌面切换，已解除键鼠截断并恢复正常睡眠与合盖休眠。");
                    return;
                }
            }

            if (_lastDisplayState != 0)
            {
                double elapsedMs = (DateTime.UtcNow - _lastMonitorOffSentUtc).TotalMilliseconds;
                if (elapsedMs < MonitorReOffCooldownMs)
                {
                    int waitMs = Math.Max(150, (int)(MonitorReOffCooldownMs - elapsedMs));
                    ScheduleKeepScreenOff(waitMs);
                    return;
                }
                _monitorReOffCount++;
                if (_sessionLocked && IsInLockedSettleWindow())
                {
                    _lockedSettleReOffCount++;
                }
                Logger.Log(string.Format(
                    "Display state is {0} during away mode (locked={1}); re-sending SC_MONITORPOWER=2 (count={2}, settleCount={3}, blockedKb={4}, blockedMouse={5}).",
                    _lastDisplayState,
                    _sessionLocked,
                    _monitorReOffCount,
                    _lockedSettleReOffCount,
                    _inputBlocker.BlockedKeyboardCount,
                    _inputBlocker.BlockedMouseCount));
                TurnOffDisplaySync();
            }
        }

        private void OnDesktopWatchTick(object sender, EventArgs e)
        {
            if (!_awayActive || _exiting || _suspended || _sessionLocked) return;

            string desktopName;
            if (DesktopHelper.IsInputDesktopDefault(out desktopName))
            {
                _nonDefaultDesktopCount = 0;
                return;
            }

            if (DesktopHelper.IsSessionLocked())
            {
                HandleSessionLocked("DesktopWatch/WTS");
                return;
            }

            _nonDefaultDesktopCount++;
            if (_nonDefaultDesktopCount >= 2)
            {
                Logger.Log("Non-Default unlocked input desktop detected (" + (desktopName ?? "Winlogon/Secure") + "). Releasing input blocker.");
                FinishAndRestore("检测到 Ctrl+Alt+Del 或安全桌面界面，已解除键鼠截断并恢复正常睡眠与合盖休眠。");
            }
        }

        private void TurnOffDisplaySync()
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                _lastMonitorOffSentUtc = DateTime.UtcNow;
                NativeMethods.SendMessage(
                    Handle,
                    NativeMethods.WM_SYSCOMMAND,
                    NativeMethods.SC_MONITORPOWER,
                    NativeMethods.MONITOR_OFF);
                Logger.Log("Sent SC_MONITORPOWER=2 to own window handle.");
            }
            catch (Exception ex)
            {
                Logger.Log("TurnOffDisplaySync failed: " + ex.Message);
            }
        }

        private static bool IsLowBattery(out int percent)
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            percent = (int)Math.Round(ps.BatteryLifePercent * 100);
            bool isUnknown = (ps.BatteryChargeStatus & BatteryChargeStatus.Unknown) == BatteryChargeStatus.Unknown;
            bool hasBattery = !isUnknown && (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            return hasBattery && ps.PowerLineStatus == PowerLineStatus.Offline && percent < LowBatteryPercentThreshold;
        }

        private void OnBatteryAndKeepAliveTick(object sender, EventArgs e)
        {
            if (_exiting || _suspended) return;

            if (!_hardwareOff && !_sessionLocked)
            {
                if (_dimOnly)
                {
                    if (_hudAwake && _floatingHudForm != null && !_floatingHudForm.IsDisposed)
                    {
                        _floatingHudForm.ReinforceTopMost();
                    }
                }
                else
                {
                    for (int i = 0; i < _blackoutForms.Count; i++)
                    {
                        _blackoutForms[i].ReinforceTopMost();
                    }
                }
            }

            if (_maintainEndsUtc != DateTime.MinValue && DateTime.UtcNow >= _maintainEndsUtc)
            {
                EnterRealStandbyAndExit(string.Format(
                    "Maintain timer reached ({0}). Releasing guards, restoring brightness/lid, locking and entering real sleep.",
                    _activePresetShortLabel));
                return;
            }

            _keepAlive.ReassertLegacy();

            int pct;
            if (IsLowBattery(out pct))
            {
                EnterRealStandbyAndExit(string.Format(
                    "Low battery protection triggered ({0}% < {1}% on battery). Releasing guards, restoring brightness/lid, locking and entering real sleep.",
                    pct,
                    LowBatteryPercentThreshold));
            }
        }

        private void CleanupGuardsAndMarkers(bool releaseSingleInstanceLock)
        {
            _graceTimer.Stop();
            _batteryTimer.Stop();
            _maxDurationTimer.Stop();
            _keepScreenOffTimer.Stop();
            _desktopWatchTimer.Stop();
            _hudTimer.Stop();
            _hudLiveTimer.Stop();
            HideBlackoutAndRestoreCursor();
            _brightnessGuard.Restore();
            _inputBlocker.Uninstall();
            _keepAlive.Dispose();
            _lidGuard.Restore();
            ClearAwayActiveMarker();
            ReleaseAwayActiveMutex();
            if (releaseSingleInstanceLock)
            {
                ReleaseSingleInstanceLockSafe();
            }
        }

        private void EnterRealStandbyAndExit(string logReason)
        {
            if (_exiting) return;
            _exiting = true;
            _awayActive = false;
            Logger.Log(string.Format(
                "{0} (blockedKb={1}, blockedMouse={2})",
                logReason,
                _inputBlocker.BlockedKeyboardCount,
                _inputBlocker.BlockedMouseCount));

            CleanupGuardsAndMarkers(true);

            _trayIcon.Visible = false;
            try
            {
                bool locked = NativeMethods.LockWorkStation();
                Logger.Log("LockWorkStation before real standby: ok=" + locked);
            }
            catch (Exception ex)
            {
                Logger.Log("LockWorkStation failed before real standby: " + ex.Message);
            }

            _standbyTimer.Start();
        }

        private void TriggerSystemStandbyAndClose()
        {
            try
            {
                bool suspended = NativeMethods.SetSuspendState(false, false, false);
                if (suspended)
                {
                    Logger.Log("SetSuspendState(Suspend) succeeded; system entering real standby.");
                    Close();
                    return;
                }
                Logger.Log("SetSuspendState(Suspend) returned false (err=" + Marshal.GetLastWin32Error() + "); using monitored SC_MONITORPOWER=2 fallback.");
            }
            catch (Exception ex)
            {
                Logger.Log("TriggerSystemStandby failed: " + ex.Message + "; using monitored SC_MONITORPOWER=2 fallback.");
            }

            _awaitingDisplayOffBeforeClose = true;
            _standbySettleRetries = 0;
            TurnOffDisplaySync();
            _keepScreenOffTimer.Interval = 1200;
            _keepScreenOffTimer.Start();
            _exitTimer.Interval = 5000;
            _exitTimer.Start();
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            Logger.Log("SessionSwitch: " + e.Reason);
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                RunOnUiThread(delegate
                {
                    HandleSessionLocked("SessionSwitch.SessionLock");
                });
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                RunOnUiThread(delegate
                {
                    if (!_exiting && (_suspended || _sessionLocked || _awayActive))
                    {
                        _sessionLocked = false;
                        FinishAndRestore(null);
                    }
                });
            }
        }

        private void RunOnUiThread(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                if (InvokeRequired)
                {
                    BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void PostToUiThread(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(action);
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void ReleaseSingleInstanceLockSafe()
        {
            if (_releaseSingleInstanceLock != null)
            {
                try { _releaseSingleInstanceLock(); } catch { }
            }
        }

        private void FinishAndRestore(string customMessage)
        {
            if (_exiting) return;
            _exiting = true;
            _awayActive = false;

            long kbBlocked = _inputBlocker.BlockedKeyboardCount;
            long mouseBlocked = _inputBlocker.BlockedMouseCount;

            CleanupGuardsAndMarkers(true);

            TimeSpan elapsed = _startedUtc == DateTime.MinValue
                ? TimeSpan.Zero
                : DateTime.UtcNow - _startedUtc;

            string durationText = FormatDuration(elapsed);
            string body = customMessage ?? string.Format("已解除键鼠截断并恢复正常睡眠与合盖休眠（本次挂机 {0}），蓝牙保持关闭。", durationText);
            Logger.Log(string.Format(
                "Restored normal sleep. {0} (sessionLockObserved={1}, blockedKb={2}, blockedMouse={3})",
                body,
                _sessionLockedObserved,
                kbBlocked,
                mouseBlocked));

            if (DesktopHelper.IsSessionLocked())
            {
                Logger.Log("Session is locked at exit; skipping balloon notification so display is not woken.");
                _trayIcon.Visible = false;
                Close();
                return;
            }

            ShowNotificationAndExit("息屏保活已结束", body, ToolTipIcon.Info);
        }

        private void ShowNotificationAndExit(string title, string text, ToolTipIcon icon)
        {
            _exiting = true;
            try
            {
                _trayIcon.Text = title;
                _trayIcon.ShowBalloonTip(5000, title, text, icon);
            }
            catch (Exception ex)
            {
                Logger.Log("ShowBalloonTip failed: " + ex.Message);
            }
            _exitTimer.Start();
        }

        private static string FormatDuration(TimeSpan elapsed)
        {
            int totalMinutes = (int)Math.Floor(elapsed.TotalMinutes);
            if (totalMinutes < 1)
            {
                int secs = Math.Max(1, (int)Math.Round(elapsed.TotalSeconds));
                return secs + " 秒";
            }
            if (totalMinutes < 60)
            {
                return totalMinutes + " 分钟";
            }
            int hours = totalMinutes / 60;
            int mins = totalMinutes % 60;
            return mins == 0
                ? hours + " 小时"
                : string.Format("{0} 小时 {1} 分钟", hours, mins);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_POWERBROADCAST)
            {
                long wp = m.WParam.ToInt64();
                if (wp == NativeMethods.PBT_APMSUSPEND)
                {
                    if (_awaitingDisplayOffBeforeClose)
                    {
                        _awaitingDisplayOffBeforeClose = false;
                        _keepScreenOffTimer.Stop();
                        _exitTimer.Stop();
                        Logger.Log("PBT_APMSUSPEND received while settling standby fallback; closing cleanly.");
                        Close();
                        return;
                    }
                    if (!_exiting && !_suspended)
                    {
                        _suspended = true;
                        _awayActive = false;
                        long kbBlocked = _inputBlocker.BlockedKeyboardCount;
                        long mouseBlocked = _inputBlocker.BlockedMouseCount;
                        CleanupGuardsAndMarkers(false);
                        Logger.Log(string.Format(
                            "PBT_APMSUSPEND received (power button / sleep). Blackout, brightness, hooks, mutex and lid restored (blockedKb={0}, blockedMouse={1}).",
                            kbBlocked,
                            mouseBlocked));
                    }
                }
                else if (wp == NativeMethods.PBT_APMRESUMESUSPEND || wp == NativeMethods.PBT_APMRESUMEAUTOMATIC)
                {
                    if (_suspended && !_exiting)
                    {
                        Logger.Log("Power resume received (" + wp + "); finishing away mode.");
                        FinishAndRestore(null);
                    }
                }
                else if (wp == NativeMethods.PBT_POWERSETTINGCHANGE && m.LParam != IntPtr.Zero)
                {
                    try
                    {
                        var setting = (NativeMethods.POWERBROADCAST_SETTING)Marshal.PtrToStructure(
                            m.LParam,
                            typeof(NativeMethods.POWERBROADCAST_SETTING));
                        if (setting.PowerSetting == NativeMethods.GUID_CONSOLE_DISPLAY_STATE && setting.DataLength >= 4)
                        {
                            _lastDisplayState = unchecked((int)setting.Data);
                            Logger.Log("Console display state changed -> " + _lastDisplayState + " (0=Off,1=On,2=Dim)");
                            if (_awaitingDisplayOffBeforeClose && _lastDisplayState == 0)
                            {
                                _awaitingDisplayOffBeforeClose = false;
                                _keepScreenOffTimer.Stop();
                                _exitTimer.Stop();
                                Close();
                            }
                            else if (_hardwareOff && _awayActive && !_exiting && !_suspended && _lastDisplayState != 0)
                            {
                                ScheduleKeepScreenOff(GetDisplayReOffDelayMs());
                            }
                        }
                    }
                    catch { }
                }
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _awayActive = false;
                SystemEvents.SessionSwitch -= OnSessionSwitch;
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                CleanupGuardsAndMarkers(false);
                _brightnessGuard.Dispose();
                _inputBlocker.Dispose();
                _keepAlive.Dispose();
                _lidGuard.Dispose();
                if (_graceTimer != null) _graceTimer.Dispose();
                if (_batteryTimer != null) _batteryTimer.Dispose();
                if (_maxDurationTimer != null) _maxDurationTimer.Dispose();
                if (_keepScreenOffTimer != null) _keepScreenOffTimer.Dispose();
                if (_desktopWatchTimer != null) _desktopWatchTimer.Dispose();
                if (_hudTimer != null) _hudTimer.Dispose();
                if (_hudLiveTimer != null) _hudLiveTimer.Dispose();
                if (_standbyTimer != null) _standbyTimer.Dispose();
                if (_exitTimer != null) _exitTimer.Dispose();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                if (_trayMenu != null) _trayMenu.Dispose();
                if (_appIcon != null) _appIcon.Dispose();
            }
            if (_powerNotifyHandle != IntPtr.Zero)
            {
                NativeMethods.UnregisterPowerSettingNotification(_powerNotifyHandle);
                _powerNotifyHandle = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }
    }

    internal static class Logger
    {
        private static readonly string LogPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "away.log");

        private static readonly object Sync = new object();

        public static void ResetIfLarge()
        {
            try
            {
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 65536)
                {
                    File.Delete(LogPath);
                }
            }
            catch { }
        }

        public static void Log(string message)
        {
            try
            {
                lock (Sync)
                {
                    string line = string.Format(
                        "[{0}] {1}{2}",
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                        message,
                        Environment.NewLine);
                    File.AppendAllText(LogPath, line, new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                DesktopHelper.EnableDpiAwareness();
                bool checkMode = false;
                bool restoreLidMode = false;
                bool hardwareOff = false;
                double? initialHoursOverride = null;
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        string a = args[i];
                        if (string.Equals(a, "--check", StringComparison.OrdinalIgnoreCase)) checkMode = true;
                        else if (string.Equals(a, "--restore-lid", StringComparison.OrdinalIgnoreCase)) restoreLidMode = true;
                        else if (string.Equals(a, "--hardware-off", StringComparison.OrdinalIgnoreCase)) hardwareOff = true;
                        else if (string.Equals(a, "--hours", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                        {
                            double h;
                            if (double.TryParse(
                                args[i + 1],
                                System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture,
                                out h) && h > 0)
                            {
                                initialHoursOverride = h;
                            }
                            i++;
                        }
                    }
                }

                if (checkMode)
                {
                    return RunSelfCheck();
                }
                if (restoreLidMode)
                {
                    Logger.Log("Manual --restore-lid: " + LidActionGuard.RestoreFromBackupFileIfPresent());
                    return 0;
                }

                bool createdNew;
                Mutex mutex = new Mutex(true, @"Local\AwayScreenOff_SingleInstance_Mutex", out createdNew);
                if (!createdNew)
                {
                    mutex.Close();
                    Logger.Log("Second instance ignored because AwayScreenOff is already running.");
                    return 0;
                }

                bool mutexReleased = false;
                Action releaseMutexOnce = delegate
                {
                    if (mutexReleased) return;
                    mutexReleased = true;
                    // Close the handle (not just ReleaseMutex) so a new launch during the 5.5s exit toast gets createdNew=true.
                    try { mutex.ReleaseMutex(); } catch { }
                    try { mutex.Close(); } catch { }
                };

                try
                {
                    Logger.ResetIfLarge();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    using (var form = new AwayWatcherForm(releaseMutexOnce, hardwareOff, initialHoursOverride))
                    {
                        form.BeginAwaySequence();
                        Application.Run(form);
                    }
                }
                finally
                {
                    releaseMutexOnce();
                }

                return 0;
            }
            catch (Exception ex)
            {
                Logger.Log("FATAL: " + ex.ToString());
                return 1;
            }
        }

        private static bool IsMutexHeld(string name)
        {
            try
            {
                using (Mutex existing = Mutex.OpenExisting(name))
                {
                    return existing != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static int RunSelfCheck()
        {
            string checkPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selfcheck.log");
            var lines = new List<string>();
            try
            {
                lines.Add("timestamp=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                bool createdNew;
                using (var mutex = new Mutex(true, @"Local\AwayScreenOff_SelfCheck_Mutex", out createdNew))
                {
                    lines.Add("mutex=" + createdNew);
                }
                lines.Add("away_active_mutex_held=" + IsMutexHeld(AwayWatcherForm.AwayActiveMutexName));

                lines.Add("radios=" + BluetoothHelper.InspectRadios());

                using (var ka = new PowerKeepAlive())
                {
                    ka.Activate("AwayScreenOff self-check", true);
                    lines.Add(string.Format(
                        "power_keep_alive: system={0}, execution={1}, display={2}, legacy={3}, note={4}",
                        ka.SystemRequestActive,
                        ka.ExecutionRequestActive,
                        ka.DisplayRequestActive,
                        ka.LegacyExecutionStateActive,
                        ka.DiagnosticNote));
                }

                lines.Add("brightness=" + BrightnessGuard.InspectCurrent());
                lines.Add("screens=" + Screen.AllScreens.Length);

                PowerStatus ps = SystemInformation.PowerStatus;
                lines.Add(string.Format(
                    "power_status: line={0}, charge={1}, percent={2}%",
                    ps.PowerLineStatus,
                    ps.BatteryChargeStatus,
                    Math.Round(ps.BatteryLifePercent * 100)));

                lines.Add("lid_action=" + LidActionGuard.InspectCurrent(true));

                string desktopName;
                bool isDefaultDesktop = DesktopHelper.IsInputDesktopDefault(out desktopName);
                lines.Add(string.Format(
                    "input_desktop: is_default={0}, name={1}, session_locked={2}, input_idle_ms={3}",
                    isDefaultDesktop,
                    desktopName ?? "null",
                    DesktopHelper.IsSessionLocked(),
                    DesktopHelper.GetIdleTimeMs()));

                using (var ib = new InputBlocker())
                {
                    bool hooksOk = ib.Install(null, null);
                    lines.Add(string.Format(
                        "input_blocker: ok={0}, kb={1}, mouse={2}, note={3}",
                        hooksOk,
                        ib.IsKeyboardHooked,
                        ib.IsMouseHooked,
                        ib.DiagnosticNote));
                }

                lines.Add(string.Format(
                    "policy=default_mode=active_blackout, default_maintain_hours={0}, presets_hours=0.5/1/1.5/2/2.5/3, legacy_flag=--hardware-off, low_battery_cutoff_lt={1}%",
                    AwayWatcherForm.DefaultMaintainHours.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture),
                    AwayWatcherForm.LowBatteryPercentThreshold));
            }
            catch (Exception ex)
            {
                lines.Add("exception=" + ex.ToString());
            }

            File.WriteAllLines(checkPath, lines.ToArray(), new UTF8Encoding(false));
            return 0;
        }
    }
}
