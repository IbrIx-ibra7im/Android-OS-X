using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AndroidOsX.Updater
{
    public class UpdateDialog : Window
    {
        private readonly AppUpdateInfo _info;
        private readonly UpdateDownloader _downloader;
        private UpdateStatus _status = UpdateStatus.UpdateAvailable;
        private string _errorMessage = "";
        private string _statusMessage = "";
        private bool _allowClose;

        private Border _iconCircle;
        private TextBlock _iconGlyph;
        private ScaleTransform _iconScale;
        private ContentControl _bodyHost;
        private TextBlock _progressStatusText;
        private ProgressBar _progressBar;
        private TextBlock _progressPctText;
        private TextBlock _progressSizeText;
        private TextBlock _progressSpeedText;
        private TextBlock _progressEtaText;

        public UpdateDialog(Window owner, AppUpdateInfo info)
        {
            _info = info;
            _downloader = new UpdateDownloader();
            _downloader.StatusChanged += OnDownloaderStatusChanged;
            _downloader.ProgressChanged += OnDownloaderProgressChanged;

            Owner = owner;
            Title = "تحديث جديد - " + UpdateConfig.AppName;
            Width = 460;
            SizeToContent = SizeToContent.Height;
            MinHeight = 320;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            FlowDirection = FlowDirection.RightToLeft;
            Background = BrushHex("#121417");
            Foreground = BrushHex("#E6EDF3");
            FontFamily = new FontFamily("Segoe UI");

            Closing += OnWindowClosing;

            BuildShell();
            RenderState();
        }

        private static SolidColorBrush BrushHex(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }

        private void BuildShell()
        {
            Border outer = new Border
            {
                Padding = new Thickness(20),
                Background = BrushHex("#121417")
            };

            StackPanel root = new StackPanel();

            // Circular animated badge icon
            _iconScale = new ScaleTransform(1.0, 1.0);
            _iconCircle = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(32),
                Background = BrushHex("#182B44"),
                BorderBrush = BrushHex("#58A6FF"),
                BorderThickness = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _iconScale
            };
            _iconGlyph = new TextBlock
            {
                Text = "↓",
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = BrushHex("#58A6FF"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _iconCircle.Child = _iconGlyph;
            root.Children.Add(_iconCircle);

            _bodyHost = new ContentControl();
            root.Children.Add(_bodyHost);

            outer.Child = root;
            Content = outer;
        }

        private void SetPulse(bool active)
        {
            if (active)
            {
                DoubleAnimation anim = new DoubleAnimation(1.0, 1.10, TimeSpan.FromMilliseconds(650))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                _iconScale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                _iconScale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
            else
            {
                _iconScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _iconScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _iconScale.ScaleX = 1.0;
                _iconScale.ScaleY = 1.0;
            }
        }

        private void SetBadgeStyle(string bg, string border, string fg, string glyph, bool pulse)
        {
            _iconCircle.Background = BrushHex(bg);
            _iconCircle.BorderBrush = BrushHex(border);
            _iconGlyph.Foreground = BrushHex(fg);
            _iconGlyph.Text = glyph;
            SetPulse(pulse);
        }

        private Button MakeButton(string text, string bg, string fg, RoutedEventHandler onClick)
        {
            Button btn = new Button
            {
                Content = text,
                Background = BrushHex(bg),
                Foreground = BrushHex(fg),
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Padding = new Thickness(14, 9, 14, 9),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);
            tpl.VisualTree = borderFactory;
            btn.Template = tpl;
            if (onClick != null) btn.Click += onClick;
            return btn;
        }

        private void RenderState()
        {
            switch (_status)
            {
                case UpdateStatus.UpdateAvailable:
                case UpdateStatus.Cancelled:
                    SetBadgeStyle("#182B44", "#58A6FF", "#58A6FF", "↓", false);
                    _bodyHost.Content = BuildOverviewView();
                    break;
                case UpdateStatus.Downloading:
                    SetBadgeStyle("#182B44", "#58A6FF", "#58A6FF", "⬇", true);
                    _bodyHost.Content = BuildDownloadingView();
                    break;
                case UpdateStatus.Verifying:
                    SetBadgeStyle("#2A2240", "#D2A8FF", "#D2A8FF", "🛡", true);
                    _bodyHost.Content = BuildVerifyingView();
                    break;
                case UpdateStatus.ReadyToInstall:
                    SetBadgeStyle("#112B1C", "#238636", "#7EE787", "✓", false);
                    _bodyHost.Content = BuildReadyToInstallView();
                    break;
                case UpdateStatus.Installing:
                    SetBadgeStyle("#182B44", "#58A6FF", "#58A6FF", "⚙", true);
                    _bodyHost.Content = BuildSimpleMessageView("جاري تثبيت التحديث...", "سيتم إعادة تشغيل التطبيق تلقائياً خلال لحظات.", "#58A6FF");
                    break;
                case UpdateStatus.Completed:
                    SetBadgeStyle("#112B1C", "#238636", "#7EE787", "✓", false);
                    _bodyHost.Content = BuildCompletedView();
                    break;
                case UpdateStatus.Error:
                    SetBadgeStyle("#331819", "#DA3633", "#F85149", "!", false);
                    _bodyHost.Content = BuildErrorView();
                    break;
                default:
                    _bodyHost.Content = BuildOverviewView();
                    break;
            }
        }

        private UIElement BuildOverviewView()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(_info.Title) ? "يتوفر تحديث جديد" : _info.Title,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });

            // Version compare + size badge
            StackPanel badges = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 10)
            };
            Border verBadge = new Border
            {
                Background = BrushHex("#1B1F24"),
                BorderBrush = BrushHex("#30363D"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(4, 0, 4, 0)
            };
            verBadge.Child = new TextBlock
            {
                Text = "v" + _info.CurrentVersion + "  →  v" + _info.Version,
                FlowDirection = FlowDirection.LeftToRight,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushHex("#7EE787")
            };
            badges.Children.Add(verBadge);

            if (_info.FileSizeBytes > 0)
            {
                Border szBadge = new Border
                {
                    Background = BrushHex("#1B1F24"),
                    BorderBrush = BrushHex("#30363D"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 4, 0)
                };
                szBadge.Child = new TextBlock
                {
                    Text = DownloadProgress.FormatBytesAr(_info.FileSizeBytes),
                    FontSize = 12,
                    Foreground = BrushHex("#8B949E")
                };
                badges.Children.Add(szBadge);
            }
            sp.Children.Add(badges);

            if (_info.IsMandatory)
            {
                Border warn = new Border
                {
                    Background = BrushHex("#2D1A12"),
                    BorderBrush = BrushHex("#F0883E"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                warn.Child = new TextBlock
                {
                    Text = "⚠ هذا التحديث إلزامي ويجب تثبيته لمتابعة استخدام التطبيق.",
                    FontSize = 12,
                    Foreground = BrushHex("#F0883E"),
                    TextWrapping = TextWrapping.Wrap
                };
                sp.Children.Add(warn);
            }

            if (_status == UpdateStatus.Cancelled && !string.IsNullOrEmpty(_statusMessage))
            {
                Border note = new Border
                {
                    Background = BrushHex("#1B1F24"),
                    BorderBrush = BrushHex("#30363D"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                note.Child = new TextBlock
                {
                    Text = _statusMessage,
                    FontSize = 11.5,
                    Foreground = BrushHex("#8B949E"),
                    TextWrapping = TextWrapping.Wrap
                };
                sp.Children.Add(note);
            }

            // Release notes card
            Border notesCard = new Border
            {
                Background = BrushHex("#1B1F24"),
                BorderBrush = BrushHex("#30363D"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 14)
            };
            StackPanel notesStack = new StackPanel();
            notesStack.Children.Add(new TextBlock
            {
                Text = "ما الجديد في هذا الإصدار:",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushHex("#58A6FF"),
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (!string.IsNullOrWhiteSpace(_info.Description))
            {
                notesStack.Children.Add(new TextBlock
                {
                    Text = _info.Description,
                    FontSize = 12,
                    Foreground = BrushHex("#C9D1D9"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                });
            }

            ScrollViewer sv = new ScrollViewer
            {
                MaxHeight = 130,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            StackPanel listPanel = new StackPanel();
            if (_info.ReleaseNotesList != null && _info.ReleaseNotesList.Count > 0)
            {
                foreach (string line in _info.ReleaseNotesList)
                {
                    listPanel.Children.Add(new TextBlock
                    {
                        Text = "• " + line,
                        FontSize = 12,
                        Foreground = BrushHex("#C9D1D9"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 2)
                    });
                }
            }
            else
            {
                listPanel.Children.Add(new TextBlock
                {
                    Text = "• تحسينات عامة وإصلاحات في الأداء والاستقرار.",
                    FontSize = 12,
                    Foreground = BrushHex("#8B949E")
                });
            }
            sv.Content = listPanel;
            notesStack.Children.Add(sv);
            notesCard.Child = notesStack;
            sp.Children.Add(notesCard);

            Grid btns = new Grid();
            btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            if (!_info.IsMandatory)
            {
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            }

            Button dlBtn = MakeButton("تنزيل التحديث الآن", "#238636", "#FFFFFF", delegate { StartDownload(); });
            Grid.SetColumn(dlBtn, 0);
            btns.Children.Add(dlBtn);

            if (!_info.IsMandatory)
            {
                Button laterBtn = MakeButton("تذكيري لاحقاً", "#30363D", "#E6EDF3", delegate
                {
                    UpdateService.DismissVersion(_info.Version);
                    _allowClose = true;
                    Close();
                });
                Grid.SetColumn(laterBtn, 2);
                btns.Children.Add(laterBtn);
            }

            sp.Children.Add(btns);
            return sp;
        }

        private UIElement BuildDownloadingView()
        {
            StackPanel sp = new StackPanel();
            _progressStatusText = new TextBlock
            {
                Text = string.IsNullOrEmpty(_statusMessage) ? "جاري تنزيل التحديث..." : _statusMessage,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            sp.Children.Add(_progressStatusText);

            _progressBar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Height = 12,
                Foreground = BrushHex("#238636"),
                Background = BrushHex("#21262D"),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 8)
            };
            sp.Children.Add(_progressBar);

            Grid stats = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stats.RowDefinitions.Add(new RowDefinition());
            stats.RowDefinitions.Add(new RowDefinition());

            _progressPctText = new TextBlock { Text = "0%", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = BrushHex("#7EE787") };
            _progressSizeText = new TextBlock { Text = "0 / ...", FontSize = 12, Foreground = BrushHex("#8B949E"), HorizontalAlignment = HorizontalAlignment.Left };
            _progressSpeedText = new TextBlock { Text = "السرعة: ...", FontSize = 12, Foreground = BrushHex("#8B949E"), Margin = new Thickness(0, 4, 0, 0) };
            _progressEtaText = new TextBlock { Text = "المتبقي: ...", FontSize = 12, Foreground = BrushHex("#8B949E"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };

            Grid.SetRow(_progressPctText, 0); Grid.SetColumn(_progressPctText, 0);
            Grid.SetRow(_progressSizeText, 0); Grid.SetColumn(_progressSizeText, 1);
            Grid.SetRow(_progressSpeedText, 1); Grid.SetColumn(_progressSpeedText, 0);
            Grid.SetRow(_progressEtaText, 1); Grid.SetColumn(_progressEtaText, 1);

            stats.Children.Add(_progressPctText);
            stats.Children.Add(_progressSizeText);
            stats.Children.Add(_progressSpeedText);
            stats.Children.Add(_progressEtaText);
            sp.Children.Add(stats);

            Button cancelBtn = MakeButton("إلغاء التنزيل (حفظ للاستكمال)", "#30363D", "#E6EDF3", delegate
            {
                _downloader.Cancel();
            });
            sp.Children.Add(cancelBtn);
            return sp;
        }

        private UIElement BuildVerifyingView()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "جاري التحقق من الأمان والسلامة...",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = "يتم الآن فحص بصمة SHA-256 وحجم الملف للتأكد من مطابقته للإصدار الرسمي.",
                FontSize = 12,
                Foreground = BrushHex("#8B949E"),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });
            sp.Children.Add(new ProgressBar
            {
                IsIndeterminate = true,
                Height = 8,
                Foreground = BrushHex("#D2A8FF"),
                Background = BrushHex("#21262D"),
                BorderThickness = new Thickness(0)
            });
            return sp;
        }

        private UIElement BuildReadyToInstallView()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "التحديث جاهز للتثبيت!",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Border safeCard = new Border
            {
                Background = BrushHex("#112419"),
                BorderBrush = BrushHex("#25D366"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 14)
            };
            safeCard.Child = new TextBlock
            {
                Text = "🛡 تم التحقق من بصمة SHA-256 وسلامة الملف بنجاح.\nسيُغلق التطبيق ويُثبّت الإصدار الجديد (v" + _info.Version + ") بأمان.",
                FontSize = 12,
                Foreground = BrushHex("#7EE787"),
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(safeCard);

            Grid btns = new Grid();
            btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            if (!_info.IsMandatory)
            {
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            }

            Button installBtn = MakeButton("تثبيت وإعادة التشغيل", "#238636", "#FFFFFF", delegate
            {
                _status = UpdateStatus.Installing;
                RenderState();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        UpdateDownloader.InstallAndRestart(_downloader.FinalFilePath);
                    }
                    catch (Exception ex)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            _errorMessage = "فشل تشغيل التثبيت: " + ex.Message;
                            _status = UpdateStatus.Error;
                            RenderState();
                        }));
                    }
                });
            });
            Grid.SetColumn(installBtn, 0);
            btns.Children.Add(installBtn);

            if (!_info.IsMandatory)
            {
                Button laterBtn = MakeButton("تثبيت لاحقاً", "#30363D", "#E6EDF3", delegate
                {
                    _allowClose = true;
                    Close();
                });
                Grid.SetColumn(laterBtn, 2);
                btns.Children.Add(laterBtn);
            }
            sp.Children.Add(btns);
            return sp;
        }

        private UIElement BuildSimpleMessageView(string title, string sub, string colorHex)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = BrushHex(colorHex),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = sub,
                FontSize = 12,
                Foreground = BrushHex("#8B949E"),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });
            sp.Children.Add(new ProgressBar
            {
                IsIndeterminate = true,
                Height = 8,
                Foreground = BrushHex(colorHex),
                Background = BrushHex("#21262D"),
                BorderThickness = new Thickness(0)
            });
            return sp;
        }

        private UIElement BuildCompletedView()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "تم التحديث بنجاح!",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = BrushHex("#7EE787"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            });
            sp.Children.Add(MakeButton("إغلاق", "#30363D", "#FFFFFF", delegate
            {
                _allowClose = true;
                Close();
            }));
            return sp;
        }

        private UIElement BuildErrorView()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "تعذّر إكمال التحديث",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = BrushHex("#F85149"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Border errCard = new Border
            {
                Background = BrushHex("#2B1416"),
                BorderBrush = BrushHex("#DA3633"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 14)
            };
            errCard.Child = new TextBlock
            {
                Text = _errorMessage,
                FontSize = 12,
                Foreground = BrushHex("#FFA198"),
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(errCard);

            Grid btns = new Grid();
            btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            if (!_info.IsMandatory)
            {
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            Button retryBtn = MakeButton("إعادة المحاولة", "#1F6FEB", "#FFFFFF", delegate { StartDownload(); });
            Grid.SetColumn(retryBtn, 0);
            btns.Children.Add(retryBtn);

            if (!_info.IsMandatory)
            {
                Button closeBtn = MakeButton("إغلاق", "#30363D", "#E6EDF3", delegate
                {
                    _allowClose = true;
                    Close();
                });
                Grid.SetColumn(closeBtn, 2);
                btns.Children.Add(closeBtn);
            }
            sp.Children.Add(btns);
            return sp;
        }

        private void StartDownload()
        {
            _status = UpdateStatus.Downloading;
            _statusMessage = "جاري بدء التنزيل...";
            RenderState();
            ThreadPool.QueueUserWorkItem(delegate
            {
                _downloader.DownloadAndVerify(_info);
            });
        }

        private void OnDownloaderStatusChanged(UpdateStatus st, string msg)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _status = st;
                _statusMessage = msg;
                if (st == UpdateStatus.Error) _errorMessage = msg;
                RenderState();
            }));
        }

        private void OnDownloaderProgressChanged(DownloadProgress p)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_status != UpdateStatus.Downloading || _progressBar == null) return;
                _progressBar.Value = p.ProgressPercent;
                _progressPctText.Text = p.ProgressPercent.ToString("0.0") + "%";
                string tot = p.TotalBytes > 0 ? DownloadProgress.FormatBytesAr(p.TotalBytes) : "...";
                _progressSizeText.Text = DownloadProgress.FormatBytesAr(p.BytesReceived) + " / " + tot;
                _progressSpeedText.Text = "السرعة: " + p.FormatSpeedAr();
                _progressEtaText.Text = "المتبقي: " + p.FormatRemainingAr();
            }));
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_allowClose) return;
            if (_status == UpdateStatus.Downloading || _status == UpdateStatus.Verifying || _status == UpdateStatus.Installing)
            {
                MessageBoxResult r = MessageBox.Show(
                    this,
                    "هناك عملية تحديث قيد التنفيذ. هل تريد إلغاء التنزيل؟ (سيُحفظ التقدم للاستكمال لاحقاً)",
                    "تأكيد الإلغاء",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (r == MessageBoxResult.Yes)
                {
                    _downloader.Cancel();
                }
                else
                {
                    e.Cancel = true;
                }
                return;
            }
            if (_info.IsMandatory && _status != UpdateStatus.Completed)
            {
                e.Cancel = true;
                MessageBox.Show(this, "هذا التحديث إلزامي ولا يمكن إغلاق النافذة قبل إتمامه.", "تحديث إلزامي", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
