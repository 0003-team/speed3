using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Program Entry Point
    // ==========================================
    static class Program
    {
        private const string SingleInstanceMutexName = @"Local\SpeedThree_SingleInstance_Mutex_v1";
        private const string WakeupEventName = @"Local\SpeedThree_SingleInstance_Wakeup_v1";

        private static Mutex _singleInstanceMutex;
        private static EventWaitHandle _wakeupEvent;
        private static ManualResetEvent _shutdownEvent;
        private static bool _mutexOwned = false;
        private static int _mutexOwnerThreadId = -1;
        private static int _listenerStarted = 0;

        private static string GetCrashLogPath()
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "speedthree");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "crash.log");
            }
            catch
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            }
        }

        private static string WriteCrashLog(string source, object errorObj)
        {
            string logPath = GetCrashLogPath();
            try
            {
                string detail = errorObj != null ? errorObj.ToString() : "Unknown error";
                string entry = string.Format(
                    CultureInfo.InvariantCulture,
                    "[{0:yyyy-MM-dd HH:mm:ss}] [{1}]{2}{3}{2}----------------------------------------{2}",
                    DateTime.Now,
                    source,
                    Environment.NewLine,
                    detail);
                File.AppendAllText(logPath, entry, Encoding.UTF8);
            }
            catch { }
            return logPath;
        }

        private static bool TryAcquireSingleInstance(bool isElevating)
        {
            int waitMs = isElevating ? 5000 : 0;
            try
            {
                SecurityIdentifier worldSid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                MutexSecurity mSec = new MutexSecurity();
                mSec.AddAccessRule(new MutexAccessRule(worldSid, MutexRights.FullControl, AccessControlType.Allow));

                bool createdNew;
                _singleInstanceMutex = new Mutex(false, SingleInstanceMutexName, out createdNew, mSec);
                try
                {
                    _mutexOwned = _singleInstanceMutex.WaitOne(waitMs, false);
                }
                catch (AbandonedMutexException)
                {
                    _mutexOwned = true;
                }

                if (_mutexOwned)
                {
                    _mutexOwnerThreadId = Thread.CurrentThread.ManagedThreadId;
                    return true;
                }
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                // Another instance (possibly elevated) already holds the mutex with tighter ACL
                return false;
            }
            catch
            {
                // Fallback without custom security descriptor
                try
                {
                    bool createdNew;
                    _singleInstanceMutex = new Mutex(false, SingleInstanceMutexName, out createdNew);
                    try
                    {
                        _mutexOwned = _singleInstanceMutex.WaitOne(waitMs, false);
                    }
                    catch (AbandonedMutexException)
                    {
                        _mutexOwned = true;
                    }

                    if (_mutexOwned)
                    {
                        _mutexOwnerThreadId = Thread.CurrentThread.ManagedThreadId;
                        return true;
                    }
                    return false;
                }
                catch
                {
                    return true;
                }
            }
        }

        private static void SignalRunningInstance()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(WakeupEventName, EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize))
                {
                    ev.Set();
                    return;
                }
            }
            catch { }

            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(WakeupEventName))
                {
                    ev.Set();
                }
            }
            catch { }
        }

        private static void InitWakeupHandles()
        {
            try
            {
                _shutdownEvent = new ManualResetEvent(false);
                SecurityIdentifier worldSid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                EventWaitHandleSecurity evSec = new EventWaitHandleSecurity();
                evSec.AddAccessRule(new EventWaitHandleAccessRule(worldSid, EventWaitHandleRights.FullControl, AccessControlType.Allow));

                bool createdNew;
                _wakeupEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeupEventName, out createdNew, evSec);
            }
            catch
            {
                try
                {
                    _wakeupEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeupEventName);
                }
                catch { }
            }
        }

        private static void StartWakeupListener(MainForm form)
        {
            if (_wakeupEvent == null || _shutdownEvent == null || form == null) return;
            if (Interlocked.Exchange(ref _listenerStarted, 1) != 0) return;

            Thread t = new Thread(delegate() {
                WaitHandle[] handles = new WaitHandle[] { _wakeupEvent, _shutdownEvent };
                while (true)
                {
                    try
                    {
                        int idx = WaitHandle.WaitAny(handles);
                        if (idx == 1 || idx == WaitHandle.WaitTimeout) break;
                        if (idx == 0)
                        {
                            if (!form.IsDisposed && form.IsHandleCreated)
                            {
                                form.BeginInvoke(new Action(delegate {
                                    if (!form.IsDisposed)
                                    {
                                        form.RestoreFromTray();
                                    }
                                }));
                            }
                        }
                    }
                    catch
                    {
                        break;
                    }
                }
            });
            t.IsBackground = true;
            t.Name = "SpeedThree_SingleInstance_WakeupListener";
            t.Start();
        }

        internal static void ReleaseSingleInstance()
        {
            try
            {
                if (_shutdownEvent != null) _shutdownEvent.Set();
            }
            catch { }

            try
            {
                if (_singleInstanceMutex != null && _mutexOwned && Thread.CurrentThread.ManagedThreadId == _mutexOwnerThreadId)
                {
                    _singleInstanceMutex.ReleaseMutex();
                    _mutexOwned = false;
                }
            }
            catch { }

            try
            {
                if (_singleInstanceMutex != null)
                {
                    _singleInstanceMutex.Dispose();
                    _singleInstanceMutex = null;
                }
            }
            catch { }

            try
            {
                if (_wakeupEvent != null)
                {
                    _wakeupEvent.Dispose();
                    _wakeupEvent = null;
                }
            }
            catch { }

            try
            {
                if (_shutdownEvent != null)
                {
                    _shutdownEvent.Dispose();
                    _shutdownEvent = null;
                }
            }
            catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            bool isElevating = false;
            bool startMinimized = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--elevating", StringComparison.OrdinalIgnoreCase))
                    {
                        isElevating = true;
                    }
                    else if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                }
            }

            if (!TryAcquireSingleInstance(isElevating))
            {
                if (!startMinimized)
                {
                    SignalRunningInstance();
                }
                return;
            }

            InitWakeupHandles();

            try
            {
                NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            }
            catch { }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                WriteCrashLog("UnhandledException", e.ExceptionObject);
            };
            Application.ThreadException += (s, e) => {
                WriteCrashLog("ThreadException", e.Exception);
            };
            try
            {
                MainForm mainForm = new MainForm(startMinimized);
                mainForm.HandleCreated += delegate {
                    StartWakeupListener(mainForm);
                };
                if (mainForm.IsHandleCreated)
                {
                    StartWakeupListener(mainForm);
                }
                Application.Run(mainForm);
            }
            catch (Exception ex)
            {
                string logPath = WriteCrashLog("FatalMain", ex);
                try
                {
                    MessageBox.Show(
                        "An unexpected error occurred and the application could not continue.\n\nDetails were saved to:\n" + logPath,
                        "speedthree - Unexpected Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                catch { }
            }
            finally
            {
                ReleaseSingleInstance();
            }
        }
    }
}
