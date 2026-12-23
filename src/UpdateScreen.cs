using System;
using System.Diagnostics;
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
        private string _statusColor = "#8B949E";

        private TextBox _ownerBox;
        private TextBox _repoBox;
        private CheckBox _autoCheckBox;
        private Button _checkBtn;
        private Button _downloadBtn;
        private StackPanel _contentRoot;

        public UpdateScreen(Window owner)
        {
            Owner = owner;
            Width = 520;
            Height = 640;
            MinWidth = 460;
            MinHeight = 540;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = BrushHex("#121417");
            Foreground = BrushHex("#E6EDF3");
            FontFamily = new FontFamily("Segoe UI");

            RebuildUI();
        }

        private static SolidColorBrush BrushHex(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }

        private string T(string ar, string en)
        {
            return _isEnglish ? en : ar;
        }

        private Button MakeBtn(string text, string bg, string fg, RoutedEventHandler click)
        {
            Button btn = new Button
            {
                Content = text,
                Background = BrushHex(bg),
                Foreground = BrushHex(fg),
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5,
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bf = new FrameworkElementFactory(typeof(Border));
            bf.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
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
            return new Border
            {
                Background = BrushHex("#1B1F24"),
                BorderBrush = BrushHex("#30363D"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private void RebuildUI()
        {
            FlowDirection = _isEnglish ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            Title = T("إدارة التحديثات - " + UpdateConfig.AppName, "Updates Manager - " + UpdateConfig.AppName);

            ScrollViewer scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = BrushHex("#121417")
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
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = T("تحديثات GitHub الآمنة مع التحقق من بصمة SHA-256", "Secure GitHub Releases with SHA-256 verification"),
                FontSize = 11.5,
                Foreground = BrushHex("#8B949E")
            });
            hdr.Children.Add(titleStack);

            Button langBtn = MakeBtn(_isEnglish ? "عربي" : "EN", "#21262D", "#E6EDF3", delegate
            {
                _isEnglish = !_isEnglish;
                RebuildUI();
            });
            langBtn.Padding = new Thickness(12, 6, 12, 6);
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
                ? (UpdateService.IsConfigured() ? T("جاهز للفحص", "Ready to check") : T("يرجى إعداد مستودع GitHub أدناه", "Please configure GitHub repository below"))
                : _statusText;

            AddRow(vGrid, 0, T("الإصدار الحالي:", "Current Version:"), "\u200ev" + UpdateConfig.CurrentVersion + " (build " + UpdateConfig.CurrentVersionCode + ")\u200e", "#E6EDF3", false);
            AddRow(vGrid, 1, T("أحدث إصدار:", "Latest Release:"), _latestInfo != null ? ("\u200e" + latestText + "\u200e") : latestText, "#7EE787", false);
            AddRow(vGrid, 2, T("آخر فحص:", "Last Checked:"), lastChecked, "#8B949E", false);
            AddRow(vGrid, 3, T("الحالة:", "Status:"), curStatus, _statusColor, false);

            vCard.Child = vGrid;
            _contentRoot.Children.Add(vCard);

            // Action Buttons
            Grid actions = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _checkBtn = MakeBtn(T("🔍  فحص التحديثات الآن", "🔍  Check Now"), "#1F6FEB", "#FFFFFF", delegate { CheckNow(); });
            Grid.SetColumn(_checkBtn, 0);
            actions.Children.Add(_checkBtn);

            _downloadBtn = MakeBtn(T("⬇  تحميل التحديث", "⬇  Download Update"), "#238636", "#FFFFFF", delegate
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
                    Foreground = BrushHex("#58A6FF"),
                    Margin = new Thickness(0, 0, 0, 6)
                });
                if (!string.IsNullOrEmpty(_latestInfo.PublishedAt))
                {
                    rs.Children.Add(new TextBlock
                    {
                        Text = T("تاريخ النشر: ", "Published: ") + FormatIsoDate(_latestInfo.PublishedAt) +
                               (_latestInfo.FileSizeBytes > 0 ? "  ·  " + (_isEnglish ? DownloadProgress.FormatBytesEn(_latestInfo.FileSizeBytes) : DownloadProgress.FormatBytesAr(_latestInfo.FileSizeBytes)) : ""),
                        FontSize = 11.5,
                        Foreground = BrushHex("#8B949E"),
                        Margin = new Thickness(0, 0, 0, 6)
                    });
                }
                if (!string.IsNullOrWhiteSpace(_latestInfo.Description))
                {
                    rs.Children.Add(new TextBlock
                    {
                        Text = _latestInfo.Description,
                        FontSize = 12,
                        Foreground = BrushHex("#C9D1D9"),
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
                        Foreground = BrushHex("#C9D1D9"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 2)
                    });
                }
                rCard.Child = rs;
                _contentRoot.Children.Add(rCard);
            }

            // GitHub Repository Configuration & Auto-check Card
            Border cfgCard = MakeCard();
            StackPanel cs = new StackPanel();
            cs.Children.Add(new TextBlock
            {
                Text = T("إعدادات مستودع GitHub", "GitHub Repository Settings"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushHex("#58A6FF"),
                Margin = new Thickness(0, 0, 0, 8)
            });

            Grid repoGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            repoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            repoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            repoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            repoGrid.RowDefinitions.Add(new RowDefinition());
            repoGrid.RowDefinitions.Add(new RowDefinition());

            TextBlock ownerLbl = new TextBlock { Text = T("المالك (Owner):", "Owner:"), FontSize = 11.5, Foreground = BrushHex("#8B949E"), Margin = new Thickness(0, 0, 0, 3) };
            TextBlock repoLbl = new TextBlock { Text = T("المستودع (Repository):", "Repository:"), FontSize = 11.5, Foreground = BrushHex("#8B949E"), Margin = new Thickness(0, 0, 0, 3) };
            Grid.SetRow(ownerLbl, 0); Grid.SetColumn(ownerLbl, 0);
            Grid.SetRow(repoLbl, 0); Grid.SetColumn(repoLbl, 2);

            _ownerBox = MakeTextBox(st.GithubOwner);
            _repoBox = MakeTextBox(st.Repository);
            Grid.SetRow(_ownerBox, 1); Grid.SetColumn(_ownerBox, 0);
            Grid.SetRow(_repoBox, 1); Grid.SetColumn(_repoBox, 2);

            repoGrid.Children.Add(ownerLbl);
            repoGrid.Children.Add(repoLbl);
            repoGrid.Children.Add(_ownerBox);
            repoGrid.Children.Add(_repoBox);
            cs.Children.Add(repoGrid);

            Grid cfgBtns = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            cfgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cfgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            cfgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button saveRepoBtn = MakeBtn(T("حفظ المستودع", "Save Repository"), "#238636", "#FFFFFF", delegate
            {
                string o = _ownerBox.Text.Trim();
                string r = _repoBox.Text.Trim();
                if (!UpdateConfig.IsValidRepo(o, r))
                {
                    MessageBox.Show(this, T("يرجى إدخال اسم المالك والمستودع بشكل صحيح (بدون مسافات أو /).", "Please enter a valid GitHub owner and repository name."), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                UpdateService.SaveRepository(o, r);
                _statusText = T("تم حفظ المستودع بنجاح: ", "Repository saved: ") + o + "/" + r;
                _statusColor = "#7EE787";
                RebuildUI();
            });
            Grid.SetColumn(saveRepoBtn, 0);
            cfgBtns.Children.Add(saveRepoBtn);

            Button openRepoBtn = MakeBtn(T("فتح صفحة الإصدارات", "Open Releases Page"), "#30363D", "#E6EDF3", delegate
            {
                string o = _ownerBox.Text.Trim();
                string r = _repoBox.Text.Trim();
                if (!UpdateConfig.IsValidRepo(o, r)) return;
                try
                {
                    Process.Start(new ProcessStartInfo(UpdateConfig.GetReleasesUrl(o, r)) { UseShellExecute = true });
                }
                catch { }
            });
            Grid.SetColumn(openRepoBtn, 2);
            cfgBtns.Children.Add(openRepoBtn);
            cs.Children.Add(cfgBtns);

            _autoCheckBox = new CheckBox
            {
                Content = T("فحص التحديثات تلقائياً عند فتح التطبيق", "Check for updates automatically on startup"),
                IsChecked = st.AutoCheckEnabled,
                Foreground = BrushHex("#C9D1D9"),
                FontSize = 12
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
                Foreground = BrushHex("#58A6FF"),
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (st.ReleaseHistory == null || st.ReleaseHistory.Count == 0)
            {
                hs.Children.Add(new TextBlock
                {
                    Text = T("لا يوجد سجل بعد.", "No history recorded yet."),
                    FontSize = 12,
                    Foreground = BrushHex("#8B949E")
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
                        Foreground = BrushHex("#E6EDF3")
                    };
                    TextBlock dateTxt = new TextBlock
                    {
                        Text = e.RecordedAt ?? "",
                        FontSize = 11,
                        Foreground = BrushHex("#8B949E")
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
            Button closeBtn = MakeBtn(T("إغلاق", "Close"), "#30363D", "#FFFFFF", delegate { Close(); });
            closeBtn.HorizontalAlignment = HorizontalAlignment.Left;
            closeBtn.Padding = new Thickness(24, 8, 24, 8);
            _contentRoot.Children.Add(closeBtn);

            scroller.Content = _contentRoot;
            Content = scroller;
        }

        private TextBox MakeTextBox(string val)
        {
            return new TextBox
            {
                Text = val ?? "",
                Background = BrushHex("#0D1117"),
                Foreground = BrushHex("#E6EDF3"),
                BorderBrush = BrushHex("#30363D"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12.5,
                FlowDirection = FlowDirection.LeftToRight
            };
        }

        private void AddRow(Grid grid, int row, string key, string val, string valColor, bool ltrVal)
        {
            TextBlock k = new TextBlock
            {
                Text = key,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushHex("#8B949E"),
                Margin = new Thickness(0, 3, 12, 3)
            };
            TextBlock v = new TextBlock
            {
                Text = val,
                FontSize = 12,
                Foreground = BrushHex(valColor),
                Margin = new Thickness(0, 3, 0, 3),
                TextWrapping = TextWrapping.Wrap
            };
            if (ltrVal)
            {
                v.FlowDirection = FlowDirection.LeftToRight;
                v.HorizontalAlignment = _isEnglish ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                v.TextAlignment = _isEnglish ? TextAlignment.Left : TextAlignment.Right;
            }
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
            _statusText = T("جاري الفحص من GitHub...", "Checking GitHub Releases...");
            _statusColor = "#58A6FF";
            _checkBtn.IsEnabled = false;
            RebuildUI();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    AppUpdateInfo info = UpdateService.CheckForUpdates(true);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _latestInfo = info;
                        if (info.HasUpdate)
                        {
                            _statusText = info.IsMandatory
                                ? T("يتوفر تحديث إلزامي: v", "Mandatory update available: v") + info.Version
                                : T("يتوفر تحديث جديد: v", "Update available: v") + info.Version;
                            _statusColor = info.IsMandatory ? "#F0883E" : "#7EE787";
                        }
                        else
                        {
                            _statusText = T("أنت تستخدم أحدث إصدار!", "You are up to date!");
                            _statusColor = "#7EE787";
                        }
                        RebuildUI();
                    }));
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _statusText = ex.Message;
                        _statusColor = "#F85149";
                        RebuildUI();
                    }));
                }
            });
        }
    }
}
