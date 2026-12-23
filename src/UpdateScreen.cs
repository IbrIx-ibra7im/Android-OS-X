using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AndroidOsX.Updater
{
    public class UpdateScreen : Window
    {
        private bool _isEnglish;
        private AppUpdateInfo _latestInfo;
        private string _statusText = "";
        private string _statusColor = "";

        private CheckBox _autoCheckBox;
        private Button _checkBtn;
        private Button _downloadBtn;
        private StackPanel _contentRoot;

        public UpdateScreen(Window owner)
        {
            Owner = owner;
            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(560, Math.Max(420, wa.Width * 0.45));
            Height = Math.Min(640, Math.Max(460, wa.Height * 0.78));
            MinWidth = 380;
            MinHeight = 420;
            MaxWidth = wa.Width * 0.95;
            MaxHeight = wa.Height * 0.94;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");

            RebuildUI();
        }

        private string T(string ar, string en)
        {
            return _isEnglish ? en : ar;
        }

        private Button MakeBtn(string text, string bg, string fg, string borderHex, RoutedEventHandler click)
        {
            Button btn = new Button
            {
                Content = text,
                Background = AppTheme.Brush(bg),
                Foreground = AppTheme.Brush(fg),
                BorderBrush = string.IsNullOrEmpty(borderHex) ? Brushes.Transparent : AppTheme.Brush(borderHex),
                BorderThickness = string.IsNullOrEmpty(borderHex) ? new Thickness(0) : new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5,
                MinHeight = 38,
                Padding = new Thickness(12, 8, 12, 8),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bf = new FrameworkElementFactory(typeof(Border));
            bf.Name = "bd";
            bf.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bf.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bf.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bf.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bf.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cf = new FrameworkElementFactory(typeof(ContentPresenter));
            cf.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cf.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bf.AppendChild(cf);
            tpl.VisualTree = bf;
            btn.Template = tpl;
            if (click != null) btn.Click += click;
            return btn;
        }

        private Border MakeCard()
        {
            ThemePalette pal = AppTheme.Current;
            return new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private void RebuildUI()
        {
            ThemePalette pal = AppTheme.Current;
            Background = AppTheme.Brush(pal.WindowBg);
            Foreground = AppTheme.Brush(pal.TextPrimary);
            FlowDirection = _isEnglish ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            Title = T("إدارة التحديثات - " + UpdateConfig.AppName, "Updates Manager - " + UpdateConfig.AppName);

            ScrollViewer scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = AppTheme.Brush(pal.WindowBg)
            };
            _contentRoot = new StackPanel { Margin = new Thickness(18) };

            // Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock
            {
                Text = T("إدارة التحديثات", "Software Updates"),
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary)
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = T("فحص وتنزيل التحديثات الآمنة مع التحقق من بصمة SHA-256", "Secure updates with SHA-256 verification"),
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted)
            });
            hdr.Children.Add(titleStack);

            Button langBtn = MakeBtn(_isEnglish ? "عربي" : "EN", pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate
            {
                _isEnglish = !_isEnglish;
                RebuildUI();
            });
            langBtn.Padding = new Thickness(12, 6, 12, 6);
            langBtn.MinHeight = 32;
            Grid.SetColumn(langBtn, 1);
            hdr.Children.Add(langBtn);
            _contentRoot.Children.Add(hdr);

            // Version & Status Card
            Border vCard = MakeCard();
            Grid vGrid = new Grid();
            vGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            vGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            vGrid.RowDefinitions.Add(new RowDefinition());
            vGrid.RowDefinitions.Add(new RowDefinition());
            vGrid.RowDefinitions.Add(new RowDefinition());
            vGrid.RowDefinitions.Add(new RowDefinition());

            UpdateSettingsState st = UpdateService.State;
            string lastChecked = string.IsNullOrEmpty(st.LastCheckedAt) ? T("لم يتم الفحص بعد", "Never checked") : FormatIsoDate(st.LastCheckedAt);
            string latestText = _latestInfo != null
                ? ("v" + _latestInfo.Version + (_latestInfo.VersionCode > 0 ? " (build " + _latestInfo.VersionCode + ")" : ""))
                : "—";
            string curStatus = string.IsNullOrEmpty(_statusText)
                ? T("جاهز للفحص", "Ready to check")
                : _statusText;
            string stColor = string.IsNullOrEmpty(_statusColor) ? pal.TextMuted : _statusColor;

            AddRow(vGrid, 0, T("الإصدار الحالي:", "Current Version:"), "\u200ev" + UpdateConfig.CurrentVersion + " (build " + UpdateConfig.CurrentVersionCode + ")\u200e", pal.TextPrimary);
            AddRow(vGrid, 1, T("أحدث إصدار:", "Latest Release:"), _latestInfo != null ? ("\u200e" + latestText + "\u200e") : latestText, pal.AccentGreen);
            AddRow(vGrid, 2, T("آخر فحص:", "Last Checked:"), lastChecked, pal.TextMuted);
            AddRow(vGrid, 3, T("الحالة:", "Status:"), curStatus, stColor);

            vCard.Child = vGrid;
            _contentRoot.Children.Add(vCard);

            // Action Buttons
            Grid actions = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _checkBtn = MakeBtn(T("🔍  فحص التحديثات الآن", "🔍  Check Now"), "#1F6FEB", "#FFFFFF", null, delegate { CheckNow(); });
            Grid.SetColumn(_checkBtn, 0);
            actions.Children.Add(_checkBtn);

            _downloadBtn = MakeBtn(T("⬇  تحميل التحديث", "⬇  Download Update"), "#238636", "#FFFFFF", null, delegate
            {
                if (_latestInfo != null && _latestInfo.HasUpdate)
                {
                    UpdateDialog dlg = new UpdateDialog(this, _latestInfo);
                    dlg.ShowDialog();
                }
            });
            _downloadBtn.IsEnabled = (_latestInfo != null && _latestInfo.HasUpdate);
            _downloadBtn.Opacity = _downloadBtn.IsEnabled ? 1.0 : 0.45;
            Grid.SetColumn(_downloadBtn, 2);
            actions.Children.Add(_downloadBtn);
            _contentRoot.Children.Add(actions);

            // Latest Release Details Card (when fetched)
            if (_latestInfo != null)
            {
                Border rCard = MakeCard();
                StackPanel rs = new StackPanel();
                rs.Children.Add(new TextBlock
                {
                    Text = T("تفاصيل الإصدار: ", "Release Details: ") + _latestInfo.Title,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = AppTheme.Brush(pal.AccentBlue),
                    Margin = new Thickness(0, 0, 0, 6)
                });
                if (!string.IsNullOrEmpty(_latestInfo.PublishedAt))
                {
                    rs.Children.Add(new TextBlock
                    {
                        Text = T("تاريخ النشر: ", "Published: ") + FormatIsoDate(_latestInfo.PublishedAt) +
                               (_latestInfo.FileSizeBytes > 0 ? "  ·  " + (_isEnglish ? DownloadProgress.FormatBytesEn(_latestInfo.FileSizeBytes) : DownloadProgress.FormatBytesAr(_latestInfo.FileSizeBytes)) : ""),
                        FontSize = 11.5,
                        Foreground = AppTheme.Brush(pal.TextMuted),
                        Margin = new Thickness(0, 0, 0, 6)
                    });
                }
                if (!string.IsNullOrWhiteSpace(_latestInfo.Description))
                {
                    rs.Children.Add(new TextBlock
                    {
                        Text = _latestInfo.Description,
                        FontSize = 12,
                        Foreground = AppTheme.Brush(pal.TextSecondary),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 6)
                    });
                }
                foreach (string n in _latestInfo.ReleaseNotesList)
                {
                    rs.Children.Add(new TextBlock
                    {
                        Text = "• " + n,
                        FontSize = 12,
                        Foreground = AppTheme.Brush(pal.TextSecondary),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 2)
                    });
                }
                rCard.Child = rs;
                _contentRoot.Children.Add(rCard);
            }

            // General Update Preferences Card (NO repository settings, NO GitHub name, NO external navigation)
            Border cfgCard = MakeCard();
            StackPanel cs = new StackPanel();
            cs.Children.Add(new TextBlock
            {
                Text = T("إعدادات التحديثات", "Update Preferences"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 8)
            });

            _autoCheckBox = new CheckBox
            {
                Content = T("فحص التحديثات تلقائياً عند فتح التطبيق", "Check for updates automatically on startup"),
                IsChecked = st.AutoCheckEnabled,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                FontSize = 12.5
            };
            _autoCheckBox.Checked += delegate { UpdateService.SetAutoCheck(true); };
            _autoCheckBox.Unchecked += delegate { UpdateService.SetAutoCheck(false); };
            cs.Children.Add(_autoCheckBox);

            cfgCard.Child = cs;
            _contentRoot.Children.Add(cfgCard);

            // Release History Card
            Border hCard = MakeCard();
            StackPanel hs = new StackPanel();
            hs.Children.Add(new TextBlock
            {
                Text = T("سجل الإصدارات الأخيرة", "Recent Release History"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (st.ReleaseHistory == null || st.ReleaseHistory.Count == 0)
            {
                hs.Children.Add(new TextBlock
                {
                    Text = T("لا يوجد سجل بعد.", "No history recorded yet."),
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextMuted)
                });
            }
            else
            {
                foreach (ReleaseHistoryEntry e in st.ReleaseHistory)
                {
                    Grid row = new Grid { Margin = new Thickness(0, 2, 0, 4) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    TextBlock nameTxt = new TextBlock
                    {
                        Text = "v" + e.Version + "  —  " + (string.IsNullOrEmpty(e.Title) ? "" : e.Title),
                        FontSize = 12,
                        Foreground = AppTheme.Brush(pal.TextPrimary),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    TextBlock dateTxt = new TextBlock
                    {
                        Text = e.RecordedAt ?? "",
                        FontSize = 11,
                        Foreground = AppTheme.Brush(pal.TextMuted),
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    Grid.SetColumn(dateTxt, 1);
                    row.Children.Add(nameTxt);
                    row.Children.Add(dateTxt);
                    hs.Children.Add(row);
                }
            }
            hCard.Child = hs;
            _contentRoot.Children.Add(hCard);

            // Close button
            Button closeBtn = MakeBtn(T("إغلاق", "Close"), pal.NeutralBtnBg, pal.NeutralBtnFg, pal.NeutralBtnBorder, delegate { Close(); });
            closeBtn.HorizontalAlignment = HorizontalAlignment.Left;
            closeBtn.Padding = new Thickness(24, 8, 24, 8);
            _contentRoot.Children.Add(closeBtn);

            scroller.Content = _contentRoot;
            Content = scroller;
        }

        private void AddRow(Grid grid, int row, string key, string val, string valColor)
        {
            ThemePalette pal = AppTheme.Current;
            TextBlock k = new TextBlock
            {
                Text = key,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 3, 12, 3)
            };
            TextBlock v = new TextBlock
            {
                Text = val,
                FontSize = 12,
                Foreground = AppTheme.Brush(valColor),
                Margin = new Thickness(0, 3, 0, 3),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetRow(k, row); Grid.SetColumn(k, 0);
            Grid.SetRow(v, row); Grid.SetColumn(v, 1);
            grid.Children.Add(k);
            grid.Children.Add(v);
        }

        private static string FormatIsoDate(string iso)
        {
            DateTime dt;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out dt))
            {
                return dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            return iso;
        }

        private void CheckNow()
        {
            ThemePalette pal = AppTheme.Current;
            _statusText = T("جاري البحث عن تحديثات...", "Checking for updates...");
            _statusColor = pal.AccentBlue;
            _checkBtn.IsEnabled = false;
            RebuildUI();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    AppUpdateInfo info = UpdateService.CheckForUpdates(true);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ThemePalette p = AppTheme.Current;
                        _latestInfo = info;
                        if (info.HasUpdate)
                        {
                            _statusText = info.IsMandatory
                                ? T("يتوفر تحديث إلزامي: v", "Mandatory update available: v") + info.Version
                                : T("يتوفر تحديث جديد: v", "Update available: v") + info.Version;
                            _statusColor = info.IsMandatory ? p.AccentOrange : p.AccentGreen;
                        }
                        else
                        {
                            _statusText = T("أنت تستخدم أحدث إصدار!", "You are up to date!");
                            _statusColor = p.AccentGreen;
                        }
                        RebuildUI();
                    }));
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ThemePalette p = AppTheme.Current;
                        _statusText = ex.Message;
                        _statusColor = p.AccentRed;
                        RebuildUI();
                    }));
                }
            });
        }
    }
}
