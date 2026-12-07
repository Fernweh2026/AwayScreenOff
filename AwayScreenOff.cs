using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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

        public const uint DESKTOP_READOBJECTS = 0x0001;
        public const int UOI_NAME = 2;

        public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;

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
    }

    internal sealed class InputBlocker : IDisposable
    {
        private IntPtr _keyboardHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private NativeMethods.LowLevelHookProc _keyboardProc;
        private NativeMethods.LowLevelHookProc _mouseProc;
        private Action _onBlockedInput;
        private bool _blocking;
        private long _blockedKeyboardCount;
        private long _blockedMouseCount;

        public bool IsKeyboardHooked { get { return _keyboardHook != IntPtr.Zero; } }
        public bool IsMouseHooked { get { return _mouseHook != IntPtr.Zero; } }
        public bool IsActive { get { return _blocking && (_keyboardHook != IntPtr.Zero || _mouseHook != IntPtr.Zero); } }
        public long BlockedKeyboardCount { get { return Interlocked.Read(ref _blockedKeyboardCount); } }
        public long BlockedMouseCount { get { return Interlocked.Read(ref _blockedMouseCount); } }
        public string DiagnosticNote { get; private set; }

        public bool Install(Action onBlockedInput)
        {
            Uninstall();
            _onBlockedInput = onBlockedInput;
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
            _onBlockedInput = null;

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
                NotifyBlockedInput();
                return new IntPtr(1);
            }
            return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _blocking)
            {
                Interlocked.Increment(ref _blockedMouseCount);
                NotifyBlockedInput();
                return new IntPtr(1);
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void NotifyBlockedInput()
        {
            Action cb = _onBlockedInput;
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
    }

    internal sealed class PowerKeepAlive : IDisposable
    {
        private IntPtr _handle = IntPtr.Zero;
        private bool _hasSystemRequest;
        private bool _hasExecutionRequest;
        private bool _disposed;

        public bool SystemRequestActive { get { return _hasSystemRequest; } }
        public bool ExecutionRequestActive { get { return _hasExecutionRequest; } }
        public bool LegacyExecutionStateActive { get; private set; }
        public string DiagnosticNote { get; private set; }

        public void Activate(string reason)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("PowerKeepAlive");
            }
            if (_handle != IntPtr.Zero)
            {
                ReleaseHandleOnly();
            }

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

            uint prev = NativeMethods.SetThreadExecutionState(
                NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED);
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
            NativeMethods.SetThreadExecutionState(
                NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED);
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
                NativeMethods.CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            ReleaseHandleOnly();
            NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
            LegacyExecutionStateActive = false;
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
        private readonly PowerKeepAlive _keepAlive = new PowerKeepAlive();
        private readonly LidActionGuard _lidGuard = new LidActionGuard();
        private readonly InputBlocker _inputBlocker = new InputBlocker();
        private readonly Action _releaseSingleInstanceLock;
        private readonly Icon _appIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly NotifyIcon _trayIcon;
        private readonly System.Windows.Forms.Timer _graceTimer;
        private readonly System.Windows.Forms.Timer _batteryTimer;
        private readonly System.Windows.Forms.Timer _maxDurationTimer;
        private readonly System.Windows.Forms.Timer _keepScreenOffTimer;
        private readonly System.Windows.Forms.Timer _desktopWatchTimer;
        private readonly System.Windows.Forms.Timer _exitTimer;

        private IntPtr _powerNotifyHandle = IntPtr.Zero;
        private DateTime _graceStartUtc;
        private DateTime _startedUtc;
        private DateTime _sessionLockedUtc = DateTime.MinValue;
        private DateTime _lastMonitorOffSentUtc = DateTime.MinValue;
        private bool _awayActive;
        private bool _suspended;
        private bool _sessionLocked;
        private bool _sessionLockedObserved;
        private bool _exiting;
        private int _lastDisplayState = -1;
        private int _nonDefaultDesktopCount;
        private int _monitorReOffCount;
        private int _lockedSettleReOffCount;

        private const int GraceDelayMs = 1500;
        private const int GracePollIntervalMs = 250;
        private const int InputQuietThresholdMs = 1500;
        private const int MaxGraceWaitMs = 6000;
        private const int BatteryPollIntervalMs = 30000;
        private const int DesktopWatchIntervalMs = 400;
        private const int MonitorReOffDebounceMs = 250;
        private const int LockedSettleReOffDebounceMs = 400;
        private const int LockedIdleReOffDelayMs = 12000;
        private const int LockedSettleWindowMs = 10000;
        private const int PostLockSettleWindowMs = 5000;
        private const int MaxLockedSettleReOffAttempts = 5;
        private const int MonitorReOffCooldownMs = 1200;
        private const int MaxDurationMs = 3 * 60 * 60 * 1000;
        private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(3);
        public const int LowBatteryPercentThreshold = 30;

        public AwayWatcherForm(Action releaseSingleInstanceLock)
        {
            _releaseSingleInstanceLock = releaseSingleInstanceLock;

            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Minimized;
            Opacity = 0;
            Size = new System.Drawing.Size(1, 1);
            Location = new System.Drawing.Point(-32000, -32000);

            _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon ?? SystemIcons.Information;
            _trayIcon.Text = "息屏保活运行中（键鼠与F键已截断，按电源键或Ctrl+Alt+Del退出）";
            _trayIcon.Visible = true;

            _trayMenu = new ContextMenuStrip();
            var stopItem = new ToolStripMenuItem("立即结束保活并恢复正常睡眠");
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
            _maxDurationTimer.Interval = MaxDurationMs;
            _maxDurationTimer.Tick += delegate
            {
                ExitSafelyWhileLocked("Max duration timer reached (3 hours). Releasing input hooks, restoring lid action and locking.");
            };

            _keepScreenOffTimer = new System.Windows.Forms.Timer();
            _keepScreenOffTimer.Interval = MonitorReOffDebounceMs;
            _keepScreenOffTimer.Tick += OnKeepScreenOffTick;

            _desktopWatchTimer = new System.Windows.Forms.Timer();
            _desktopWatchTimer.Interval = DesktopWatchIntervalMs;
            _desktopWatchTimer.Tick += OnDesktopWatchTick;

            _exitTimer = new System.Windows.Forms.Timer();
            _exitTimer.Interval = 5500;
            _exitTimer.Tick += delegate
            {
                _exitTimer.Stop();
                Close();
            };

            SystemEvents.SessionSwitch += OnSessionSwitch;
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

        private static void WriteAwayActiveMarker(DateTime startedUtc)
        {
            try
            {
                int pid = Process.GetCurrentProcess().Id;
                string json = string.Format(
                    "{{\"pid\":{0},\"startedUtc\":\"{1:O}\",\"notifyWeChatOnSessionDone\":true}}",
                    pid,
                    startedUtc);
                File.WriteAllText(AwayActiveMarkerPath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Logger.Log("WriteAwayActiveMarker failed: " + ex.Message);
            }
        }

        private static void ClearAwayActiveMarker()
        {
            try
            {
                if (File.Exists(AwayActiveMarkerPath))
                {
                    File.Delete(AwayActiveMarkerPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("ClearAwayActiveMarker failed: " + ex.Message);
            }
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
                    string.Format("当前未插电且电量仅 {0}%（低于30%），为避免耗尽已跳过保活。", pct),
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
                    string.Format("当前未插电且电量仅 {0}%（低于30%），为避免耗尽已取消息屏。", pct),
                    ToolTipIcon.Warning);
                return;
            }

            bool alreadyLocked = DesktopHelper.IsSessionLocked();
            if (!alreadyLocked)
            {
                bool hooksOk = _inputBlocker.Install(null);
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

            _keepAlive.Activate("AwayScreenOff keeping agent and downloads awake while screen is off");
            Logger.Log(string.Format(
                "PowerKeepAlive: system={0}, execution={1}, legacy={2}, note={3}",
                _keepAlive.SystemRequestActive,
                _keepAlive.ExecutionRequestActive,
                _keepAlive.LegacyExecutionStateActive,
                _keepAlive.DiagnosticNote));

            _startedUtc = DateTime.UtcNow;
            _awayActive = true;
            _suspended = false;
            _nonDefaultDesktopCount = 0;
            _lockedSettleReOffCount = 0;

            WriteAwayActiveMarker(_startedUtc);

            _batteryTimer.Start();
            _maxDurationTimer.Start();
            _desktopWatchTimer.Start();

            // Execute monitor off strictly LAST after all guards, hooks, radios and timers are ready.
            TurnOffDisplaySync();

            // Fallback check in case display didn't turn off or bounced back on during Modern Standby transition.
            ScheduleKeepScreenOff(1500);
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
                try
                {
                    _trayIcon.Text = "息屏保活运行中（已锁屏保活，解锁后自动恢复）";
                }
                catch { }
                Logger.Log("Session locked (" + source + "); releasing LL hooks while keeping power/lid guards and screen-off active.");
            }

            // Re-check display state shortly after lock because SessionLock/Modern Standby often lights up the lock screen.
            ScheduleKeepScreenOff(500);
        }

        private void ScheduleKeepScreenOff(int delayMs)
        {
            if (!_awayActive || _exiting || _suspended) return;
            _keepScreenOffTimer.Stop();
            _keepScreenOffTimer.Interval = delayMs;
            _keepScreenOffTimer.Start();
        }

        private void OnKeepScreenOffTick(object sender, EventArgs e)
        {
            _keepScreenOffTimer.Stop();
            if (!_awayActive || _exiting || _suspended) return;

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
            bool hasBattery = (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            return hasBattery && ps.PowerLineStatus == PowerLineStatus.Offline && percent < LowBatteryPercentThreshold;
        }

        private void OnBatteryAndKeepAliveTick(object sender, EventArgs e)
        {
            if (_exiting || _suspended) return;

            if (_startedUtc != DateTime.MinValue && (DateTime.UtcNow - _startedUtc) >= MaxDuration)
            {
                ExitSafelyWhileLocked("Max duration reached (3 hours). Releasing input hooks, restoring lid action and locking.");
                return;
            }

            _keepAlive.ReassertLegacy();

            int pct;
            if (IsLowBattery(out pct))
            {
                ExitSafelyWhileLocked(string.Format("Low battery protection triggered ({0}% < 30% on battery). Releasing input hooks, restoring lid action and locking.", pct));
            }
        }

        private void ExitSafelyWhileLocked(string logReason)
        {
            if (_exiting) return;
            _exiting = true;
            _awayActive = false;
            Logger.Log(string.Format(
                "{0} (blockedKb={1}, blockedMouse={2})",
                logReason,
                _inputBlocker.BlockedKeyboardCount,
                _inputBlocker.BlockedMouseCount));

            _graceTimer.Stop();
            _batteryTimer.Stop();
            _maxDurationTimer.Stop();
            _keepScreenOffTimer.Stop();
            _desktopWatchTimer.Stop();
            _inputBlocker.Uninstall();
            _keepAlive.Dispose();
            _lidGuard.Restore();
            ClearAwayActiveMarker();
            ReleaseSingleInstanceLockSafe();

            try { NativeMethods.LockWorkStation(); } catch { }

            _trayIcon.Visible = false;
            Close();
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

            _graceTimer.Stop();
            _batteryTimer.Stop();
            _maxDurationTimer.Stop();
            _keepScreenOffTimer.Stop();
            _desktopWatchTimer.Stop();
            _inputBlocker.Uninstall();
            _keepAlive.Dispose();
            _lidGuard.Restore();
            ClearAwayActiveMarker();
            ReleaseSingleInstanceLockSafe();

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
                    if (!_exiting && !_suspended)
                    {
                        _suspended = true;
                        _awayActive = false;
                        long kbBlocked = _inputBlocker.BlockedKeyboardCount;
                        long mouseBlocked = _inputBlocker.BlockedMouseCount;
                        _graceTimer.Stop();
                        _batteryTimer.Stop();
                        _maxDurationTimer.Stop();
                        _keepScreenOffTimer.Stop();
                        _desktopWatchTimer.Stop();
                        _inputBlocker.Uninstall();
                        _keepAlive.Dispose();
                        _lidGuard.Restore();
                        ClearAwayActiveMarker();
                        Logger.Log(string.Format(
                            "PBT_APMSUSPEND received (power button / sleep). Input hooks released and lid restored (blockedKb={0}, blockedMouse={1}).",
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
                            if (_awayActive && !_exiting && !_suspended && _lastDisplayState != 0)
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
                ClearAwayActiveMarker();
                SystemEvents.SessionSwitch -= OnSessionSwitch;
                _inputBlocker.Dispose();
                _keepAlive.Dispose();
                _lidGuard.Dispose();
                if (_graceTimer != null) _graceTimer.Dispose();
                if (_batteryTimer != null) _batteryTimer.Dispose();
                if (_maxDurationTimer != null) _maxDurationTimer.Dispose();
                if (_keepScreenOffTimer != null) _keepScreenOffTimer.Dispose();
                if (_desktopWatchTimer != null) _desktopWatchTimer.Dispose();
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
                    File.AppendAllText(LogPath, line, Encoding.UTF8);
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
                if (args != null && args.Length > 0 && string.Equals(args[0], "--check", StringComparison.OrdinalIgnoreCase))
                {
                    return RunSelfCheck();
                }
                if (args != null && args.Length > 0 && string.Equals(args[0], "--restore-lid", StringComparison.OrdinalIgnoreCase))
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

                    using (var form = new AwayWatcherForm(releaseMutexOnce))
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

                lines.Add("radios=" + BluetoothHelper.InspectRadios());

                using (var ka = new PowerKeepAlive())
                {
                    ka.Activate("AwayScreenOff self-check");
                    lines.Add(string.Format(
                        "power_keep_alive: system={0}, execution={1}, legacy={2}, note={3}",
                        ka.SystemRequestActive,
                        ka.ExecutionRequestActive,
                        ka.LegacyExecutionStateActive,
                        ka.DiagnosticNote));
                }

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
                    bool hooksOk = ib.Install(null);
                    lines.Add(string.Format(
                        "input_blocker: ok={0}, kb={1}, mouse={2}, note={3}",
                        hooksOk,
                        ib.IsKeyboardHooked,
                        ib.IsMouseHooked,
                        ib.DiagnosticNote));
                }

                lines.Add(string.Format("policy=max_duration_hours=3, low_battery_cutoff_lt={0}%", AwayWatcherForm.LowBatteryPercentThreshold));
            }
            catch (Exception ex)
            {
                lines.Add("exception=" + ex.ToString());
            }

            File.WriteAllLines(checkPath, lines.ToArray(), Encoding.UTF8);
            return 0;
        }
    }
}
