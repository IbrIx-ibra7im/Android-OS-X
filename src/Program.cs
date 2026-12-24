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

[assembly: AssemblyTitle("Android emulator-5554")]
[assembly: AssemblyDescription("Android emulator-5554 Control Panel & Full Emulator Controller")]
[assembly: AssemblyCompany("ibrix")]
[assembly: AssemblyProduct("Android emulator-5554")]
[assembly: AssemblyCopyright("Copyright © ibrix")]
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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern bool SetWindowText(IntPtr hWnd, string lpString);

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

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT Point);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    public class HomeIconInfo
    {
        public string Title { get; set; }
        public string PackageName { get; set; }
        public bool IsUserApp { get; set; }
        public int Left { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
        public int CenterX { get { return (Left + Right) / 2; } }
        public int CenterY { get { return (Top + Bottom) / 2; } }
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
        public const string AppName = "Android emulator-5554";
        public const string DeveloperName = "ibrix";
        public const string WhatsAppNumber = "249906840981";
        public const string WhatsAppDisplay = "\u200e+249906840981\u200e";
        public const string WhatsAppUrl = "https://wa.me/249906840981";
        public const string EmailAddress = "ibrix0906@gmail.com";
        public const string EmailUrl = "mailto:ibrix0906@gmail.com";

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

        public static ImageSource LoadEmbeddedLogo()
        {
            try
            {
                Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("ibrix-logo.png");
                if (st != null)
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = st;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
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

        public static Viewbox MakeGmailIcon(double size)
        {
            Canvas c = new Canvas { Width = 64, Height = 64 };
            Border badge = new Border
            {
                Width = 60,
                Height = 48,
                Background = Brushes.White,
                CornerRadius = new CornerRadius(8)
            };
            Canvas.SetLeft(badge, 2);
            Canvas.SetTop(badge, 8);
            c.Children.Add(badge);

            Action<string, string> addStroke = delegate(string geometry, string color)
            {
                System.Windows.Shapes.Path stroke = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(geometry),
                    Stroke = AppTheme.Brush(color),
                    StrokeThickness = 5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                c.Children.Add(stroke);
            };

            addStroke("M11 20 L11 48", "#4285F4");
            addStroke("M11 20 L32 36", "#EA4335");
            addStroke("M32 36 L53 20", "#EA4335");
            addStroke("M53 20 L53 48", "#34A853");
            addStroke("M11 35 L25 47", "#FBBC04");
            addStroke("M53 35 L39 47", "#4285F4");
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

        public static void OpenEmail()
        {
            try
            {
                Process.Start(new ProcessStartInfo(EmailUrl) { UseShellExecute = true });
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

        public static bool EnforceEmulatorFullScreenAndSuppressSettings(bool suppressEmuUi, bool snapMaximizedWindows = true)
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
                    if (qemuPids.Contains(pid) && title != "Android emulator-5554")
                    {
                        NativeMethods.SetWindowText(hwnd, "Android emulator-5554");
                    }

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
                    if (snapMaximizedWindows && isMaximizedAttempt && needsFullSnap)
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
            EnforceEmulatorFullScreenAndSuppressSettings(!UpdateService.State.AllowBuiltInEmuSettings, false);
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

        public static void GetOptimalHardwareProfile(out int ramMb, out int cores)
        {
            int cpuCount = Environment.ProcessorCount;
            cores = Math.Max(4, Math.Min(6, cpuCount >= 8 ? cpuCount / 2 : cpuCount));
            ramMb = 3072;
            try
            {
                NativeMethods.MEMORYSTATUSEX mem = new NativeMethods.MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(NativeMethods.MEMORYSTATUSEX));
                if (NativeMethods.GlobalMemoryStatusEx(ref mem))
                {
                    long totalMb = (long)(mem.ullTotalPhys / (1024UL * 1024UL));
                    if (totalMb >= 14000) ramMb = 4096;
                    else if (totalMb >= 8000) ramMb = 3072;
                    else ramMb = 2048;
                }
            }
            catch { }
        }

        public static void StartEmulatorProcess(string avd, string gpu, bool coldBoot, bool noSkin, bool arabicLocale, bool wipeData)
        {
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi;
            ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            UpdateAvdConfigResolution(avd, gw, gh, gdpi);

            int ramMb, cores;
            GetOptimalHardwareProfile(out ramMb, out cores);
            string effectiveGpu = string.Equals(gpu, "auto", StringComparison.OrdinalIgnoreCase) ? "host" : gpu;

            StringBuilder args = new StringBuilder();
            args.Append("-avd \"").Append(avd).Append("\" -gpu ").Append(effectiveGpu)
                .Append(" -cores ").Append(cores)
                .Append(" -memory ").Append(ramMb)
                .Append(" -no-boot-anim -no-metrics -netdelay none -netspeed full");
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

        public static void TuneGuestPerformanceAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    for (int i = 0; i < 45; i++)
                    {
                        if (!IsEmulatorRunning()) return;
                        string booted = RunAdb("shell getprop sys.boot_completed", 4000).Trim();
                        if (booted == "1")
                        {
                            RunAdb("shell \"setprop persist.sys.device_name 'Android emulator-5554'; settings put global device_name 'Android emulator-5554'; settings put secure bluetooth_name 'Android emulator-5554'\"", 10000);
                            if (UpdateService.State.ScreenMagnificationConfigured)
                            {
                                string magnificationResult = SetGuestScreenMagnification(UpdateService.State.ScreenMagnificationEnabled);
                                if (IsAdbFailure(magnificationResult) && Application.Current != null)
                                {
                                    Application.Current.Dispatcher.BeginInvoke(new Action(delegate
                                    {
                                        MessageBox.Show("تعذّر تفعيل تكبير الشاشة في المحاكي:\n" + magnificationResult, AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
                                    }));
                                }
                            }
                            // Prefer gesture navigation instead of the three-button navigation bar.
                            RunAdb("shell \"settings put global window_animation_scale 0.5; settings put global transition_animation_scale 0.5; settings put global animator_duration_scale 0.5; cmd overlay enable-exclusive com.android.internal.systemui.navbar.gestural; settings put secure navigation_mode 2\"", 10000);
                            DisableEmulatedCameraCutout();
                            return;
                        }
                        Thread.Sleep(1500);
                    }
                }
                catch { }
            });
        }

        public static string DisableEmulatedCameraCutout()
        {
            string[] overlays =
            {
                "com.android.internal.display.cutout.emulation.hole",
                "com.android.internal.emulation.pixel_7",
                "com.android.systemui.emulation.pixel_7"
            };
            string overlayList = RunAdb("shell cmd overlay list", 5000);
            if (overlayList == "Timeout"
                || overlayList.StartsWith("Error:", StringComparison.OrdinalIgnoreCase)
                || overlayList.StartsWith("adb:", StringComparison.OrdinalIgnoreCase)
                || overlayList.IndexOf("error:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return overlayList;
            }

            List<string> activeOverlays = new List<string>();
            foreach (string overlay in overlays)
            {
                if (overlayList.IndexOf("[x] " + overlay, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    activeOverlays.Add(overlay);
                }
            }
            if (activeOverlays.Count == 0) return "No active display cutout overlay.";

            foreach (string overlay in activeOverlays)
            {
                string result = RunAdb("shell cmd overlay disable " + overlay, 8000);
                if (result == "Timeout"
                    || result.StartsWith("Error:", StringComparison.OrdinalIgnoreCase)
                    || result.StartsWith("adb:", StringComparison.OrdinalIgnoreCase)
                    || result.IndexOf("error:", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return result;
                }
            }
            string updatedOverlayList = RunAdb("shell cmd overlay list", 5000);
            if (updatedOverlayList == "Timeout"
                || updatedOverlayList.StartsWith("Error:", StringComparison.OrdinalIgnoreCase)
                || updatedOverlayList.StartsWith("adb:", StringComparison.OrdinalIgnoreCase)
                || updatedOverlayList.IndexOf("error:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return updatedOverlayList;
            }
            foreach (string overlay in activeOverlays)
            {
                if (updatedOverlayList.IndexOf("[x] " + overlay, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Failed to disable display cutout overlay: " + overlay;
                }
            }
            return "Disabled display cutout overlays: " + string.Join(", ", activeOverlays.ToArray());
        }

        public static bool GetEmulatorClientScreenRect(out IntPtr mainHwnd, out NativeMethods.RECT screenClientRect)
        {
            mainHwnd = IntPtr.Zero;
            screenClientRect = new NativeMethods.RECT();
            List<IntPtr> hwnds = FindEmulatorHwnds();
            if (hwnds.Count == 0) return false;
            mainHwnd = hwnds[0];
            NativeMethods.RECT cr;
            if (!NativeMethods.GetClientRect(mainHwnd, out cr)) return false;
            NativeMethods.POINT tl = new NativeMethods.POINT { X = 0, Y = 0 };
            if (!NativeMethods.ClientToScreen(mainHwnd, ref tl)) return false;
            screenClientRect = new NativeMethods.RECT
            {
                Left = tl.X,
                Top = tl.Y,
                Right = tl.X + (cr.Right - cr.Left),
                Bottom = tl.Y + (cr.Bottom - cr.Top)
            };
            return (screenClientRect.Right > screenClientRect.Left) && (screenClientRect.Bottom > screenClientRect.Top);
        }

        public static bool IsPointOnEmulatorClient(NativeMethods.POINT screenPt, out IntPtr mainHwnd, out int gx, out int gy)
        {
            gx = 0;
            gy = 0;
            NativeMethods.RECT clientRect;
            if (!GetEmulatorClientScreenRect(out mainHwnd, out clientRect)) return false;
            if (screenPt.X < clientRect.Left || screenPt.X >= clientRect.Right || screenPt.Y < clientRect.Top || screenPt.Y >= clientRect.Bottom)
                return false;

            IntPtr winUnder = NativeMethods.WindowFromPoint(screenPt);
            if (winUnder == IntPtr.Zero) return false;
            IntPtr rootUnder = NativeMethods.GetAncestor(winUnder, 2); // GA_ROOT
            if (rootUnder != mainHwnd && winUnder != mainHwnd) return false;

            int cw = clientRect.Right - clientRect.Left;
            int ch = clientRect.Bottom - clientRect.Top;
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi;
            ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            gx = Math.Max(0, Math.Min(gw - 1, (int)Math.Round(((screenPt.X - clientRect.Left) / (double)cw) * gw)));
            gy = Math.Max(0, Math.Min(gh - 1, (int)Math.Round(((screenPt.Y - clientRect.Top) / (double)ch) * gh)));
            return true;
        }

        public static string GuessPackageFromTitle(string title, Dictionary<string, bool> installedPkgs)
        {
            if (string.IsNullOrWhiteSpace(title)) return "";
            string t = title.Trim();
            string tl = t.ToLowerInvariant();

            string[][] exactMap = new string[][]
            {
                new string[] { "photos", "صور google", "صور", "google photos" },
                new string[] { "camera", "الكاميرا" },
                new string[] { "chrome", "كروم" },
                new string[] { "gmail", "البريد" },
                new string[] { "messages", "الرسائل" },
                new string[] { "settings", "الإعدادات" },
                new string[] { "play store", "متجر play", "متجر" },
                new string[] { "youtube", "يوتيوب" },
                new string[] { "maps", "الخرائط", "خرائط" },
                new string[] { "phone", "الهاتف" },
                new string[] { "contacts", "جهات الاتصال" },
                new string[] { "clock", "الساعة" },
                new string[] { "calendar", "التقويم" },
                new string[] { "files", "الملفات" },
                new string[] { "docs", "مستندات" },
                new string[] { "calculator", "الحاسبة", "الآلة الحاسبة" },
                new string[] { "music", "yt music" }
            };
            string[] mapPkgs = new string[]
            {
                "com.google.android.apps.photos",
                "com.android.camera2",
                "com.android.chrome",
                "com.google.android.gm",
                "com.google.android.apps.messaging",
                "com.android.settings",
                "com.android.vending",
                "com.google.android.youtube",
                "com.google.android.apps.maps",
                "com.google.android.dialer",
                "com.google.android.contacts",
                "com.google.android.deskclock",
                "com.google.android.calendar",
                "com.google.android.documentsui",
                "com.google.android.apps.docs",
                "com.google.android.calculator",
                "com.google.android.apps.youtube.music"
            };
            for (int i = 0; i < exactMap.Length && i < mapPkgs.Length; i++)
            {
                foreach (string alias in exactMap[i])
                {
                    if (string.Equals(tl, alias, StringComparison.OrdinalIgnoreCase) || tl.Contains(alias))
                    {
                        return mapPkgs[i];
                    }
                }
            }

            if (installedPkgs != null)
            {
                string bestPkg = "";
                foreach (string pkg in installedPkgs.Keys)
                {
                    string pLower = pkg.ToLowerInvariant();
                    string cleanTitle = tl.Replace(" ", "");
                    if (cleanTitle.Length >= 3 && pLower.Contains(cleanTitle))
                    {
                        if (installedPkgs[pkg]) return pkg;
                        if (string.IsNullOrEmpty(bestPkg)) bestPkg = pkg;
                    }
                }
                if (!string.IsNullOrEmpty(bestPkg)) return bestPkg;
            }
            return "";
        }

        public static List<HomeIconInfo> CaptureHomeIconsFromLauncher(out bool isOnLauncher)
        {
            isOnLauncher = false;
            List<HomeIconInfo> icons = new List<HomeIconInfo>();
            try
            {
                if (!IsEmulatorRunning()) return icons;
                string xml = "";
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    string dumpOut = RunAdb("shell uiautomator dump --compressed /data/local/tmp/ui_hover.xml", 4500);
                    if (dumpOut.IndexOf("UI hierchary dumped", StringComparison.OrdinalIgnoreCase) >= 0
                        || dumpOut.IndexOf("UI hierarchy dumped", StringComparison.OrdinalIgnoreCase) >= 0
                        || dumpOut.IndexOf("ERROR:", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        xml = RunAdb("shell cat /data/local/tmp/ui_hover.xml", 4500);
                        if (!string.IsNullOrEmpty(xml) && xml.IndexOf("<hierarchy", StringComparison.OrdinalIgnoreCase) >= 0) break;
                    }
                    Thread.Sleep(250);
                }
                if (string.IsNullOrEmpty(xml)) return icons;

                if (xml.IndexOf("com.google.android.apps.nexuslauncher", StringComparison.OrdinalIgnoreCase) < 0)
                    return icons;
                // Don't match if launcher popup is already open
                if (xml.IndexOf("popup_container", StringComparison.OrdinalIgnoreCase) >= 0)
                    return icons;

                isOnLauncher = true;

                Dictionary<string, bool> installed = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                string r3 = RunAdb("shell pm list packages -3", 4000);
                foreach (string l in r3.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string tr = l.Trim();
                    if (tr.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                    {
                        string pk = tr.Substring(8).Trim();
                        if (!string.IsNullOrEmpty(pk)) installed[pk] = true;
                    }
                }

                System.Text.RegularExpressions.MatchCollection mc = System.Text.RegularExpressions.Regex.Matches(xml, @"<node\b[^>]+>");
                foreach (System.Text.RegularExpressions.Match m in mc)
                {
                    string tag = m.Value;
                    if (tag.IndexOf("nexuslauncher", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (tag.IndexOf("long-clickable=\"true\"", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (tag.IndexOf("clickable=\"true\"", StringComparison.OrdinalIgnoreCase) < 0) continue;

                    System.Text.RegularExpressions.Match bm = System.Text.RegularExpressions.Regex.Match(tag, @"bounds=""\[(\d+),(\d+)\]\[(\d+),(\d+)\]""");
                    if (!bm.Success) continue;
                    int l = int.Parse(bm.Groups[1].Value);
                    int t = int.Parse(bm.Groups[2].Value);
                    int r = int.Parse(bm.Groups[3].Value);
                    int b = int.Parse(bm.Groups[4].Value);
                    if (r - l < 40 || b - t < 40 || r - l > 350 || b - t > 350) continue;

                    System.Text.RegularExpressions.Match tm = System.Text.RegularExpressions.Regex.Match(tag, @"text=""([^""]*)""");
                    System.Text.RegularExpressions.Match dm = System.Text.RegularExpressions.Regex.Match(tag, @"content-desc=""([^""]*)""");
                    string label = tm.Success ? tm.Groups[1].Value : "";
                    if (string.IsNullOrWhiteSpace(label) && dm.Success) label = dm.Groups[1].Value;
                    if (label.StartsWith("التطبيق المتوقع:", StringComparison.OrdinalIgnoreCase))
                        label = label.Substring("التطبيق المتوقع:".Length).Trim();
                    if (string.IsNullOrWhiteSpace(label)) continue;

                    string pkg = GuessPackageFromTitle(label, installed);
                    bool isUser = !string.IsNullOrEmpty(pkg) && installed.ContainsKey(pkg) && installed[pkg];
                    icons.Add(new HomeIconInfo
                    {
                        Title = label,
                        PackageName = pkg,
                        IsUserApp = isUser,
                        Left = l,
                        Top = t,
                        Right = r,
                        Bottom = b
                    });
                }
            }
            catch { }
            return icons;
        }

        public static void KillEmulatorAndQemu()
        {
            try { RunAdb("emu kill", 3500); } catch { }
            string[] names = { "qemu-system-x86_64", "qemu-system-aarch64", "emulator" };
            foreach (string procName in names)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(procName))
                    {
                        try { p.Kill(); } catch { }
                    }
                }
                catch { }
            }
        }

        public static string OpenCameraInEmulator()
        {
            return RunAdb("shell \"am start -a android.media.action.STILL_IMAGE_CAMERA || monkey -p com.android.camera2 -c android.intent.category.LAUNCHER 1\"", 8000);
        }

        public static string OpenPhotosInEmulator()
        {
            return RunAdb("shell \"am start -n com.google.android.apps.photos/.home.HomeActivity || monkey -p com.google.android.apps.photos -c android.intent.category.LAUNCHER 1 || am start -a android.intent.action.VIEW -t image/*\"", 8000);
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
                if (NativeMethods.IsZoomed(hwnd))
                {
                    NativeMethods.ShowWindow(hwnd, 9);
                }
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

                int ramMb, cores;
                GetOptimalHardwareProfile(out ramMb, out cores);

                Dictionary<string, string> overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                overrides["hw.lcd.width"] = width.ToString();
                overrides["hw.lcd.height"] = height.ToString();
                overrides["hw.lcd.density"] = dpi.ToString();
                overrides["hw.gpu.enabled"] = "yes";
                overrides["hw.gpu.mode"] = "host";
                overrides["hw.ramSize"] = ramMb.ToString();
                overrides["vm.heapSize"] = "512M";
                overrides["hw.cpu.ncore"] = cores.ToString();
                overrides["hw.keyboard"] = "yes";
                overrides["hw.camera.back"] = "emulated";
                overrides["hw.camera.front"] = "emulated";
                overrides["fastboot.forceFastBoot"] = "yes";
                overrides["fastboot.forceChosenSnapshotBoot"] = "no";
                overrides["firstboot.bootFromLocalSnapshot"] = "yes";
                overrides["firstboot.saveToLocalSnapshot"] = "yes";

                string[] lines = File.ReadAllLines(cfgPath, Encoding.UTF8);
                HashSet<string> written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> updated = new List<string>(lines.Length + overrides.Count);
                foreach (string line in lines)
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                    {
                        string key = line.Substring(0, eq).Trim();
                        string val;
                        if (overrides.TryGetValue(key, out val))
                        {
                            updated.Add(key + "=" + val);
                            written.Add(key);
                            continue;
                        }
                    }
                    updated.Add(line);
                }
                foreach (KeyValuePair<string, string> kv in overrides)
                {
                    if (!written.Contains(kv.Key)) updated.Add(kv.Key + "=" + kv.Value);
                }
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
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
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

        public static string SetGuestScreenMagnification(bool enabled)
        {
            return RunAdb("shell settings put secure accessibility_display_magnification_enabled " + (enabled ? "1" : "0"), 10000);
        }

        public static bool IsAdbFailure(string result)
        {
            return result == "Timeout"
                || result.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase)
                || result.StartsWith("Error:", StringComparison.OrdinalIgnoreCase)
                || result.StartsWith("adb:", StringComparison.OrdinalIgnoreCase)
                || result.IndexOf("error:", StringComparison.OrdinalIgnoreCase) >= 0;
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
    /// Floating Android 17 emulator right-side vertical toolbar with quick controls
    /// (Exit on lock/power, Photos, Camera, Screenshot, Apps manager, Nav keys)
    /// and the bottom three-dots button to open the Arabic popup settings window.
    /// </summary>
    public class ThreeDotsDockWindow : Window
    {
        private readonly Action _onOpenSettings;
        private readonly Action _onToggleFullScreen;
        private readonly Action _onOpenApps;
        private readonly Action _onExitApp;
        private Border _card;
        private Ellipse[] _dots = new Ellipse[3];
        private Border _divider1;
        private Border _divider2;
        private readonly List<Button> _toolButtons = new List<Button>();
        private bool _allowClose;

        public ThreeDotsDockWindow(Action onOpenSettings, Action onToggleFullScreen, Action onOpenApps, Action onExitApp)
        {
            _onOpenSettings = onOpenSettings;
            _onToggleFullScreen = onToggleFullScreen;
            _onOpenApps = onOpenApps;
            _onExitApp = onExitApp;
            Title = "قائمة أندرويد 17";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 44;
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
                _card.BorderBrush = AppTheme.Brush(pal.CardBorder);
            }
            if (_divider1 != null) _divider1.Background = AppTheme.Brush(pal.CardBorder);
            if (_divider2 != null) _divider2.Background = AppTheme.Brush(pal.CardBorder);
            foreach (Button b in _toolButtons)
            {
                b.Foreground = AppTheme.Brush(pal.TextPrimary);
            }
            foreach (Ellipse dot in _dots)
            {
                if (dot != null) dot.Fill = AppTheme.Brush(pal.AccentBlue);
            }
        }

        private Button MakeDockIconButton(string glyph, string tip, Action onClick)
        {
            ThemePalette pal = AppTheme.Current;
            Button btn = new Button
            {
                Content = glyph,
                ToolTip = tip,
                Width = 34,
                Height = 29,
                FontSize = 13.5,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 1, 0, 1)
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.Brush(pal.NavHoverBg), "bd"));
            tpl.Triggers.Add(hover);
            btn.Template = tpl;
            btn.Click += delegate { if (onClick != null) onClick(); };
            _toolButtons.Add(btn);
            return btn;
        }

        private static void RunKeyAsync(string keyCode)
        {
            ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunAdb("shell input keyevent " + keyCode, 6000); });
        }

        private void BuildUi()
        {
            ThemePalette pal = AppTheme.Current;
            _toolButtons.Clear();

            _card = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(4, 6, 4, 6),
                Opacity = 0.96
            };

            StackPanel sp = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            // Lock/Power exit button: exits emulator and app cleanly
            sp.Children.Add(MakeDockIconButton("⏻", "قفل وإغلاق البرنامج", delegate { if (_onExitApp != null) _onExitApp(); }));
            sp.Children.Add(MakeDockIconButton("🔊", "رفع الصوت", delegate { RunKeyAsync("24"); }));
            sp.Children.Add(MakeDockIconButton("🔉", "خفض الصوت", delegate { RunKeyAsync("25"); }));
            sp.Children.Add(MakeDockIconButton("↻", "تدوير الشاشة", delegate { ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunEmu("rotate", 6000); }); }));
            sp.Children.Add(MakeDockIconButton("📷", "فتح الكاميرا", delegate { ThreadPool.QueueUserWorkItem(delegate { AppEnv.OpenCameraInEmulator(); }); }));
            sp.Children.Add(MakeDockIconButton("🖼", "فتح الصور", delegate { ThreadPool.QueueUserWorkItem(delegate { AppEnv.OpenPhotosInEmulator(); }); }));
            sp.Children.Add(MakeDockIconButton("📸", "لقطة شاشة", delegate
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "androidos_x");
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    AppEnv.RunEmu("screenrecord screenshot \"" + dir + "\"", 12000);
                });
            }));
            sp.Children.Add(MakeDockIconButton("📱", "إدارة التطبيقات (إضافة / حذف)", delegate { if (_onOpenApps != null) _onOpenApps(); }));
            sp.Children.Add(MakeDockIconButton("⛶", "تكبير / استعادة الشاشة", delegate { if (_onToggleFullScreen != null) _onToggleFullScreen(); }));

            _divider1 = new Border { Height = 1, Width = 26, Background = AppTheme.Brush(pal.CardBorder), Margin = new Thickness(0, 4, 0, 4) };
            sp.Children.Add(_divider1);

            sp.Children.Add(MakeDockIconButton("◀", "رجوع", delegate { RunKeyAsync("4"); }));
            sp.Children.Add(MakeDockIconButton("●", "الشاشة الرئيسية", delegate { RunKeyAsync("3"); }));
            sp.Children.Add(MakeDockIconButton("▢", "التطبيقات الأخيرة", delegate { RunKeyAsync("187"); }));

            _divider2 = new Border { Height = 1, Width = 26, Background = AppTheme.Brush(pal.CardBorder), Margin = new Thickness(0, 4, 0, 4) };
            sp.Children.Add(_divider2);

            Button dotsBtn = new Button
            {
                ToolTip = "إعدادات أندرويد 17",
                Width = 34,
                Height = 32,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 1, 0, 0)
            };
            StackPanel dotsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FlowDirection = FlowDirection.LeftToRight
            };
            for (int i = 0; i < 3; i++)
            {
                _dots[i] = new Ellipse
                {
                    Width = 5,
                    Height = 5,
                    Fill = AppTheme.Brush(pal.AccentBlue),
                    Margin = new Thickness(1.5, 0, 1.5, 0)
                };
                dotsRow.Children.Add(_dots[i]);
            }
            dotsBtn.Content = dotsRow;

            ControlTemplate dtpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory dbd = new FrameworkElementFactory(typeof(Border));
            dbd.Name = "dbd";
            dbd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            dbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            FrameworkElementFactory dcp = new FrameworkElementFactory(typeof(ContentPresenter));
            dcp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            dcp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            dbd.AppendChild(dcp);
            dtpl.VisualTree = dbd;
            Trigger dhover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            dhover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.Brush(pal.NavActiveBg), "dbd"));
            dtpl.Triggers.Add(dhover);
            dotsBtn.Template = dtpl;
            dotsBtn.Click += delegate { if (_onOpenSettings != null) _onOpenSettings(); };
            sp.Children.Add(dotsBtn);

            _card.Child = sp;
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
            double emuTop = r.Top / scaleY;
            double emuRight = r.Right / scaleX;
            double emuHeight = (r.Bottom - r.Top) / scaleY;

            Rect wa = SystemParameters.WorkArea;
            double dockW = (ActualWidth > 10) ? ActualWidth : 44;
            double dockH = (ActualHeight > 20) ? ActualHeight : 440;

            double targetLeft;
            if (emuRight + 8 + dockW <= wa.Right)
            {
                targetLeft = emuRight + 6;
            }
            else
            {
                targetLeft = Math.Min(wa.Right, emuRight) - dockW - 8;
            }

            double preferredTop = emuTop + Math.Max(36, (emuHeight - dockH) * 0.5);
            double targetTop = Math.Max(wa.Top + 36, Math.Min(wa.Bottom - dockH - 8, preferredTop));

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

    public class NotificationToastWindow : Window
    {
        public NotificationToastWindow(AppNotificationItem item, Action onDismiss)
        {
            ThemePalette pal = AppTheme.Current;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = 340;
            SizeToContent = SizeToContent.Height;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = new FontFamily("Segoe UI");

            string accentHex = pal.AccentBlue;
            if (item.Type == "warning" || item.Type == "urgent") accentHex = pal.AccentOrange;
            else if (item.Type == "success") accentHex = pal.AccentGreen;

            Border card = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(accentHex),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(8)
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid hdr = new Grid();
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock titleTxt = new TextBlock
            {
                Text = "🔔  " + (string.IsNullOrEmpty(item.Title) ? "إشعار جديد" : item.Title),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(accentHex),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(titleTxt, 0);
            hdr.Children.Add(titleTxt);

            Button closeBtn = AppEnv.MakeStyledButton("✕", pal.NeutralBtnBg, pal.NeutralBtnFg, 11, new Thickness(7, 2, 7, 2), pal.CardBorder, 24);
            closeBtn.Click += delegate
            {
                if (onDismiss != null) onDismiss();
                Close();
            };
            Grid.SetColumn(closeBtn, 1);
            hdr.Children.Add(closeBtn);
            Grid.SetRow(hdr, 0);
            g.Children.Add(hdr);

            StackPanel bodySp = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            if (!string.IsNullOrEmpty(item.Message))
            {
                bodySp.Children.Add(new TextBlock
                {
                    Text = item.Message,
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextSecondary),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 18
                });
            }
            if (!string.IsNullOrEmpty(item.ActionUrl))
            {
                string actLabel = string.IsNullOrEmpty(item.ActionText) ? "فتح الرابط" : item.ActionText;
                Button actBtn = AppEnv.MakeStyledButton(actLabel, "#1F6FEB", "#FFFFFF", 11.5, new Thickness(12, 5, 12, 5), null, 28);
                actBtn.HorizontalAlignment = HorizontalAlignment.Left;
                actBtn.Margin = new Thickness(0, 8, 0, 0);
                actBtn.Click += delegate
                {
                    try { Process.Start(new ProcessStartInfo(item.ActionUrl) { UseShellExecute = true }); } catch { }
                    if (onDismiss != null) onDismiss();
                    Close();
                };
                bodySp.Children.Add(actBtn);
            }
            Grid.SetRow(bodySp, 1);
            g.Children.Add(bodySp);

            card.Child = g;
            Content = card;

            Loaded += delegate
            {
                Rect wa = SystemParameters.WorkArea;
                Left = Math.Max(wa.Left + 10, wa.Right - ActualWidth - 14);
                Top = Math.Max(wa.Top + 10, wa.Bottom - ActualHeight - 14);
            };

            DispatcherTimer autoHide = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            autoHide.Tick += delegate { autoHide.Stop(); Close(); };
            autoHide.Start();
        }
    }

    public class MouseOptionsPopupWindow : Window
    {
        private readonly bool _openedByHover;
        private Border _card;
        private readonly TextBlock _headerTitle;
        private readonly StackPanel _appSection;
        private readonly EmulatorControlWindow _ownerCtrl;
        private int _guestX;
        private int _guestY;
        private HomeIconInfo _icon;

        public bool OpenedByHover { get { return _openedByHover; } }
        public HomeIconInfo TargetIcon { get { return _icon; } }

        public MouseOptionsPopupWindow(
            EmulatorControlWindow ownerCtrl,
            NativeMethods.POINT screenPt,
            int guestX,
            int guestY,
            HomeIconInfo matchedIcon,
            bool openedByHover)
        {
            _ownerCtrl = ownerCtrl;
            _guestX = guestX;
            _guestY = guestY;
            _icon = matchedIcon;
            _openedByHover = openedByHover;

            ThemePalette pal = AppTheme.Current;
            Title = "خيارات الماوس";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = !openedByHover;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = 236;
            SizeToContent = SizeToContent.Height;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = new FontFamily("Segoe UI");

            _card = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8),
                Opacity = 0.98
            };

            StackPanel root = new StackPanel();
            _headerTitle = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(4, 2, 4, 6),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            root.Children.Add(_headerTitle);

            _appSection = new StackPanel();
            root.Children.Add(_appSection);

            RebuildAppSection();

            root.Children.Add(new Border { Height = 1, Background = AppTheme.Brush(pal.CardBorder), Margin = new Thickness(2, 4, 2, 6) });

            if (!openedByHover)
            {
                root.Children.Add(MakeMenuRow("🖐  ضغط مطوّل على الشاشة", pal.NeutralBtnBg, pal.TextPrimary, delegate
                {
                    Close();
                    ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunAdb("shell input swipe " + _guestX + " " + _guestY + " " + _guestX + " " + _guestY + " 750", 6000); });
                }));
            }

            root.Children.Add(MakeMenuRow("➕  إضافة تطبيق جديد (APK)", pal.NeutralBtnBg, pal.AccentGreen, delegate
            {
                Close();
                if (_ownerCtrl != null) _ownerCtrl.InvokeAddApkFromPopup();
            }));

            root.Children.Add(MakeMenuRow("📱  إدارة التطبيقات (حذف وإضافة)", pal.NeutralBtnBg, pal.TextPrimary, delegate
            {
                Close();
                if (_ownerCtrl != null) _ownerCtrl.OpenAppsSectionFromPopup();
            }));

            root.Children.Add(new Border { Height = 1, Background = AppTheme.Brush(pal.CardBorder), Margin = new Thickness(2, 4, 2, 6) });

            // Bottom quick actions: Back / Home / Recents
            Grid navGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            navGrid.ColumnDefinitions.Add(new ColumnDefinition());
            navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            navGrid.ColumnDefinitions.Add(new ColumnDefinition());
            navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            navGrid.ColumnDefinitions.Add(new ColumnDefinition());

            Button bBack = AppEnv.MakeStyledButton("◀ رجوع", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bBack.Click += delegate { Close(); ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunAdb("shell input keyevent 4", 5000); }); };
            Button bHome = AppEnv.MakeStyledButton("● الرئيسية", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bHome.Click += delegate { Close(); ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunAdb("shell input keyevent 3", 5000); }); };
            Button bRec = AppEnv.MakeStyledButton("▢ التطبيقات", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bRec.Click += delegate { Close(); ThreadPool.QueueUserWorkItem(delegate { AppEnv.RunAdb("shell input keyevent 187", 5000); }); };
            Grid.SetColumn(bBack, 0); Grid.SetColumn(bHome, 2); Grid.SetColumn(bRec, 4);
            navGrid.Children.Add(bBack); navGrid.Children.Add(bHome); navGrid.Children.Add(bRec);
            root.Children.Add(navGrid);

            Grid mediaGrid = new Grid();
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition());
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition());
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition());

            Button bCam = AppEnv.MakeStyledButton("📷 كاميرا", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bCam.Click += delegate { Close(); ThreadPool.QueueUserWorkItem(delegate { AppEnv.OpenCameraInEmulator(); }); };
            Button bPho = AppEnv.MakeStyledButton("🖼 صور", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bPho.Click += delegate { Close(); ThreadPool.QueueUserWorkItem(delegate { AppEnv.OpenPhotosInEmulator(); }); };
            Button bSet = AppEnv.MakeStyledButton("⚙ إعدادات", pal.NeutralBtnBg, pal.TextPrimary, 11, new Thickness(4, 5, 4, 5), pal.CardBorder, 28);
            bSet.Click += delegate { Close(); if (_ownerCtrl != null) _ownerCtrl.OpenSettingsSectionFromPopup(); };
            Grid.SetColumn(bCam, 0); Grid.SetColumn(bPho, 2); Grid.SetColumn(bSet, 4);
            mediaGrid.Children.Add(bCam); mediaGrid.Children.Add(bPho); mediaGrid.Children.Add(bSet);
            root.Children.Add(mediaGrid);

            _card.Child = root;
            Content = _card;

            Loaded += delegate
            {
                double sx, sy;
                AppEnv.ApplyDpiScale(out sx, out sy);
                double px = screenPt.X / sx;
                double py = screenPt.Y / sy;
                Rect wa = SystemParameters.WorkArea;
                double w = (ActualWidth > 10) ? ActualWidth : 236;
                double h = (ActualHeight > 10) ? ActualHeight : 260;
                double x = (px + 10 + w <= wa.Right) ? (px + 10) : Math.Max(wa.Left + 8, px - w - 10);
                double y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - h - 8, py + 6));
                Left = x;
                Top = y;
            };

            Deactivated += delegate
            {
                if (!_openedByHover) Close();
            };
        }

        public void UpdateMatchedIcon(HomeIconInfo icon)
        {
            _icon = icon;
            RebuildAppSection();
        }

        private void RebuildAppSection()
        {
            ThemePalette pal = AppTheme.Current;
            _appSection.Children.Clear();
            if (_icon != null)
            {
                _headerTitle.Text = "📱  " + _icon.Title;
                _appSection.Children.Add(MakeMenuRow("▶  فتح التطبيق", "#1F6FEB", "#FFFFFF", delegate
                {
                    int tx = _icon.CenterX;
                    int ty = _icon.CenterY;
                    string pkg = _icon.PackageName;
                    Close();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        if (!string.IsNullOrEmpty(pkg)) AppEnv.RunAdb("shell monkey -p " + pkg + " -c android.intent.category.LAUNCHER 1", 6000);
                        else AppEnv.RunAdb("shell input tap " + tx + " " + ty, 5000);
                    });
                }));

                _appSection.Children.Add(MakeMenuRow("🗑  حذف / إلغاء تثبيت التطبيق", "#DA3633", "#FFFFFF", delegate
                {
                    HomeIconInfo target = _icon;
                    Close();
                    if (_ownerCtrl != null) _ownerCtrl.UninstallOrRemoveHomeIcon(target);
                }));

                _appSection.Children.Add(MakeMenuRow("ℹ  معلومات التطبيق (إعدادات)", pal.NeutralBtnBg, pal.TextPrimary, delegate
                {
                    HomeIconInfo target = _icon;
                    Close();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        if (!string.IsNullOrEmpty(target.PackageName))
                            AppEnv.RunAdb("shell am start -a android.settings.APPLICATION_DETAILS_SETTINGS -d package:" + target.PackageName, 8000);
                        else
                            AppEnv.RunAdb("shell input swipe " + target.CenterX + " " + target.CenterY + " " + target.CenterX + " " + target.CenterY + " 750", 6000);
                    });
                }));
            }
            else
            {
                _headerTitle.Text = "🖱  خيارات الشاشة السريعة";
            }
        }

        private static Button MakeMenuRow(string label, string bgHex, string fgHex, Action onClick)
        {
            ThemePalette pal = AppTheme.Current;
            Button btn = new Button
            {
                Content = label,
                Background = AppTheme.Brush(bgHex),
                Foreground = AppTheme.Brush(fgHex),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 2, 0, 2),
                BorderThickness = new Thickness(1),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88, "bd"));
            tpl.Triggers.Add(hover);
            btn.Template = tpl;
            btn.Click += delegate { if (onClick != null) onClick(); };
            return btn;
        }
    }

    public partial class EmulatorControlWindow : Window
    {
        private const int SectionApps = 12;
        private const int SectionSettings = 13;
        private const int SectionHelp = 14;
        private const int SectionNotifications = 15;

        private int _activeSectionIndex = 0;
        private readonly List<Button> _navButtons = new List<Button>();
        private ContentControl _sectionHost;
        private Border _dropBanner;
        private Border _notifBanner;
        private TextBlock _notifBannerTitle;
        private TextBlock _notifBannerMsg;
        private AppNotificationItem _activeBannerNotif;
        private TextBox _logBox;

        private DispatcherTimer _timer;
        private DispatcherTimer _emuWatchTimer;
        private DispatcherTimer _hoverTimer;
        private ThreeDotsDockWindow _dockWindow;
        private MouseOptionsPopupWindow _mousePopup;
        private IntPtr _mouseHookHandle = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _mouseHookProc;
        private NativeMethods.POINT _lastMousePt;
        private DateTime _lastMouseMoveUtc = DateTime.UtcNow;
        private bool _hoverTriggeredForStop;
        private List<HomeIconInfo> _cachedHomeIcons = new List<HomeIconInfo>();
        private DateTime _lastHomeDumpUtc = DateTime.MinValue;
        private bool _homeDumpInProgress;
        private DateTime _lastNavCheckUtc = DateTime.MinValue;
        private bool _allowProcessClose;
        private bool _emuWasSeenRunning;
        private bool _mandatoryUpdateLock;
        private DateTime _directLaunchUtc = DateTime.MinValue;
        private int _stoppedTicksInDirectMode;
        private DateTime _lastExtRedirectUtc = DateTime.MinValue;
        private bool _pendingAutoMax;
        private int _autoMaxDelayTicks;
        private bool _isStatusCheckBusy;
        private bool _lastRunningState;

        // Shared state across section switches and theme rebuilds
        private List<string> _cachedAvds = new List<string>();
        private int _savedAvdIndex = 0;
        private string _savedLogText = "";
        private bool _isRecording;
        private string _recordingOutputPath = "";

        private readonly List<SecondaryDisplayConfig> _secondaryDisplays = new List<SecondaryDisplayConfig>();

        private static readonly string[] DispKeys = { "desktop", "default", "hd", "tablet", "custom" };

        private static readonly string[][] NavItems = new string[][]
        {
            new string[] { "🖥", "الشاشات" },
            new string[] { "📶", "الشبكة الخلوية" },
            new string[] { "🔋", "البطارية" },
            new string[] { "📍", "الموقع الجغرافي" },
            new string[] { "📞", "الهاتف" },
            new string[] { "🎮", "لوحة التوجيه" },
            new string[] { "🎙", "الميكروفون" },
            new string[] { "☝", "البصمة" },
            new string[] { "🧭", "المستشعرات الافتراضية" },
            new string[] { "🐞", "تقرير الأخطاء" },
            new string[] { "🕒", "اللقطات السريعة" },
            new string[] { "🎥", "التسجيل والتشغيل" },
            new string[] { "📱", "إدارة التطبيقات" },
            new string[] { "⚙", "الإعدادات" },
            new string[] { "❓", "مساعدة" },
            new string[] { "🔔", "الإشعارات" }
        };

        public EmulatorControlWindow() : this(false, false)
        {
        }

        public EmulatorControlWindow(bool startHidden, bool launchEmulatorNow)
        {
            Title = "Android emulator-5554";
            Icon = AppEnv.LoadEmbeddedIcon();
            AllowDrop = true;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = new FontFamily("Segoe UI");

            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(860, Math.Max(700, wa.Width * 0.68));
            Height = Math.Min(650, Math.Max(540, wa.Height * 0.84));
            MinWidth = 680;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowState = WindowState.Normal;
            Topmost = true;

            BuildShell();

            _dockWindow = new ThreeDotsDockWindow(
                delegate { ToggleArabicSettingsFromDock(); },
                delegate { ToggleEmulatorFullScreen(); },
                delegate { OpenSectionFromDock(SectionApps); },
                delegate { ExitEmulatorAndProgram(); });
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

        private void OpenSectionFromDock(int sectionIndex)
        {
            if (_mandatoryUpdateLock) sectionIndex = SectionSettings;
            SelectSection(sectionIndex);
            BringArabicSettingsInPlace();
        }

        public void ExitEmulatorAndProgram()
        {
            _allowProcessClose = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                AppEnv.KillEmulatorAndQemu();
            });
            ShutdownAll();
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

            // Check GitHub mandatory updates on startup
            if (UpdateService.IsConfigured() && UpdateService.State.AutoCheckEnabled)
            {
                DispatcherTimer updTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };
                updTimer.Tick += delegate
                {
                    updTimer.Stop();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            AppUpdateInfo info = UpdateService.CheckForUpdates(false);
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                ApplyInlineUpdateCheckResult(info, null);
                            }));
                        }
                        catch { }
                    });
                };
                updTimer.Start();
            }

            // Check GitHub remote notifications on startup
            DispatcherTimer notifTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2200) };
            notifTimer.Tick += delegate
            {
                notifTimer.Stop();
                RefreshNotificationsFromGitHubAsync(true, true);
            };
            notifTimer.Start();

            // Install low-level mouse hook & hover dwell timer for emulator context menu (right-click & hover on apps)
            InstallMouseHook();
            _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
            _hoverTimer.Tick += OnHoverCheckTick;
            _hoverTimer.Start();
        }

        private void InstallMouseHook()
        {
            if (_mouseHookHandle != IntPtr.Zero) return;
            try
            {
                _mouseHookProc = MouseHookCallback;
                using (Process curProc = Process.GetCurrentProcess())
                using (ProcessModule curMod = curProc.MainModule)
                {
                    IntPtr hMod = (curMod != null) ? NativeMethods.GetModuleHandle(curMod.ModuleName) : IntPtr.Zero;
                    _mouseHookHandle = NativeMethods.SetWindowsHookEx(14, _mouseHookProc, hMod, 0);
                }
            }
            catch { }
        }

        private void UninstallMouseHook()
        {
            if (_mouseHookHandle != IntPtr.Zero)
            {
                try { NativeMethods.UnhookWindowsHookEx(_mouseHookHandle); } catch { }
                _mouseHookHandle = IntPtr.Zero;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                NativeMethods.MSLLHOOKSTRUCT hs = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                if (msg == 0x0200) // WM_MOUSEMOVE
                {
                    if (Math.Abs(hs.pt.X - _lastMousePt.X) > 6 || Math.Abs(hs.pt.Y - _lastMousePt.Y) > 6)
                    {
                        _lastMousePt = hs.pt;
                        _lastMouseMoveUtc = DateTime.UtcNow;
                        _hoverTriggeredForStop = false;
                    }
                }
                else if (msg == 0x0201) // WM_LBUTTONDOWN
                {
                    _lastMouseMoveUtc = DateTime.UtcNow;
                    _hoverTriggeredForStop = true;
                    MouseOptionsPopupWindow mp = _mousePopup;
                    if (mp != null)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate { DismissMousePopupIfPointOutside(hs.pt); }));
                    }
                }
                else if (msg == 0x0204 || msg == 0x0205) // WM_RBUTTONDOWN / WM_RBUTTONUP
                {
                    IntPtr mainHwnd;
                    int gx, gy;
                    if (AppEnv.IsPointOnEmulatorClient(hs.pt, out mainHwnd, out gx, out gy))
                    {
                        if (msg == 0x0205)
                        {
                            NativeMethods.POINT ptCopy = hs.pt;
                            int capGx = gx, capGy = gy;
                            Dispatcher.BeginInvoke(new Action(delegate { ShowMouseOptionsPopup(ptCopy, capGx, capGy, false); }));
                        }
                        return (IntPtr)1; // Consume right-click on emulator screen cleanly
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
        }

        private void DismissMousePopupIfPointOutside(NativeMethods.POINT screenPt)
        {
            if (_mousePopup == null || !_mousePopup.IsVisible) return;
            IntPtr h = new WindowInteropHelper(_mousePopup).Handle;
            if (h != IntPtr.Zero)
            {
                NativeMethods.RECT r;
                if (NativeMethods.GetWindowRect(h, out r))
                {
                    if (screenPt.X >= r.Left && screenPt.X <= r.Right && screenPt.Y >= r.Top && screenPt.Y <= r.Bottom)
                        return;
                }
            }
            try { _mousePopup.Close(); } catch { }
            _mousePopup = null;
        }

        private void RefreshHomeIconsCacheAsync(Action onDone)
        {
            if (_homeDumpInProgress || !AppEnv.IsEmulatorRunning()) return;
            _homeDumpInProgress = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool onLauncher = false;
                List<HomeIconInfo> icons = AppEnv.CaptureHomeIconsFromLauncher(out onLauncher);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _homeDumpInProgress = false;
                    _lastHomeDumpUtc = DateTime.UtcNow;
                    if (onLauncher && icons.Count > 0)
                    {
                        _cachedHomeIcons = icons;
                    }
                    else if (!onLauncher)
                    {
                        _cachedHomeIcons = new List<HomeIconInfo>();
                    }
                    if (onDone != null) onDone();
                }));
            });
        }

        private HomeIconInfo FindCachedIconAt(int gx, int gy)
        {
            foreach (HomeIconInfo ic in _cachedHomeIcons)
            {
                if (gx >= ic.Left - 8 && gx <= ic.Right + 8 && gy >= ic.Top - 8 && gy <= ic.Bottom + 8)
                {
                    return ic;
                }
            }
            return null;
        }

        private void OnHoverCheckTick(object sender, EventArgs e)
        {
            if (_mandatoryUpdateLock || !AppEnv.IsEmulatorRunning()) return;

            NativeMethods.POINT pt;
            if (!NativeMethods.GetCursorPos(out pt)) return;

            // Keep hover popup open while cursor is inside the popup itself; close if cursor moves far away
            if (_mousePopup != null && _mousePopup.IsVisible && _mousePopup.OpenedByHover)
            {
                IntPtr ph = new WindowInteropHelper(_mousePopup).Handle;
                if (ph != IntPtr.Zero)
                {
                    NativeMethods.RECT pr;
                    if (NativeMethods.GetWindowRect(ph, out pr))
                    {
                        if (pt.X >= pr.Left - 14 && pt.X <= pr.Right + 14 && pt.Y >= pr.Top - 14 && pt.Y <= pr.Bottom + 14)
                            return;
                    }
                }
                IntPtr mh;
                int cgx, cgy;
                if (!AppEnv.IsPointOnEmulatorClient(pt, out mh, out cgx, out cgy) ||
                    (_mousePopup.TargetIcon != null && (cgx < _mousePopup.TargetIcon.Left - 24 || cgx > _mousePopup.TargetIcon.Right + 24 || cgy < _mousePopup.TargetIcon.Top - 24 || cgy > _mousePopup.TargetIcon.Bottom + 24)))
                {
                    try { _mousePopup.Close(); } catch { }
                    _mousePopup = null;
                }
                return;
            }

            if (_mousePopup != null && _mousePopup.IsVisible) return;

            if ((NativeMethods.GetAsyncKeyState(0x01) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(0x02) & 0x8000) != 0)
            {
                _lastMouseMoveUtc = DateTime.UtcNow;
                return;
            }

            IntPtr mainHwnd;
            int gx, gy;
            if (!AppEnv.IsPointOnEmulatorClient(pt, out mainHwnd, out gx, out gy)) return;
            if (NativeMethods.GetForegroundWindow() != mainHwnd) return;

            if (!_hoverTriggeredForStop && (DateTime.UtcNow - _lastMouseMoveUtc).TotalMilliseconds >= 650)
            {
                _hoverTriggeredForStop = true;
                if ((DateTime.UtcNow - _lastHomeDumpUtc).TotalSeconds > 3.5)
                {
                    NativeMethods.POINT ptCap = pt;
                    int gxCap = gx, gyCap = gy;
                    RefreshHomeIconsCacheAsync(delegate
                    {
                        NativeMethods.POINT nowPt;
                        NativeMethods.GetCursorPos(out nowPt);
                        if (Math.Abs(nowPt.X - ptCap.X) <= 12 && Math.Abs(nowPt.Y - ptCap.Y) <= 12)
                        {
                            HomeIconInfo hit = FindCachedIconAt(gxCap, gyCap);
                            if (hit != null) ShowMouseOptionsPopup(nowPt, gxCap, gyCap, true);
                        }
                    });
                }
                else
                {
                    HomeIconInfo hit = FindCachedIconAt(gx, gy);
                    if (hit != null) ShowMouseOptionsPopup(pt, gx, gy, true);
                }
            }
        }

        private void ShowMouseOptionsPopup(NativeMethods.POINT screenPt, int gx, int gy, bool byHover)
        {
            if (_mousePopup != null)
            {
                try { _mousePopup.Close(); } catch { }
                _mousePopup = null;
            }
            HomeIconInfo icon = FindCachedIconAt(gx, gy);
            _mousePopup = new MouseOptionsPopupWindow(this, screenPt, gx, gy, icon, byHover);
            _mousePopup.Closed += delegate { _mousePopup = null; };
            _mousePopup.Show();

            if ((DateTime.UtcNow - _lastHomeDumpUtc).TotalSeconds > 2.5)
            {
                int capGx = gx, capGy = gy;
                MouseOptionsPopupWindow popupRef = _mousePopup;
                RefreshHomeIconsCacheAsync(delegate
                {
                    if (popupRef != null && popupRef.IsVisible)
                    {
                        HomeIconInfo fresh = FindCachedIconAt(capGx, capGy);
                        if (fresh != null) popupRef.UpdateMatchedIcon(fresh);
                    }
                });
            }
        }

        public void InvokeAddApkFromPopup()
        {
            BringArabicSettingsInPlace();
            BrowseApks();
        }

        public void OpenAppsSectionFromPopup()
        {
            OpenSectionFromDock(SectionApps);
        }

        public void OpenSettingsSectionFromPopup()
        {
            OpenSectionFromDock(SectionSettings);
        }

        public void UninstallOrRemoveHomeIcon(HomeIconInfo icon)
        {
            if (icon == null) return;
            if (string.IsNullOrEmpty(icon.PackageName))
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AppEnv.RunAdb("shell input swipe " + icon.CenterX + " " + icon.CenterY + " " + icon.CenterX + " " + icon.CenterY + " 750", 6000);
                });
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                this,
                "هل تريد حذف / إلغاء تثبيت «" + icon.Title + "» من شاشة المحاكي؟",
                "تأكيد الحذف",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            RunBg("UninstallIcon", delegate
            {
                string res = icon.IsUserApp
                    ? AppEnv.RunAdb("uninstall " + icon.PackageName, 20000)
                    : AppEnv.RunAdb("shell pm uninstall -k --user 0 " + icon.PackageName, 20000);
                AppEnv.RunAdb("shell input keyevent 3", 5000);
                _lastHomeDumpUtc = DateTime.MinValue;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    RefreshHomeIconsCacheAsync(null);
                    if (_activeSectionIndex == SectionApps) RefreshInstalledAppsAsync();
                }));
                return res;
            });
        }

        private void RefreshNotificationsFromGitHubAsync(bool showToastIfUnread, bool bypassCache)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<AppNotificationItem> items = NotificationService.FetchNotifications(bypassCache);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        UpdateNotificationUi(items, showToastIfUnread);
                    }));
                }
                catch { }
            });
        }

        private void UpdateNotificationUi(List<AppNotificationItem> items, bool showToastIfUnread)
        {
            _activeBannerNotif = null;
            AppNotificationItem unreadToast = null;
            if (items != null)
            {
                foreach (AppNotificationItem it in items)
                {
                    if (!it.Active || NotificationService.IsDismissed(it.Id)) continue;
                    if (_activeBannerNotif == null && it.ShowInBanner) _activeBannerNotif = it;
                    if (unreadToast == null && it.ShowToast) unreadToast = it;
                }
            }

            if (_notifBanner != null)
            {
                if (_activeBannerNotif != null)
                {
                    ThemePalette pal = AppTheme.Current;
                    string accent = pal.AccentBlue;
                    if (_activeBannerNotif.Type == "warning" || _activeBannerNotif.Type == "urgent") accent = pal.AccentOrange;
                    else if (_activeBannerNotif.Type == "success") accent = pal.AccentGreen;

                    _notifBanner.BorderBrush = AppTheme.Brush(accent);
                    _notifBannerTitle.Text = "🔔  " + _activeBannerNotif.Title;
                    _notifBannerTitle.Foreground = AppTheme.Brush(accent);
                    _notifBannerMsg.Text = _activeBannerNotif.Message;
                    _notifBanner.Visibility = Visibility.Visible;
                }
                else
                {
                    _notifBanner.Visibility = Visibility.Collapsed;
                }
            }

            if (showToastIfUnread && unreadToast != null && !_mandatoryUpdateLock)
            {
                AppNotificationItem captured = unreadToast;
                NotificationToastWindow toast = new NotificationToastWindow(captured, delegate
                {
                    NotificationService.DismissNotification(captured.Id);
                    UpdateNotificationUi(NotificationService.Cached, false);
                });
                toast.Show();
            }

            if (_activeSectionIndex == SectionSettings || _activeSectionIndex == SectionNotifications) RenderActiveSection();
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            UpdateStatusAsync();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_mandatoryUpdateLock)
            {
                ShutdownAll();
                return;
            }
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
            UninstallMouseHook();
            try
            {
                if (_hoverTimer != null) _hoverTimer.Stop();
                if (_mousePopup != null) _mousePopup.Close();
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
            if (AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(suppress) && suppress && !_mandatoryUpdateLock)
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
                if ((DateTime.UtcNow - _lastNavCheckUtc).TotalSeconds > 15)
                {
                    _lastNavCheckUtc = DateTime.UtcNow;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            string cutoutResult = AppEnv.DisableEmulatedCameraCutout();
                            if (cutoutResult != "No active display cutout overlay."
                                && !cutoutResult.StartsWith("Disabled display cutout overlays:", StringComparison.Ordinal))
                            {
                                Dispatcher.BeginInvoke(new Action(delegate { Log("تعذّر إخفاء فتحة الكاميرا: " + cutoutResult); }));
                            }

                            string nav = AppEnv.RunAdb("shell settings get secure navigation_mode", 3000).Trim();
                            if (nav != "2")
                            {
                                AppEnv.RunAdb("shell \"cmd overlay enable-exclusive com.android.internal.systemui.navbar.gestural; settings put secure navigation_mode 2\"", 8000);
                            }
                        }
                        catch { }
                    });
                }
            }
            else if (!_mandatoryUpdateLock && (_emuWasSeenRunning || (_directLaunchUtc != DateTime.MinValue && !IsVisible && (DateTime.UtcNow - _directLaunchUtc).TotalSeconds > 20)))
            {
                _stoppedTicksInDirectMode++;
                if (_stoppedTicksInDirectMode >= 10)
                {
                    ShutdownAll();
                    return;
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
                    AppEnv.StartEmulatorProcess(avds[0], "host", false, true, true, false);
                    AppEnv.TuneGuestPerformanceAsync();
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
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                Topmost = true;
                Activate();
                IntPtr selfHwnd = new WindowInteropHelper(this).Handle;
                if (selfHwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(selfHwnd);
                Log("تم فتح إعدادات أندرويد 17 العربية.");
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

            // Clean 2-pane popup layout matching Extended Controls
            Grid mainArea = new Grid { Background = AppTheme.Brush(pal.WindowBg) };
            mainArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(206) });
            mainArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border sidebarBorder = new Border
            {
                Background = AppTheme.Brush(pal.SidebarBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1, 0, 0, 0)
            };
            Grid sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel navStack = new StackPanel { Margin = new Thickness(6, 8, 6, 8) };
            _navButtons.Clear();

            for (int i = 0; i < NavItems.Length; i++)
            {
                if (i == 10)
                {
                    navStack.Children.Add(new Border
                    {
                        Height = 1,
                        Background = AppTheme.Brush(pal.CardBorder),
                        Margin = new Thickness(8, 6, 8, 6)
                    });
                }

                int idx = i;
                Button navBtn = CreateNavButton(NavItems[i][0], NavItems[i][1], i == _activeSectionIndex, pal);
                navBtn.Click += delegate
                {
                    SelectSection(idx);
                    if (idx == SectionNotifications) RefreshNotificationsFromGitHubAsync(false, true);
                };
                _navButtons.Add(navBtn);
                navStack.Children.Add(navBtn);
            }

            navScroll.Content = navStack;
            Grid.SetRow(navScroll, 0);
            sideGrid.Children.Add(navScroll);

            // Compact developer signature footer with embedded Ibrix logo
            Border brandFooter = new Border
            {
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(10, 8, 10, 8),
                Cursor = Cursors.Hand,
                ToolTip = "برمجة وتطوير: " + AppEnv.DeveloperName
            };
            brandFooter.MouseLeftButtonUp += delegate { SelectSection(SectionHelp); };
            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            ImageSource devLogo = AppEnv.LoadEmbeddedLogo();
            if (devLogo != null)
            {
                Border logoPill = new Border
                {
                    Background = Brushes.White,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(5, 2, 5, 2),
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = new Image { Source = devLogo, Height = 20, Stretch = Stretch.Uniform }
                };
                RenderOptions.SetBitmapScalingMode(logoPill.Child, BitmapScalingMode.HighQuality);
                brandRow.Children.Add(logoPill);
            }
            brandRow.Children.Add(new TextBlock
            {
                Text = "تطوير: " + AppEnv.DeveloperName,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentGreen),
                VerticalAlignment = VerticalAlignment.Center
            });
            brandFooter.Child = brandRow;
            Grid.SetRow(brandFooter, 1);
            sideGrid.Children.Add(brandFooter);

            sidebarBorder.Child = sideGrid;
            Grid.SetColumn(sidebarBorder, 0);
            mainArea.Children.Add(sidebarBorder);

            Grid contentWrapper = new Grid { Background = AppTheme.Brush(pal.WindowBg) };
            contentWrapper.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentWrapper.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentWrapper.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Remote GitHub Notification Banner
            _notifBanner = new Border
            {
                Background = AppTheme.Brush(pal.InfoBadgeBg),
                BorderBrush = AppTheme.Brush(pal.AccentBlue),
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                Padding = new Thickness(12, 8, 12, 8),
                Visibility = Visibility.Collapsed
            };
            Grid nbGrid = new Grid();
            nbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            nbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel nbText = new StackPanel();
            _notifBannerTitle = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = AppTheme.Brush(pal.AccentBlue) };
            _notifBannerMsg = new TextBlock { FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextPrimary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            nbText.Children.Add(_notifBannerTitle);
            nbText.Children.Add(_notifBannerMsg);
            Grid.SetColumn(nbText, 0);
            nbGrid.Children.Add(nbText);
            Button nbDismiss = AppEnv.MakeStyledButton("✕", pal.NeutralBtnBg, pal.NeutralBtnFg, 11, new Thickness(8, 2, 8, 2), pal.CardBorder, 24);
            nbDismiss.VerticalAlignment = VerticalAlignment.Center;
            nbDismiss.Click += delegate
            {
                if (_activeBannerNotif != null) NotificationService.DismissNotification(_activeBannerNotif.Id);
                UpdateNotificationUi(NotificationService.Cached, false);
            };
            Grid.SetColumn(nbDismiss, 1);
            nbGrid.Children.Add(nbDismiss);
            _notifBanner.Child = nbGrid;
            Grid.SetRow(_notifBanner, 0);
            contentWrapper.Children.Add(_notifBanner);

            _dropBanner = new Border
            {
                Background = AppTheme.Brush(pal.SuccessCardBg),
                BorderBrush = AppTheme.Brush(pal.SuccessCardBorder),
                BorderThickness = new Thickness(0, 0, 0, 2),
                Padding = new Thickness(12, 6, 12, 6),
                Visibility = Visibility.Collapsed
            };
            _dropBanner.Child = new TextBlock
            {
                Text = "أفلت ملف APK هنا لتثبيته فوراً على المحاكي",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.SuccessText),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetRow(_dropBanner, 1);
            contentWrapper.Children.Add(_dropBanner);

            ScrollViewer contentScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(20, 16, 20, 16)
            };
            _sectionHost = new ContentControl();
            contentScroll.Content = _sectionHost;
            Grid.SetRow(contentScroll, 2);
            contentWrapper.Children.Add(contentScroll);

            Grid.SetColumn(contentWrapper, 1);
            mainArea.Children.Add(contentWrapper);

            Content = mainArea;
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
                Padding = new Thickness(10, 5, 10, 5),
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
            if (_mandatoryUpdateLock && idx != SectionSettings)
            {
                idx = SectionSettings;
            }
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
            _savedLogText += line + Environment.NewLine;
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
                    if (avds.Count > 0)
                    {
                        _savedAvdIndex = 0;
                        Log("تم العثور على المحاكي: " + string.Join(", ", avds));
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
            if (running)
            {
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
                AppEnv.ApplyEmulatorWindowSize("large", 90, st.CustomEmuWidth, st.CustomEmuHeight, gw, gh, out aw, out ah);
            }
            else
            {
                foreach (IntPtr h in hwnds) AppEnv.MaximizeEmulatorFullScreen(h);
                AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(!UpdateService.State.AllowBuiltInEmuSettings);
            }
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
                RunBg(name, delegate
                {
                    string res = AppEnv.RunAdb("install -r \"" + path + "\"", 180000);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (_activeSectionIndex == SectionApps) RefreshInstalledAppsAsync();
                    }));
                    return res;
                });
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
                MessageBox.Show("لم يتم العثور على emulator.exe:\n" + AppEnv.EmulatorExe, AppEnv.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            bool running = AppEnv.IsEmulatorRunning();
            if (running && !string.IsNullOrEmpty(apkPath))
            {
                string outText = AppEnv.RunAdb("install -r \"" + apkPath + "\"", 180000);
                MessageBox.Show("نتيجة تثبيت " + System.IO.Path.GetFileName(apkPath) + ":\n" + outText, AppEnv.AppName + " - تثبيت APK", MessageBoxButton.OK, MessageBoxImage.Information);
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
                MessageBox.Show("لا يوجد أي جهاز افتراضي (AVD) معرف حالياً.", AppEnv.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UpdateSettingsState cfg = UpdateService.State;
            int qgw, qgh, qgdpi;
            AppEnv.ResolveDisplaySpec(cfg.EmulatorDisplayPreset, cfg.CustomDispWidth, cfg.CustomDispHeight, cfg.CustomDispDpi, out qgw, out qgh, out qgdpi);
            int ramMb, cores;
            AppEnv.GetOptimalHardwareProfile(out ramMb, out cores);
            AppEnv.UpdateAvdConfigResolution(avds[0], qgw, qgh, qgdpi);

            ProcessStartInfo psi = new ProcessStartInfo(AppEnv.EmulatorExe, "-avd \"" + avds[0] + "\" -gpu host -cores " + cores + " -memory " + ramMb + " -no-boot-anim -no-metrics -netdelay none -netspeed full -no-skin -prop persist.sys.locale=ar-EG")
            {
                WorkingDirectory = AppEnv.SdkRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);
            AppEnv.TuneGuestPerformanceAsync();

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
                MessageBox.Show("نتيجة تثبيت " + System.IO.Path.GetFileName(apkPath) + ":\n" + res, AppEnv.AppName + " - تثبيت APK", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
