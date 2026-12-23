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

            ThemePalette pal = AppTheme.Current;
            Rect wa = SystemParameters.WorkArea;

            Owner = owner;
            Title = "تحديث جديد - " + UpdateConfig.AppName;
            Width = Math.Min(480, Math.Max(360, wa.Width * 0.90));
            MaxHeight = wa.Height * 0.90;
            SizeToContent = SizeToContent.Height;
            MinHeight = 320;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            FlowDirection = FlowDirection.RightToLeft;
            Background = AppTheme.Brush(pal.WindowBg);
            Foreground = AppTheme.Brush(pal.TextPrimary);
            FontFamily = new FontFamily("Segoe UI");

            Closing += OnWindowClosing;

            BuildShell();
            RenderState();
        }

        private void BuildShell()
        {
            ThemePalette pal = AppTheme.Current;
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = AppTheme.Brush(pal.WindowBg)
            };

            Border outer = new Border
            {
                Padding = new Thickness(20),
                Background = AppTheme.Brush(pal.WindowBg)
            };

            StackPanel root = new StackPanel();

            _iconScale = new ScaleTransform(1.0, 1.0);
            _iconCircle = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(32),
                Background = AppTheme.Brush(pal.InfoBadgeBg),
                BorderBrush = AppTheme.Brush(pal.AccentBlue),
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
                Foreground = AppTheme.Brush(pal.AccentBlue),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _iconCircle.Child = _iconGlyph;
            root.Children.Add(_iconCircle);

            _bodyHost = new ContentControl();
            root.Children.Add(_bodyHost);

            outer.Child = root;
            sv.Content = outer;
            Content = sv;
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
            _iconCircle.Background = AppTheme.Brush(bg);
            _iconCircle.BorderBrush = AppTheme.Brush(border);
            _iconGlyph.Foreground = AppTheme.Brush(fg);
            _iconGlyph.Text = glyph;
            SetPulse(pulse);
        }

        private Button MakeButton(string text, string bg, string fg, string borderHex, RoutedEventHandler onClick)
        {
            Button btn = new Button
            {
                Content = text,
                Background = AppTheme.Brush(bg),
                Foreground = AppTheme.Brush(fg),
                BorderBrush = string.IsNullOrEmpty(borderHex) ? Brushes.Transparent : AppTheme.Brush(borderHex),
                BorderThickness = string.IsNullOrEmpty(borderHex) ? new Thickness(0) : new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                MinHeight = 38,
                Padding = new Thickness(14, 9, 14, 9),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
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
            ThemePalette pal = AppTheme.Current;
            switch (_status)
            {
                case UpdateStatus.UpdateAvailable:
                case UpdateStatus.Cancelled:
                    SetBadgeStyle(pal.InfoBadgeBg, pal.AccentBlue, pal.AccentBlue, "↓", false);
                    _bodyHost.Content = BuildOverviewView();
                    break;
                case UpdateStatus.Downloading:
                    SetBadgeStyle(pal.InfoBadgeBg, pal.AccentBlue, pal.AccentBlue, "⬇", true);
                    _bodyHost.Content = BuildDownloadingView();
                    break;
                case UpdateStatus.Verifying:
                    SetBadgeStyle(pal.VerifyBadgeBg, pal.AccentPurple, pal.AccentPurple, "🛡", true);
                    _bodyHost.Content = BuildVerifyingView();
                    break;
                case UpdateStatus.ReadyToInstall:
                    SetBadgeStyle(pal.SuccessCardBg, "#238636", pal.AccentGreen, "✓", false);
                    _bodyHost.Content = BuildReadyToInstallView();
                    break;
                case UpdateStatus.Installing:
                    SetBadgeStyle(pal.InfoBadgeBg, pal.AccentBlue, pal.AccentBlue, "⚙", true);
                    _bodyHost.Content = BuildSimpleMessageView("جاري تثبيت التحديث...", "سيتم إعادة تشغيل التطبيق تلقائياً خلال لحظات.", pal.AccentBlue);
                    break;
                case UpdateStatus.Completed:
                    SetBadgeStyle(pal.SuccessCardBg, "#238636", pal.AccentGreen, "✓", false);
                    _bodyHost.Content = BuildCompletedView();
                    break;
                case UpdateStatus.Error:
                    SetBadgeStyle(pal.ErrorCardBg, pal.ErrorCardBorder, pal.AccentRed, "!", false);
                    _bodyHost.Content = BuildErrorView();
                    break;
                default:
                    _bodyHost.Content = BuildOverviewView();
                    break;
            }
        }

        private UIElement BuildOverviewView()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(_info.Title) ? "يتوفر تحديث جديد" : _info.Title,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });

            StackPanel badges = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 10)
            };
            Border verBadge = new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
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
                Foreground = AppTheme.Brush(pal.AccentGreen)
            };
            badges.Children.Add(verBadge);

            if (_info.FileSizeBytes > 0)
            {
                Border szBadge = new Border
                {
                    Background = AppTheme.Brush(pal.CardBg),
                    BorderBrush = AppTheme.Brush(pal.CardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 4, 0)
                };
                szBadge.Child = new TextBlock
                {
                    Text = DownloadProgress.FormatBytesAr(_info.FileSizeBytes),
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextMuted)
                };
                badges.Children.Add(szBadge);
            }
            sp.Children.Add(badges);

            if (_info.IsMandatory)
            {
                Border warn = new Border
                {
                    Background = AppTheme.Brush(pal.WarnCardBg),
                    BorderBrush = AppTheme.Brush(pal.WarnCardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                warn.Child = new TextBlock
                {
                    Text = "⚠ هذا التحديث إلزامي ويجب تثبيته لمتابعة استخدام التطبيق.",
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.AccentOrange),
                    TextWrapping = TextWrapping.Wrap
                };
                sp.Children.Add(warn);
            }

            if (_status == UpdateStatus.Cancelled && !string.IsNullOrEmpty(_statusMessage))
            {
                Border note = new Border
                {
                    Background = AppTheme.Brush(pal.CardBg),
                    BorderBrush = AppTheme.Brush(pal.CardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                note.Child = new TextBlock
                {
                    Text = _statusMessage,
                    FontSize = 11.5,
                    Foreground = AppTheme.Brush(pal.TextMuted),
                    TextWrapping = TextWrapping.Wrap
                };
                sp.Children.Add(note);
            }

            Border notesCard = new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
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
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (!string.IsNullOrWhiteSpace(_info.Description))
            {
                notesStack.Children.Add(new TextBlock
                {
                    Text = _info.Description,
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextSecondary),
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
                        Foreground = AppTheme.Brush(pal.TextSecondary),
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
                    Foreground = AppTheme.Brush(pal.TextMuted)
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

            Button dlBtn = MakeButton("تنزيل التحديث الآن", "#238636", "#FFFFFF", null, delegate { StartDownload(); });
            Grid.SetColumn(dlBtn, 0);
            btns.Children.Add(dlBtn);

            if (!_info.IsMandatory)
            {
                Button laterBtn = MakeButton("تذكيري لاحقاً", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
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
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            _progressStatusText = new TextBlock
            {
                Text = string.IsNullOrEmpty(_statusMessage) ? "جاري تنزيل التحديث..." : _statusMessage,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            sp.Children.Add(_progressStatusText);

            _progressBar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Height = 12,
                Foreground = AppTheme.Brush("#238636"),
                Background = AppTheme.Brush(pal.StatusStoppedBg),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 8)
            };
            sp.Children.Add(_progressBar);

            Grid stats = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stats.RowDefinitions.Add(new RowDefinition());
            stats.RowDefinitions.Add(new RowDefinition());

            _progressPctText = new TextBlock { Text = "0%", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = AppTheme.Brush(pal.AccentGreen) };
            _progressSizeText = new TextBlock { Text = "0 / ...", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), HorizontalAlignment = HorizontalAlignment.Left };
            _progressSpeedText = new TextBlock { Text = "السرعة: ...", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 4, 0, 0) };
            _progressEtaText = new TextBlock { Text = "المتبقي: ...", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };

            Grid.SetRow(_progressPctText, 0); Grid.SetColumn(_progressPctText, 0);
            Grid.SetRow(_progressSizeText, 0); Grid.SetColumn(_progressSizeText, 1);
            Grid.SetRow(_progressSpeedText, 1); Grid.SetColumn(_progressSpeedText, 0);
            Grid.SetRow(_progressEtaText, 1); Grid.SetColumn(_progressEtaText, 1);

            stats.Children.Add(_progressPctText);
            stats.Children.Add(_progressSizeText);
            stats.Children.Add(_progressSpeedText);
            stats.Children.Add(_progressEtaText);
            sp.Children.Add(stats);

            Button cancelBtn = MakeButton("إلغاء التنزيل (حفظ للاستكمال)", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
            {
                _downloader.Cancel();
            });
            sp.Children.Add(cancelBtn);
            return sp;
        }

        private UIElement BuildVerifyingView()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "جاري التحقق من الأمان والسلامة...",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = "يتم الآن فحص بصمة SHA-256 وحجم الملف للتأكد من مطابقته للإصدار الرسمي.",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });
            sp.Children.Add(new ProgressBar
            {
                IsIndeterminate = true,
                Height = 8,
                Foreground = AppTheme.Brush(pal.AccentPurple),
                Background = AppTheme.Brush(pal.StatusStoppedBg),
                BorderThickness = new Thickness(0)
            });
            return sp;
        }

        private UIElement BuildReadyToInstallView()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "التحديث جاهز للتثبيت!",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Border safeCard = new Border
            {
                Background = AppTheme.Brush(pal.SuccessCardBg),
                BorderBrush = AppTheme.Brush(pal.SuccessCardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 14)
            };
            safeCard.Child = new TextBlock
            {
                Text = "🛡 تم التحقق من بصمة SHA-256 وسلامة الملف بنجاح.\nسيُغلق التطبيق ويُثبّت الإصدار الجديد (v" + _info.Version + ") بأمان.",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.SuccessText),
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

            Button installBtn = MakeButton("تثبيت وإعادة التشغيل", "#238636", "#FFFFFF", null, delegate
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
                Button laterBtn = MakeButton("تثبيت لاحقاً", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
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
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(colorHex),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = sub,
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });
            sp.Children.Add(new ProgressBar
            {
                IsIndeterminate = true,
                Height = 8,
                Foreground = AppTheme.Brush(colorHex),
                Background = AppTheme.Brush(pal.StatusStoppedBg),
                BorderThickness = new Thickness(0)
            });
            return sp;
        }

        private UIElement BuildCompletedView()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "تم التحديث بنجاح!",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.AccentGreen),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            });
            sp.Children.Add(MakeButton("إغلاق", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
            {
                _allowClose = true;
                Close();
            }));
            return sp;
        }

        private UIElement BuildErrorView()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "تعذّر إكمال التحديث",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.AccentRed),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            });

            Border errCard = new Border
            {
                Background = AppTheme.Brush(pal.ErrorCardBg),
                BorderBrush = AppTheme.Brush(pal.ErrorCardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 14)
            };
            errCard.Child = new TextBlock
            {
                Text = _errorMessage,
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.ErrorText),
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

            Button retryBtn = MakeButton("إعادة المحاولة", "#1F6FEB", "#FFFFFF", null, delegate { StartDownload(); });
            Grid.SetColumn(retryBtn, 0);
            btns.Children.Add(retryBtn);

            if (!_info.IsMandatory)
            {
                Button closeBtn = MakeButton("إغلاق", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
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
