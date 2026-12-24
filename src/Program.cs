using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using AndroidOsX.Updater;
using WinForms = System.Windows.Forms;

[assembly: AssemblyTitle("androidos_x")]
[assembly: AssemblyDescription("androidos_x Control Panel & Full Emulator Controller")]
[assembly: AssemblyProduct("androidos_x")]
[assembly: AssemblyVersion("1.0.9.0")]
[assembly: AssemblyFileVersion("1.0.9.0")]

namespace AndroidOsX
{
    public static class NativeMethods
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SystemParametersInfo(int uiAction, int uiParam, ref RECT pvParam, int fWinIni);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool EnableWindow(IntPtr hWnd, bool bEnable);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    public class SecondaryDisplayConfig
    {
        public int Id { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Dpi { get; set; }
    }

    public static class AppEnv
    {
        public const string AppName = "androidos_x";
        public const string WhatsAppNumber = "249906840981";
        public const string WhatsAppDisplay = "\u200e+249906840981\u200e";
        public const string WhatsAppUrl = "https://wa.me/249906840981";

        public static readonly string SdkRoot = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        public static readonly string EmulatorExe = System.IO.Path.Combine(SdkRoot, "emulator", "emulator.exe");
        public static readonly string AdbExe = System.IO.Path.Combine(SdkRoot, "platform-tools", "adb.exe");

        private static System.Drawing.Icon _emuSmallIcon;
        private static System.Drawing.Icon _emuBigIcon;
        private static readonly HashSet<IntPtr> _iconAppliedHwnds = new HashSet<IntPtr>();

        public static void SetupEnvironment()
        {
            Environment.SetEnvironmentVariable("__COMPAT_LAYER", "RunAsInvoker");
            Environment.SetEnvironmentVariable("ANDROID_HOME", SdkRoot);
            Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", SdkRoot);
            string extra = System.IO.Path.Combine(SdkRoot, "emulator") + ";" + System.IO.Path.Combine(SdkRoot, "platform-tools");
            string curPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            Environment.SetEnvironmentVariable("PATH", extra + ";" + curPath);
        }

        public static ImageSource LoadEmbeddedIcon()
        {
            try
            {
                Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("emulator-play.ico");
                if (st != null)
                {
                    IconBitmapDecoder dec = new IconBitmapDecoder(st, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    BitmapFrame best = null;
                    foreach (BitmapFrame f in dec.Frames)
                    {
                        if (best == null || f.PixelWidth > best.PixelWidth) best = f;
                    }
                    if (best != null)
                    {
                        best.Freeze();
                        return best;
                    }
                }
            }
            catch { }
            return null;
        }

        private static void EnsureEmbeddedWin32Icons()
        {
            if (_emuSmallIcon != null && _emuBigIcon != null) return;
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("emulator-play.ico"))
                {
                    if (st != null)
                    {
                        using (System.Drawing.Icon baseIco = new System.Drawing.Icon(st))
                        {
                            _emuSmallIcon = new System.Drawing.Icon(baseIco, new System.Drawing.Size(32, 32));
                            _emuBigIcon = new System.Drawing.Icon(baseIco, new System.Drawing.Size(64, 64));
                        }
                    }
                }
            }
            catch { }
        }

        public static void ApplyIconToEmulatorWindow(IntPtr hwnd)
        {
            const uint WM_SETICON = 0x0080;
            if (_iconAppliedHwnds.Contains(hwnd)) return;
            EnsureEmbeddedWin32Icons();
            if (_emuSmallIcon != null) NativeMethods.SendMessage(hwnd, WM_SETICON, (IntPtr)0, _emuSmallIcon.Handle);
            if (_emuBigIcon != null) NativeMethods.SendMessage(hwnd, WM_SETICON, (IntPtr)1, _emuBigIcon.Handle);
            _iconAppliedHwnds.Add(hwnd);
        }

        public static Viewbox MakeWhatsAppIcon(double size)
        {
            Canvas c = new Canvas { Width = 64, Height = 64 };
            c.Children.Add(new Ellipse { Width = 60, Height = 60, Fill = AppTheme.Brush("#25D366") });
            Canvas.SetLeft(c.Children[0], 2);
            Canvas.SetTop(c.Children[0], 2);
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path
            {
                Fill = Brushes.White,
                Data = Geometry.Parse("M32 14c-9.9 0-18 8-18 17.9 0 3.2.8 6.3 2.4 9L14 50l9.4-2.5c2.6 1.4 5.5 2.2 8.6 2.2 9.9 0 18-8 18-17.9S41.9 14 32 14zm0 32.7c-2.7 0-5.4-.7-7.7-2.1l-.6-.3-5.6 1.5 1.5-5.4-.4-.6c-1.5-2.4-2.3-5.1-2.3-7.9 0-8.2 6.8-14.9 15.1-14.9s15.1 6.7 15.1 14.9S40.3 46.7 32 46.7zm8.3-11.2c-.5-.2-2.7-1.3-3.1-1.5-.4-.2-.7-.2-1 .2s-1.1 1.5-1.4 1.8c-.3.3-.5.3-1 .1s-1.9-.7-3.6-2.2c-1.3-1.2-2.2-2.6-2.5-3.1-.3-.5 0-.7.2-.9.2-.2.5-.5.7-.8.2-.3.3-.5.5-.8.2-.3.1-.6 0-.8-.1-.2-1-2.4-1.4-3.3-.4-.9-.7-.8-1-.8h-.9c-.3 0-.8.1-1.2.6-.4.5-1.6 1.6-1.6 3.8s1.6 4.4 1.9 4.7c.2.3 3.2 4.9 7.8 6.9 1.1.5 1.9.7 2.6 1 1.1.3 2.1.3 2.9.2.9-.1 2.7-1.1 3.1-2.2.4-1.1.4-2 .3-2.2-.2-.2-.5-.3-.9-.5z")
            };
            c.Children.Add(p);
            return new Viewbox { Width = size, Height = size, Child = c };
        }

        public static void OpenWhatsApp()
        {
            try
            {
                Process.Start(new ProcessStartInfo(WhatsAppUrl) { UseShellExecute = true });
            }
            catch { }
        }

        public static HashSet<uint> GetQemuPids()
        {
            HashSet<uint> qemuPids = new HashSet<uint>();
            string[] names = { "qemu-system-x86_64", "qemu-system-aarch64" };
            foreach (string procName in names)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(procName))
                    {
                        qemuPids.Add((uint)p.Id);
                    }
                }
                catch { }
            }
            return qemuPids;
        }

        public static List<IntPtr> FindEmulatorHwnds()
        {
            List<IntPtr> hwnds = new List<IntPtr>();
            HashSet<uint> qemuPids = GetQemuPids();
            if (qemuPids.Count == 0) return hwnds;

            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (NativeMethods.IsWindowVisible(hwnd))
                {
                    uint pid = 0;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    if (qemuPids.Contains(pid))
                    {
                        NativeMethods.RECT r;
                        NativeMethods.GetWindowRect(hwnd, out r);
                        int w = r.Right - r.Left;
                        int h = r.Bottom - r.Top;
                        if (w > 120 && h > 120)
                        {
                            int len = NativeMethods.GetWindowTextLength(hwnd);
                            string title = "";
                            if (len > 0)
                            {
                                StringBuilder sb = new StringBuilder(len + 1);
                                NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
                                title = sb.ToString();
                            }
                            if (title.IndexOf("Extended Controls", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                hwnds.Add(hwnd);
                            }
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);
            return hwnds;
        }

        public static bool IsEmulatorRunning()
        {
            return GetQemuPids().Count > 0 || FindEmulatorHwnds().Count > 0;
        }

        public static void MaximizeEmulatorFullScreen(IntPtr hwnd)
        {
            const int SW_RESTORE = 9;
            NativeMethods.RECT work = new NativeMethods.RECT();
            NativeMethods.SystemParametersInfo(0x0030, 0, ref work, 0);
            int workW = work.Right - work.Left;
            int workH = work.Bottom - work.Top;
            if (NativeMethods.IsZoomed(hwnd))
            {
                NativeMethods.ShowWindow(hwnd, SW_RESTORE);
            }
            NativeMethods.MoveWindow(hwnd, work.Left, work.Top, workW, workH, true);
            NativeMethods.SetForegroundWindow(hwnd);
        }

        public static bool IsEmulatorFullScreen()
        {
            NativeMethods.RECT work = new NativeMethods.RECT();
            NativeMethods.SystemParametersInfo(0x0030, 0, ref work, 0);
            int workW = work.Right - work.Left;
            int workH = work.Bottom - work.Top;
            foreach (IntPtr hwnd in FindEmulatorHwnds())
            {
                NativeMethods.RECT cur;
                if (NativeMethods.GetWindowRect(hwnd, out cur))
                {
                    int curW = cur.Right - cur.Left;
                    int curH = cur.Bottom - cur.Top;
                    if (curW >= workW - 20 && curH >= workH - 20 && Math.Abs(cur.Left - work.Left) <= 10 && Math.Abs(cur.Top - work.Top) <= 10)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool EnforceEmulatorFullScreenAndSuppressSettings(bool suppressEmuUi)
        {
            const uint WM_CLOSE = 0x0010;
            const uint WM_SYSCOMMAND = 0x0112;
            const int SC_CLOSE = 0xF060;
            const int SW_HIDE = 0;
            const int GWL_STYLE = -16;
            const int WS_MAXIMIZEBOX = 0x00010000;
            const int WS_MINIMIZEBOX = 0x00020000;
            const int WS_THICKFRAME = 0x00040000;
            const int WS_SYSMENU = 0x00080000;
            const uint SWP_FLAGS = 0x0001 | 0x0002 | 0x0004 | 0x0020;

            HashSet<uint> qemuPids = GetQemuPids();
            if (qemuPids.Count == 0) return false;

            NativeMethods.RECT work = new NativeMethods.RECT();
            NativeMethods.SystemParametersInfo(0x0030, 0, ref work, 0);
            int workW = work.Right - work.Left;
            int workH = work.Bottom - work.Top;
            bool extendedIntercepted = false;

            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hwnd)) return true;

                int len = NativeMethods.GetWindowTextLength(hwnd);
                string title = "";
                if (len > 0)
                {
                    StringBuilder sb = new StringBuilder(len + 1);
                    NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
                    title = sb.ToString();
                }

                uint pid = 0;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                bool isExtendedControls = title.IndexOf("Extended Controls", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!qemuPids.Contains(pid) && !isExtendedControls) return true;

                StringBuilder clsSb = new StringBuilder(128);
                NativeMethods.GetClassName(hwnd, clsSb, clsSb.Capacity);
                string cls = clsSb.ToString();

                NativeMethods.RECT r;
                NativeMethods.GetWindowRect(hwnd, out r);
                int w = r.Right - r.Left;
                int h = r.Bottom - r.Top;

                bool isToolBar = cls.IndexOf("ToolSaveBits", StringComparison.OrdinalIgnoreCase) >= 0
                    || (title == "Emulator" && ((w > 0 && w <= 120) || (h > 0 && h <= 60)));

                if (isExtendedControls || isToolBar)
                {
                    if (suppressEmuUi)
                    {
                        if (isExtendedControls)
                        {
                            NativeMethods.ShowWindow(hwnd, SW_HIDE);
                            NativeMethods.PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                            NativeMethods.PostMessage(hwnd, WM_SYSCOMMAND, (IntPtr)SC_CLOSE, IntPtr.Zero);
                            extendedIntercepted = true;
                        }
                        else
                        {
                            NativeMethods.EnableWindow(hwnd, false);
                            NativeMethods.ShowWindow(hwnd, SW_HIDE);
                        }
                    }
                    else if (isToolBar)
                    {
                        NativeMethods.EnableWindow(hwnd, true);
                    }
                    return true;
                }

                if (w > 120 && h > 120)
                {
                    int style = NativeMethods.GetWindowLong(hwnd, GWL_STYLE);
                    int desired = style | WS_MAXIMIZEBOX | WS_MINIMIZEBOX | WS_THICKFRAME | WS_SYSMENU;
                    if (style != desired)
                    {
                        NativeMethods.SetWindowLong(hwnd, GWL_STYLE, desired);
                        NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_FLAGS);
                    }
                    ApplyIconToEmulatorWindow(hwnd);

                    bool isMaximizedAttempt = NativeMethods.IsZoomed(hwnd) || (w >= workW - 20 && h >= workH - 20);
                    bool needsFullSnap = Math.Abs(r.Left - work.Left) > 8 || Math.Abs(r.Top - work.Top) > 8 || w < workW - 8 || h < workH - 8;
                    if (isMaximizedAttempt && needsFullSnap)
                    {
                        MaximizeEmulatorFullScreen(hwnd);
                    }
                }
                return true;
            }, IntPtr.Zero);
            return extendedIntercepted;
        }

        public static void EnsureEmulatorResizable()
        {
            EnforceEmulatorFullScreenAndSuppressSettings(!UpdateService.State.AllowBuiltInEmuSettings);
        }

        public static void ResolveDisplaySpec(string dispPreset, int customW, int customH, int customDpi, out int w, out int h, out int dpi)
        {
            switch (dispPreset)
            {
                case "hd":
                    w = 720; h = 1600; dpi = 320; break;
                case "tablet":
                    w = 1600; h = 2560; dpi = 320; break;
                case "desktop":
                    w = 1920; h = 1080; dpi = 240; break;
                case "custom":
                    w = Math.Max(320, Math.Min(3840, customW));
                    h = Math.Max(480, Math.Min(3840, customH));
                    dpi = Math.Max(120, Math.Min(640, customDpi));
                    break;
                default:
                    w = 1080; h = 2400; dpi = 420; break;
            }
        }

        public static void StartEmulatorProcess(string avd, string gpu, bool coldBoot, bool noSkin, bool arabicLocale, bool wipeData)
        {
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi;
            ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            UpdateAvdConfigResolution(avd, gw, gh, gdpi);

            StringBuilder args = new StringBuilder();
            args.Append("-avd \"").Append(avd).Append("\" -gpu ").Append(gpu).Append(" -netdelay none -netspeed full");
            if (coldBoot) args.Append(" -no-snapshot-load");
            if (noSkin) args.Append(" -no-skin");
            if (arabicLocale) args.Append(" -prop persist.sys.locale=ar-EG");
            if (wipeData) args.Append(" -wipe-data");

            ProcessStartInfo psi = new ProcessStartInfo(EmulatorExe, args.ToString())
            {
                WorkingDirectory = SdkRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);
        }

        public static void ApplyDpiScale(out double scaleX, out double scaleY)
        {
            scaleX = 1.0;
            scaleY = 1.0;
            try
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero))
                {
                    if (g.DpiX > 0) scaleX = g.DpiX / 96.0;
                    if (g.DpiY > 0) scaleY = g.DpiY / 96.0;
                }
            }
            catch { }
        }

        public static bool ApplyEmulatorWindowSize(string sizePreset, int scalePercent, int customW, int customH, int guestW, int guestH, out int appliedW, out int appliedH)
        {
            appliedW = 0;
            appliedH = 0;
            List<IntPtr> hwnds = FindEmulatorHwnds();
            if (hwnds.Count == 0) return false;

            NativeMethods.RECT work = new NativeMethods.RECT();
            NativeMethods.SystemParametersInfo(0x0030, 0, ref work, 0);
            int workW = work.Right - work.Left;
            int workH = work.Bottom - work.Top;

            double aspect = (guestH > 0 && guestW > 0) ? ((double)guestW / (double)guestH) : 0.45;
            int targetW;
            int targetH;

            switch (sizePreset)
            {
                case "small":
                    targetH = (int)(workH * 0.62);
                    targetW = Math.Min(workW - 24, (int)(targetH * aspect) + 48);
                    break;
                case "medium":
                    targetH = (int)(workH * 0.78);
                    targetW = Math.Min(workW - 24, (int)(targetH * aspect) + 48);
                    break;
                case "large":
                    targetH = (int)(workH * 0.92);
                    targetW = Math.Min(workW - 24, (int)(targetH * aspect) + 48);
                    break;
                case "fullscreen":
                    targetW = workW;
                    targetH = workH;
                    break;
                case "slider":
                    int pct = Math.Max(45, Math.Min(100, scalePercent));
                    if (pct >= 100)
                    {
                        targetW = workW;
                        targetH = workH;
                    }
                    else
                    {
                        targetH = (int)(workH * (pct / 100.0));
                        targetW = Math.Min(workW - 24, (int)(targetH * aspect) + 48);
                    }
                    break;
                case "custom":
                    targetW = Math.Max(260, Math.Min(workW, customW));
                    targetH = Math.Max(380, Math.Min(workH, customH));
                    break;
                default:
                    targetH = (int)(workH * 0.85);
                    targetW = Math.Min(workW - 24, (int)(targetH * aspect) + 48);
                    break;
            }

            if (targetW > workW) targetW = workW;
            if (targetH > workH) targetH = workH;

            EnsureEmulatorResizable();

            foreach (IntPtr hwnd in hwnds)
            {
                int x = work.Left + Math.Max(0, (workW - targetW) / 2);
                int y = work.Top + Math.Max(0, (workH - targetH) / 2);
                NativeMethods.MoveWindow(hwnd, x, y, targetW, targetH, true);

                NativeMethods.RECT after;
                NativeMethods.GetWindowRect(hwnd, out after);
                int actualW = after.Right - after.Left;
                int actualH = after.Bottom - after.Top;
                int cx = work.Left + Math.Max(0, (workW - actualW) / 2);
                int cy = work.Top + Math.Max(0, (workH - actualH) / 2);
                if (cx != after.Left || cy != after.Top)
                {
                    NativeMethods.MoveWindow(hwnd, cx, cy, actualW, actualH, true);
                }
                appliedW = actualW;
                appliedH = actualH;
                NativeMethods.SetForegroundWindow(hwnd);
            }
            return true;
        }

        public static bool UpdateAvdConfigResolution(string avdName, int width, int height, int dpi)
        {
            if (string.IsNullOrWhiteSpace(avdName)) return false;
            try
            {
                string userProf = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string cfgPath = System.IO.Path.Combine(userProf, ".android", "avd", avdName.Trim() + ".avd", "config.ini");
                if (!File.Exists(cfgPath)) return false;

                string[] lines = File.ReadAllLines(cfgPath, Encoding.UTF8);
                bool hasW = false, hasH = false, hasD = false;
                List<string> updated = new List<string>(lines.Length + 3);
                foreach (string line in lines)
                {
                    if (line.StartsWith("hw.lcd.width=", StringComparison.OrdinalIgnoreCase))
                    {
                        updated.Add("hw.lcd.width=" + width);
                        hasW = true;
                    }
                    else if (line.StartsWith("hw.lcd.height=", StringComparison.OrdinalIgnoreCase))
                    {
                        updated.Add("hw.lcd.height=" + height);
                        hasH = true;
                    }
                    else if (line.StartsWith("hw.lcd.density=", StringComparison.OrdinalIgnoreCase))
                    {
                        updated.Add("hw.lcd.density=" + dpi);
                        hasD = true;
                    }
                    else
                    {
                        updated.Add(line);
                    }
                }
                if (!hasW) updated.Add("hw.lcd.width=" + width);
                if (!hasH) updated.Add("hw.lcd.height=" + height);
                if (!hasD) updated.Add("hw.lcd.density=" + dpi);
                File.WriteAllLines(cfgPath, updated.ToArray(), new UTF8Encoding(false));
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string RunProcessCapture(string exe, string args, int timeoutMs)
        {
            if (!File.Exists(exe)) return "ERROR: " + System.IO.Path.GetFileName(exe) + " not found.";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = SdkRoot
                };
                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return "Timeout";
                    }
                    string combined = (stdout + "\n" + stderr).Trim();
                    return string.IsNullOrEmpty(combined) ? "Done" : combined;
                }
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        public static List<string> ListAvds()
        {
            List<string> list = new List<string>();
            if (!File.Exists(EmulatorExe)) return list;
            string outText = RunProcessCapture(EmulatorExe, "-list-avds", 5000);
            if (outText.StartsWith("ERROR:") || outText.StartsWith("Error:") || outText == "Timeout") return list;
            string[] lines = outText.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string t = line.Trim();
                if (t.Length > 0 && !t.StartsWith("INFO")) list.Add(t);
            }
            return list;
        }

        public static string RunAdb(string args, int timeoutMs)
        {
            return RunProcessCapture(AdbExe, args, timeoutMs);
        }

        public static string RunEmu(string subArgs, int timeoutMs)
        {
            return RunProcessCapture(AdbExe, "emu " + subArgs, timeoutMs);
        }

        public static Button MakeStyledButton(object content, string bgHex, string fgHex, double fontSize, Thickness padding, string borderHex, double minHeight)
        {
            Button btn = new Button
            {
                Content = content,
                Background = AppTheme.Brush(bgHex),
                Foreground = AppTheme.Brush(fgHex),
                FontWeight = FontWeights.SemiBold,
                FontSize = fontSize,
                MinHeight = minHeight,
                Padding = padding,
                BorderThickness = string.IsNullOrEmpty(borderHex) ? new Thickness(0) : new Thickness(1),
                BorderBrush = string.IsNullOrEmpty(borderHex) ? Brushes.Transparent : AppTheme.Brush(borderHex),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;

            Trigger disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "bd"));
            tpl.Triggers.Add(disabledTrigger);

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88, "bd"));
            tpl.Triggers.Add(hoverTrigger);

            btn.Template = tpl;
            return btn;
        }
    }

    /// <summary>
    /// Floating three-dots trigger docked on the right side of the Android Emulator window
    /// to open androidos_x's Arabic settings window directly.
    /// </summary>
    public class ThreeDotsDockWindow : Window
    {
        private readonly Action _onOpenSettings;
        private Border _card;
        private Ellipse[] _dots = new Ellipse[3];
        private TextBlock _caption;
        private bool _allowClose;

        public ThreeDotsDockWindow(Action onOpenSettings)
        {
            _onOpenSettings = onOpenSettings;
            Title = "إعدادات androidos_x";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 48;
            SizeToContent = SizeToContent.Height;
            FlowDirection = FlowDirection.RightToLeft;

            BuildUi();
            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!_allowClose) e.Cancel = true;
            };
        }

        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        public void ApplyTheme()
        {
            ThemePalette pal = AppTheme.Current;
            if (_card != null)
            {
                _card.Background = AppTheme.Brush(pal.SidebarBg);
                _card.BorderBrush = AppTheme.Brush(pal.AccentBlue);
            }
            foreach (Ellipse dot in _dots)
            {
                if (dot != null) dot.Fill = AppTheme.Brush(pal.TextPrimary);
            }
            if (_caption != null) _caption.Foreground = AppTheme.Brush(pal.AccentBlue);
        }

        private void BuildUi()
        {
            ThemePalette pal = AppTheme.Current;
            _card = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.AccentBlue),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(5, 8, 5, 7),
                Opacity = 0.94,
                Cursor = Cursors.Hand,
                ToolTip = "إعدادات المحاكي العربية (•••)"
            };

            StackPanel sp = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            StackPanel dotsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Thickness(0, 1, 0, 4)
            };
            for (int i = 0; i < 3; i++)
            {
                _dots[i] = new Ellipse
                {
                    Width = 5.5,
                    Height = 5.5,
                    Fill = AppTheme.Brush(pal.TextPrimary),
                    Margin = new Thickness(1.5, 0, 1.5, 0)
                };
                dotsRow.Children.Add(_dots[i]);
            }

            _caption = new TextBlock
            {
                Text = "إعدادات",
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            sp.Children.Add(dotsRow);
            sp.Children.Add(_caption);
            _card.Child = sp;

            _card.MouseEnter += delegate { _card.Opacity = 1.0; };
            _card.MouseLeave += delegate { _card.Opacity = 0.94; };
            _card.MouseLeftButtonUp += delegate
            {
                if (_onOpenSettings != null) _onOpenSettings();
            };

            Content = _card;
        }

        public void SyncToEmulator(IntPtr mainHwnd, IntPtr controlHwnd)
        {
            if (mainHwnd == IntPtr.Zero || !NativeMethods.IsWindowVisible(mainHwnd) || NativeMethods.IsIconic(mainHwnd))
            {
                if (IsVisible) Hide();
                return;
            }

            NativeMethods.RECT r;
            if (!NativeMethods.GetWindowRect(mainHwnd, out r))
            {
                if (IsVisible) Hide();
                return;
            }

            double scaleX, scaleY;
            AppEnv.ApplyDpiScale(out scaleX, out scaleY);
            double emuLeft = r.Left / scaleX;
            double emuTop = r.Top / scaleY;
            double emuRight = r.Right / scaleX;
            double emuHeight = (r.Bottom - r.Top) / scaleY;

            Rect wa = SystemParameters.WorkArea;
            double dockW = (ActualWidth > 10) ? ActualWidth : 48;
            double dockH = (ActualHeight > 10) ? ActualHeight : 44;

            double targetLeft;
            if (emuRight + 8 + dockW <= wa.Right)
            {
                targetLeft = emuRight + 6;
            }
            else
            {
                targetLeft = Math.Min(wa.Right, emuRight) - dockW - 10;
            }

            double preferredTop = emuTop + Math.Max(46, Math.Min(120, (emuHeight - dockH) * 0.25));
            double targetTop = Math.Max(wa.Top + 44, Math.Min(wa.Bottom - dockH - 8, preferredTop));

            if (double.IsNaN(Left) || Math.Abs(Left - targetLeft) >= 1.0) Left = targetLeft;
            if (double.IsNaN(Top) || Math.Abs(Top - targetTop) >= 1.0) Top = targetTop;

            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint fgPid = 0;
            if (fg != IntPtr.Zero) NativeMethods.GetWindowThreadProcessId(fg, out fgPid);
            IntPtr dockHwnd = new WindowInteropHelper(this).Handle;
            bool activeRelated = (fg == mainHwnd)
                || (controlHwnd != IntPtr.Zero && fg == controlHwnd)
                || (dockHwnd != IntPtr.Zero && fg == dockHwnd)
                || AppEnv.GetQemuPids().Contains(fgPid);

            if (!IsVisible) Show();
            if (Topmost != activeRelated) Topmost = activeRelated;
        }
    }

    public partial class EmulatorControlWindow : Window
    {
        private int _activeSectionIndex = 0;
        private readonly List<Button> _navButtons = new List<Button>();
        private ContentControl _sectionHost;
        private Border _statusBadge;
        private Ellipse _statusDot;
        private TextBlock _statusText;
        private Button _topStartBtn;
        private Button _topStopBtn;
        private Button _topPauseBtn;
        private Button _topFullEmuBtn;
        private TextBlock _footerLastLog;
        private Border _dropBanner;
        private TextBox _logBox;

        private DispatcherTimer _timer;
        private DispatcherTimer _emuWatchTimer;
        private ThreeDotsDockWindow _dockWindow;
        private bool _allowProcessClose;
        private bool _emuWasSeenRunning;
        private DateTime _directLaunchUtc = DateTime.MinValue;
        private int _stoppedTicksInDirectMode;
        private DateTime _lastExtRedirectUtc = DateTime.MinValue;
        private bool _pendingAutoMax;
        private int _autoMaxDelayTicks;
        private bool _isStatusCheckBusy;
        private bool _isPaused;
        private bool _lastRunningState;

        // Shared state across section switches and theme rebuilds
        private List<string> _cachedAvds = new List<string>();
        private int _savedAvdIndex = 0;
        private int _savedBootIndex = 0;
        private int _savedGpuIndex = 0;
        private bool _savedAutoMax = true;
        private bool _savedNoSkin = true;
        private bool _savedArabic = true;
        private bool _savedWipe = false;
        private string _savedLogText = "";
        private string _lastLogLine = "جاهز للتشغيل والتحكم الكامل.";
        private bool _isRecording;
        private string _recordingOutputPath = "";

        private readonly List<SecondaryDisplayConfig> _secondaryDisplays = new List<SecondaryDisplayConfig>();

        private static readonly string[] SizeKeys = { "default", "small", "medium", "large", "fullscreen", "slider", "custom" };
        private static readonly string[] DispKeys = { "default", "hd", "tablet", "desktop", "custom" };

        private static readonly string[][] NavItems = new string[][]
        {
            new string[] { "🖥", "الشاشات والتشغيل" },
            new string[] { "📶", "الشبكة الخلوية" },
            new string[] { "🔋", "البطارية والطاقة" },
            new string[] { "📍", "الموقع الجغرافي" },
            new string[] { "📞", "الهاتف والرسائل" },
            new string[] { "🎮", "لوحة الأزرار" },
            new string[] { "🎙", "الميكروفون والصوت" },
            new string[] { "☝", "البصمة والأمان" },
            new string[] { "🧭", "المستشعرات الافتراضية" },
            new string[] { "🐞", "السجلات والأخطاء" },
            new string[] { "🕒", "اللقطات (Snapshots)" },
            new string[] { "🎥", "التسجيل والتطبيقات" },
            new string[] { "⚙", "الإعدادات والتحديثات" },
            new string[] { "❓", "المساعدة والمعلومات" }
        };

        public EmulatorControlWindow() : this(false, false)
        {
        }

        public EmulatorControlWindow(bool startHidden, bool launchEmulatorNow)
        {
            Title = "androidos_x - لوحة التحكم الكاملة";
            Icon = AppEnv.LoadEmbeddedIcon();
            AllowDrop = true;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = new FontFamily("Segoe UI");

            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(1200, Math.Max(780, wa.Width * 0.88));
            Height = Math.Min(780, Math.Max(560, wa.Height * 0.88));
            MinWidth = 680;
            MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowState = WindowState.Maximized;

            _savedAutoMax = UpdateService.State.AutoApplySizeOnStart;
            BuildShell();

            _dockWindow = new ThreeDotsDockWindow(delegate { ToggleArabicSettingsFromDock(); });
            StartWatchers();

            DragEnter += OnDragEnterApk;
            DragLeave += OnDragLeaveApk;
            Drop += OnDropApk;
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;

            if (launchEmulatorNow)
            {
                _directLaunchUtc = DateTime.UtcNow;
                LaunchDefaultEmulatorForDirectMode();
            }

            if (startHidden)
            {
                ShowInTaskbar = true;
                Visibility = Visibility.Hidden;
            }
        }

        private void StartWatchers()
        {
            Log("Ready (Native WPF Extended Controller v" + UpdateConfig.CurrentVersion + ").");
            RefreshAvdsAsync();
            UpdateStatusAsync();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _timer.Tick += delegate { UpdateStatusAsync(); };
            _timer.Start();

            _emuWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _emuWatchTimer.Tick += OnEmuWatchTick;
            _emuWatchTimer.Start();

            if (UpdateService.IsConfigured() && UpdateService.State.AutoCheckEnabled)
            {
                DispatcherTimer updTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2000) };
                updTimer.Tick += delegate
                {
                    updTimer.Stop();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            AppUpdateInfo info = UpdateService.CheckForUpdates(false);
                            if (info.HasUpdate && (info.IsMandatory || !UpdateService.IsVersionDismissed(info.Version)))
                            {
                                Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    UpdateDialog dlg = new UpdateDialog(this, info);
                                    dlg.ShowDialog();
                                }));
                            }
                        }
                        catch { }
                    });
                };
                updTimer.Start();
            }
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            UpdateStatusAsync();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowProcessClose && AppEnv.IsEmulatorRunning())
            {
                e.Cancel = true;
                Hide();
                return;
            }
            ShutdownAll();
        }

        public void ShutdownAll()
        {
            _allowProcessClose = true;
            try
            {
                if (_emuWatchTimer != null) _emuWatchTimer.Stop();
                if (_timer != null) _timer.Stop();
                if (_dockWindow != null) _dockWindow.ForceClose();
            }
            catch { }
            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        private void OnEmuWatchTick(object sender, EventArgs e)
        {
            bool suppress = !UpdateService.State.AllowBuiltInEmuSettings;
            if (AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(suppress) && suppress)
            {
                if ((DateTime.UtcNow - _lastExtRedirectUtc).TotalMilliseconds > 500)
                {
                    _lastExtRedirectUtc = DateTime.UtcNow;
                    BringArabicSettingsInPlace();
                }
            }

            List<IntPtr> hwnds = AppEnv.FindEmulatorHwnds();
            IntPtr mainHwnd = hwnds.Count > 0 ? hwnds[0] : IntPtr.Zero;
            bool running = mainHwnd != IntPtr.Zero || AppEnv.IsEmulatorRunning();
            if (running)
            {
                _emuWasSeenRunning = true;
                _stoppedTicksInDirectMode = 0;
            }
            else if (_directLaunchUtc != DateTime.MinValue && !IsVisible)
            {
                bool pastStartupGrace = (DateTime.UtcNow - _directLaunchUtc).TotalSeconds > 20;
                if (_emuWasSeenRunning || pastStartupGrace)
                {
                    _stoppedTicksInDirectMode++;
                    if (_stoppedTicksInDirectMode >= 12)
                    {
                        ShutdownAll();
                        return;
                    }
                }
            }

            if (_dockWindow != null)
            {
                IntPtr ctrlHwnd = IsVisible ? new WindowInteropHelper(this).Handle : IntPtr.Zero;
                _dockWindow.SyncToEmulator(mainHwnd, ctrlHwnd);
            }
        }

        public void ToggleArabicSettingsFromDock()
        {
            if (IsVisible && WindowState != WindowState.Minimized && IsActive)
            {
                Hide();
                return;
            }
            BringArabicSettingsInPlace();
        }

        public void FocusEmulatorFromSecondLaunch()
        {
            List<IntPtr> hwnds = AppEnv.FindEmulatorHwnds();
            if (hwnds.Count > 0)
            {
                if (NativeMethods.IsIconic(hwnds[0])) NativeMethods.ShowWindow(hwnds[0], 9);
                NativeMethods.SetForegroundWindow(hwnds[0]);
            }
            else if (!AppEnv.IsEmulatorRunning())
            {
                LaunchDefaultEmulatorForDirectMode();
            }
        }

        private void LaunchDefaultEmulatorForDirectMode()
        {
            if (!File.Exists(AppEnv.EmulatorExe))
            {
                Show();
                Log("لم يتم العثور على emulator.exe:\n" + AppEnv.EmulatorExe);
                return;
            }
            if (AppEnv.IsEmulatorRunning())
            {
                FocusEmulatorFromSecondLaunch();
                return;
            }

            _pendingAutoMax = UpdateService.State.AutoApplySizeOnStart;
            _autoMaxDelayTicks = 2;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<string> avds = AppEnv.ListAvds();
                    if (avds.Count == 0)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            Show();
                            Log("لا يوجد أي جهاز افتراضي (AVD) معرف حالياً.");
                        }));
                        return;
                    }
                    AppEnv.StartEmulatorProcess(avds[0], "auto", false, true, true, false);
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        Show();
                        Log("خطأ في تشغيل المحاكي: " + ex.Message);
                    }));
                }
            });
        }

        private void BringArabicSettingsInPlace()
        {
            try
            {
                if (!IsVisible) Show();
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Maximized;
                Topmost = true;
                Activate();
                Topmost = false;
                IntPtr selfHwnd = new WindowInteropHelper(this).Handle;
                if (selfHwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(selfHwnd);
                Log("تم فتح إعدادات التطبيق العربية.");
            }
            catch { }
        }

        private void ToggleTheme()
        {
            UpdateService.SetLightMode(!UpdateService.State.LightMode);
            BuildShell();
            ApplyStatusToUi(_lastRunningState);
            if (_dockWindow != null) _dockWindow.ApplyTheme();
        }

        private void BuildShell()
        {
            ThemePalette pal = AppTheme.Current;
            Background = AppTheme.Brush(pal.WindowBg);
            Foreground = AppTheme.Brush(pal.TextPrimary);

            Grid root = new Grid { Background = AppTheme.Brush(pal.WindowBg) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Header Bar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Sidebar + Content
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Status Bar

            // ===== TOP BAR =====
            Border topBar = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 10, 16, 10)
            };
            Grid hdr = new Grid();
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ImageSource ico = AppEnv.LoadEmbeddedIcon();
            if (ico != null)
            {
                titleRow.Children.Add(new Image
                {
                    Source = ico,
                    Width = 34,
                    Height = 34,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            StackPanel titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleCol.Children.Add(new TextBlock
            {
                Text = "لوحة التحكم — " + AppEnv.AppName,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary)
            });
            titleCol.Children.Add(new TextBlock
            {
                Text = "التحكم الكامل في محاكي أندرويد  ·  \u200ev" + UpdateConfig.CurrentVersion + "\u200e",
                FontSize = 11,
                Foreground = AppTheme.Brush(pal.TextMuted)
            });
            titleRow.Children.Add(titleCol);
            Grid.SetColumn(titleRow, 0);
            hdr.Children.Add(titleRow);

            WrapPanel topActions = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _topStartBtn = AppEnv.MakeStyledButton("▶  تشغيل", "#238636", "#FFFFFF", 12, new Thickness(14, 6, 14, 6), null, 34);
            _topStartBtn.Margin = new Thickness(0, 2, 6, 2);
            _topStartBtn.Click += delegate { StartEmulator(); };
            topActions.Children.Add(_topStartBtn);

            _topPauseBtn = AppEnv.MakeStyledButton("⏸  إيقاف مؤقت", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 6, 12, 6), pal.NeutralBtnBorder, 34);
            _topPauseBtn.Margin = new Thickness(0, 2, 6, 2);
            _topPauseBtn.IsEnabled = false;
            _topPauseBtn.Click += delegate { TogglePauseResume(); };
            topActions.Children.Add(_topPauseBtn);

            _topStopBtn = AppEnv.MakeStyledButton("■  إيقاف", "#DA3633", "#FFFFFF", 12, new Thickness(14, 6, 14, 6), null, 34);
            _topStopBtn.Margin = new Thickness(0, 2, 6, 2);
            _topStopBtn.IsEnabled = false;
            _topStopBtn.Click += delegate { StopEmulator(); };
            topActions.Children.Add(_topStopBtn);

            _topFullEmuBtn = AppEnv.MakeStyledButton("⛶  تكبير المحاكي", "#1F6FEB", "#FFFFFF", 12, new Thickness(12, 6, 12, 6), null, 34);
            _topFullEmuBtn.ToolTip = "تكبير شاشة المحاكي بملء الشاشة / استعادة الحجم";
            _topFullEmuBtn.Margin = new Thickness(0, 2, 10, 2);
            _topFullEmuBtn.IsEnabled = false;
            _topFullEmuBtn.Click += delegate { ToggleEmulatorFullScreen(); };
            topActions.Children.Add(_topFullEmuBtn);

            string themeLabel = pal.IsLight ? "🌙  داكن" : "☀  فاتح";
            Button themeBtn = AppEnv.MakeStyledButton(themeLabel, pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(11, 6, 11, 6), pal.NeutralBtnBorder, 34);
            themeBtn.Margin = new Thickness(0, 2, 6, 2);
            themeBtn.Click += delegate { ToggleTheme(); };
            topActions.Children.Add(themeBtn);

            Button maxWinBtn = AppEnv.MakeStyledButton("❐", pal.NeutralBtnBg, pal.NeutralBtnFg, 13, new Thickness(10, 5, 10, 5), pal.NeutralBtnBorder, 34);
            maxWinBtn.ToolTip = "تكبير / استعادة نافذة لوحة التحكم";
            maxWinBtn.Margin = new Thickness(0, 2, 8, 2);
            maxWinBtn.Click += delegate { WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized; };
            topActions.Children.Add(maxWinBtn);

            _statusBadge = new Border
            {
                Background = AppTheme.Brush(pal.StatusStoppedBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 2, 0, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel stRow = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new Ellipse { Width = 8, Height = 8, Fill = AppTheme.Brush(pal.StatusStoppedFg), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            _statusText = new TextBlock { Text = "متوقف", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.StatusStoppedFg) };
            stRow.Children.Add(_statusDot);
            stRow.Children.Add(_statusText);
            _statusBadge.Child = stRow;
            topActions.Children.Add(_statusBadge);

            Grid.SetColumn(topActions, 1);
            hdr.Children.Add(topActions);
            topBar.Child = hdr;
            Grid.SetRow(topBar, 0);
            root.Children.Add(topBar);

            // ===== MAIN AREA (SIDEBAR + CONTENT) =====
            Grid mainArea = new Grid();
            mainArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(232) });
            mainArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Sidebar (matches Extended Controls left/RTL-right list with divider before Snapshots)
            Border sidebarBorder = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1, 0, 0, 0)
            };
            ScrollViewer navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel navStack = new StackPanel { Margin = new Thickness(6, 10, 6, 10) };
            _navButtons.Clear();

            for (int i = 0; i < NavItems.Length; i++)
            {
                if (i == 10) // Divider before Snapshots, just like Extended Controls
                {
                    navStack.Children.Add(new Border
                    {
                        Height = 1,
                        Background = AppTheme.Brush(pal.CardBorder),
                        Margin = new Thickness(8, 8, 8, 8)
                    });
                }

                int idx = i;
                Button navBtn = CreateNavButton(NavItems[i][0], NavItems[i][1], i == _activeSectionIndex, pal);
                navBtn.Click += delegate { SelectSection(idx); };
                _navButtons.Add(navBtn);
                navStack.Children.Add(navBtn);
            }

            navScroll.Content = navStack;
            sidebarBorder.Child = navScroll;
            Grid.SetColumn(sidebarBorder, 0);
            mainArea.Children.Add(sidebarBorder);

            // Right/Left Content Area
            Grid contentWrapper = new Grid { Background = AppTheme.Brush(pal.WindowBg) };
            contentWrapper.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Drop banner
            contentWrapper.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _dropBanner = new Border
            {
                Background = AppTheme.Brush(pal.SuccessCardBg),
                BorderBrush = AppTheme.Brush(pal.SuccessCardBorder),
                BorderThickness = new Thickness(0, 0, 0, 2),
                Padding = new Thickness(16, 8, 16, 8),
                Visibility = Visibility.Collapsed
            };
            _dropBanner.Child = new TextBlock
            {
                Text = "📦 أفلت ملف APK هنا لتثبيته فوراً على المحاكي عبر ADB",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.SuccessText),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetRow(_dropBanner, 0);
            contentWrapper.Children.Add(_dropBanner);

            ScrollViewer contentScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(24, 20, 24, 20)
            };
            _sectionHost = new ContentControl();
            contentScroll.Content = _sectionHost;
            Grid.SetRow(contentScroll, 1);
            contentWrapper.Children.Add(contentScroll);

            Grid.SetColumn(contentWrapper, 1);
            mainArea.Children.Add(contentWrapper);
            Grid.SetRow(mainArea, 1);
            root.Children.Add(mainArea);

            // ===== BOTTOM FOOTER BAR =====
            Border footerBar = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 8, 16, 8)
            };
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _footerLastLog = new TextBlock
            {
                Text = _lastLogLine,
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(_footerLastLog, 0);
            footer.Children.Add(_footerLastLog);

            StackPanel fBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button quickApkBtn = AppEnv.MakeStyledButton("📦  تثبيت APK", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 5, 12, 5), pal.NeutralBtnBorder, 32);
            quickApkBtn.Margin = new Thickness(0, 0, 8, 0);
            quickApkBtn.Click += delegate { BrowseApks(); };
            fBtns.Children.Add(quickApkBtn);

            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(17));
            waContent.Children.Add(new TextBlock
            {
                Text = "  " + AppEnv.WhatsAppDisplay,
                Foreground = AppTheme.Brush(pal.WhatsAppBtnFg),
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button waBtn = AppEnv.MakeStyledButton(waContent, pal.WhatsAppBtnBg, pal.WhatsAppBtnFg, 12, new Thickness(12, 5, 12, 5), pal.WhatsAppBorder, 32);
            waBtn.Click += delegate
            {
                AppEnv.OpenWhatsApp();
                Log("Opened WhatsApp contact.");
            };
            fBtns.Children.Add(waBtn);

            Grid.SetColumn(fBtns, 1);
            footer.Children.Add(fBtns);
            footerBar.Child = footer;
            Grid.SetRow(footerBar, 2);
            root.Children.Add(footerBar);

            Content = root;
            RenderActiveSection();
        }

        private static Button CreateNavButton(string icon, string label, bool active, ThemePalette pal)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new TextBlock
            {
                Text = icon,
                FontSize = 15,
                Width = 26,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Foreground = AppTheme.Brush(active ? pal.NavActiveFg : pal.TextMuted)
            });
            row.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = AppTheme.Brush(active ? pal.TextPrimary : pal.TextSecondary)
            });

            Button btn = new Button
            {
                Content = row,
                Background = AppTheme.Brush(active ? pal.NavActiveBg : "Transparent"),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(10, 9, 10, 9),
                Margin = new Thickness(0, 1, 0, 1),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "nb";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            if (!active)
            {
                Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
                hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.Brush(pal.NavHoverBg), "nb"));
                tpl.Triggers.Add(hover);
            }
            btn.Template = tpl;
            return btn;
        }

        private void SelectSection(int idx)
        {
            _activeSectionIndex = idx;
            ThemePalette pal = AppTheme.Current;
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool active = (i == idx);
                _navButtons[i].Background = AppTheme.Brush(active ? pal.NavActiveBg : "Transparent");
                StackPanel sp = _navButtons[i].Content as StackPanel;
                if (sp != null && sp.Children.Count >= 2)
                {
                    ((TextBlock)sp.Children[0]).Foreground = AppTheme.Brush(active ? pal.NavActiveFg : pal.TextMuted);
                    TextBlock lbl = (TextBlock)sp.Children[1];
                    lbl.Foreground = AppTheme.Brush(active ? pal.TextPrimary : pal.TextSecondary);
                    lbl.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                }
            }
            RenderActiveSection();
        }

        private void Log(string msg)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss");
            string line = "[" + ts + "] " + msg;
            _lastLogLine = line;
            _savedLogText += line + Environment.NewLine;
            if (_footerLastLog != null) _footerLastLog.Text = line;
            if (_logBox != null)
            {
                _logBox.AppendText(line + Environment.NewLine);
                _logBox.ScrollToEnd();
            }
        }

        private void RunBg(string label, Func<string> fn)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string result;
                try { result = fn(); }
                catch (Exception ex) { result = "Error: " + ex.Message; }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    Log("[" + label + "] -> " + result);
                }));
            });
        }

        private void RefreshAvdsAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> avds = AppEnv.ListAvds();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _cachedAvds = avds;
                    if (_avdCombo != null)
                    {
                        _avdCombo.Items.Clear();
                        foreach (string a in avds) _avdCombo.Items.Add(a);
                        if (_avdCombo.Items.Count > 0) _avdCombo.SelectedIndex = 0;
                    }
                    if (avds.Count > 0)
                    {
                        _savedAvdIndex = 0;
                        Log("Loaded " + avds.Count + " AVD(s): " + string.Join(", ", avds));
                    }
                    else
                    {
                        Log("No AVDs found.");
                    }
                    ApplyStatusToUi(_lastRunningState);
                }));
            });
        }

        private void UpdateStatusAsync()
        {
            if (_isStatusCheckBusy) return;
            _isStatusCheckBusy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool running = AppEnv.IsEmulatorRunning();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _isStatusCheckBusy = false;
                    _lastRunningState = running;
                    ApplyStatusToUi(running);
                }));
            });
        }

        private void ApplyStatusToUi(bool running)
        {
            ThemePalette pal = AppTheme.Current;
            if (running)
            {
                _statusText.Text = _isPaused ? "متوقف مؤقتاً" : "يعمل (Running)";
                _statusText.Foreground = AppTheme.Brush(_isPaused ? pal.AccentOrange : pal.StatusRunningFg);
                _statusDot.Fill = AppTheme.Brush(_isPaused ? pal.AccentOrange : pal.StatusRunningFg);
                _statusBadge.Background = AppTheme.Brush(_isPaused ? pal.WarnCardBg : pal.StatusRunningBg);
                _topStartBtn.IsEnabled = false;
                _topPauseBtn.IsEnabled = true;
                _topPauseBtn.Content = _isPaused ? "▶  استئناف" : "⏸  إيقاف مؤقت";
                _topStopBtn.IsEnabled = true;
                _topFullEmuBtn.IsEnabled = true;
                _topFullEmuBtn.Content = AppEnv.IsEmulatorFullScreen() ? "❐  استعادة المحاكي" : "⛶  تكبير المحاكي";
                AppEnv.EnsureEmulatorResizable();
                if (_pendingAutoMax)
                {
                    if (_autoMaxDelayTicks > 0) _autoMaxDelayTicks--;
                    else if (ApplySelectedWindowSize(false))
                    {
                        _pendingAutoMax = false;
                    }
                }
            }
            else
            {
                _isPaused = false;
                _statusText.Text = "متوقف (Stopped)";
                _statusText.Foreground = AppTheme.Brush(pal.StatusStoppedFg);
                _statusDot.Fill = AppTheme.Brush(pal.StatusStoppedFg);
                _statusBadge.Background = AppTheme.Brush(pal.StatusStoppedBg);
                _topStartBtn.IsEnabled = _cachedAvds.Count > 0;
                _topPauseBtn.IsEnabled = false;
                _topPauseBtn.Content = "⏸  إيقاف مؤقت";
                _topStopBtn.IsEnabled = false;
                _topFullEmuBtn.IsEnabled = false;
                _topFullEmuBtn.Content = "⛶  تكبير المحاكي";
                _pendingAutoMax = false;
            }
        }

        private void ToggleEmulatorFullScreen()
        {
            List<IntPtr> hwnds = AppEnv.FindEmulatorHwnds();
            if (hwnds.Count == 0)
            {
                Log("المحاكي غير قيد التشغيل حالياً.");
                return;
            }
            if (AppEnv.IsEmulatorFullScreen())
            {
                UpdateSettingsState st = UpdateService.State;
                int gw, gh, gdpi, aw, ah;
                AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
                string preset = (st.EmulatorSizePreset == "fullscreen" || (st.EmulatorSizePreset == "slider" && st.EmulatorScalePercent >= 100)) ? "default" : st.EmulatorSizePreset;
                AppEnv.ApplyEmulatorWindowSize(preset, Math.Min(92, st.EmulatorScalePercent), st.CustomEmuWidth, st.CustomEmuHeight, gw, gh, out aw, out ah);
                _topFullEmuBtn.Content = "⛶  تكبير المحاكي";
                Log("تمت استعادة حجم نافذة المحاكي: " + aw + "x" + ah);
            }
            else
            {
                foreach (IntPtr h in hwnds) AppEnv.MaximizeEmulatorFullScreen(h);
                AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(!UpdateService.State.AllowBuiltInEmuSettings);
                _topFullEmuBtn.Content = "❐  استعادة المحاكي";
                Log("تم تكبير شاشة المحاكي بملء الشاشة.");
            }
        }

        private void StartEmulator()
        {
            string avd = (_cachedAvds.Count > 0) ? _cachedAvds[Math.Min(_savedAvdIndex, _cachedAvds.Count - 1)] : "";
            if (_avdCombo != null && _avdCombo.SelectedItem != null) avd = _avdCombo.SelectedItem.ToString();
            if (string.IsNullOrWhiteSpace(avd))
            {
                Log("لا يوجد جهاز افتراضي (AVD) محدد للتشغيل.");
                return;
            }

            if (_savedWipe)
            {
                MessageBoxResult r = MessageBox.Show(
                    this,
                    "هل أنت متأكد من مسح جميع بيانات المحاكي (" + avd + ") قبل التشغيل؟",
                    "تأكيد مسح البيانات",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return;
            }

            UpdateSettingsState st = UpdateService.State;
            string[] gpus = { "auto", "host", "swiftshader_indirect" };
            string gpu = gpus[Math.Min(_savedGpuIndex, gpus.Length - 1)];

            Log("Starting '" + avd + "' (" + st.EmulatorSizePreset + ")...");
            _pendingAutoMax = _savedAutoMax;
            _autoMaxDelayTicks = 2;

            try
            {
                AppEnv.StartEmulatorProcess(avd, gpu, _savedBootIndex == 1, _savedNoSkin, _savedArabic, _savedWipe);
                _savedWipe = false;
                UpdateStatusAsync();
            }
            catch (Exception ex)
            {
                Log("Error starting emulator: " + ex.Message);
            }
        }

        private void TogglePauseResume()
        {
            if (!AppEnv.IsEmulatorRunning()) return;
            bool pauseNow = !_isPaused;
            RunBg(pauseNow ? "Pause" : "Resume", delegate
            {
                string outTxt = AppEnv.RunEmu(pauseNow ? "avd pause" : "avd resume", 10000);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _isPaused = pauseNow;
                    ApplyStatusToUi(true);
                }));
                return outTxt;
            });
        }

        private void StopEmulator()
        {
            Log("Stopping emulator...");
            RunBg("Stop", delegate
            {
                AppEnv.RunAdb("emu kill", 10000);
                Thread.Sleep(600);
                foreach (Process p in Process.GetProcessesByName("qemu-system-x86_64"))
                {
                    try { p.Kill(); } catch { }
                }
                return "Stopped";
            });
        }

        private void BrowseApks()
        {
            WinForms.OpenFileDialog dlg = new WinForms.OpenFileDialog
            {
                Title = "اختر ملفات APK للتثبيت",
                Filter = "Android Package (*.apk)|*.apk",
                Multiselect = true
            };
            if (dlg.ShowDialog() == WinForms.DialogResult.OK && dlg.FileNames.Length > 0)
            {
                InstallApks(dlg.FileNames);
            }
        }

        private void InstallApks(string[] files)
        {
            if (!AppEnv.IsEmulatorRunning())
            {
                Log("المحاكي متوقف! يرجى تشغيل المحاكي أولاً.");
                return;
            }
            foreach (string apk in files)
            {
                string path = apk;
                string name = System.IO.Path.GetFileName(path);
                Log("Installing: " + name + " ...");
                RunBg(name, delegate { return AppEnv.RunAdb("install -r \"" + path + "\"", 180000); });
            }
        }

        private static string[] GetApkFilesFromDrag(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return new string[0];
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return new string[0];
            List<string> apks = new List<string>();
            foreach (string f in files)
            {
                if (f.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) apks.Add(f);
            }
            return apks.ToArray();
        }

        private void OnDragEnterApk(object sender, DragEventArgs e)
        {
            string[] apks = GetApkFilesFromDrag(e);
            if (apks.Length > 0)
            {
                _dropBanner.Visibility = Visibility.Visible;
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void OnDragLeaveApk(object sender, DragEventArgs e)
        {
            _dropBanner.Visibility = Visibility.Collapsed;
        }

        private void OnDropApk(object sender, DragEventArgs e)
        {
            _dropBanner.Visibility = Visibility.Collapsed;
            string[] apks = GetApkFilesFromDrag(e);
            if (apks.Length > 0) InstallApks(apks);
        }
    }

    public static class Program
    {
        private const string FocusEventName = "Local\\androidos_x_focus_v1";
        private const string SettingsEventName = "Local\\androidos_x_settings_v1";

        [STAThread]
        public static void Main(string[] args)
        {
            AppEnv.SetupEnvironment();
            UpdateService.Initialize();

            bool quickMode = false;
            bool forceSettings = false;
            string apkPath = "";
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (string.Equals(a, "--quick", StringComparison.OrdinalIgnoreCase)) quickMode = true;
                    else if (string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(a, "--panel", StringComparison.OrdinalIgnoreCase)) forceSettings = true;
                    else if (a.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) && File.Exists(a))
                    {
                        apkPath = a;
                        quickMode = true;
                    }
                }
            }

            if (quickMode)
            {
                RunQuickMode(apkPath);
                return;
            }

            bool createdNew = false;
            using (Mutex singleMutex = new Mutex(true, "Local\\androidos_x_single_instance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(forceSettings ? SettingsEventName : FocusEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                bool directLaunch = !forceSettings && !UpdateService.State.DisableDirectEmulatorLaunch;
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                EmulatorControlWindow win = new EmulatorControlWindow(directLaunch, directLaunch);
                app.MainWindow = win;

                EventWaitHandle focusEv = new EventWaitHandle(false, EventResetMode.AutoReset, FocusEventName);
                EventWaitHandle settingsEv = new EventWaitHandle(false, EventResetMode.AutoReset, SettingsEventName);
                ThreadPool.QueueUserWorkItem(delegate
                {
                    WaitHandle[] handles = new WaitHandle[] { focusEv, settingsEv };
                    while (true)
                    {
                        int idx = WaitHandle.WaitAny(handles);
                        if (app.Dispatcher.HasShutdownStarted) break;
                        app.Dispatcher.BeginInvoke(new Action(delegate
                        {
                            if (idx == 1) win.ToggleArabicSettingsFromDock();
                            else win.FocusEmulatorFromSecondLaunch();
                        }));
                    }
                });

                if (!directLaunch)
                {
                    win.Show();
                }
                app.Run();
            }
        }

        private static void RunQuickMode(string apkPath)
        {
            if (!File.Exists(AppEnv.EmulatorExe))
            {
                MessageBox.Show("لم يتم العثور على emulator.exe:\n" + AppEnv.EmulatorExe, "androidos_x", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            bool running = AppEnv.IsEmulatorRunning();
            if (running && !string.IsNullOrEmpty(apkPath))
            {
                string outText = AppEnv.RunAdb("install -r \"" + apkPath + "\"", 180000);
                MessageBox.Show("نتيجة تثبيت " + System.IO.Path.GetFileName(apkPath) + ":\n" + outText, "androidos_x - تثبيت APK", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (running)
            {
                UpdateSettingsState st = UpdateService.State;
                int gw, gh, gdpi, aw, ah;
                AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
                AppEnv.ApplyEmulatorWindowSize(st.EmulatorSizePreset, st.EmulatorScalePercent, st.CustomEmuWidth, st.CustomEmuHeight, gw, gh, out aw, out ah);
                return;
            }

            List<string> avds = AppEnv.ListAvds();
            if (avds.Count == 0)
            {
                MessageBox.Show("لا يوجد أي جهاز افتراضي (AVD) معرف حالياً.", "androidos_x", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UpdateSettingsState cfg = UpdateService.State;
            int qgw, qgh, qgdpi;
            AppEnv.ResolveDisplaySpec(cfg.EmulatorDisplayPreset, cfg.CustomDispWidth, cfg.CustomDispHeight, cfg.CustomDispDpi, out qgw, out qgh, out qgdpi);
            AppEnv.UpdateAvdConfigResolution(avds[0], qgw, qgh, qgdpi);

            ProcessStartInfo psi = new ProcessStartInfo(AppEnv.EmulatorExe, "-avd \"" + avds[0] + "\" -gpu auto -netdelay none -netspeed full -no-skin -prop persist.sys.locale=ar-EG")
            {
                WorkingDirectory = AppEnv.SdkRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);

            for (int i = 0; i < 30; i++)
            {
                if (AppEnv.FindEmulatorHwnds().Count > 0)
                {
                    int aw, ah;
                    Thread.Sleep(2500);
                    if (cfg.AutoApplySizeOnStart)
                    {
                        AppEnv.ApplyEmulatorWindowSize(cfg.EmulatorSizePreset, cfg.EmulatorScalePercent, cfg.CustomEmuWidth, cfg.CustomEmuHeight, qgw, qgh, out aw, out ah);
                        Thread.Sleep(1500);
                        AppEnv.ApplyEmulatorWindowSize(cfg.EmulatorSizePreset, cfg.EmulatorScalePercent, cfg.CustomEmuWidth, cfg.CustomEmuHeight, qgw, qgh, out aw, out ah);
                    }
                    else
                    {
                        AppEnv.EnsureEmulatorResizable();
                    }
                    AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(!cfg.AllowBuiltInEmuSettings);
                    break;
                }
                Thread.Sleep(500);
            }

            if (!string.IsNullOrEmpty(apkPath))
            {
                AppEnv.RunAdb("wait-for-device", 120000);
                for (int i = 0; i < 60; i++)
                {
                    string boot = AppEnv.RunAdb("shell getprop sys.boot_completed", 10000).Trim();
                    if (boot == "1") break;
                    Thread.Sleep(2000);
                }
                string res = AppEnv.RunAdb("install -r \"" + apkPath + "\"", 180000);
                MessageBox.Show("نتيجة تثبيت " + System.IO.Path.GetFileName(apkPath) + ":\n" + res, "androidos_x - تثبيت APK", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
