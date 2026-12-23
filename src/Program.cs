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
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using AndroidOsX.Updater;
using WinForms = System.Windows.Forms;

[assembly: AssemblyTitle("androidos_x")]
[assembly: AssemblyDescription("androidos_x Control Panel & Quick Launcher")]
[assembly: AssemblyProduct("androidos_x")]
[assembly: AssemblyVersion("1.0.5.0")]
[assembly: AssemblyFileVersion("1.0.5.0")]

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

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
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

        public static void SetupEnvironment()
        {
            Environment.SetEnvironmentVariable("__COMPAT_LAYER", "RunAsInvoker");
            Environment.SetEnvironmentVariable("ANDROID_HOME", SdkRoot);
            Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", SdkRoot);
            string extra = System.IO.Path.Combine(SdkRoot, "emulator") + ";" + System.IO.Path.Combine(SdkRoot, "platform-tools");
            string curPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            Environment.SetEnvironmentVariable("PATH", extra + ";" + curPath);
        }

        private static System.Drawing.Icon _emuSmallIcon;
        private static System.Drawing.Icon _emuBigIcon;
        private static readonly HashSet<IntPtr> _iconAppliedHwnds = new HashSet<IntPtr>();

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

        public static Viewbox MakeInfoIcon(double size)
        {
            string blue = AppTheme.Current.AccentBlue;
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Ellipse ring = new Ellipse
            {
                Width = 20,
                Height = 20,
                Stroke = AppTheme.Brush(blue),
                StrokeThickness = 2
            };
            Canvas.SetLeft(ring, 2);
            Canvas.SetTop(ring, 2);
            c.Children.Add(ring);

            Ellipse dot = new Ellipse { Width = 2.6, Height = 2.6, Fill = AppTheme.Brush(blue) };
            Canvas.SetLeft(dot, 10.7);
            Canvas.SetTop(dot, 6.2);
            c.Children.Add(dot);

            Line stem = new Line
            {
                X1 = 12, Y1 = 11, X2 = 12, Y2 = 17,
                Stroke = AppTheme.Brush(blue),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            c.Children.Add(stem);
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

        public static List<IntPtr> FindEmulatorHwnds()
        {
            List<IntPtr> hwnds = new List<IntPtr>();
            HashSet<uint> qemuPids = new HashSet<uint>();
            try
            {
                foreach (Process p in Process.GetProcessesByName("qemu-system-x86_64"))
                {
                    qemuPids.Add((uint)p.Id);
                }
            }
            catch { }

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
                            if (!title.Contains("Extended Controls"))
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
            try
            {
                Process[] procs = Process.GetProcessesByName("qemu-system-x86_64");
                return procs != null && procs.Length > 0;
            }
            catch
            {
                return FindEmulatorHwnds().Count > 0;
            }
        }

        public static void EnsureEmulatorResizable()
        {
            const int GWL_STYLE = -16;
            const int WS_MAXIMIZEBOX = 0x00010000;
            const int WS_MINIMIZEBOX = 0x00020000;
            const int WS_THICKFRAME = 0x00040000;
            const int WS_SYSMENU = 0x00080000;
            const uint SWP_FLAGS = 0x0001 | 0x0002 | 0x0004 | 0x0020;
            foreach (IntPtr hwnd in FindEmulatorHwnds())
            {
                int style = NativeMethods.GetWindowLong(hwnd, GWL_STYLE);
                int desired = style | WS_MAXIMIZEBOX | WS_MINIMIZEBOX | WS_THICKFRAME | WS_SYSMENU;
                if (style != desired)
                {
                    NativeMethods.SetWindowLong(hwnd, GWL_STYLE, desired);
                    NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_FLAGS);
                }
                ApplyIconToEmulatorWindow(hwnd);
            }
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
                default: // "default" (Android 17 / Pixel Phone)
                    w = 1080; h = 2400; dpi = 420; break;
            }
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
                default: // "default" -> Standard Android 17 emulator window (~85% height centered)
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

    public class AppInfoDialog : Window
    {
        private Button _copyBtn;

        public AppInfoDialog(Window owner)
        {
            ThemePalette pal = AppTheme.Current;
            Rect wa = SystemParameters.WorkArea;

            Owner = owner;
            Title = "معلومات التطبيق - " + AppEnv.AppName;
            Icon = AppEnv.LoadEmbeddedIcon();
            Width = Math.Min(470, Math.Max(360, wa.Width * 0.90));
            MaxHeight = wa.Height * 0.90;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            FlowDirection = FlowDirection.RightToLeft;
            Background = AppTheme.Brush(pal.WindowBg);
            Foreground = AppTheme.Brush(pal.TextPrimary);
            FontFamily = new FontFamily("Segoe UI");

            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = AppTheme.Brush(pal.WindowBg)
            };

            StackPanel root = new StackPanel { Margin = new Thickness(18) };

            // Header Card
            Border headerCard = MakeCard(pal.CardBg, pal.CardBorder);
            Grid hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ImageSource ico = AppEnv.LoadEmbeddedIcon();
            if (ico != null)
            {
                Image img = new Image { Source = ico, Width = 48, Height = 48, Margin = new Thickness(0, 0, 12, 0) };
                hGrid.Children.Add(img);
            }
            StackPanel titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleCol.Children.Add(new TextBlock
            {
                Text = "\u200e" + AppEnv.AppName + "  v" + UpdateConfig.CurrentVersion + "\u200e",
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextAlignment = TextAlignment.Left
            });
            titleCol.Children.Add(new TextBlock
            {
                Text = "لوحة التحكم والتشغيل السريع لمحاكي أندرويد",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextMuted)
            });
            Grid.SetColumn(titleCol, 1);
            hGrid.Children.Add(titleCol);
            headerCard.Child = hGrid;
            root.Children.Add(headerCard);

            // Description Card
            Border descCard = MakeCard(pal.CardBg, pal.CardBorder);
            StackPanel dStack = new StackPanel();
            dStack.Children.Add(new TextBlock
            {
                Text = "عن التطبيق",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 4)
            });
            dStack.Children.Add(new TextBlock
            {
                Text = "أداة خفيفة وسريعة لتشغيل وإدارة محاكي أندرويد بضغطة واحدة، مع دعم:\n" +
                       "• التشغيل السريع (Quick Boot) والبارد (Cold Boot).\n" +
                       "• تكبير شاشة المحاكي تلقائياً وإخفاء إطار الهاتف (-no-skin).\n" +
                       "• تفعيل اللغة العربية (ar-EG) داخل المحاكي.\n" +
                       "• تثبيت ملفات APK عبر السحب والإفلات باستخدام ADB.\n" +
                       "• التحديث المباشر والآمن والتحقق التلقائي من الإصدارات.",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            });
            descCard.Child = dStack;
            root.Children.Add(descCard);

            // Updates Button Card (No GitHub / Repo mention)
            Border updCard = MakeCard(pal.CardBg, pal.CardBorder);
            Grid updGrid = new Grid();
            updGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            updGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel updTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            updTxt.Children.Add(new TextBlock { Text = "نظام التحديثات", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.TextPrimary) });
            updTxt.Children.Add(new TextBlock { Text = "التحقق من وجود إصدار أحدث وتنزيله بأمان", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), TextWrapping = TextWrapping.Wrap });
            Button updBtn = AppEnv.MakeStyledButton("إدارة التحديثات", "#1F6FEB", "#FFFFFF", 12, new Thickness(12, 7, 12, 7), null, 34);
            updBtn.Click += delegate
            {
                UpdateScreen screen = new UpdateScreen(this);
                screen.ShowDialog();
            };
            Grid.SetColumn(updBtn, 1);
            updGrid.Children.Add(updTxt);
            updGrid.Children.Add(updBtn);
            updCard.Child = updGrid;
            root.Children.Add(updCard);

            // WhatsApp Contact Card
            Border waCard = MakeCard(pal.WhatsAppCardBg, pal.WhatsAppBorder);
            StackPanel cStack = new StackPanel();
            cStack.Children.Add(new TextBlock
            {
                Text = "التواصل والدعم الفني عبر واتساب",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.WhatsAppBtnFg),
                Margin = new Thickness(0, 0, 0, 8)
            });

            Grid cRow = new Grid();
            cRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            cRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(19));
            waContent.Children.Add(new TextBlock
            {
                Text = "  " + AppEnv.WhatsAppDisplay,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button waBtn = AppEnv.MakeStyledButton(waContent, "#1F9D55", "#FFFFFF", 13, new Thickness(12, 8, 12, 8), null, 38);
            waBtn.Click += delegate { AppEnv.OpenWhatsApp(); };
            Grid.SetColumn(waBtn, 0);
            cRow.Children.Add(waBtn);

            _copyBtn = AppEnv.MakeStyledButton("نسخ الرقم", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 8, 12, 8), pal.NeutralBtnBorder, 38);
            _copyBtn.Click += delegate
            {
                Clipboard.SetText(AppEnv.WhatsAppNumber);
                _copyBtn.Content = "تم النسخ ✓";
                DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                t.Tick += delegate { t.Stop(); _copyBtn.Content = "نسخ الرقم"; };
                t.Start();
            };
            Grid.SetColumn(_copyBtn, 2);
            cRow.Children.Add(_copyBtn);

            cStack.Children.Add(cRow);
            waCard.Child = cStack;
            root.Children.Add(waCard);

            // Close button
            Button closeBtn = AppEnv.MakeStyledButton("إغلاق", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(24, 8, 24, 8), pal.NeutralBtnBorder, 36);
            closeBtn.HorizontalAlignment = HorizontalAlignment.Left;
            closeBtn.Click += delegate { Close(); };
            root.Children.Add(closeBtn);

            sv.Content = root;
            Content = sv;
        }

        private static Border MakeCard(string bg, string border)
        {
            return new Border
            {
                Background = AppTheme.Brush(bg),
                BorderBrush = AppTheme.Brush(border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }
    }

    public class EmulatorControlWindow : Window
    {
        private Border _statusBadge;
        private System.Windows.Shapes.Ellipse _statusDot;
        private TextBlock _statusText;
        private ComboBox _avdCombo;
        private ComboBox _bootCombo;
        private ComboBox _gpuCombo;
        private ComboBox _sizePresetCombo;
        private ComboBox _dispPresetCombo;
        private Slider _sizeSlider;
        private TextBlock _sizeSliderLbl;
        private bool _suppressSizeEvents;
        private StackPanel _customSizePanel;
        private StackPanel _customDispPanel;
        private TextBox _customEmuWBox;
        private TextBox _customEmuHBox;
        private TextBox _customDispWBox;
        private TextBox _customDispHBox;
        private TextBox _customDispDpiBox;
        private Button _applySizeBtn;
        private Button _applyDispBtn;
        private CheckBox _autoMaxChk;
        private CheckBox _noSkinChk;
        private CheckBox _arabicChk;
        private CheckBox _wipeChk;
        private Button _startBtn;
        private Button _stopBtn;
        private Button _arabicNowBtn;
        private Border _dropZone;
        private TextBox _logBox;
        private Grid _twoColGrid;

        private static readonly string[] SizeKeys = { "default", "small", "medium", "large", "fullscreen", "slider", "custom" };
        private static readonly string[] DispKeys = { "default", "hd", "tablet", "desktop", "custom" };

        private DispatcherTimer _timer;
        private bool _pendingAutoMax;
        private int _autoMaxDelayTicks;
        private bool _isStatusCheckBusy;
        private bool _isWideLayout;

        // Cached UI state preserved across theme/layout rebuilds
        private List<string> _cachedAvds = new List<string>();
        private int _savedAvdIndex = 0;
        private int _savedBootIndex = 0;
        private int _savedGpuIndex = 0;
        private bool _savedAutoMax = true;
        private bool _savedNoSkin = true;
        private bool _savedArabic = true;
        private bool _savedWipe = false;
        private string _savedLogText = "";
        private bool _lastRunningState = false;

        public EmulatorControlWindow()
        {
            Title = "androidos_x - لوحة التحكم";
            Icon = AppEnv.LoadEmbeddedIcon();
            AllowDrop = true;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = new FontFamily("Segoe UI");

            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(1160, Math.Max(700, wa.Width * 0.86));
            Height = Math.Min(760, Math.Max(520, wa.Height * 0.88));
            MinWidth = 440;
            MinHeight = 460;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            // Open full-screen (maximized) on startup
            WindowState = WindowState.Maximized;

            _isWideLayout = (wa.Width >= 840);
            _savedAutoMax = UpdateService.State.AutoApplySizeOnStart;
            BuildUI();

            DragEnter += OnDragEnterApk;
            DragLeave += OnDragLeaveApk;
            Drop += OnDropApk;
            SizeChanged += OnWindowSizeChanged;
            Loaded += OnWindowLoaded;
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool shouldBeWide = e.NewSize.Width >= 840;
            if (shouldBeWide != _isWideLayout)
            {
                _isWideLayout = shouldBeWide;
                SaveUiState();
                BuildUI();
                ApplyStatusToUi(_lastRunningState);
            }
            else if (_isWideLayout && _twoColGrid != null)
            {
                _twoColGrid.MinHeight = Math.Max(430, e.NewSize.Height - 175);
            }
        }

        private void SaveUiState()
        {
            if (_avdCombo != null && _avdCombo.SelectedIndex >= 0) _savedAvdIndex = _avdCombo.SelectedIndex;
            if (_bootCombo != null && _bootCombo.SelectedIndex >= 0) _savedBootIndex = _bootCombo.SelectedIndex;
            if (_gpuCombo != null && _gpuCombo.SelectedIndex >= 0) _savedGpuIndex = _gpuCombo.SelectedIndex;
            if (_autoMaxChk != null) _savedAutoMax = (_autoMaxChk.IsChecked == true);
            if (_noSkinChk != null) _savedNoSkin = (_noSkinChk.IsChecked == true);
            if (_arabicChk != null) _savedArabic = (_arabicChk.IsChecked == true);
            if (_wipeChk != null) _savedWipe = (_wipeChk.IsChecked == true);
            if (_logBox != null) _savedLogText = _logBox.Text;
            SaveEmulatorSizeSettingsFromUi();
        }

        private void SaveEmulatorSizeSettingsFromUi()
        {
            if (_sizePresetCombo == null || _dispPresetCombo == null) return;
            string sKey = (_sizePresetCombo.SelectedIndex >= 0 && _sizePresetCombo.SelectedIndex < SizeKeys.Length)
                ? SizeKeys[_sizePresetCombo.SelectedIndex] : "default";
            string dKey = (_dispPresetCombo.SelectedIndex >= 0 && _dispPresetCombo.SelectedIndex < DispKeys.Length)
                ? DispKeys[_dispPresetCombo.SelectedIndex] : "default";

            int pct = (_sizeSlider != null) ? (int)Math.Round(_sizeSlider.Value) : UpdateService.State.EmulatorScalePercent;
            int cw = ParseIntOr(_customEmuWBox != null ? _customEmuWBox.Text : "", UpdateService.State.CustomEmuWidth);
            int ch = ParseIntOr(_customEmuHBox != null ? _customEmuHBox.Text : "", UpdateService.State.CustomEmuHeight);
            int dw = ParseIntOr(_customDispWBox != null ? _customDispWBox.Text : "", UpdateService.State.CustomDispWidth);
            int dh = ParseIntOr(_customDispHBox != null ? _customDispHBox.Text : "", UpdateService.State.CustomDispHeight);
            int dd = ParseIntOr(_customDispDpiBox != null ? _customDispDpiBox.Text : "", UpdateService.State.CustomDispDpi);
            bool autoApp = (_autoMaxChk != null) ? (_autoMaxChk.IsChecked == true) : _savedAutoMax;

            UpdateService.SaveEmulatorSettings(sKey, pct, cw, ch, dKey, dw, dh, dd, autoApp);
        }

        private static int ParseIntOr(string text, int fallback)
        {
            int n;
            return int.TryParse((text ?? "").Trim(), out n) ? n : fallback;
        }

        private void ToggleTheme()
        {
            SaveUiState();
            UpdateService.SetLightMode(!UpdateService.State.LightMode);
            BuildUI();
            ApplyStatusToUi(_lastRunningState);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            Log("Ready (Native WPF). Fast startup active.");
            RefreshAvdsAsync();
            UpdateStatusAsync();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _timer.Tick += delegate { UpdateStatusAsync(); };
            _timer.Start();

            if (UpdateService.IsConfigured() && UpdateService.State.AutoCheckEnabled)
            {
                DispatcherTimer updTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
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

        private void BuildUI()
        {
            ThemePalette pal = AppTheme.Current;
            Background = AppTheme.Brush(pal.WindowBg);
            Foreground = AppTheme.Brush(pal.TextPrimary);

            Grid outerShell = new Grid { Background = AppTheme.Brush(pal.WindowBg) };
            Grid container = new Grid
            {
                MaxWidth = 1240,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(20, 12, 20, 10)
            };
            container.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            container.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Main body
            container.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // ===== HEADER =====
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ImageSource ico = AppEnv.LoadEmbeddedIcon();
            if (ico != null)
            {
                titleRow.Children.Add(new Image
                {
                    Source = ico,
                    Width = 38,
                    Height = 38,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = AppEnv.AppName,
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                FlowDirection = FlowDirection.LeftToRight,
                HorizontalAlignment = HorizontalAlignment.Right
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "لوحة التحكم السريعة  ·  \u200ev" + UpdateConfig.CurrentVersion + "\u200e",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted)
            });
            titleRow.Children.Add(titleStack);
            Grid.SetColumn(titleRow, 0);
            hdr.Children.Add(titleRow);

            WrapPanel hdrRight = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            string themeLabel = pal.IsLight ? "🌙  الوضع الداكن" : "☀  الوضع الفاتح";
            Button themeBtn = AppEnv.MakeStyledButton(themeLabel, pal.CardBg, pal.TextPrimary, 12, new Thickness(12, 6, 12, 6), pal.CardBorder, 34);
            themeBtn.ToolTip = pal.IsLight ? "التبديل إلى الوضع الداكن" : "التبديل إلى الوضع الفاتح";
            themeBtn.Margin = new Thickness(0, 2, 8, 2);
            themeBtn.Click += delegate { ToggleTheme(); };
            hdrRight.Children.Add(themeBtn);

            Button maxWinBtn = AppEnv.MakeStyledButton("⛶", pal.NeutralBtnBg, pal.NeutralBtnFg, 13, new Thickness(10, 5, 10, 5), pal.NeutralBtnBorder, 34);
            maxWinBtn.ToolTip = "تكبير / استعادة نافذة التحكم";
            maxWinBtn.Margin = new Thickness(0, 2, 8, 2);
            maxWinBtn.Click += delegate
            {
                WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
            };
            hdrRight.Children.Add(maxWinBtn);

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
            _statusDot = new System.Windows.Shapes.Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = AppTheme.Brush(pal.StatusStoppedFg),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _statusText = new TextBlock
            {
                Text = "جاري الفحص...",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.StatusStoppedFg)
            };
            stRow.Children.Add(_statusDot);
            stRow.Children.Add(_statusText);
            _statusBadge.Child = stRow;
            hdrRight.Children.Add(_statusBadge);

            Grid.SetColumn(hdrRight, 1);
            hdr.Children.Add(hdrRight);
            Grid.SetRow(hdr, 0);
            container.Children.Add(hdr);

            // ===== BUILD SHARED CONTROLS =====
            Border avdCard = BuildAvdCard(pal);
            Border sizeCard = BuildEmulatorSizeCard(pal);
            Border optCard = BuildOptionsCard(pal);
            Grid primRow = BuildPrimaryButtons(pal);
            Grid utilRow = BuildUtilityButtons(pal);
            _dropZone = BuildDropZone(pal);
            Border logCard = BuildLogCard(pal);

            // ===== MAIN BODY (RESPONSIVE 2-COL OR 1-COL) =====
            ScrollViewer bodyScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            if (_isWideLayout)
            {
                Grid twoCol = new Grid();
                _twoColGrid = twoCol;
                twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.08, GridUnitType.Star) });
                twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

                StackPanel controlsCol = new StackPanel();
                controlsCol.Children.Add(avdCard);
                controlsCol.Children.Add(sizeCard);
                controlsCol.Children.Add(optCard);
                controlsCol.Children.Add(primRow);
                controlsCol.Children.Add(utilRow);
                Grid.SetColumn(controlsCol, 0);
                twoCol.Children.Add(controlsCol);

                Grid rightCol = new Grid();
                rightCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                Grid.SetRow(_dropZone, 0);
                Grid.SetRow(logCard, 1);
                rightCol.Children.Add(_dropZone);
                rightCol.Children.Add(logCard);
                Grid.SetColumn(rightCol, 2);
                twoCol.Children.Add(rightCol);

                double curH = (ActualHeight > 0) ? ActualHeight : SystemParameters.WorkArea.Height;
                twoCol.MinHeight = Math.Max(430, curH - 175);
                bodyScroll.Content = twoCol;
            }
            else
            {
                _twoColGrid = null;
                StackPanel oneCol = new StackPanel();
                oneCol.Children.Add(avdCard);
                oneCol.Children.Add(sizeCard);
                oneCol.Children.Add(optCard);
                oneCol.Children.Add(primRow);
                oneCol.Children.Add(utilRow);
                oneCol.Children.Add(_dropZone);
                logCard.MinHeight = 190;
                oneCol.Children.Add(logCard);
                bodyScroll.Content = oneCol;
            }

            Grid.SetRow(bodyScroll, 1);
            container.Children.Add(bodyScroll);

            // ===== FOOTER BAR =====
            Grid footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            WrapPanel footerStart = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            StackPanel infoContent = new StackPanel { Orientation = Orientation.Horizontal };
            infoContent.Children.Add(AppEnv.MakeInfoIcon(17));
            infoContent.Children.Add(new TextBlock { Text = "  معلومات التطبيق", Foreground = AppTheme.Brush(pal.TextPrimary), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
            Button infoBtn = AppEnv.MakeStyledButton(infoContent, pal.CardBg, pal.TextPrimary, 12.5, new Thickness(14, 7, 14, 7), pal.CardBorder, 38);
            infoBtn.Margin = new Thickness(0, 2, 8, 2);
            infoBtn.ToolTip = "عرض معلومات التطبيق والدعم الفني";
            infoBtn.Click += delegate
            {
                AppInfoDialog dlg = new AppInfoDialog(this);
                dlg.ShowDialog();
            };
            footerStart.Children.Add(infoBtn);

            Button updatesBtn = AppEnv.MakeStyledButton("⟳  التحديثات", pal.CardBg, pal.AccentBlue, 12.5, new Thickness(14, 7, 14, 7), pal.CardBorder, 38);
            updatesBtn.Margin = new Thickness(0, 2, 8, 2);
            updatesBtn.ToolTip = "فحص وإدارة تحديثات التطبيق";
            updatesBtn.Click += delegate
            {
                UpdateScreen screen = new UpdateScreen(this);
                screen.ShowDialog();
            };
            footerStart.Children.Add(updatesBtn);

            Grid.SetColumn(footerStart, 0);
            footer.Children.Add(footerStart);

            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(19));
            waContent.Children.Add(new TextBlock
            {
                Text = "  " + AppEnv.WhatsAppDisplay,
                Foreground = AppTheme.Brush(pal.WhatsAppBtnFg),
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button waBtn = AppEnv.MakeStyledButton(waContent, pal.WhatsAppBtnBg, pal.WhatsAppBtnFg, 12.5, new Thickness(14, 6, 14, 6), pal.WhatsAppBorder, 38);
            waBtn.Margin = new Thickness(0, 2, 0, 2);
            waBtn.ToolTip = "التواصل عبر واتساب: " + AppEnv.WhatsAppDisplay;
            waBtn.Click += delegate
            {
                AppEnv.OpenWhatsApp();
                Log("Opened WhatsApp contact.");
            };
            Grid.SetColumn(waBtn, 1);
            footer.Children.Add(waBtn);

            Grid.SetRow(footer, 2);
            container.Children.Add(footer);

            outerShell.Children.Add(container);
            Content = outerShell;
        }

        private Border BuildAvdCard(ThemePalette pal)
        {
            Border avdCard = MakeCard(pal);
            StackPanel avdStack = new StackPanel();
            avdStack.Children.Add(new TextBlock { Text = "الجهاز الافتراضي (AVD)", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 0, 0, 6) });
            Grid avdRow = new Grid();
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _avdCombo = MakeCombo(FlowDirection.LeftToRight, pal);
            foreach (string a in _cachedAvds) _avdCombo.Items.Add(a);
            if (_avdCombo.Items.Count > 0)
            {
                _avdCombo.SelectedIndex = Math.Min(_savedAvdIndex, _avdCombo.Items.Count - 1);
            }
            Grid.SetColumn(_avdCombo, 0);
            avdRow.Children.Add(_avdCombo);

            Button refBtn = AppEnv.MakeStyledButton("تحديث", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(16, 6, 16, 6), pal.NeutralBtnBorder, 34);
            refBtn.Click += delegate { RefreshAvdsAsync(); };
            Grid.SetColumn(refBtn, 2);
            avdRow.Children.Add(refBtn);

            avdStack.Children.Add(avdRow);
            avdCard.Child = avdStack;
            return avdCard;
        }

        private Border BuildEmulatorSizeCard(ThemePalette pal)
        {
            UpdateSettingsState st = UpdateService.State;
            Border card = MakeCard(pal);
            StackPanel sp = new StackPanel();

            sp.Children.Add(new TextBlock
            {
                Text = "التحكم في حجم شاشة المحاكي والدقة (أندرويد 17)",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 8)
            });

            // Row 1: Window Size preset + Apply Size button
            sp.Children.Add(new TextBlock
            {
                Text = "حجم نافذة المحاكي",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 4)
            });

            Grid sizeRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            sizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _sizePresetCombo = MakeCombo(FlowDirection.RightToLeft, pal);
            _sizePresetCombo.Items.Add("القياسي - شاشة أندرويد 17 (~85%)");
            _sizePresetCombo.Items.Add("هاتف صغير (~62%)");
            _sizePresetCombo.Items.Add("متوسط (~78%)");
            _sizePresetCombo.Items.Add("كبير (~92%)");
            _sizePresetCombo.Items.Add("ملء الشاشة (100%)");
            _sizePresetCombo.Items.Add("حسب شريط السحب (%)");
            _sizePresetCombo.Items.Add("حجم مخصص (بكسل)");
            int sIdx = Array.IndexOf(SizeKeys, st.EmulatorSizePreset);
            _sizePresetCombo.SelectedIndex = sIdx >= 0 ? sIdx : 0;
            Grid.SetColumn(_sizePresetCombo, 0);
            sizeRow.Children.Add(_sizePresetCombo);

            _applySizeBtn = AppEnv.MakeStyledButton("📐  تطبيق الحجم", "#1F6FEB", "#FFFFFF", 12, new Thickness(12, 6, 12, 6), null, 34);
            _applySizeBtn.ToolTip = "تطبيق حجم نافذة المحاكي فوراً";
            _applySizeBtn.Click += delegate
            {
                SaveEmulatorSizeSettingsFromUi();
                ApplySelectedWindowSize(true);
            };
            Grid.SetColumn(_applySizeBtn, 2);
            sizeRow.Children.Add(_applySizeBtn);
            sp.Children.Add(sizeRow);

            // Drag Slider for smooth resizing (45% to 100%) + supports direct mouse drag on emulator borders
            Grid sliderRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock slTitle = new TextBlock
            {
                Text = "سحب لتغيير الحجم:",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(slTitle, 0);
            sliderRow.Children.Add(slTitle);

            int initPct = Math.Max(45, Math.Min(100, st.EmulatorScalePercent));
            _sizeSlider = new Slider
            {
                Minimum = 45,
                Maximum = 100,
                Value = initPct,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
                FlowDirection = FlowDirection.LeftToRight
            };
            Grid.SetColumn(_sizeSlider, 2);
            sliderRow.Children.Add(_sizeSlider);

            _sizeSliderLbl = new TextBlock
            {
                Text = "\u200e" + initPct + "%\u200e",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.AccentGreen),
                MinWidth = 38,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_sizeSliderLbl, 4);
            sliderRow.Children.Add(_sizeSliderLbl);
            sp.Children.Add(sliderRow);

            // Custom Window Size row (visible only when "custom" selected)
            _customSizePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = (_sizePresetCombo.SelectedIndex == 6) ? Visibility.Visible : Visibility.Collapsed
            };
            _customSizePanel.Children.Add(new TextBlock { Text = "العرض:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            _customEmuWBox = MakeSmallNumBox(st.CustomEmuWidth.ToString(), pal);
            _customSizePanel.Children.Add(_customEmuWBox);
            _customSizePanel.Children.Add(new TextBlock { Text = "×   الارتفاع:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 6, 0) });
            _customEmuHBox = MakeSmallNumBox(st.CustomEmuHeight.ToString(), pal);
            _customSizePanel.Children.Add(_customEmuHBox);
            sp.Children.Add(_customSizePanel);

            // Row 2: Internal Display Resolution + Apply Resolution button
            sp.Children.Add(new TextBlock
            {
                Text = "دقة العرض الداخلية (Resolution & DPI)",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 4)
            });

            Grid dispRow = new Grid();
            dispRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dispRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dispRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _dispPresetCombo = MakeCombo(FlowDirection.RightToLeft, pal);
            _dispPresetCombo.Items.Add("الافتراضي (1080×2400 · 420dpi)");
            _dispPresetCombo.Items.Add("قياسي خفيف (720×1600 · 320dpi)");
            _dispPresetCombo.Items.Add("تابلت (1600×2560 · 320dpi)");
            _dispPresetCombo.Items.Add("سطح مكتب (1920×1080 · 240dpi)");
            _dispPresetCombo.Items.Add("دقة مخصصة");
            int dIdx = Array.IndexOf(DispKeys, st.EmulatorDisplayPreset);
            _dispPresetCombo.SelectedIndex = dIdx >= 0 ? dIdx : 0;
            Grid.SetColumn(_dispPresetCombo, 0);
            dispRow.Children.Add(_dispPresetCombo);

            _applyDispBtn = AppEnv.MakeStyledButton("🖥  تطبيق الدقة", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 6, 12, 6), pal.NeutralBtnBorder, 34);
            _applyDispBtn.ToolTip = "حفظ وتطبيق دقة العرض على المحاكي";
            _applyDispBtn.Click += delegate
            {
                SaveEmulatorSizeSettingsFromUi();
                ApplySelectedDisplayResolution();
            };
            Grid.SetColumn(_applyDispBtn, 2);
            dispRow.Children.Add(_applyDispBtn);
            sp.Children.Add(dispRow);

            // Custom Display Resolution row
            _customDispPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 8, 0, 0),
                Visibility = (_dispPresetCombo.SelectedIndex == 4) ? Visibility.Visible : Visibility.Collapsed
            };
            _customDispPanel.Children.Add(new TextBlock { Text = "عرض:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
            _customDispWBox = MakeSmallNumBox(st.CustomDispWidth.ToString(), pal);
            _customDispPanel.Children.Add(_customDispWBox);
            _customDispPanel.Children.Add(new TextBlock { Text = "× ارتفاع:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) });
            _customDispHBox = MakeSmallNumBox(st.CustomDispHeight.ToString(), pal);
            _customDispPanel.Children.Add(_customDispHBox);
            _customDispPanel.Children.Add(new TextBlock { Text = "DPI:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) });
            _customDispDpiBox = MakeSmallNumBox(st.CustomDispDpi.ToString(), pal);
            _customDispDpiBox.Width = 56;
            _customDispPanel.Children.Add(_customDispDpiBox);
            sp.Children.Add(_customDispPanel);

            // Live combo & slider selection handlers
            _sizePresetCombo.SelectionChanged += delegate
            {
                if (_suppressSizeEvents) return;
                _customSizePanel.Visibility = (_sizePresetCombo.SelectedIndex == 6) ? Visibility.Visible : Visibility.Collapsed;
                int[] presetPcts = { 85, 62, 78, 92, 100 };
                if (_sizePresetCombo.SelectedIndex >= 0 && _sizePresetCombo.SelectedIndex < presetPcts.Length)
                {
                    _suppressSizeEvents = true;
                    _sizeSlider.Value = presetPcts[_sizePresetCombo.SelectedIndex];
                    _sizeSliderLbl.Text = "\u200e" + presetPcts[_sizePresetCombo.SelectedIndex] + "%\u200e";
                    _suppressSizeEvents = false;
                }
                SaveEmulatorSizeSettingsFromUi();
                if (AppEnv.IsEmulatorRunning())
                {
                    ApplySelectedWindowSize(false);
                }
            };

            _sizeSlider.ValueChanged += delegate
            {
                int val = (int)Math.Round(_sizeSlider.Value);
                _sizeSliderLbl.Text = "\u200e" + val + "%\u200e";
                if (_suppressSizeEvents) return;
                _suppressSizeEvents = true;
                _sizePresetCombo.SelectedIndex = 5; // "slider"
                _customSizePanel.Visibility = Visibility.Collapsed;
                _suppressSizeEvents = false;
                SaveEmulatorSizeSettingsFromUi();
                if (AppEnv.IsEmulatorRunning())
                {
                    ApplySelectedWindowSize(false);
                }
            };

            _dispPresetCombo.SelectionChanged += delegate
            {
                _customDispPanel.Visibility = (_dispPresetCombo.SelectedIndex == 4) ? Visibility.Visible : Visibility.Collapsed;
                SaveEmulatorSizeSettingsFromUi();
            };

            card.Child = sp;
            return card;
        }

        private static TextBox MakeSmallNumBox(string text, ThemePalette pal)
        {
            return new TextBox
            {
                Text = text,
                Width = 66,
                Height = 28,
                FontSize = 12,
                Padding = new Thickness(6, 3, 6, 3),
                FlowDirection = FlowDirection.LeftToRight,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = AppTheme.Brush(pal.InputBg),
                Foreground = AppTheme.Brush(pal.TextPrimary),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1)
            };
        }

        private Border BuildOptionsCard(ThemePalette pal)
        {
            Border optCard = MakeCard(pal);
            Grid optGrid = new Grid();
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 5; r++) optGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel bootStack = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            bootStack.Children.Add(new TextBlock { Text = "وضع التشغيل (Boot)", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 0, 0, 4) });
            _bootCombo = MakeCombo(FlowDirection.RightToLeft, pal);
            _bootCombo.Items.Add("Quick Boot (سريع)");
            _bootCombo.Items.Add("Cold Boot (بارد)");
            _bootCombo.SelectedIndex = _savedBootIndex;
            bootStack.Children.Add(_bootCombo);
            Grid.SetRow(bootStack, 0); Grid.SetColumn(bootStack, 0);
            optGrid.Children.Add(bootStack);

            StackPanel gpuStack = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            gpuStack.Children.Add(new TextBlock { Text = "معالج الرسوميات (GPU)", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 0, 0, 4) });
            _gpuCombo = MakeCombo(FlowDirection.LeftToRight, pal);
            _gpuCombo.Items.Add("auto");
            _gpuCombo.Items.Add("host");
            _gpuCombo.Items.Add("swiftshader_indirect");
            _gpuCombo.SelectedIndex = _savedGpuIndex;
            gpuStack.Children.Add(_gpuCombo);
            Grid.SetRow(gpuStack, 0); Grid.SetColumn(gpuStack, 2);
            optGrid.Children.Add(gpuStack);

            _autoMaxChk = MakeCheck("تطبيق حجم الشاشة المختار تلقائياً عند التشغيل (أندرويد 17)", pal.AccentGreen, _savedAutoMax);
            _autoMaxChk.Checked += delegate { SaveEmulatorSizeSettingsFromUi(); };
            _autoMaxChk.Unchecked += delegate { SaveEmulatorSizeSettingsFromUi(); };
            _noSkinChk = MakeCheck("إخفاء إطار الهاتف (-no-skin) لتوافق أفضل مع جميع الشاشات", pal.AccentBlue, _savedNoSkin);
            _arabicChk = MakeCheck("دعم وتشغيل اللغة العربية داخل المحاكي (ar-EG)", pal.AccentPurple, _savedArabic);
            _wipeChk = MakeCheck("مسح البيانات عند التشغيل (-wipe-data)", pal.AccentOrange, _savedWipe);

            Grid.SetRow(_autoMaxChk, 1); Grid.SetColumnSpan(_autoMaxChk, 3);
            Grid.SetRow(_noSkinChk, 2); Grid.SetColumnSpan(_noSkinChk, 3);
            Grid.SetRow(_arabicChk, 3); Grid.SetColumnSpan(_arabicChk, 3);
            Grid.SetRow(_wipeChk, 4); Grid.SetColumnSpan(_wipeChk, 3);
            optGrid.Children.Add(_autoMaxChk);
            optGrid.Children.Add(_noSkinChk);
            optGrid.Children.Add(_arabicChk);
            optGrid.Children.Add(_wipeChk);

            optCard.Child = optGrid;
            return optCard;
        }

        private Grid BuildPrimaryButtons(ThemePalette pal)
        {
            Grid prim = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _startBtn = AppEnv.MakeStyledButton("▶  تشغيل المحاكي", "#238636", "#FFFFFF", 14.5, new Thickness(12, 9, 12, 9), null, 42);
            _startBtn.Click += delegate { StartEmulator(); };
            Grid.SetColumn(_startBtn, 0);
            prim.Children.Add(_startBtn);

            _stopBtn = AppEnv.MakeStyledButton("■  إيقاف", "#DA3633", "#FFFFFF", 14, new Thickness(12, 9, 12, 9), null, 42);
            _stopBtn.IsEnabled = false;
            _stopBtn.Click += delegate { StopEmulator(); };
            Grid.SetColumn(_stopBtn, 2);
            prim.Children.Add(_stopBtn);
            return prim;
        }

        private Grid BuildUtilityButtons(ThemePalette pal)
        {
            Grid util = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _arabicNowBtn = AppEnv.MakeStyledButton("🌐  تفعيل العربية", "#6E40C9", "#FFFFFF", 12.5, new Thickness(8, 8, 8, 8), null, 40);
            _arabicNowBtn.IsEnabled = false;
            _arabicNowBtn.Click += delegate { ApplyArabicNow(); };
            Grid.SetColumn(_arabicNowBtn, 0);
            util.Children.Add(_arabicNowBtn);

            Button adbBtn = AppEnv.MakeStyledButton("📱  أجهزة ADB", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(8, 8, 8, 8), pal.NeutralBtnBorder, 40);
            adbBtn.Click += delegate
            {
                RunBg("ADB", delegate { return AppEnv.RunAdb("devices", 15000); });
            };
            Grid.SetColumn(adbBtn, 2);
            util.Children.Add(adbBtn);
            return util;
        }

        private Border BuildDropZone(ThemePalette pal)
        {
            Border dz = new Border
            {
                AllowDrop = true,
                Background = AppTheme.Brush(pal.DropZoneBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid dzGrid = new Grid();
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel dzTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            dzTxt.Children.Add(new TextBlock
            {
                Text = "📦 اسحب ملف APK وأفلته هنا لتثبيته",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextWrapping = TextWrapping.Wrap
            });
            dzTxt.Children.Add(new TextBlock
            {
                Text = "يدعم تثبيت تطبيق واحد أو عدة تطبيقات تلقائياً عبر ADB",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(dzTxt, 0);
            dzGrid.Children.Add(dzTxt);

            Button browseBtn = AppEnv.MakeStyledButton("اختيار APK", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 38);
            browseBtn.Click += delegate { BrowseApks(); };
            Grid.SetColumn(browseBtn, 2);
            dzGrid.Children.Add(browseBtn);
            dz.Child = dzGrid;
            return dz;
        }

        private Border BuildLogCard(ThemePalette pal)
        {
            Border card = new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            TextBlock title = new TextBlock
            {
                Text = "سجل العمليات (Log)",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 6)
            };
            Grid.SetRow(title, 0);
            g.Children.Add(title);

            _logBox = new TextBox
            {
                IsReadOnly = true,
                Text = _savedLogText,
                Background = AppTheme.Brush(pal.LogBg),
                Foreground = AppTheme.Brush(pal.LogFg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Thickness(8),
                MinHeight = 160
            };
            Grid.SetRow(_logBox, 1);
            g.Children.Add(_logBox);

            card.Child = g;
            return card;
        }

        private static Border MakeCard(ThemePalette pal)
        {
            return new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 9, 13, 9),
                Margin = new Thickness(0, 0, 0, 8)
            };
        }

        private static ComboBox MakeCombo(FlowDirection dir, ThemePalette pal)
        {
            ComboBox cb = new ComboBox
            {
                Height = 34,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                FlowDirection = dir,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                Background = AppTheme.Brush(pal.InputBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1)
            };

            string xaml =
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>" +
                "<Grid>" +
                "<ToggleButton x:Name='ToggleButton' Grid.Column='2' Focusable='false' ClickMode='Press' " +
                "IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>" +
                "<ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>" +
                "<Border Background='" + pal.InputBg + "' BorderBrush='" + pal.CardBorder + "' BorderThickness='1' CornerRadius='6'>" +
                "<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='24'/></Grid.ColumnDefinitions>" +
                "<Path Grid.Column='1' HorizontalAlignment='Center' VerticalAlignment='Center' Fill='" + pal.TextMuted + "' Data='M0,0 L4,4 L8,0 Z'/>" +
                "</Grid></Border></ControlTemplate></ToggleButton.Template></ToggleButton>" +
                "<ContentPresenter x:Name='ContentSite' IsHitTestVisible='False' Margin='10,3,26,3' VerticalAlignment='Center' HorizontalAlignment='Left' " +
                "Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>" +
                "<Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>" +
                "<Border MinWidth='{TemplateBinding ActualWidth}' Background='" + pal.CardBg + "' BorderBrush='" + pal.CardBorder + "' BorderThickness='1' CornerRadius='6' Margin='0,2,0,0'>" +
                "<ScrollViewer><ItemsPresenter/></ScrollViewer></Border></Popup></Grid></ControlTemplate>";
            cb.Template = (ControlTemplate)XamlReader.Parse(xaml);

            Style itemStyle = new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, AppTheme.Brush(pal.TextPrimary)));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
            Trigger hover = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BackgroundProperty, AppTheme.Brush(pal.ComboHoverBg)));
            hover.Setters.Add(new Setter(Control.ForegroundProperty, AppTheme.Brush(pal.ComboHoverFg)));
            itemStyle.Triggers.Add(hover);
            cb.ItemContainerStyle = itemStyle;
            return cb;
        }

        private static CheckBox MakeCheck(string text, string colorHex, bool isChecked)
        {
            return new CheckBox
            {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                IsChecked = isChecked,
                Foreground = AppTheme.Brush(colorHex),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 3, 0, 3)
            };
        }

        private void Log(string msg)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss");
            _logBox.AppendText("[" + ts + "] " + msg + Environment.NewLine);
            _logBox.ScrollToEnd();
            _savedLogText = _logBox.Text;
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
                    _avdCombo.Items.Clear();
                    if (avds.Count > 0)
                    {
                        foreach (string a in avds) _avdCombo.Items.Add(a);
                        _avdCombo.SelectedIndex = 0;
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
                _statusText.Text = "يعمل (Running)";
                _statusText.Foreground = AppTheme.Brush(pal.StatusRunningFg);
                _statusDot.Fill = AppTheme.Brush(pal.StatusRunningFg);
                _statusBadge.Background = AppTheme.Brush(pal.StatusRunningBg);
                _startBtn.IsEnabled = false;
                _stopBtn.IsEnabled = true;
                _arabicNowBtn.IsEnabled = true;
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
                _statusText.Text = "متوقف (Stopped)";
                _statusText.Foreground = AppTheme.Brush(pal.StatusStoppedFg);
                _statusDot.Fill = AppTheme.Brush(pal.StatusStoppedFg);
                _statusBadge.Background = AppTheme.Brush(pal.StatusStoppedBg);
                _startBtn.IsEnabled = _avdCombo.Items.Count > 0;
                _stopBtn.IsEnabled = false;
                _arabicNowBtn.IsEnabled = false;
                _pendingAutoMax = false;
            }
            if (_applySizeBtn != null) _applySizeBtn.IsEnabled = running;
        }

        private bool ApplySelectedWindowSize(bool logIfNotRunning)
        {
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            int aw, ah;
            bool ok = AppEnv.ApplyEmulatorWindowSize(st.EmulatorSizePreset, st.EmulatorScalePercent, st.CustomEmuWidth, st.CustomEmuHeight, gw, gh, out aw, out ah);
            if (ok)
            {
                Log("Emulator window resized (" + st.EmulatorSizePreset + "): " + aw + "x" + ah + ".");
            }
            else if (logIfNotRunning)
            {
                Log("المحاكي متوقف. سيتم تطبيق الحجم المختار تلقائياً عند التشغيل.");
            }
            return ok;
        }

        private void ApplySelectedDisplayResolution()
        {
            string avd = (_avdCombo.SelectedItem as string) ?? "";
            UpdateSettingsState st = UpdateService.State;
            int w, h, dpi;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out w, out h, out dpi);

            bool cfgOk = AppEnv.UpdateAvdConfigResolution(avd, w, h, dpi);
            if (cfgOk)
            {
                Log("Updated AVD config.ini resolution -> " + w + "x" + h + " @ " + dpi + "dpi.");
            }

            if (AppEnv.IsEmulatorRunning())
            {
                bool isDefault = string.Equals(st.EmulatorDisplayPreset, "default", StringComparison.OrdinalIgnoreCase);
                RunBg("Display", delegate
                {
                    string res;
                    if (isDefault)
                    {
                        string o1 = AppEnv.RunAdb("shell wm size reset", 10000);
                        string o2 = AppEnv.RunAdb("shell wm density reset", 10000);
                        res = "Reset to default (" + w + "x" + h + " @ " + dpi + "dpi): " + o1 + " / " + o2;
                    }
                    else
                    {
                        string o1 = AppEnv.RunAdb("shell wm size " + w + "x" + h, 10000);
                        string o2 = AppEnv.RunAdb("shell wm density " + dpi, 10000);
                        res = "Applied live " + w + "x" + h + " @ " + dpi + "dpi: " + o1 + " / " + o2;
                    }
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ApplySelectedWindowSize(false);
                    }));
                    return res;
                });
            }
            else
            {
                Log("تم حفظ الدقة (" + w + "x" + h + " · " + dpi + "dpi) وستظهر عند التشغيل.");
            }
        }

        private void StartEmulator()
        {
            string avd = (_avdCombo.SelectedItem as string) ?? "";
            if (string.IsNullOrWhiteSpace(avd)) return;

            bool wipe = _wipeChk.IsChecked == true;
            if (wipe)
            {
                MessageBoxResult r = MessageBox.Show(
                    this,
                    "هل أنت متأكد من مسح جميع بيانات المحاكي (" + avd + ") قبل التشغيل؟",
                    "تأكيد مسح البيانات",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return;
            }

            SaveEmulatorSizeSettingsFromUi();
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            AppEnv.UpdateAvdConfigResolution(avd, gw, gh, gdpi);

            string gpu = (_gpuCombo.SelectedItem as string) ?? "auto";
            StringBuilder args = new StringBuilder();
            args.Append("-avd \"").Append(avd).Append("\" -gpu ").Append(gpu).Append(" -netdelay none -netspeed full");
            if (_bootCombo.SelectedIndex == 1) args.Append(" -no-snapshot-load");
            if (_noSkinChk.IsChecked == true) args.Append(" -no-skin");
            if (_arabicChk.IsChecked == true) args.Append(" -prop persist.sys.locale=ar-EG");
            if (wipe) args.Append(" -wipe-data");

            Log("Starting '" + avd + "' (size=" + st.EmulatorSizePreset + ", res=" + gw + "x" + gh + ")...");
            _pendingAutoMax = (_autoMaxChk.IsChecked == true);
            _autoMaxDelayTicks = 2;

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(AppEnv.EmulatorExe, args.ToString())
                {
                    WorkingDirectory = AppEnv.SdkRoot,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
                _wipeChk.IsChecked = false;
                _savedWipe = false;
                UpdateStatusAsync();
            }
            catch (Exception ex)
            {
                Log("Error starting emulator: " + ex.Message);
            }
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

        private void ApplyArabicNow()
        {
            Log("Applying Arabic locale (ar-EG) via adb root...");
            RunBg("Arabic", delegate
            {
                AppEnv.RunAdb("root", 10000);
                Thread.Sleep(1500);
                AppEnv.RunAdb("wait-for-device", 20000);
                string o = AppEnv.RunAdb("shell \"setprop persist.sys.locale ar-EG; settings put system system_locales ar-EG; setprop ctl.restart zygote\"", 20000);
                string loc = AppEnv.RunAdb("shell getprop persist.sys.locale", 10000);
                return "Locale=" + loc + " (" + o + ")";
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
                _dropZone.BorderBrush = AppTheme.Brush("#238636");
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                _dropZone.BorderBrush = AppTheme.Brush("#DA3633");
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void OnDragLeaveApk(object sender, DragEventArgs e)
        {
            _dropZone.BorderBrush = AppTheme.Brush(AppTheme.Current.CardBorder);
        }

        private void OnDropApk(object sender, DragEventArgs e)
        {
            _dropZone.BorderBrush = AppTheme.Brush(AppTheme.Current.CardBorder);
            string[] apks = GetApkFilesFromDrag(e);
            if (apks.Length > 0) InstallApks(apks);
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            AppEnv.SetupEnvironment();
            UpdateService.Initialize();

            bool quickMode = false;
            string apkPath = "";
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (string.Equals(a, "--quick", StringComparison.OrdinalIgnoreCase)) quickMode = true;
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

            Application app = new Application();
            app.Run(new EmulatorControlWindow());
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
