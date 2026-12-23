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
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using AndroidOsX.Updater;
using WinForms = System.Windows.Forms;

[assembly: AssemblyTitle("androidos_x")]
[assembly: AssemblyDescription("androidos_x Control Panel & Quick Launcher")]
[assembly: AssemblyProduct("androidos_x")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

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

        public static ImageSource LoadEmbeddedIcon()
        {
            try
            {
                Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("emulator-play.ico");
                if (st != null)
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = st;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch { }
            return null;
        }

        public static SolidColorBrush BrushHex(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }

        public static Viewbox MakeWhatsAppIcon(double size)
        {
            Canvas c = new Canvas { Width = 64, Height = 64 };
            c.Children.Add(new Ellipse { Width = 60, Height = 60, Fill = BrushHex("#25D366") });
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
            Canvas c = new Canvas { Width = 24, Height = 24 };
            Ellipse ring = new Ellipse
            {
                Width = 20,
                Height = 20,
                Stroke = BrushHex("#58A6FF"),
                StrokeThickness = 2
            };
            Canvas.SetLeft(ring, 2);
            Canvas.SetTop(ring, 2);
            c.Children.Add(ring);

            Ellipse dot = new Ellipse { Width = 2.6, Height = 2.6, Fill = BrushHex("#58A6FF") };
            Canvas.SetLeft(dot, 10.7);
            Canvas.SetTop(dot, 6.2);
            c.Children.Add(dot);

            Line stem = new Line
            {
                X1 = 12, Y1 = 11, X2 = 12, Y2 = 17,
                Stroke = BrushHex("#58A6FF"),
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
            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (NativeMethods.IsWindowVisible(hwnd))
                {
                    int len = NativeMethods.GetWindowTextLength(hwnd);
                    if (len > 0)
                    {
                        StringBuilder sb = new StringBuilder(len + 1);
                        NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
                        string title = sb.ToString();
                        if ((title.Contains("Android Emulator") || title.Contains("androidos_x")) &&
                            !title.Contains("لوحة التحكم") && !title.Contains("معلومات التطبيق") && !title.Contains("التحديثات"))
                        {
                            hwnds.Add(hwnd);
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

        public static void EnsureMaximizeBox()
        {
            const int GWL_STYLE = -16;
            const int WS_MAXIMIZEBOX = 0x00010000;
            const uint SWP_FLAGS = 0x0001 | 0x0002 | 0x0004 | 0x0020;
            foreach (IntPtr hwnd in FindEmulatorHwnds())
            {
                int style = NativeMethods.GetWindowLong(hwnd, GWL_STYLE);
                if ((style & WS_MAXIMIZEBOX) == 0)
                {
                    NativeMethods.SetWindowLong(hwnd, GWL_STYLE, style | WS_MAXIMIZEBOX);
                    NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_FLAGS);
                }
            }
        }

        public static bool MaximizeEmulatorWindow(bool toggle)
        {
            List<IntPtr> hwnds = FindEmulatorHwnds();
            if (hwnds.Count == 0) return false;

            NativeMethods.RECT work = new NativeMethods.RECT();
            NativeMethods.SystemParametersInfo(0x0030, 0, ref work, 0);
            int workW = work.Right - work.Left;
            int workH = work.Bottom - work.Top;

            const int GWL_STYLE = -16;
            const int WS_MAXIMIZEBOX = 0x00010000;
            const uint SWP_FLAGS = 0x0001 | 0x0002 | 0x0004 | 0x0020;

            foreach (IntPtr hwnd in hwnds)
            {
                int style = NativeMethods.GetWindowLong(hwnd, GWL_STYLE);
                if ((style & WS_MAXIMIZEBOX) == 0)
                {
                    NativeMethods.SetWindowLong(hwnd, GWL_STYLE, style | WS_MAXIMIZEBOX);
                    NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_FLAGS);
                }

                NativeMethods.RECT cur;
                NativeMethods.GetWindowRect(hwnd, out cur);
                int curH = cur.Bottom - cur.Top;

                if (toggle && curH >= workH - 12)
                {
                    NativeMethods.MoveWindow(hwnd, work.Left, work.Top, (int)(workW * 0.80), (int)(workH * 0.80), true);
                }
                else
                {
                    NativeMethods.MoveWindow(hwnd, work.Left, work.Top, workW, workH, true);
                }

                NativeMethods.RECT after;
                NativeMethods.GetWindowRect(hwnd, out after);
                int actualW = after.Right - after.Left;
                int actualH = after.Bottom - after.Top;
                if (actualW < workW)
                {
                    int cx = work.Left + (workW - actualW) / 2;
                    int cy = work.Top + Math.Max(0, (workH - actualH) / 2);
                    NativeMethods.MoveWindow(hwnd, cx, cy, actualW, actualH, true);
                }
                NativeMethods.SetForegroundWindow(hwnd);
            }
            return true;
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

        public static Button MakeStyledButton(object content, string bgHex, string fgHex, double fontSize, Thickness padding, string borderHex)
        {
            Button btn = new Button
            {
                Content = content,
                Background = BrushHex(bgHex),
                Foreground = BrushHex(fgHex),
                FontWeight = FontWeights.SemiBold,
                FontSize = fontSize,
                Padding = padding,
                BorderThickness = string.IsNullOrEmpty(borderHex) ? new Thickness(0) : new Thickness(1),
                BorderBrush = string.IsNullOrEmpty(borderHex) ? Brushes.Transparent : BrushHex(borderHex),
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
            Owner = owner;
            Title = "معلومات التطبيق - " + AppEnv.AppName;
            Icon = AppEnv.LoadEmbeddedIcon();
            Width = 440;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            FlowDirection = FlowDirection.RightToLeft;
            Background = AppEnv.BrushHex("#121417");
            Foreground = AppEnv.BrushHex("#E6EDF3");
            FontFamily = new FontFamily("Segoe UI");

            StackPanel root = new StackPanel { Margin = new Thickness(18) };

            // Header Card
            Border headerCard = MakeCard("#1B1F24", "#30363D");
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
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Left
            });
            titleCol.Children.Add(new TextBlock
            {
                Text = "لوحة التحكم والتشغيل السريع لمحاكي أندرويد",
                FontSize = 12,
                Foreground = AppEnv.BrushHex("#8B949E")
            });
            Grid.SetColumn(titleCol, 1);
            hGrid.Children.Add(titleCol);
            headerCard.Child = hGrid;
            root.Children.Add(headerCard);

            // Description Card
            Border descCard = MakeCard("#1B1F24", "#30363D");
            StackPanel dStack = new StackPanel();
            dStack.Children.Add(new TextBlock
            {
                Text = "عن التطبيق",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppEnv.BrushHex("#58A6FF"),
                Margin = new Thickness(0, 0, 0, 4)
            });
            dStack.Children.Add(new TextBlock
            {
                Text = "أداة خفيفة وسريعة لتشغيل وإدارة محاكي أندرويد بضغطة واحدة، مع دعم:\n" +
                       "• التشغيل السريع (Quick Boot) والبارد (Cold Boot).\n" +
                       "• تكبير شاشة المحاكي تلقائياً وإخفاء إطار الهاتف (-no-skin).\n" +
                       "• تفعيل اللغة العربية (ar-EG) داخل المحاكي.\n" +
                       "• تثبيت ملفات APK عبر السحب والإفلات باستخدام ADB.\n" +
                       "• التحديث المباشر والآمن عبر GitHub Releases.",
                FontSize = 12,
                Foreground = AppEnv.BrushHex("#C9D1D9"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            });
            descCard.Child = dStack;
            root.Children.Add(descCard);

            // Updates Button Card (Technical details card intentionally REMOVED per user request)
            Border updCard = MakeCard("#1B1F24", "#30363D");
            Grid updGrid = new Grid();
            updGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            updGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel updTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            updTxt.Children.Add(new TextBlock { Text = "نظام التحديثات", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
            updTxt.Children.Add(new TextBlock { Text = "التحقق من وجود إصدار أحدث عبر GitHub", FontSize = 11.5, Foreground = AppEnv.BrushHex("#8B949E") });
            Button updBtn = AppEnv.MakeStyledButton("إدارة التحديثات", "#1F6FEB", "#FFFFFF", 12, new Thickness(12, 7, 12, 7), null);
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
            Border waCard = MakeCard("#112419", "#25D366");
            StackPanel cStack = new StackPanel();
            cStack.Children.Add(new TextBlock
            {
                Text = "التواصل والدعم الفني عبر واتساب",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppEnv.BrushHex("#25D366"),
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
                Foreground = AppEnv.BrushHex("#0B1A10"),
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button waBtn = AppEnv.MakeStyledButton(waContent, "#25D366", "#0B1A10", 13, new Thickness(12, 8, 12, 8), null);
            waBtn.Click += delegate { AppEnv.OpenWhatsApp(); };
            Grid.SetColumn(waBtn, 0);
            cRow.Children.Add(waBtn);

            _copyBtn = AppEnv.MakeStyledButton("نسخ الرقم", "#21262D", "#E6EDF3", 12, new Thickness(12, 8, 12, 8), "#30363D");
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
            Button closeBtn = AppEnv.MakeStyledButton("إغلاق", "#30363D", "#FFFFFF", 12.5, new Thickness(24, 8, 24, 8), null);
            closeBtn.HorizontalAlignment = HorizontalAlignment.Left;
            closeBtn.Click += delegate { Close(); };
            root.Children.Add(closeBtn);

            Content = root;
        }

        private static Border MakeCard(string bg, string border)
        {
            return new Border
            {
                Background = AppEnv.BrushHex(bg),
                BorderBrush = AppEnv.BrushHex(border),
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
        private CheckBox _autoMaxChk;
        private CheckBox _noSkinChk;
        private CheckBox _arabicChk;
        private CheckBox _wipeChk;
        private Button _startBtn;
        private Button _stopBtn;
        private Button _maxEmuBtn;
        private Button _arabicNowBtn;
        private Border _dropZone;
        private TextBox _logBox;

        private DispatcherTimer _timer;
        private bool _pendingAutoMax;
        private int _autoMaxDelayTicks;
        private bool _isStatusCheckBusy;

        public EmulatorControlWindow()
        {
            Title = "androidos_x - لوحة التحكم";
            Icon = AppEnv.LoadEmbeddedIcon();
            AllowDrop = true;
            FlowDirection = FlowDirection.RightToLeft;
            Background = AppEnv.BrushHex("#121417");
            Foreground = AppEnv.BrushHex("#E6EDF3");
            FontFamily = new FontFamily("Segoe UI");

            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(560, Math.Max(460, wa.Width * 0.39));
            Height = Math.Min(740, Math.Max(560, wa.Height * 0.84));
            MinWidth = 440;
            MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            BuildUI();

            DragEnter += OnDragEnterApk;
            DragLeave += OnDragLeaveApk;
            Drop += OnDropApk;

            Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            Log("Ready (Native WPF). Fast startup active.");
            RefreshAvdsAsync();
            UpdateStatusAsync();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _timer.Tick += delegate { UpdateStatusAsync(); };
            _timer.Start();

            // Silent auto-check for updates on startup if configured & enabled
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
            Grid root = new Grid { Margin = new Thickness(16, 14, 16, 12) };
            for (int i = 0; i < 8; i++)
            {
                root.RowDefinitions.Add(new RowDefinition { Height = (i == 6) ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
            }

            // 0: Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 12, 0) };
            titleStack.Children.Add(new TextBlock
            {
                Text = AppEnv.AppName,
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Left
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "v" + UpdateConfig.CurrentVersion + "  ·  " + AppEnv.SdkRoot,
                FontSize = 11,
                Foreground = AppEnv.BrushHex("#8B949E"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                FlowDirection = FlowDirection.LeftToRight,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                TextAlignment = TextAlignment.Right
            });
            Grid.SetColumn(titleStack, 0);
            hdr.Children.Add(titleStack);

            StackPanel hdrRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button maxWinBtn = AppEnv.MakeStyledButton("⛶", "#21262D", "#FFFFFF", 13, new Thickness(10, 5, 10, 5), null);
            maxWinBtn.ToolTip = "تكبير / استعادة نافذة التحكم";
            maxWinBtn.Margin = new Thickness(0, 0, 8, 0);
            maxWinBtn.Click += delegate
            {
                WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
            };
            hdrRight.Children.Add(maxWinBtn);

            _statusBadge = new Border
            {
                Background = AppEnv.BrushHex("#21262D"),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 5, 10, 5),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel stRow = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = AppEnv.BrushHex("#8B949E"), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            _statusText = new TextBlock { Text = "جاري الفحص...", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AppEnv.BrushHex("#E6EDF3") };
            stRow.Children.Add(_statusDot);
            stRow.Children.Add(_statusText);
            _statusBadge.Child = stRow;
            hdrRight.Children.Add(_statusBadge);

            Grid.SetColumn(hdrRight, 1);
            hdr.Children.Add(hdrRight);
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            // 1: AVD Card
            Border avdCard = MakeCard();
            StackPanel avdStack = new StackPanel();
            avdStack.Children.Add(new TextBlock { Text = "الجهاز الافتراضي (AVD)", FontSize = 12, Foreground = AppEnv.BrushHex("#8B949E"), Margin = new Thickness(0, 0, 0, 6) });
            Grid avdRow = new Grid();
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _avdCombo = MakeCombo(FlowDirection.LeftToRight);
            Grid.SetColumn(_avdCombo, 0);
            avdRow.Children.Add(_avdCombo);

            Button refBtn = AppEnv.MakeStyledButton("تحديث", "#30363D", "#FFFFFF", 12, new Thickness(14, 6, 14, 6), null);
            refBtn.Click += delegate { RefreshAvdsAsync(); };
            Grid.SetColumn(refBtn, 2);
            avdRow.Children.Add(refBtn);

            avdStack.Children.Add(avdRow);
            avdCard.Child = avdStack;
            Grid.SetRow(avdCard, 1);
            root.Children.Add(avdCard);

            // 2: Options Card
            Border optCard = MakeCard();
            Grid optGrid = new Grid();
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 5; r++) optGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel bootStack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            bootStack.Children.Add(new TextBlock { Text = "وضع التشغيل (Boot)", FontSize = 12, Foreground = AppEnv.BrushHex("#8B949E"), Margin = new Thickness(0, 0, 0, 4) });
            _bootCombo = MakeCombo(FlowDirection.RightToLeft);
            _bootCombo.Items.Add("Quick Boot (سريع)");
            _bootCombo.Items.Add("Cold Boot (بارد)");
            _bootCombo.SelectedIndex = 0;
            bootStack.Children.Add(_bootCombo);
            Grid.SetRow(bootStack, 0); Grid.SetColumn(bootStack, 0);
            optGrid.Children.Add(bootStack);

            StackPanel gpuStack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            gpuStack.Children.Add(new TextBlock { Text = "معالج الرسوميات (GPU)", FontSize = 12, Foreground = AppEnv.BrushHex("#8B949E"), Margin = new Thickness(0, 0, 0, 4) });
            _gpuCombo = MakeCombo(FlowDirection.LeftToRight);
            _gpuCombo.Items.Add("auto");
            _gpuCombo.Items.Add("host");
            _gpuCombo.Items.Add("swiftshader_indirect");
            _gpuCombo.SelectedIndex = 0;
            gpuStack.Children.Add(_gpuCombo);
            Grid.SetRow(gpuStack, 0); Grid.SetColumn(gpuStack, 2);
            optGrid.Children.Add(gpuStack);

            _autoMaxChk = MakeCheck("فتح شاشة المحاكي بحجم كبير تلقائياً (ملء الشاشة)", "#7EE787", true);
            _noSkinChk = MakeCheck("إخفاء إطار الهاتف (-no-skin) لتوافق أفضل مع جميع الشاشات", "#58A6FF", true);
            _arabicChk = MakeCheck("دعم وتشغيل اللغة العربية داخل المحاكي (ar-EG)", "#D2A8FF", true);
            _wipeChk = MakeCheck("مسح البيانات عند التشغيل (-wipe-data)", "#F0883E", false);

            Grid.SetRow(_autoMaxChk, 1); Grid.SetColumnSpan(_autoMaxChk, 3);
            Grid.SetRow(_noSkinChk, 2); Grid.SetColumnSpan(_noSkinChk, 3);
            Grid.SetRow(_arabicChk, 3); Grid.SetColumnSpan(_arabicChk, 3);
            Grid.SetRow(_wipeChk, 4); Grid.SetColumnSpan(_wipeChk, 3);
            optGrid.Children.Add(_autoMaxChk);
            optGrid.Children.Add(_noSkinChk);
            optGrid.Children.Add(_arabicChk);
            optGrid.Children.Add(_wipeChk);

            optCard.Child = optGrid;
            Grid.SetRow(optCard, 2);
            root.Children.Add(optCard);

            // 3: Primary Buttons
            Grid prim = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            prim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _startBtn = AppEnv.MakeStyledButton("▶  تشغيل المحاكي", "#238636", "#FFFFFF", 15, new Thickness(12, 11, 12, 11), null);
            _startBtn.Click += delegate { StartEmulator(); };
            Grid.SetColumn(_startBtn, 0);
            prim.Children.Add(_startBtn);

            _stopBtn = AppEnv.MakeStyledButton("■  إيقاف", "#DA3633", "#FFFFFF", 14, new Thickness(12, 11, 12, 11), null);
            _stopBtn.IsEnabled = false;
            _stopBtn.Click += delegate { StopEmulator(); };
            Grid.SetColumn(_stopBtn, 2);
            prim.Children.Add(_stopBtn);

            Grid.SetRow(prim, 3);
            root.Children.Add(prim);

            // 4: Utility Buttons
            Grid util = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            util.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _maxEmuBtn = AppEnv.MakeStyledButton("⛶  تكبير المحاكي", "#1F6FEB", "#FFFFFF", 12, new Thickness(8, 8, 8, 8), null);
            _maxEmuBtn.IsEnabled = false;
            _maxEmuBtn.Click += delegate
            {
                if (AppEnv.MaximizeEmulatorWindow(true)) Log("Toggled emulator maximize/restore.");
                else Log("No running emulator window found.");
            };
            Grid.SetColumn(_maxEmuBtn, 0);
            util.Children.Add(_maxEmuBtn);

            _arabicNowBtn = AppEnv.MakeStyledButton("🌐  تفعيل العربية", "#6E40C9", "#FFFFFF", 12, new Thickness(8, 8, 8, 8), null);
            _arabicNowBtn.IsEnabled = false;
            _arabicNowBtn.Click += delegate { ApplyArabicNow(); };
            Grid.SetColumn(_arabicNowBtn, 2);
            util.Children.Add(_arabicNowBtn);

            Button adbBtn = AppEnv.MakeStyledButton("📱  أجهزة ADB", "#30363D", "#FFFFFF", 12, new Thickness(8, 8, 8, 8), null);
            adbBtn.Click += delegate
            {
                RunBg("ADB", delegate { return AppEnv.RunAdb("devices", 15000); });
            };
            Grid.SetColumn(adbBtn, 4);
            util.Children.Add(adbBtn);

            Grid.SetRow(util, 4);
            root.Children.Add(util);

            // 5: Drag & Drop APK Zone
            _dropZone = new Border
            {
                AllowDrop = true,
                Background = AppEnv.BrushHex("#161B22"),
                BorderBrush = AppEnv.BrushHex("#30363D"),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid dzGrid = new Grid();
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel dzTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            dzTxt.Children.Add(new TextBlock { Text = "📦 اسحب ملف APK وأفلته هنا لتثبيته", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = AppEnv.BrushHex("#E6EDF3") });
            dzTxt.Children.Add(new TextBlock { Text = "يدعم تثبيت تطبيق واحد أو عدة تطبيقات تلقائياً عبر ADB", FontSize = 11, Foreground = AppEnv.BrushHex("#8B949E") });
            Button browseBtn = AppEnv.MakeStyledButton("اختيار APK", "#30363D", "#FFFFFF", 12, new Thickness(12, 7, 12, 7), null);
            browseBtn.Click += delegate { BrowseApks(); };
            Grid.SetColumn(browseBtn, 1);
            dzGrid.Children.Add(dzTxt);
            dzGrid.Children.Add(browseBtn);
            _dropZone.Child = dzGrid;
            Grid.SetRow(_dropZone, 5);
            root.Children.Add(_dropZone);

            // 6: Log Output
            _logBox = new TextBox
            {
                IsReadOnly = true,
                Background = AppEnv.BrushHex("#0D1117"),
                Foreground = AppEnv.BrushHex("#8B949E"),
                BorderBrush = AppEnv.BrushHex("#30363D"),
                BorderThickness = new Thickness(1),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(_logBox, 6);
            root.Children.Add(_logBox);

            // 7: Footer Bar (Info + Updates + WhatsApp)
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel infoContent = new StackPanel { Orientation = Orientation.Horizontal };
            infoContent.Children.Add(AppEnv.MakeInfoIcon(17));
            infoContent.Children.Add(new TextBlock { Text = "  معلومات التطبيق", Foreground = AppEnv.BrushHex("#E6EDF3"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            Button infoBtn = AppEnv.MakeStyledButton(infoContent, "#1B1F24", "#E6EDF3", 12, new Thickness(12, 7, 12, 7), "#30363D");
            infoBtn.ToolTip = "عرض معلومات التطبيق والدعم الفني";
            infoBtn.Click += delegate
            {
                AppInfoDialog dlg = new AppInfoDialog(this);
                dlg.ShowDialog();
            };
            Grid.SetColumn(infoBtn, 0);
            footer.Children.Add(infoBtn);

            Button updatesBtn = AppEnv.MakeStyledButton("⟳  التحديثات", "#1B1F24", "#58A6FF", 12, new Thickness(12, 7, 12, 7), "#30363D");
            updatesBtn.ToolTip = "فحص وإدارة تحديثات التطبيق عبر GitHub";
            updatesBtn.Click += delegate
            {
                UpdateScreen screen = new UpdateScreen(this);
                screen.ShowDialog();
            };
            Grid.SetColumn(updatesBtn, 2);
            footer.Children.Add(updatesBtn);

            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(19));
            waContent.Children.Add(new TextBlock
            {
                Text = "  " + AppEnv.WhatsAppDisplay,
                Foreground = AppEnv.BrushHex("#25D366"),
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });
            Button waBtn = AppEnv.MakeStyledButton(waContent, "#112419", "#25D366", 12, new Thickness(12, 6, 12, 6), "#25D366");
            waBtn.ToolTip = "التواصل عبر واتساب: " + AppEnv.WhatsAppDisplay;
            waBtn.Click += delegate
            {
                AppEnv.OpenWhatsApp();
                Log("Opened WhatsApp contact: " + AppEnv.WhatsAppUrl);
            };
            Grid.SetColumn(waBtn, 4);
            footer.Children.Add(waBtn);

            Grid.SetRow(footer, 7);
            root.Children.Add(footer);

            Content = root;
        }

        private static Border MakeCard()
        {
            return new Border
            {
                Background = AppEnv.BrushHex("#1B1F24"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private static ComboBox MakeCombo(FlowDirection dir)
        {
            ComboBox cb = new ComboBox
            {
                Height = 32,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                FlowDirection = dir,
                Foreground = AppEnv.BrushHex("#E6EDF3"),
                Background = AppEnv.BrushHex("#0D1117"),
                BorderBrush = AppEnv.BrushHex("#30363D"),
                BorderThickness = new Thickness(1)
            };

            // Custom dark ComboBox template
            string xaml =
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>" +
                "<Grid>" +
                "<ToggleButton x:Name='ToggleButton' Grid.Column='2' Focusable='false' ClickMode='Press' " +
                "IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>" +
                "<ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>" +
                "<Border Background='#0D1117' BorderBrush='#30363D' BorderThickness='1' CornerRadius='6'>" +
                "<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='24'/></Grid.ColumnDefinitions>" +
                "<Path Grid.Column='1' HorizontalAlignment='Center' VerticalAlignment='Center' Fill='#8B949E' Data='M0,0 L4,4 L8,0 Z'/>" +
                "</Grid></Border></ControlTemplate></ToggleButton.Template></ToggleButton>" +
                "<ContentPresenter x:Name='ContentSite' IsHitTestVisible='False' Margin='10,3,26,3' VerticalAlignment='Center' HorizontalAlignment='Left' " +
                "Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>" +
                "<Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>" +
                "<Border MinWidth='{TemplateBinding ActualWidth}' Background='#161B22' BorderBrush='#30363D' BorderThickness='1' CornerRadius='6' Margin='0,2,0,0'>" +
                "<ScrollViewer><ItemsPresenter/></ScrollViewer></Border></Popup></Grid></ControlTemplate>";
            cb.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);

            Style itemStyle = new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, AppEnv.BrushHex("#E6EDF3")));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
            Trigger hover = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BackgroundProperty, AppEnv.BrushHex("#1F6FEB")));
            hover.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            itemStyle.Triggers.Add(hover);
            cb.ItemContainerStyle = itemStyle;
            return cb;
        }

        private static CheckBox MakeCheck(string text, string colorHex, bool isChecked)
        {
            return new CheckBox
            {
                Content = text,
                IsChecked = isChecked,
                Foreground = AppEnv.BrushHex(colorHex),
                FontSize = 12,
                Margin = new Thickness(0, 3, 0, 3)
            };
        }

        private void Log(string msg)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss");
            _logBox.AppendText("[" + ts + "] " + msg + Environment.NewLine);
            _logBox.ScrollToEnd();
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
                    _avdCombo.Items.Clear();
                    if (avds.Count > 0)
                    {
                        foreach (string a in avds) _avdCombo.Items.Add(a);
                        _avdCombo.SelectedIndex = 0;
                        Log("Loaded " + avds.Count + " AVD(s): " + string.Join(", ", avds));
                    }
                    else
                    {
                        Log("No AVDs found.");
                    }
                    UpdateStatusAsync();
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
                    if (running)
                    {
                        _statusText.Text = "يعمل (Running)";
                        _statusText.Foreground = AppEnv.BrushHex("#7EE787");
                        _statusDot.Fill = AppEnv.BrushHex("#7EE787");
                        _statusBadge.Background = AppEnv.BrushHex("#163322");
                        _startBtn.IsEnabled = false;
                        _stopBtn.IsEnabled = true;
                        _maxEmuBtn.IsEnabled = true;
                        _arabicNowBtn.IsEnabled = true;
                        AppEnv.EnsureMaximizeBox();
                        if (_pendingAutoMax)
                        {
                            if (_autoMaxDelayTicks > 0) _autoMaxDelayTicks--;
                            else if (AppEnv.MaximizeEmulatorWindow(false))
                            {
                                _pendingAutoMax = false;
                                Log("Emulator window maximized automatically.");
                            }
                        }
                    }
                    else
                    {
                        _statusText.Text = "متوقف (Stopped)";
                        _statusText.Foreground = AppEnv.BrushHex("#8B949E");
                        _statusDot.Fill = AppEnv.BrushHex("#8B949E");
                        _statusBadge.Background = AppEnv.BrushHex("#21262D");
                        _startBtn.IsEnabled = _avdCombo.Items.Count > 0;
                        _stopBtn.IsEnabled = false;
                        _maxEmuBtn.IsEnabled = false;
                        _arabicNowBtn.IsEnabled = false;
                        _pendingAutoMax = false;
                    }
                }));
            });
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

            string gpu = (_gpuCombo.SelectedItem as string) ?? "auto";
            StringBuilder args = new StringBuilder();
            args.Append("-avd \"").Append(avd).Append("\" -gpu ").Append(gpu).Append(" -netdelay none -netspeed full");
            if (_bootCombo.SelectedIndex == 1) args.Append(" -no-snapshot-load");
            if (_noSkinChk.IsChecked == true) args.Append(" -no-skin");
            if (_arabicChk.IsChecked == true) args.Append(" -prop persist.sys.locale=ar-EG");
            if (wipe) args.Append(" -wipe-data");

            Log("Starting '" + avd + "'...");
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
                _dropZone.BorderBrush = AppEnv.BrushHex("#238636");
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                _dropZone.BorderBrush = AppEnv.BrushHex("#DA3633");
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void OnDragLeaveApk(object sender, DragEventArgs e)
        {
            _dropZone.BorderBrush = AppEnv.BrushHex("#30363D");
        }

        private void OnDropApk(object sender, DragEventArgs e)
        {
            _dropZone.BorderBrush = AppEnv.BrushHex("#30363D");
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
                AppEnv.MaximizeEmulatorWindow(false);
                return;
            }

            List<string> avds = AppEnv.ListAvds();
            if (avds.Count == 0)
            {
                MessageBox.Show("لا يوجد أي جهاز افتراضي (AVD) معرف حالياً.", "androidos_x", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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
                    Thread.Sleep(2500);
                    AppEnv.MaximizeEmulatorWindow(false);
                    Thread.Sleep(1500);
                    AppEnv.MaximizeEmulatorWindow(false);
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
