using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AndroidOsX.Updater;

namespace AndroidOsX
{
    public partial class EmulatorControlWindow
    {
        private ComboBox _dispPresetCombo;
        private StackPanel _customDispPanel;
        private TextBox _customDispWBox;
        private TextBox _customDispHBox;
        private TextBox _customDispDpiBox;
        private StackPanel _secondaryListHost;
        private WrapPanel _arrangementPreviewHost;

        private void RenderActiveSection()
        {
            if (_sectionHost == null) return;
            _logBox = null;

            switch (_activeSectionIndex)
            {
                case 0: _sectionHost.Content = BuildDisplaysSection(); break;
                case 1: _sectionHost.Content = BuildCellularSection(); break;
                case 2: _sectionHost.Content = BuildBatterySection(); break;
                case 3: _sectionHost.Content = BuildLocationSection(); break;
                case 4: _sectionHost.Content = BuildPhoneSection(); break;
                case 5: _sectionHost.Content = BuildDirectionalPadSection(); break;
                case 6: _sectionHost.Content = BuildMicrophoneSection(); break;
                case 7: _sectionHost.Content = BuildFingerprintSection(); break;
                case 8: _sectionHost.Content = BuildSensorsSection(); break;
                case 9: _sectionHost.Content = BuildBugReportLogsSection(); break;
                case 10: _sectionHost.Content = BuildSnapshotsSection(); break;
                case 11: _sectionHost.Content = BuildRecordPlaybackSection(); break;
                case SectionApps: _sectionHost.Content = BuildAppsManagerSection(); break;
                case SectionSettings: _sectionHost.Content = BuildSettingsSection(); break;
                case SectionHelp: _sectionHost.Content = BuildHelpSection(); break;
                case SectionNotifications: _sectionHost.Content = BuildNotificationsSection(); break;
                default: _sectionHost.Content = BuildDisplaysSection(); break;
            }
        }

        // ===== SHARED UI HELPERS =====
        private static TextBlock SectionTitle(string title, string subtitle, ThemePalette pal)
        {
            return new TextBlock
            {
                Text = title,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                Margin = new Thickness(0, 0, 0, string.IsNullOrEmpty(subtitle) ? 14 : 4)
            };
        }

        private static StackPanel SectionHeader(string title, string subtitle, ThemePalette pal)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.Bold, Foreground = AppTheme.Brush(pal.TextPrimary) });
            if (!string.IsNullOrEmpty(subtitle))
            {
                sp.Children.Add(new TextBlock { Text = subtitle, FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 3, 0, 0) });
            }
            return sp;
        }

        private static Border PanelCard(ThemePalette pal)
        {
            return new Border
            {
                Background = AppTheme.Brush(pal.CardBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 12)
            };
        }

        private static TextBlock FieldLabel(string text, ThemePalette pal)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 5)
            };
        }

        private static TextBox InputBox(string text, ThemePalette pal, bool ltr)
        {
            return new TextBox
            {
                Text = text ?? "",
                Height = 34,
                FontSize = 12.5,
                Padding = new Thickness(10, 5, 10, 5),
                VerticalContentAlignment = VerticalAlignment.Center,
                FlowDirection = ltr ? FlowDirection.LeftToRight : FlowDirection.RightToLeft,
                Background = AppTheme.Brush(pal.InputBg),
                Foreground = AppTheme.Brush(pal.TextPrimary),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1)
            };
        }

        private static ComboBox DarkLightCombo(FlowDirection dir, ThemePalette pal)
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

        private static int ParseIntOr(string text, int fallback)
        {
            int n;
            return int.TryParse((text ?? "").Trim(), out n) ? n : fallback;
        }

        // ===== 0. DISPLAYS (Exact Arabic match to Extended Controls Displays + Arrangement) =====
        private UIElement BuildDisplaysSection()
        {
            ThemePalette pal = AppTheme.Current;
            UpdateSettingsState st = UpdateService.State;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid cols = new Grid();
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            // PRIMARY DISPLAY COLUMN
            StackPanel leftCol = new StackPanel();
            leftCol.Children.Add(new TextBlock
            {
                Text = "الشاشة الأساسية",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                Margin = new Thickness(0, 0, 0, 12)
            });
            leftCol.Children.Add(new TextBlock
            {
                Text = "الشاشة الافتراضية",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 6)
            });

            _dispPresetCombo = DarkLightCombo(FlowDirection.LeftToRight, pal);
            _dispPresetCombo.Items.Add("1920x1080 (1920x1080)");
            _dispPresetCombo.Items.Add("1080x2400 (1080x2400)");
            _dispPresetCombo.Items.Add("720x1600 (720x1600)");
            _dispPresetCombo.Items.Add("1600x2560 (1600x2560)");
            _dispPresetCombo.Items.Add("دقة مخصصة");
            int dIdx = Array.IndexOf(DispKeys, st.EmulatorDisplayPreset);
            _dispPresetCombo.SelectedIndex = dIdx >= 0 ? dIdx : 0;
            _dispPresetCombo.Margin = new Thickness(0, 0, 0, 14);
            leftCol.Children.Add(_dispPresetCombo);

            _customDispPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 12),
                Visibility = (_dispPresetCombo.SelectedIndex == 4) ? Visibility.Visible : Visibility.Collapsed
            };
            _customDispPanel.Children.Add(new TextBlock { Text = "عرض:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
            _customDispWBox = MakeSmallNumBox(st.CustomDispWidth.ToString(), pal);
            _customDispPanel.Children.Add(_customDispWBox);
            _customDispPanel.Children.Add(new TextBlock { Text = "×", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 5, 0) });
            _customDispHBox = MakeSmallNumBox(st.CustomDispHeight.ToString(), pal);
            _customDispPanel.Children.Add(_customDispHBox);
            _customDispPanel.Children.Add(new TextBlock { Text = "DPI:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) });
            _customDispDpiBox = MakeSmallNumBox(st.CustomDispDpi.ToString(), pal);
            _customDispPanel.Children.Add(_customDispDpiBox);
            leftCol.Children.Add(_customDispPanel);

            Button addSecBtn = AppEnv.MakeStyledButton("⊞  إضافة شاشة ثانوية (بحد أقصى 3)", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(12, 10, 12, 10), pal.CardBorder, 40);
            addSecBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            addSecBtn.Margin = new Thickness(0, 0, 0, 14);
            addSecBtn.Click += delegate
            {
                if (_secondaryDisplays.Count >= 3)
                {
                    MessageBox.Show(this, "الحد الأقصى للشاشات الثانوية هو 3 شاشات.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                int nextId = 1;
                while (_secondaryDisplays.Exists(delegate(SecondaryDisplayConfig c) { return c.Id == nextId; })) nextId++;
                _secondaryDisplays.Add(new SecondaryDisplayConfig { Id = nextId, Width = 1080, Height = 1920, Dpi = 320 });
                RefreshSecondaryDisplaysUi();
            };
            leftCol.Children.Add(addSecBtn);

            _secondaryListHost = new StackPanel();
            leftCol.Children.Add(_secondaryListHost);

            Grid.SetColumn(leftCol, 0);
            cols.Children.Add(leftCol);

            // ARRANGEMENT PREVIEW COLUMN (Exact match to screenshot Arrangement box)
            Grid rightCol = new Grid();
            rightCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            rightCol.Children.Add(new TextBlock
            {
                Text = "الترتيب",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                Margin = new Thickness(0, 0, 0, 12)
            });

            Border arrBox = new Border
            {
                Background = AppTheme.Brush(pal.ArrangementBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(16),
                MinHeight = 380
            };
            Grid arrGrid = new Grid();
            arrGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            arrGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _arrangementPreviewHost = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_arrangementPreviewHost, 0);
            arrGrid.Children.Add(_arrangementPreviewHost);

            TextBlock simNote = new TextBlock
            {
                Text = "هذه مجرد محاكاة. يجب تطبيق التغييرات لمشاهدة الشاشات الجديدة على نافذة المحاكي.",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(10, 14, 10, 2)
            };
            Grid.SetRow(simNote, 1);
            arrGrid.Children.Add(simNote);

            arrBox.Child = arrGrid;
            Grid.SetRow(arrBox, 1);
            rightCol.Children.Add(arrBox);

            Grid.SetColumn(rightCol, 2);
            cols.Children.Add(rightCol);

            Grid.SetRow(cols, 0);
            root.Children.Add(cols);

            // Bottom corner Apply Changes button (matches bottom outer corner in screenshot)
            StackPanel applyRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            Button applyBtn = AppEnv.MakeStyledButton("تطبيق التغييرات", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(20, 8, 20, 8), pal.CardBorder, 36);
            applyBtn.Click += delegate
            {
                SaveDisplaysFromUi();
                ApplyAllDisplayChanges();
            };
            applyRow.Children.Add(applyBtn);

            Grid.SetRow(applyRow, 1);
            root.Children.Add(applyRow);

            _dispPresetCombo.SelectionChanged += delegate
            {
                _customDispPanel.Visibility = (_dispPresetCombo.SelectedIndex == 4) ? Visibility.Visible : Visibility.Collapsed;
                SaveDisplaysFromUi();
                RefreshArrangementPreview();
            };

            RefreshSecondaryDisplaysUi();
            return root;
        }

        private static TextBox MakeSmallNumBox(string text, ThemePalette pal)
        {
            return new TextBox
            {
                Text = text,
                Width = 64,
                Height = 30,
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

        private void RefreshSecondaryDisplaysUi()
        {
            if (_secondaryListHost == null) return;
            ThemePalette pal = AppTheme.Current;
            _secondaryListHost.Children.Clear();

            _secondaryListHost.Children.Add(new TextBlock
            {
                Text = "الشاشات الثانوية (" + _secondaryDisplays.Count + ")",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextMuted),
                Margin = new Thickness(0, 0, 0, 8)
            });

            foreach (SecondaryDisplayConfig sec in _secondaryDisplays)
            {
                SecondaryDisplayConfig item = sec;
                Grid row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock lbl = new TextBlock { Text = "شاشة " + item.Id + ":", FontSize = 12, Foreground = AppTheme.Brush(pal.TextPrimary), VerticalAlignment = VerticalAlignment.Center };
                TextBox wBox = MakeSmallNumBox(item.Width.ToString(), pal);
                TextBox hBox = MakeSmallNumBox(item.Height.ToString(), pal);
                wBox.TextChanged += delegate { item.Width = Math.Max(320, ParseIntOr(wBox.Text, item.Width)); RefreshArrangementPreview(); };
                hBox.TextChanged += delegate { item.Height = Math.Max(320, ParseIntOr(hBox.Text, item.Height)); RefreshArrangementPreview(); };

                Button delBtn = AppEnv.MakeStyledButton("حذف", "#DA3633", "#FFFFFF", 11, new Thickness(10, 4, 10, 4), null, 28);
                delBtn.Click += delegate
                {
                    _secondaryDisplays.Remove(item);
                    if (AppEnv.IsEmulatorRunning()) RunBg("DisplayDel", delegate { return AppEnv.RunEmu("multidisplay del " + item.Id, 8000); });
                    RefreshSecondaryDisplaysUi();
                };

                Grid.SetColumn(lbl, 0);
                Grid.SetColumn(wBox, 2);
                Grid.SetColumn(hBox, 4);
                Grid.SetColumn(delBtn, 6);
                row.Children.Add(lbl);
                row.Children.Add(wBox);
                row.Children.Add(hBox);
                row.Children.Add(delBtn);
                _secondaryListHost.Children.Add(row);
            }

            RefreshArrangementPreview();
        }

        private void RefreshArrangementPreview()
        {
            if (_arrangementPreviewHost == null) return;
            ThemePalette pal = AppTheme.Current;
            _arrangementPreviewHost.Children.Clear();

            UpdateSettingsState st = UpdateService.State;
            int pw, ph, pdpi;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out pw, out ph, out pdpi);

            _arrangementPreviewHost.Children.Add(MakeDisplayPreviewTile("الافتراضية", pw, ph, pal));
            foreach (SecondaryDisplayConfig sec in _secondaryDisplays)
            {
                _arrangementPreviewHost.Children.Add(MakeDisplayPreviewTile("ثانوية " + sec.Id, sec.Width, sec.Height, pal));
            }
        }

        private static Border MakeDisplayPreviewTile(string label, int w, int h, ThemePalette pal)
        {
            double maxH = 260;
            double maxW = 190;
            double ratio = (h > 0) ? ((double)w / (double)h) : 0.45;
            double boxH = maxH;
            double boxW = boxH * ratio;
            if (boxW > maxW) { boxW = maxW; boxH = boxW / ratio; }
            if (boxW < 78) boxW = 78;
            if (boxH < 90) boxH = 90;

            Border tile = new Border
            {
                Width = boxW,
                Height = boxH,
                Background = AppTheme.Brush(pal.PreviewScreenBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8),
                Margin = new Thickness(8)
            };
            Grid g = new Grid();
            g.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            });
            g.Children.Add(new TextBlock
            {
                Text = w + "×" + h,
                FlowDirection = FlowDirection.LeftToRight,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            tile.Child = g;
            return tile;
        }

        private void SaveDisplaysFromUi()
        {
            if (_dispPresetCombo == null) return;
            string dKey = (_dispPresetCombo.SelectedIndex >= 0 && _dispPresetCombo.SelectedIndex < DispKeys.Length) ? DispKeys[_dispPresetCombo.SelectedIndex] : "desktop";
            int dw = ParseIntOr(_customDispWBox != null ? _customDispWBox.Text : "", UpdateService.State.CustomDispWidth);
            int dh = ParseIntOr(_customDispHBox != null ? _customDispHBox.Text : "", UpdateService.State.CustomDispHeight);
            int dd = ParseIntOr(_customDispDpiBox != null ? _customDispDpiBox.Text : "", UpdateService.State.CustomDispDpi);
            UpdateService.SaveEmulatorSettings(UpdateService.State.EmulatorSizePreset, UpdateService.State.EmulatorScalePercent, UpdateService.State.CustomEmuWidth, UpdateService.State.CustomEmuHeight, dKey, dw, dh, dd, UpdateService.State.AutoApplySizeOnStart);
        }

        private bool ApplySelectedWindowSize(bool logIfNotRunning)
        {
            UpdateSettingsState st = UpdateService.State;
            int gw, gh, gdpi, aw, ah;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out gw, out gh, out gdpi);
            bool ok = AppEnv.ApplyEmulatorWindowSize(st.EmulatorSizePreset, st.EmulatorScalePercent, st.CustomEmuWidth, st.CustomEmuHeight, gw, gh, out aw, out ah);
            if (ok) Log("Window size (" + st.EmulatorSizePreset + "): " + aw + "x" + ah);
            else if (logIfNotRunning) Log("المحاكي متوقف. سيُطبق الحجم المختار تلقائياً عند التشغيل.");
            return ok;
        }

        private void ApplyAllDisplayChanges()
        {
            string avd = (_cachedAvds.Count > 0) ? _cachedAvds[Math.Min(_savedAvdIndex, _cachedAvds.Count - 1)] : "";
            UpdateSettingsState st = UpdateService.State;
            int w, h, dpi;
            AppEnv.ResolveDisplaySpec(st.EmulatorDisplayPreset, st.CustomDispWidth, st.CustomDispHeight, st.CustomDispDpi, out w, out h, out dpi);
            if (AppEnv.UpdateAvdConfigResolution(avd, w, h, dpi))
            {
                Log("Saved AVD config resolution -> " + w + "x" + h + " @ " + dpi + "dpi");
            }

            if (!AppEnv.IsEmulatorRunning())
            {
                Log("تم حفظ إعدادات الشاشة والحجم وستُطبق تلقائياً عند تشغيل المحاكي.");
                return;
            }

            bool isDefault = string.Equals(st.EmulatorDisplayPreset, "default", StringComparison.OrdinalIgnoreCase);
            List<SecondaryDisplayConfig> secs = new List<SecondaryDisplayConfig>(_secondaryDisplays);
            RunBg("DisplayApply", delegate
            {
                string o1 = isDefault ? AppEnv.RunAdb("shell wm size reset", 10000) : AppEnv.RunAdb("shell wm size " + w + "x" + h, 10000);
                string o2 = isDefault ? AppEnv.RunAdb("shell wm density reset", 10000) : AppEnv.RunAdb("shell wm density " + dpi, 10000);
                foreach (SecondaryDisplayConfig s in secs)
                {
                    AppEnv.RunEmu("multidisplay add " + s.Id + " " + s.Width + " " + s.Height + " " + s.Dpi + " 0", 8000);
                }
                Dispatcher.BeginInvoke(new Action(delegate { ApplySelectedWindowSize(false); }));
                return o1 + " / " + o2 + (secs.Count > 0 ? (" (+" + secs.Count + " secondary)") : "");
            });
        }

        // ===== 1. CELLULAR & WIFI =====
        private UIElement BuildCellularSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الشبكة الخلوية", "التحكم في سرعة الشبكة وقوة الإشارة وحالة التجوال والبيانات", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition());
            g.RowDefinitions.Add(new RowDefinition());

            ComboBox netSpeed = DarkLightCombo(FlowDirection.LeftToRight, pal);
            foreach (string s in new string[] { "full", "lte", "hsdpa", "umts", "edge", "gprs", "gsm" }) netSpeed.Items.Add(s);
            netSpeed.SelectedIndex = 0;

            ComboBox sigCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            sigCombo.Items.Add("ممتازة (4)"); sigCombo.Items.Add("جيدة (3)"); sigCombo.Items.Add("متوسطة (2)"); sigCombo.Items.Add("ضعيفة (1)"); sigCombo.Items.Add("لا توجد إشارة (0)");
            sigCombo.SelectedIndex = 0;

            ComboBox dataState = DarkLightCombo(FlowDirection.RightToLeft, pal);
            dataState.Items.Add("متصل (home)"); dataState.Items.Add("تجوال (roaming)"); dataState.Items.Add("بحث (searching)"); dataState.Items.Add("مرفوض (denied)"); dataState.Items.Add("مفصول (off)");
            dataState.SelectedIndex = 0;

            ComboBox delayCombo = DarkLightCombo(FlowDirection.LeftToRight, pal);
            foreach (string d in new string[] { "none", "lte", "umts", "edge", "gprs" }) delayCombo.Items.Add(d);
            delayCombo.SelectedIndex = 0;

            StackPanel c00 = new StackPanel { Margin = new Thickness(0, 0, 0, 10) }; c00.Children.Add(FieldLabel("نوع الشبكة (Network type)", pal)); c00.Children.Add(netSpeed);
            StackPanel c01 = new StackPanel { Margin = new Thickness(0, 0, 0, 10) }; c01.Children.Add(FieldLabel("قوة الإشارة (Signal strength)", pal)); c01.Children.Add(sigCombo);
            StackPanel c10 = new StackPanel(); c10.Children.Add(FieldLabel("حالة البيانات (Data status)", pal)); c10.Children.Add(dataState);
            StackPanel c11 = new StackPanel(); c11.Children.Add(FieldLabel("زمن الاستجابة (Delay)", pal)); c11.Children.Add(delayCombo);

            Grid.SetRow(c00, 0); Grid.SetColumn(c00, 0);
            Grid.SetRow(c01, 0); Grid.SetColumn(c01, 2);
            Grid.SetRow(c10, 1); Grid.SetColumn(c10, 0);
            Grid.SetRow(c11, 1); Grid.SetColumn(c11, 2);
            g.Children.Add(c00); g.Children.Add(c01); g.Children.Add(c10); g.Children.Add(c11);
            inner.Children.Add(g);

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };
            Button applyNetBtn = AppEnv.MakeStyledButton("تطبيق إعدادات الشبكة", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 36);
            applyNetBtn.Margin = new Thickness(0, 4, 8, 4);
            applyNetBtn.Click += delegate
            {
                string spd = netSpeed.SelectedItem.ToString();
                string dly = delayCombo.SelectedItem.ToString();
                int sig = 4 - sigCombo.SelectedIndex;
                string[] states = { "home", "roaming", "searching", "denied", "off" };
                string stVal = states[dataState.SelectedIndex];
                RunBg("Cellular", delegate
                {
                    string r1 = AppEnv.RunEmu("network speed " + spd, 8000);
                    string r2 = AppEnv.RunEmu("network delay " + dly, 8000);
                    string r3 = AppEnv.RunEmu("gsm signal-profile " + sig, 8000);
                    string r4 = AppEnv.RunEmu("gsm data " + stVal, 8000);
                    return spd + "/" + dly + " sig=" + sig + " data=" + stVal + " (" + r1 + ")";
                });
            };
            btns.Children.Add(applyNetBtn);

            Button wifiOn = AppEnv.MakeStyledButton("تشغيل Wi-Fi", "#238636", "#FFFFFF", 12, new Thickness(12, 8, 12, 8), null, 36);
            wifiOn.Margin = new Thickness(0, 4, 8, 4);
            wifiOn.Click += delegate { RunBg("WiFi", delegate { return AppEnv.RunAdb("shell svc wifi enable", 8000); }); };
            btns.Children.Add(wifiOn);

            Button wifiOff = AppEnv.MakeStyledButton("إيقاف Wi-Fi", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 8, 12, 8), pal.NeutralBtnBorder, 36);
            wifiOff.Margin = new Thickness(0, 4, 8, 4);
            wifiOff.Click += delegate { RunBg("WiFi", delegate { return AppEnv.RunAdb("shell svc wifi disable", 8000); }); };
            btns.Children.Add(wifiOff);

            Button netStatusBtn = AppEnv.MakeStyledButton("فحص الحالة", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 8, 12, 8), pal.NeutralBtnBorder, 36);
            netStatusBtn.Margin = new Thickness(0, 4, 0, 4);
            netStatusBtn.Click += delegate { RunBg("NetStatus", delegate { return AppEnv.RunEmu("network status", 8000); }); };
            btns.Children.Add(netStatusBtn);

            inner.Children.Add(btns);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 2. BATTERY & POWER =====
        private UIElement BuildBatterySection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("البطارية", "التحكم في نسبة الشحن وحالة الشاحن وصحة البطارية", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            inner.Children.Add(FieldLabel("نسبة شحن البطارية (Charge level)", pal));
            Grid slRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Slider batSlider = new Slider { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 1, IsSnapToTickEnabled = true, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
            TextBlock batPct = new TextBlock { Text = "\u200e100%\u200e", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = AppTheme.Brush(pal.AccentGreen), MinWidth = 44, VerticalAlignment = VerticalAlignment.Center };
            batSlider.ValueChanged += delegate { batPct.Text = "\u200e" + ((int)Math.Round(batSlider.Value)) + "%\u200e"; };
            Grid.SetColumn(batSlider, 0); Grid.SetColumn(batPct, 2);
            slRow.Children.Add(batSlider); slRow.Children.Add(batPct);
            inner.Children.Add(slRow);

            Grid combos = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            combos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            combos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            combos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            combos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            combos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            ComboBox acCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            acCombo.Items.Add("الشاحن متصل (on)"); acCombo.Items.Add("غير متصل (off)"); acCombo.SelectedIndex = 0;

            ComboBox stCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            stCombo.Items.Add("يشحن (charging)"); stCombo.Items.Add("تفريغ (discharging)"); stCombo.Items.Add("لا يشحن (not-charging)"); stCombo.Items.Add("ممتلئ (full)"); stCombo.SelectedIndex = 0;

            ComboBox hlCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            hlCombo.Items.Add("جيدة (good)"); hlCombo.Items.Add("حرارة زائدة (overheat)"); hlCombo.Items.Add("تالف (dead)"); hlCombo.Items.Add("جهد زائد (overvoltage)"); hlCombo.SelectedIndex = 0;

            StackPanel p0 = new StackPanel(); p0.Children.Add(FieldLabel("اتصال الشاحن", pal)); p0.Children.Add(acCombo);
            StackPanel p1 = new StackPanel(); p1.Children.Add(FieldLabel("حالة البطارية", pal)); p1.Children.Add(stCombo);
            StackPanel p2 = new StackPanel(); p2.Children.Add(FieldLabel("صحة البطارية", pal)); p2.Children.Add(hlCombo);
            Grid.SetColumn(p0, 0); Grid.SetColumn(p1, 2); Grid.SetColumn(p2, 4);
            combos.Children.Add(p0); combos.Children.Add(p1); combos.Children.Add(p2);
            inner.Children.Add(combos);

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };
            Button applyBat = AppEnv.MakeStyledButton("تطبيق إعدادات البطارية", "#238636", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 36);
            applyBat.Margin = new Thickness(0, 4, 8, 4);
            applyBat.Click += delegate
            {
                int cap = (int)Math.Round(batSlider.Value);
                string ac = (acCombo.SelectedIndex == 0) ? "on" : "off";
                string[] sts = { "charging", "discharging", "not-charging", "full" };
                string[] hls = { "good", "overheat", "dead", "overvoltage" };
                string stVal = sts[stCombo.SelectedIndex];
                string hlVal = hls[hlCombo.SelectedIndex];
                RunBg("Battery", delegate
                {
                    AppEnv.RunEmu("power ac " + ac, 8000);
                    AppEnv.RunEmu("power status " + stVal, 8000);
                    AppEnv.RunEmu("power health " + hlVal, 8000);
                    string r = AppEnv.RunEmu("power capacity " + cap, 8000);
                    return "cap=" + cap + "% ac=" + ac + " status=" + stVal + " (" + r + ")";
                });
            };
            btns.Children.Add(applyBat);

            Button readBat = AppEnv.MakeStyledButton("قراءة الحالة الحالية", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 36);
            readBat.Margin = new Thickness(0, 4, 0, 4);
            readBat.Click += delegate { RunBg("Battery", delegate { return AppEnv.RunEmu("power display", 8000); }); };
            btns.Children.Add(readBat);

            inner.Children.Add(btns);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 3. LOCATION (GPS) =====
        private UIElement BuildLocationSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الموقع الجغرافي", "إرسال إحداثيات الموقع مباشرة إلى المحاكي", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            Grid coords = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            coords.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            coords.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            coords.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBox latBox = InputBox("15.5007", pal, true);
            TextBox lonBox = InputBox("32.5599", pal, true);

            StackPanel c0 = new StackPanel(); c0.Children.Add(FieldLabel("خط العرض (Latitude)", pal)); c0.Children.Add(latBox);
            StackPanel c1 = new StackPanel(); c1.Children.Add(FieldLabel("خط الطول (Longitude)", pal)); c1.Children.Add(lonBox);
            Grid.SetColumn(c0, 0); Grid.SetColumn(c1, 2);
            coords.Children.Add(c0); coords.Children.Add(c1);
            inner.Children.Add(coords);

            inner.Children.Add(FieldLabel("مواقع سريعة:", pal));
            WrapPanel presets = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            string[][] cities = new string[][]
            {
                new string[] { "الخرطوم", "15.5007", "32.5599" },
                new string[] { "الرياض", "24.7136", "46.6753" },
                new string[] { "القاهرة", "30.0444", "31.2357" },
                new string[] { "دبي", "25.2048", "55.2708" },
                new string[] { "مكة المكرمة", "21.3891", "39.8579" }
            };
            foreach (string[] c in cities)
            {
                string[] city = c;
                Button b = AppEnv.MakeStyledButton(city[0], pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 6, 12, 6), pal.NeutralBtnBorder, 32);
                b.Margin = new Thickness(0, 2, 6, 2);
                b.Click += delegate { latBox.Text = city[1]; lonBox.Text = city[2]; };
                presets.Children.Add(b);
            }
            inner.Children.Add(presets);

            Button sendGeo = AppEnv.MakeStyledButton("📍  إرسال الموقع للمحاكي", "#238636", "#FFFFFF", 13, new Thickness(18, 8, 18, 8), null, 38);
            sendGeo.HorizontalAlignment = HorizontalAlignment.Left;
            sendGeo.Click += delegate
            {
                string lat = latBox.Text.Trim();
                string lon = lonBox.Text.Trim();
                // adb emu geo fix takes <longitude> <latitude>
                RunBg("GPS", delegate { return AppEnv.RunEmu("geo fix " + lon + " " + lat, 8000); });
            };
            inner.Children.Add(sendGeo);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 4. PHONE & SMS =====
        private UIElement BuildPhoneSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الهاتف", "محاكاة المكالمات الواردة وإرسال الرسائل النصية إلى المحاكي", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            inner.Children.Add(FieldLabel("رقم الهاتف (From)", pal));
            TextBox numBox = InputBox("+249900000001", pal, true);
            numBox.Margin = new Thickness(0, 0, 0, 10);
            inner.Children.Add(numBox);

            WrapPanel callBtns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            Button callBtn = AppEnv.MakeStyledButton("📞  مكالمة واردة", "#238636", "#FFFFFF", 12, new Thickness(14, 7, 14, 7), null, 36);
            callBtn.Margin = new Thickness(0, 2, 6, 2);
            callBtn.Click += delegate { string n = numBox.Text.Trim(); RunBg("Call", delegate { return AppEnv.RunEmu("gsm call " + n, 8000); }); };

            Button ansBtn = AppEnv.MakeStyledButton("رد", "#1F6FEB", "#FFFFFF", 12, new Thickness(14, 7, 14, 7), null, 36);
            ansBtn.Margin = new Thickness(0, 2, 6, 2);
            ansBtn.Click += delegate { string n = numBox.Text.Trim(); RunBg("Accept", delegate { return AppEnv.RunEmu("gsm accept " + n, 8000); }); };

            Button holdBtn = AppEnv.MakeStyledButton("تعليق", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 7, 14, 7), pal.NeutralBtnBorder, 36);
            holdBtn.Margin = new Thickness(0, 2, 6, 2);
            holdBtn.Click += delegate { string n = numBox.Text.Trim(); RunBg("Hold", delegate { return AppEnv.RunEmu("gsm hold " + n, 8000); }); };

            Button endBtn = AppEnv.MakeStyledButton("إنهاء المكالمة", "#DA3633", "#FFFFFF", 12, new Thickness(14, 7, 14, 7), null, 36);
            endBtn.Margin = new Thickness(0, 2, 0, 2);
            endBtn.Click += delegate { string n = numBox.Text.Trim(); RunBg("EndCall", delegate { return AppEnv.RunEmu("gsm cancel " + n, 8000); }); };

            callBtns.Children.Add(callBtn); callBtns.Children.Add(ansBtn); callBtns.Children.Add(holdBtn); callBtns.Children.Add(endBtn);
            inner.Children.Add(callBtns);

            inner.Children.Add(FieldLabel("نص رسالة SMS", pal));
            TextBox smsBox = new TextBox
            {
                Text = "مرحباً من لوحة تحكم androidos_x",
                Height = 72,
                FontSize = 12.5,
                Padding = new Thickness(10, 8, 10, 8),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Background = AppTheme.Brush(pal.InputBg),
                Foreground = AppTheme.Brush(pal.TextPrimary),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 10)
            };
            inner.Children.Add(smsBox);

            Button sendSms = AppEnv.MakeStyledButton("✉  إرسال SMS للمحاكي", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(16, 8, 16, 8), null, 38);
            sendSms.HorizontalAlignment = HorizontalAlignment.Left;
            sendSms.Click += delegate
            {
                string n = numBox.Text.Trim();
                string m = smsBox.Text.Replace("\"", "'");
                RunBg("SMS", delegate { return AppEnv.RunEmu("sms send " + n + " \"" + m + "\"", 8000); });
            };
            inner.Children.Add(sendSms);

            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 5. DIRECTIONAL PAD & HARDWARE KEYS =====
        private UIElement BuildDirectionalPadSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("لوحة التوجيه", "التحكم في أزرار التنقل والنظام والصوت والدوران", pal));

            Border card = PanelCard(pal);
            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // D-Pad 3x3 grid
            Grid dpad = new Grid { Width = 190, Height = 190, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < 3; i++)
            {
                dpad.RowDefinitions.Add(new RowDefinition());
                dpad.ColumnDefinitions.Add(new ColumnDefinition());
            }
            AddKeyBtn(dpad, 0, 1, "▲", "19", pal, pal.NeutralBtnBg, pal.NeutralBtnFg); // DPAD_UP
            AddKeyBtn(dpad, 1, 0, "▶", "22", pal, pal.NeutralBtnBg, pal.NeutralBtnFg); // DPAD_RIGHT (RTL left cell)
            AddKeyBtn(dpad, 1, 1, "OK", "23", pal, "#1F6FEB", "#FFFFFF");             // DPAD_CENTER
            AddKeyBtn(dpad, 1, 2, "◀", "21", pal, pal.NeutralBtnBg, pal.NeutralBtnFg); // DPAD_LEFT
            AddKeyBtn(dpad, 2, 1, "▼", "20", pal, pal.NeutralBtnBg, pal.NeutralBtnFg); // DPAD_DOWN
            Grid.SetColumn(dpad, 0);
            layout.Children.Add(dpad);

            // System & Media Keys
            StackPanel keysCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            keysCol.Children.Add(FieldLabel("أزرار النظام والصوت", pal));
            WrapPanel sysKeys = new WrapPanel { Orientation = Orientation.Horizontal };
            string[][] keyList = new string[][]
            {
                new string[] { "↩  رجوع", "4" },
                new string[] { "⌂  الرئيسية", "3" },
                new string[] { "▢  التطبيقات", "187" },
                new string[] { "⏻  زر الطاقة", "26" },
                new string[] { "🔊  رفع الصوت", "24" },
                new string[] { "🔉  خفض الصوت", "25" },
                new string[] { "🔇  كتم الصوت", "164" },
                new string[] { "📷  كاميرا", "27" }
            };
            foreach (string[] k in keyList)
            {
                string[] item = k;
                Button b = AppEnv.MakeStyledButton(item[0], pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 8, 12, 8), pal.NeutralBtnBorder, 36);
                b.Margin = new Thickness(0, 3, 8, 3);
                b.Click += delegate { RunBg("Key", delegate { return AppEnv.RunAdb("shell input keyevent " + item[1], 8000); }); };
                sysKeys.Children.Add(b);
            }
            Button rotBtn = AppEnv.MakeStyledButton("⟳  تدوير 90°", "#6E40C9", "#FFFFFF", 12, new Thickness(12, 8, 12, 8), null, 36);
            rotBtn.Margin = new Thickness(0, 3, 8, 3);
            rotBtn.Click += delegate { RunBg("Rotate", delegate { return AppEnv.RunEmu("rotate", 8000); }); };
            sysKeys.Children.Add(rotBtn);

            keysCol.Children.Add(sysKeys);
            Grid.SetColumn(keysCol, 2);
            layout.Children.Add(keysCol);

            card.Child = layout;
            sp.Children.Add(card);
            return sp;
        }

        private void AddKeyBtn(Grid grid, int r, int c, string label, string keyCode, ThemePalette pal, string bg, string fg)
        {
            Button b = AppEnv.MakeStyledButton(label, bg, fg, 14, new Thickness(4), pal.NeutralBtnBorder, 48);
            b.Margin = new Thickness(4);
            b.Click += delegate { RunBg("Key", delegate { return AppEnv.RunAdb("shell input keyevent " + keyCode, 8000); }); };
            Grid.SetRow(b, r); Grid.SetColumn(b, c);
            grid.Children.Add(b);
        }

        // ===== 6. MICROPHONE & AUDIO =====
        private UIElement BuildMicrophoneSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الميكروفون", "تفعيل أو تعطيل إدخال ميكروفون الجهاز والتحكم بالصوت", pal));

            Border card = PanelCard(pal);
            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };

            Button micOn = AppEnv.MakeStyledButton("🎙  تفعيل ميكروفون الجهاز", "#238636", "#FFFFFF", 12.5, new Thickness(14, 9, 14, 9), null, 38);
            micOn.Margin = new Thickness(0, 4, 8, 4);
            micOn.Click += delegate { RunBg("Mic", delegate { return AppEnv.RunEmu("avd hostmicon", 8000); }); };

            Button micOff = AppEnv.MakeStyledButton("🔇  إيقاف ميكروفون الجهاز", "#DA3633", "#FFFFFF", 12.5, new Thickness(14, 9, 14, 9), null, 38);
            micOff.Margin = new Thickness(0, 4, 8, 4);
            micOff.Click += delegate { RunBg("Mic", delegate { return AppEnv.RunEmu("avd hostmicoff", 8000); }); };

            Button volUp = AppEnv.MakeStyledButton("🔊  رفع الصوت", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 9, 14, 9), pal.NeutralBtnBorder, 38);
            volUp.Margin = new Thickness(0, 4, 8, 4);
            volUp.Click += delegate { RunBg("Audio", delegate { return AppEnv.RunAdb("shell input keyevent 24", 8000); }); };

            Button volDown = AppEnv.MakeStyledButton("🔉  خفض الصوت", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 9, 14, 9), pal.NeutralBtnBorder, 38);
            volDown.Margin = new Thickness(0, 4, 0, 4);
            volDown.Click += delegate { RunBg("Audio", delegate { return AppEnv.RunAdb("shell input keyevent 25", 8000); }); };

            btns.Children.Add(micOn); btns.Children.Add(micOff); btns.Children.Add(volUp); btns.Children.Add(volDown);
            card.Child = btns;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 7. FINGERPRINT =====
        private UIElement BuildFingerprintSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("البصمة", "محاكاة لمس مستشعر البصمة أثناء التسجيل أو التحقق", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            inner.Children.Add(FieldLabel("رقم البصمة (Fingerprint ID: 1 - 10)", pal));
            ComboBox fpIdCombo = DarkLightCombo(FlowDirection.LeftToRight, pal);
            for (int i = 1; i <= 10; i++) fpIdCombo.Items.Add("Finger " + i);
            fpIdCombo.SelectedIndex = 0;
            fpIdCombo.Width = 200;
            fpIdCombo.HorizontalAlignment = HorizontalAlignment.Left;
            fpIdCombo.Margin = new Thickness(0, 0, 0, 12);
            inner.Children.Add(fpIdCombo);

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };
            Button touchBtn = AppEnv.MakeStyledButton("☝  لمس مستشعر البصمة", "#238636", "#FFFFFF", 13, new Thickness(18, 9, 18, 9), null, 40);
            touchBtn.Margin = new Thickness(0, 4, 8, 4);
            touchBtn.Click += delegate
            {
                int id = fpIdCombo.SelectedIndex + 1;
                RunBg("Fingerprint", delegate { return AppEnv.RunEmu("finger touch " + id, 8000); });
            };

            Button remBtn = AppEnv.MakeStyledButton("رفع الإصبع", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(16, 9, 16, 9), pal.NeutralBtnBorder, 40);
            remBtn.Margin = new Thickness(0, 4, 0, 4);
            remBtn.Click += delegate
            {
                int id = fpIdCombo.SelectedIndex + 1;
                RunBg("Fingerprint", delegate { return AppEnv.RunEmu("finger remove " + id, 8000); });
            };

            btns.Children.Add(touchBtn); btns.Children.Add(remBtn);
            inner.Children.Add(btns);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 8. VIRTUAL SENSORS =====
        private UIElement BuildSensorsSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("المستشعرات الافتراضية", "ضبط الإضاءة والقرب والحرارة واتجاه الجهاز", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();

            inner.Children.Add(FieldLabel("حالة اتجاه الجهاز (Orientation / Accelerometer):", pal));
            WrapPanel oriBtns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };

            Button portraitBtn = AppEnv.MakeStyledButton("وضع عمودي", "#1F6FEB", "#FFFFFF", 12, new Thickness(14, 7, 14, 7), null, 36);
            portraitBtn.Margin = new Thickness(0, 2, 8, 2);
            portraitBtn.Click += delegate { RunBg("Sensor", delegate { return AppEnv.RunEmu("sensor set acceleration 0:9.81:0", 8000); }); };

            Button landLeftBtn = AppEnv.MakeStyledButton("أفقي (يمين)", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 7, 14, 7), pal.NeutralBtnBorder, 36);
            landLeftBtn.Margin = new Thickness(0, 2, 8, 2);
            landLeftBtn.Click += delegate { RunBg("Sensor", delegate { return AppEnv.RunEmu("sensor set acceleration 9.81:0:0", 8000); }); };

            Button flatBtn = AppEnv.MakeStyledButton("مسطّح على الطاولة", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 7, 14, 7), pal.NeutralBtnBorder, 36);
            flatBtn.Margin = new Thickness(0, 2, 8, 2);
            flatBtn.Click += delegate { RunBg("Sensor", delegate { return AppEnv.RunEmu("sensor set acceleration 0:0:9.81", 8000); }); };

            Button statusBtn = AppEnv.MakeStyledButton("عرض حالة المستشعرات", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 7, 14, 7), pal.NeutralBtnBorder, 36);
            statusBtn.Margin = new Thickness(0, 2, 0, 2);
            statusBtn.Click += delegate { RunBg("SensorStatus", delegate { return AppEnv.RunEmu("sensor status", 8000); }); };

            oriBtns.Children.Add(portraitBtn); oriBtns.Children.Add(landLeftBtn); oriBtns.Children.Add(flatBtn); oriBtns.Children.Add(statusBtn);
            inner.Children.Add(oriBtns);

            Grid envGrid = new Grid();
            envGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            envGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            envGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            envGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            envGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBox lightBox = InputBox("250", pal, true);
            TextBox proxBox = InputBox("5", pal, true);
            TextBox tempBox = InputBox("25", pal, true);

            StackPanel s0 = new StackPanel(); s0.Children.Add(FieldLabel("الإضاءة (Lux)", pal)); s0.Children.Add(lightBox);
            StackPanel s1 = new StackPanel(); s1.Children.Add(FieldLabel("القرب (cm)", pal)); s1.Children.Add(proxBox);
            StackPanel s2 = new StackPanel(); s2.Children.Add(FieldLabel("الحرارة (°C)", pal)); s2.Children.Add(tempBox);
            Grid.SetColumn(s0, 0); Grid.SetColumn(s1, 2); Grid.SetColumn(s2, 4);
            envGrid.Children.Add(s0); envGrid.Children.Add(s1); envGrid.Children.Add(s2);
            inner.Children.Add(envGrid);

            Button applyEnv = AppEnv.MakeStyledButton("تطبيق قيم المستشعرات", "#238636", "#FFFFFF", 12.5, new Thickness(16, 8, 16, 8), null, 36);
            applyEnv.HorizontalAlignment = HorizontalAlignment.Left;
            applyEnv.Margin = new Thickness(0, 12, 0, 0);
            applyEnv.Click += delegate
            {
                string l = lightBox.Text.Trim(), p = proxBox.Text.Trim(), t = tempBox.Text.Trim();
                RunBg("Sensors", delegate
                {
                    AppEnv.RunEmu("sensor set light " + l, 8000);
                    AppEnv.RunEmu("sensor set proximity " + p, 8000);
                    string r = AppEnv.RunEmu("sensor set temperature " + t, 8000);
                    return "light=" + l + " prox=" + p + " temp=" + t + " (" + r + ")";
                });
            };
            inner.Children.Add(applyEnv);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 9. BUG REPORT & LOGS =====
        private UIElement BuildBugReportLogsSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel();
            sp.Children.Add(SectionHeader("تقرير الأخطاء", "سجل العمليات الحي، فحص الاتصال، وتصدير تقارير النظام", pal));

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            Button adbBtn = AppEnv.MakeStyledButton("📱  فحص أجهزة ADB", "#1F6FEB", "#FFFFFF", 12, new Thickness(12, 7, 12, 7), null, 36);
            adbBtn.Margin = new Thickness(0, 2, 8, 2);
            adbBtn.Click += delegate { RunBg("ADB", delegate { return AppEnv.RunAdb("devices", 15000); }); };

            Button logcatBtn = AppEnv.MakeStyledButton("📄  جلب آخر Logcat", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 7, 12, 7), pal.NeutralBtnBorder, 36);
            logcatBtn.Margin = new Thickness(0, 2, 8, 2);
            logcatBtn.Click += delegate { RunBg("Logcat", delegate { return AppEnv.RunAdb("logcat -d -t 40", 15000); }); };

            Button bugBtn = AppEnv.MakeStyledButton("🐞  تقرير أخطاء (Bugreport)", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 7, 12, 7), pal.NeutralBtnBorder, 36);
            bugBtn.Margin = new Thickness(0, 2, 8, 2);
            bugBtn.Click += delegate { RunBg("Bugreport", delegate { return AppEnv.RunEmu("avd bugreport", 30000); }); };

            Button restartAdbBtn = AppEnv.MakeStyledButton("⟳  إعادة تشغيل ADB", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 7, 12, 7), pal.NeutralBtnBorder, 36);
            restartAdbBtn.Margin = new Thickness(0, 2, 8, 2);
            restartAdbBtn.Click += delegate
            {
                RunBg("ADB-Restart", delegate
                {
                    AppEnv.RunAdb("kill-server", 10000);
                    return AppEnv.RunAdb("start-server", 15000);
                });
            };

            Button clearBtn = AppEnv.MakeStyledButton("مسح السجل", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(12, 7, 12, 7), pal.NeutralBtnBorder, 36);
            clearBtn.Margin = new Thickness(0, 2, 0, 2);
            clearBtn.Click += delegate { _savedLogText = ""; if (_logBox != null) _logBox.Clear(); };

            btns.Children.Add(adbBtn); btns.Children.Add(logcatBtn); btns.Children.Add(bugBtn); btns.Children.Add(restartAdbBtn); btns.Children.Add(clearBtn);
            sp.Children.Add(btns);

            Border logCard = PanelCard(pal);
            _logBox = new TextBox
            {
                IsReadOnly = true,
                Text = _savedLogText,
                Height = 380,
                Background = AppTheme.Brush(pal.LogBg),
                Foreground = AppTheme.Brush(pal.LogFg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Thickness(10)
            };
            _logBox.ScrollToEnd();
            logCard.Child = _logBox;
            sp.Children.Add(logCard);
            return sp;
        }

        // ===== 10. SNAPSHOTS =====
        private UIElement BuildSnapshotsSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("اللقطات السريعة", "حفظ حالة المحاكي الحالية أو استعادتها فوراً", pal));

            Border card = PanelCard(pal);
            StackPanel inner = new StackPanel();
            inner.Children.Add(FieldLabel("اسم اللقطة (Snapshot name)", pal));
            TextBox snapName = InputBox("snap_1", pal, true);
            snapName.Margin = new Thickness(0, 0, 0, 12);
            inner.Children.Add(snapName);

            WrapPanel btns = new WrapPanel { Orientation = Orientation.Horizontal };
            Button saveSnap = AppEnv.MakeStyledButton("💾  حفظ اللقطة", "#238636", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 36);
            saveSnap.Margin = new Thickness(0, 2, 8, 2);
            saveSnap.Click += delegate { string n = snapName.Text.Trim(); RunBg("SnapSave", delegate { return AppEnv.RunEmu("avd snapshot save " + n, 60000); }); };

            Button loadSnap = AppEnv.MakeStyledButton("▶  استعادة اللقطة", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 36);
            loadSnap.Margin = new Thickness(0, 2, 8, 2);
            loadSnap.Click += delegate { string n = snapName.Text.Trim(); RunBg("SnapLoad", delegate { return AppEnv.RunEmu("avd snapshot load " + n, 60000); }); };

            Button delSnap = AppEnv.MakeStyledButton("🗑  حذف اللقطة", "#DA3633", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 36);
            delSnap.Margin = new Thickness(0, 2, 8, 2);
            delSnap.Click += delegate { string n = snapName.Text.Trim(); RunBg("SnapDel", delegate { return AppEnv.RunEmu("avd snapshot delete " + n, 30000); }); };

            Button listSnap = AppEnv.MakeStyledButton("📋  عرض اللقطات", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 36);
            listSnap.Margin = new Thickness(0, 2, 0, 2);
            listSnap.Click += delegate { RunBg("SnapList", delegate { return AppEnv.RunEmu("avd snapshot list", 15000); }); };

            btns.Children.Add(saveSnap); btns.Children.Add(loadSnap); btns.Children.Add(delSnap); btns.Children.Add(listSnap);
            inner.Children.Add(btns);
            card.Child = inner;
            sp.Children.Add(card);
            return sp;
        }

        // ===== 11. RECORD, SCREENSHOT & APK INSTALL =====
        private UIElement BuildRecordPlaybackSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("التسجيل والتشغيل", "التقاط صور الشاشة وتسجيل الفيديو وتثبيت ملفات التطبيقات", pal));

            string picsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "androidos_x");
            if (!Directory.Exists(picsDir)) Directory.CreateDirectory(picsDir);

            Border recCard = PanelCard(pal);
            StackPanel recSp = new StackPanel();
            recSp.Children.Add(FieldLabel("التقاط الشاشة والتسجيل (المجلد: Pictures\\androidos_x)", pal));

            WrapPanel rBtns = new WrapPanel { Orientation = Orientation.Horizontal };
            Button ssBtn = AppEnv.MakeStyledButton("📸  التقاط صورة الشاشة", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            ssBtn.Margin = new Thickness(0, 4, 8, 4);
            ssBtn.Click += delegate
            {
                RunBg("Screenshot", delegate
                {
                    string res = AppEnv.RunEmu("screenrecord screenshot \"" + picsDir + "\"", 15000);
                    return "Saved to " + picsDir + " (" + res + ")";
                });
            };

            Button camBtn = AppEnv.MakeStyledButton("📷  فتح الكاميرا", "#6E40C9", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            camBtn.Margin = new Thickness(0, 4, 8, 4);
            camBtn.Click += delegate { RunBg("Camera", delegate { return AppEnv.OpenCameraInEmulator(); }); };

            Button photosBtn = AppEnv.MakeStyledButton("🖼  فتح الصور", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            photosBtn.Margin = new Thickness(0, 4, 8, 4);
            photosBtn.Click += delegate { RunBg("Photos", delegate { return AppEnv.OpenPhotosInEmulator(); }); };

            Button recBtn = AppEnv.MakeStyledButton(_isRecording ? "⏹  إيقاف التسجيل" : "⏺  بدء تسجيل الفيديو", _isRecording ? "#DA3633" : "#238636", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            recBtn.Margin = new Thickness(0, 4, 8, 4);
            recBtn.Click += delegate
            {
                if (!_isRecording)
                {
                    _recordingOutputPath = Path.Combine(picsDir, "record_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".webm");
                    _isRecording = true;
                    recBtn.Content = "⏹  إيقاف التسجيل";
                    recBtn.Background = AppTheme.Brush("#DA3633");
                    RunBg("RecordStart", delegate { return AppEnv.RunEmu("screenrecord start \"" + _recordingOutputPath + "\"", 15000); });
                }
                else
                {
                    _isRecording = false;
                    recBtn.Content = "⏺  بدء تسجيل الفيديو";
                    recBtn.Background = AppTheme.Brush("#238636");
                    RunBg("RecordStop", delegate { return AppEnv.RunEmu("screenrecord stop", 15000) + " -> " + _recordingOutputPath; });
                }
            };

            Button openFolderBtn = AppEnv.MakeStyledButton("📂  فتح المجلد", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 38);
            openFolderBtn.Margin = new Thickness(0, 4, 0, 4);
            openFolderBtn.Click += delegate { Process.Start(new ProcessStartInfo(picsDir) { UseShellExecute = true }); };

            rBtns.Children.Add(ssBtn); rBtns.Children.Add(camBtn); rBtns.Children.Add(photosBtn); rBtns.Children.Add(recBtn); rBtns.Children.Add(openFolderBtn);
            recSp.Children.Add(rBtns);
            recCard.Child = recSp;
            sp.Children.Add(recCard);

            // APK Drag & Drop card
            Border apkCard = PanelCard(pal);
            Grid dzGrid = new Grid();
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dzGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel dzTxt = new StackPanel();
            dzTxt.Children.Add(new TextBlock { Text = "📦 تثبيت ملفات APK (السحب والإفلات في أي مكان بالنافذة)", FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.TextPrimary) });
            dzTxt.Children.Add(new TextBlock { Text = "يمكنك سحب ملف APK وإفلاته مباشرة أو اختياره بالضغط على الزر", FontSize = 12, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 3, 0, 0) });
            Button browseApk = AppEnv.MakeStyledButton("اختيار ملف APK", "#238636", "#FFFFFF", 12.5, new Thickness(16, 8, 16, 8), null, 38);
            browseApk.Click += delegate { BrowseApks(); };
            Grid.SetColumn(browseApk, 1);
            dzGrid.Children.Add(dzTxt); dzGrid.Children.Add(browseApk);
            apkCard.Child = dzGrid;
            sp.Children.Add(apkCard);

            return sp;
        }

        // ===== 12. APPS MANAGER (Home Screen Add & Delete) =====
        private class InstalledAppItem
        {
            public string PackageName { get; set; }
            public string Label { get; set; }
            public bool IsUserApp { get; set; }
        }

        private List<InstalledAppItem> _installedAppsCache = new List<InstalledAppItem>();
        private bool _appsLoading;
        private bool _includeSystemLauncherApps = true;
        private string _appsFilterText = "";
        private string _appsStatusMsg = "";
        private StackPanel _appsListHost;
        private TextBlock _appsStatusBlock;

        private static string FormatFriendlyPackageLabel(string pkg)
        {
            if (string.IsNullOrEmpty(pkg)) return "";
            switch (pkg)
            {
                case "com.android.camera2": return "الكاميرا (Camera)";
                case "com.google.android.apps.photos": return "الصور (Photos)";
                case "com.android.chrome": return "متصفح كروم (Chrome)";
                case "com.android.vending": return "متجر بلاي (Play Store)";
                case "com.google.android.youtube": return "يوتيوب (YouTube)";
                case "com.google.android.apps.maps": return "خرائط قوقل (Maps)";
                case "com.google.android.gm": return "البريد (Gmail)";
                case "com.android.settings": return "إعدادات النظام";
                case "com.google.android.deskclock": return "الساعة";
                case "com.google.android.contacts": return "جهات الاتصال";
                case "com.google.android.dialer": return "الهاتف";
                case "com.google.android.apps.messaging": return "الرسائل";
                case "com.google.android.calendar": return "التقويم";
                case "com.google.android.calculator": return "الآلة الحاسبة";
                case "com.google.android.documentsui": return "الملفات (Files)";
            }
            string[] parts = pkg.Split('.');
            string last = parts[parts.Length - 1];
            if (last.Length > 0) last = char.ToUpperInvariant(last[0]) + last.Substring(1);
            return last;
        }

        private void RefreshInstalledAppsAsync()
        {
            if (_appsLoading) return;
            _appsLoading = true;
            _appsStatusMsg = "جاري جلب تطبيقات الشاشة الرئيسية...";
            if (_appsStatusBlock != null) _appsStatusBlock.Text = _appsStatusMsg;

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<InstalledAppItem> list = new List<InstalledAppItem>();
                try
                {
                    if (!AppEnv.IsEmulatorRunning())
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            _appsLoading = false;
                            _appsStatusMsg = "المحاكي متوقف حالياً.";
                            if (_activeSectionIndex == SectionApps) RenderAppsListRows();
                        }));
                        return;
                    }

                    HashSet<string> userPkgs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    string raw3 = AppEnv.RunAdb("shell pm list packages -3", 10000);
                    foreach (string line in raw3.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string t = line.Trim();
                        if (t.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                        {
                            string pkg = t.Substring(8).Trim();
                            if (!string.IsNullOrEmpty(pkg)) userPkgs.Add(pkg);
                        }
                    }

                    HashSet<string> launcherPkgs = new HashSet<string>(userPkgs, StringComparer.OrdinalIgnoreCase);
                    string rawHome = AppEnv.RunAdb("shell cmd package query-activities --brief -a android.intent.action.MAIN -c android.intent.category.LAUNCHER", 10000);
                    foreach (string line in rawHome.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string t = line.Trim();
                        int slash = t.IndexOf('/');
                        if (slash > 0 && !t.StartsWith("priority", StringComparison.OrdinalIgnoreCase))
                        {
                            string pkg = t.Substring(0, slash).Trim();
                            if (!string.IsNullOrEmpty(pkg) && !pkg.StartsWith("com.google.android.apps.nexuslauncher", StringComparison.OrdinalIgnoreCase))
                            {
                                launcherPkgs.Add(pkg);
                            }
                        }
                    }

                    foreach (string pkg in launcherPkgs)
                    {
                        list.Add(new InstalledAppItem
                        {
                            PackageName = pkg,
                            Label = FormatFriendlyPackageLabel(pkg),
                            IsUserApp = userPkgs.Contains(pkg)
                        });
                    }
                    list.Sort(delegate(InstalledAppItem a, InstalledAppItem b)
                    {
                        if (a.IsUserApp != b.IsUserApp) return a.IsUserApp ? -1 : 1;
                        return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
                    });
                }
                catch { }

                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _appsLoading = false;
                    _installedAppsCache = list;
                    _appsStatusMsg = "تم العثور على " + list.Count + " تطبيق على الشاشة الرئيسية.";
                    if (_activeSectionIndex == SectionApps) RenderAppsListRows();
                }));
            });
        }

        private UIElement BuildAppsManagerSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("إدارة التطبيقات (الشاشة الرئيسية)", "إضافة تطبيقات جديدة (APK) وحذف أو إخفاء التطبيقات من الشاشة الرئيسية", pal));

            Border topCard = PanelCard(pal);
            StackPanel topSp = new StackPanel();

            WrapPanel actions = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            Button addApkBtn = AppEnv.MakeStyledButton("➕  إضافة تطبيق (APK)", "#238636", "#FFFFFF", 12.5, new Thickness(16, 8, 16, 8), null, 38);
            addApkBtn.Margin = new Thickness(0, 2, 8, 2);
            addApkBtn.Click += delegate { BrowseApks(); };
            actions.Children.Add(addApkBtn);

            Button refreshListBtn = AppEnv.MakeStyledButton("🔄  تحديث القائمة", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            refreshListBtn.Margin = new Thickness(0, 2, 8, 2);
            refreshListBtn.Click += delegate { RefreshInstalledAppsAsync(); };
            actions.Children.Add(refreshListBtn);

            Button refreshHomeBtn = AppEnv.MakeStyledButton("⌂  تحديث الشاشة الرئيسية", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 38);
            refreshHomeBtn.Margin = new Thickness(0, 2, 0, 2);
            refreshHomeBtn.Click += delegate
            {
                RunBg("HomeRefresh", delegate
                {
                    return AppEnv.RunAdb("shell \"am force-stop com.google.android.apps.nexuslauncher; input keyevent 3\"", 10000);
                });
            };
            actions.Children.Add(refreshHomeBtn);
            topSp.Children.Add(actions);

            Grid filterRow = new Grid();
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox searchBox = InputBox(_appsFilterText, pal, false);
            searchBox.ToolTip = "بحث باسم التطبيق أو الحزمة";
            searchBox.TextChanged += delegate
            {
                _appsFilterText = searchBox.Text ?? "";
                RenderAppsListRows();
            };
            Grid.SetColumn(searchBox, 0);
            filterRow.Children.Add(searchBox);

            CheckBox sysChk = new CheckBox
            {
                Content = "إظهار تطبيقات الشاشة الأساسية",
                IsChecked = _includeSystemLauncherApps,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            sysChk.Checked += delegate { _includeSystemLauncherApps = true; RenderAppsListRows(); };
            sysChk.Unchecked += delegate { _includeSystemLauncherApps = false; RenderAppsListRows(); };
            Grid.SetColumn(sysChk, 2);
            filterRow.Children.Add(sysChk);
            topSp.Children.Add(filterRow);

            _appsStatusBlock = new TextBlock
            {
                Text = string.IsNullOrEmpty(_appsStatusMsg) ? "اضغط تحديث القائمة لعرض التطبيقات، أو أفلت ملف APK للإضافة." : _appsStatusMsg,
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 8, 0, 0)
            };
            topSp.Children.Add(_appsStatusBlock);

            topCard.Child = topSp;
            sp.Children.Add(topCard);

            Border appsCard = PanelCard(pal);
            _appsListHost = new StackPanel();
            appsCard.Child = _appsListHost;
            sp.Children.Add(appsCard);

            if (_installedAppsCache.Count == 0 && AppEnv.IsEmulatorRunning())
            {
                RefreshInstalledAppsAsync();
            }
            else
            {
                RenderAppsListRows();
            }

            return sp;
        }

        private void RenderAppsListRows()
        {
            if (_appsListHost == null) return;
            ThemePalette pal = AppTheme.Current;
            _appsListHost.Children.Clear();
            if (_appsStatusBlock != null && !string.IsNullOrEmpty(_appsStatusMsg)) _appsStatusBlock.Text = _appsStatusMsg;

            string q = (_appsFilterText ?? "").Trim();
            int shown = 0;
            foreach (InstalledAppItem app in _installedAppsCache)
            {
                if (!_includeSystemLauncherApps && !app.IsUserApp) continue;
                if (!string.IsNullOrEmpty(q) &&
                    app.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    app.PackageName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                InstalledAppItem item = app;
                shown++;
                Border rowCard = new Border
                {
                    Background = AppTheme.Brush(pal.InputBg),
                    BorderBrush = AppTheme.Brush(pal.CardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                Grid rg = new Grid();
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel infoSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                infoSp.Children.Add(new TextBlock
                {
                    Text = item.Label + (item.IsUserApp ? "  (مضاف)" : "  (أساسي)"),
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = AppTheme.Brush(item.IsUserApp ? pal.AccentGreen : pal.TextPrimary)
                });
                infoSp.Children.Add(new TextBlock
                {
                    Text = item.PackageName,
                    FontSize = 11,
                    Foreground = AppTheme.Brush(pal.TextMuted),
                    FlowDirection = FlowDirection.LeftToRight,
                    HorizontalAlignment = HorizontalAlignment.Left
                });
                Grid.SetColumn(infoSp, 0);
                rg.Children.Add(infoSp);

                StackPanel bRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Button launchBtn = AppEnv.MakeStyledButton("▶  فتح", "#1F6FEB", "#FFFFFF", 11.5, new Thickness(10, 4, 10, 4), null, 30);
                launchBtn.Margin = new Thickness(0, 0, 6, 0);
                launchBtn.Click += delegate
                {
                    RunBg("LaunchApp", delegate
                    {
                        return AppEnv.RunAdb("shell monkey -p " + item.PackageName + " -c android.intent.category.LAUNCHER 1", 8000);
                    });
                };
                bRow.Children.Add(launchBtn);

                Button delBtn = AppEnv.MakeStyledButton("🗑  حذف من الشاشة", "#DA3633", "#FFFFFF", 11.5, new Thickness(10, 4, 10, 4), null, 30);
                delBtn.Click += delegate
                {
                    MessageBoxResult confirm = MessageBox.Show(
                        this,
                        "هل تريد حذف «" + item.Label + "» (" + item.PackageName + ") من الشاشة الرئيسية للمحاكي؟",
                        "تأكيد الحذف",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (confirm != MessageBoxResult.Yes) return;

                    RunBg("DeleteApp", delegate
                    {
                        string res = item.IsUserApp
                            ? AppEnv.RunAdb("uninstall " + item.PackageName, 20000)
                            : AppEnv.RunAdb("shell pm uninstall -k --user 0 " + item.PackageName, 20000);
                        AppEnv.RunAdb("shell input keyevent 3", 5000);
                        Dispatcher.BeginInvoke(new Action(delegate { RefreshInstalledAppsAsync(); }));
                        return res;
                    });
                };
                bRow.Children.Add(delBtn);

                Grid.SetColumn(bRow, 1);
                rg.Children.Add(bRow);
                rowCard.Child = rg;
                _appsListHost.Children.Add(rowCard);
            }

            if (shown == 0)
            {
                _appsListHost.Children.Add(new TextBlock
                {
                    Text = AppEnv.IsEmulatorRunning()
                        ? "لا توجد تطبيقات مطابقة. يمكنك إضافة تطبيق عبر زر «➕ إضافة تطبيق (APK)» أو سحب ملف APK وإفلاته هنا."
                        : "شغّل المحاكي ثم اضغط «تحديث القائمة» لعرض تطبيقات الشاشة الرئيسية وحذفها أو إضافة تطبيقات جديدة.",
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextMuted),
                    TextWrapping = TextWrapping.Wrap
                });
            }
        }

        // Inline update state inside Settings section (no popup dialog)
        private AppUpdateInfo _inlineUpdateInfo;
        private string _inlineUpdateStatusText = "جاهز للفحص";
        private string _inlineUpdateStatusColor;
        private bool _inlineUpdateChecking;
        private bool _inlineUpdateDownloading;
        private bool _inlineUpdateReadyToInstall;
        private string _inlineDownloadedPath = "";
        private double _inlineDownloadPct;
        private string _inlineDownloadDetail = "";
        private ProgressBar _inlineDlProgressBar;
        private TextBlock _inlineDlDetailBlock;
        private UpdateDownloader _inlineDownloader;

        private void ApplyInlineUpdateCheckResult(AppUpdateInfo info, string errorMsg)
        {
            ThemePalette pal = AppTheme.Current;
            _inlineUpdateChecking = false;
            if (!string.IsNullOrEmpty(errorMsg))
            {
                _inlineUpdateStatusText = errorMsg;
                _inlineUpdateStatusColor = pal.AccentRed;
            }
            else if (info != null)
            {
                _inlineUpdateInfo = info;
                _inlineUpdateReadyToInstall = false;
                _inlineDownloadedPath = "";
                if (info.HasUpdate)
                {
                    _inlineUpdateStatusText = info.IsMandatory
                        ? ("⚠ تحديث إجباري مطلوب: v" + info.Version + " — يجب التحديث الآن للاستمرار")
                        : ("يتوفر تحديث جديد: v" + info.Version);
                    _inlineUpdateStatusColor = info.IsMandatory ? pal.AccentOrange : pal.AccentGreen;
                    if (info.IsMandatory)
                    {
                        _mandatoryUpdateLock = true;
                        _activeSectionIndex = SectionSettings;
                        SelectSection(SectionSettings);
                        BringArabicSettingsInPlace();
                    }
                }
                else
                {
                    _mandatoryUpdateLock = false;
                    _inlineUpdateStatusText = "أنت تستخدم أحدث إصدار!";
                    _inlineUpdateStatusColor = pal.AccentGreen;
                }
            }
            if (_activeSectionIndex == SectionSettings) RenderActiveSection();
        }

        private void StartInlineUpdateCheck()
        {
            if (_inlineUpdateChecking || _inlineUpdateDownloading) return;
            ThemePalette pal = AppTheme.Current;
            _inlineUpdateChecking = true;
            _inlineUpdateStatusText = "جاري فحص التحديثات...";
            _inlineUpdateStatusColor = pal.AccentBlue;
            if (_activeSectionIndex == SectionSettings) RenderActiveSection();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    AppUpdateInfo info = UpdateService.CheckForUpdates(true);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ApplyInlineUpdateCheckResult(info, null);
                    }));
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ApplyInlineUpdateCheckResult(null, ex.Message);
                    }));
                }
            });
        }

        private void StartInlineUpdateDownload()
        {
            if (_inlineUpdateDownloading || _inlineUpdateInfo == null || !_inlineUpdateInfo.HasUpdate) return;
            ThemePalette pal = AppTheme.Current;
            _inlineUpdateDownloading = true;
            _inlineUpdateReadyToInstall = false;
            _inlineDownloadPct = 0;
            _inlineDownloadDetail = "بدء التنزيل...";
            _inlineUpdateStatusText = "جاري تنزيل التحديث...";
            _inlineUpdateStatusColor = pal.AccentBlue;
            if (_activeSectionIndex == SectionSettings) RenderActiveSection();

            UpdateDownloader dl = new UpdateDownloader();
            _inlineDownloader = dl;
            dl.ProgressChanged += delegate(DownloadProgress p)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _inlineDownloadPct = p.ProgressPercent;
                    _inlineDownloadDetail = "\u200e" + ((int)Math.Round(p.ProgressPercent)) + "%\u200e  ·  " + DownloadProgress.FormatBytesAr(p.BytesReceived) + " / " + DownloadProgress.FormatBytesAr(p.TotalBytes) + "  ·  " + p.FormatSpeedAr() + "  ·  " + p.FormatRemainingAr();
                    if (_inlineDlProgressBar != null) _inlineDlProgressBar.Value = Math.Max(0, Math.Min(100, _inlineDownloadPct));
                    if (_inlineDlDetailBlock != null) _inlineDlDetailBlock.Text = _inlineDownloadDetail;
                }));
            };
            dl.StatusChanged += delegate(UpdateStatus st, string msg)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    ThemePalette curPal = AppTheme.Current;
                    _inlineUpdateStatusText = msg;
                    if (st == UpdateStatus.ReadyToInstall)
                    {
                        _inlineUpdateDownloading = false;
                        _inlineUpdateReadyToInstall = true;
                        _inlineDownloadedPath = dl.FinalFilePath ?? "";
                        _inlineDownloadPct = 100;
                        _inlineUpdateStatusColor = curPal.AccentGreen;
                    }
                    else if (st == UpdateStatus.Error || st == UpdateStatus.Cancelled)
                    {
                        _inlineUpdateDownloading = false;
                        _inlineUpdateStatusColor = (st == UpdateStatus.Error) ? curPal.AccentRed : curPal.AccentOrange;
                    }
                    else
                    {
                        _inlineUpdateStatusColor = curPal.AccentBlue;
                    }
                    if (_activeSectionIndex == SectionSettings) RenderActiveSection();
                }));
            };

            AppUpdateInfo targetInfo = _inlineUpdateInfo;
            ThreadPool.QueueUserWorkItem(delegate
            {
                dl.DownloadAndVerify(targetInfo);
            });
        }

        private static string FormatUpdateIsoDate(string iso)
        {
            DateTime dt;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out dt))
            {
                return dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            return iso;
        }

        private UIElement BuildNotificationsSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الإشعارات", "إشعارات التطبيق المتزامنة مع مستودع GitHub", pal));
            sp.Children.Add(BuildNotificationsCard(pal));
            return sp;
        }

        private Border BuildNotificationsCard(ThemePalette pal)
        {
            Border notifCard = PanelCard(pal);
            StackPanel nCardSp = new StackPanel();
            Grid nHdr = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            nHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            nHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            nHdr.Children.Add(new TextBlock
            {
                Text = "🔔  إشعارات التطبيق (التحكم عن بُعد)",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentGreen),
                VerticalAlignment = VerticalAlignment.Center
            });
            Button refNotifBtn = AppEnv.MakeStyledButton("تحديث الإشعارات", pal.NeutralBtnBg, pal.NeutralBtnFg, 11.5, new Thickness(12, 5, 12, 5), pal.NeutralBtnBorder, 30);
            refNotifBtn.Click += delegate { RefreshNotificationsFromGitHubAsync(true, true); };
            Grid.SetColumn(refNotifBtn, 1);
            nHdr.Children.Add(refNotifBtn);
            nCardSp.Children.Add(nHdr);

            List<AppNotificationItem> notifs = NotificationService.Cached;
            if (notifs.Count == 0)
            {
                nCardSp.Children.Add(new TextBlock
                {
                    Text = "لا توجد إشعارات نشطة حالياً.",
                    FontSize = 12,
                    Foreground = AppTheme.Brush(pal.TextMuted)
                });
            }
            else
            {
                foreach (AppNotificationItem ni in notifs)
                {
                    AppNotificationItem item = ni;
                    Border nb = new Border
                    {
                        Background = AppTheme.Brush(pal.InputBg),
                        BorderBrush = AppTheme.Brush(NotificationService.IsDismissed(item.Id) ? pal.CardBorder : pal.AccentBlue),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(10, 7, 10, 7),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    StackPanel nbSp = new StackPanel();
                    nbSp.Children.Add(new TextBlock
                    {
                        Text = item.Title,
                        FontSize = 12.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = AppTheme.Brush(pal.TextPrimary)
                    });
                    if (!string.IsNullOrEmpty(item.Message))
                    {
                        nbSp.Children.Add(new TextBlock
                        {
                            Text = item.Message,
                            FontSize = 11.5,
                            Foreground = AppTheme.Brush(pal.TextSecondary),
                            TextWrapping = TextWrapping.Wrap,
                            Margin = new Thickness(0, 2, 0, 0)
                        });
                    }
                    nb.Child = nbSp;
                    nCardSp.Children.Add(nb);
                }
            }
            notifCard.Child = nCardSp;
            return notifCard;
        }

        // ===== 12. SETTINGS & INLINE UPDATES =====
        private UIElement BuildSettingsSection()
        {
            ThemePalette pal = AppTheme.Current;
            UpdateSettingsState st = UpdateService.State;
            StackPanel sp = new StackPanel { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الإعدادات", "مظهر لوحة التحكم وخيارات التشغيل وفحص التحديثات", pal));

            Border optCard = PanelCard(pal);
            StackPanel optSp = new StackPanel();

            WrapPanel sBtns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            Button arNowBtn = AppEnv.MakeStyledButton("تفعيل اللغة العربية في النظام", "#6E40C9", "#FFFFFF", 12, new Thickness(14, 8, 14, 8), null, 36);
            arNowBtn.Margin = new Thickness(0, 4, 8, 4);
            arNowBtn.Click += delegate
            {
                RunBg("Arabic", delegate
                {
                    AppEnv.RunAdb("root", 10000);
                    Thread.Sleep(1500);
                    AppEnv.RunAdb("wait-for-device", 20000);
                    string o = AppEnv.RunAdb("shell \"setprop persist.sys.locale ar-EG; settings put system system_locales ar-EG; setprop ctl.restart zygote\"", 20000);
                    return "Locale=" + AppEnv.RunAdb("shell getprop persist.sys.locale", 10000) + " (" + o + ")";
                });
            };
            sBtns.Children.Add(arNowBtn);

            Button themeBtn = AppEnv.MakeStyledButton(pal.IsLight ? "المظهر الداكن" : "المظهر الفاتح", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 36);
            themeBtn.Margin = new Thickness(0, 4, 8, 4);
            themeBtn.Click += delegate { ToggleTheme(); };
            sBtns.Children.Add(themeBtn);

            Button exitBtn = AppEnv.MakeStyledButton("⏻  قفل وإغلاق البرنامج", "#DA3633", "#FFFFFF", 12, new Thickness(14, 8, 14, 8), null, 36);
            exitBtn.Margin = new Thickness(0, 4, 0, 4);
            exitBtn.Click += delegate { ExitEmulatorAndProgram(); };
            sBtns.Children.Add(exitBtn);

            optSp.Children.Add(sBtns);
            optCard.Child = optSp;
            sp.Children.Add(optCard);

            Border magnificationCard = PanelCard(pal);
            StackPanel magnificationSp = new StackPanel();
            magnificationSp.Children.Add(new TextBlock
            {
                Text = "إمكانية الوصول",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 8)
            });
            CheckBox magnificationCheck = new CheckBox
            {
                Content = "تفعيل تكبير الشاشة في أندرويد",
                IsChecked = st.ScreenMagnificationEnabled,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                FontSize = 12.5
            };
            Action<bool> setMagnification = delegate(bool enabled)
            {
                UpdateService.SetScreenMagnificationEnabled(enabled);
                RunBg("تكبير الشاشة", delegate
                {
                    if (!AppEnv.IsEmulatorRunning()) return "تم حفظ الإعداد وسيُطبق عند تشغيل المحاكي.";
                    string result = AppEnv.SetGuestScreenMagnification(enabled);
                    if (AppEnv.IsAdbFailure(result)) return "ERROR: تعذّر تطبيق الإعداد: " + result;
                    return enabled
                        ? "تم التفعيل. انقر ثلاث مرات على الشاشة للتكبير."
                        : "تم إيقاف تكبير الشاشة.";
                });
            };
            magnificationCheck.Checked += delegate { setMagnification(true); };
            magnificationCheck.Unchecked += delegate { setMagnification(false); };
            magnificationSp.Children.Add(magnificationCheck);
            magnificationSp.Children.Add(new TextBlock
            {
                Text = "بعد التفعيل، انقر ثلاث مرات على الشاشة للتكبير، واستخدم إصبعين لتحريكها. انقر ثلاث مرات مجدداً لإيقاف التكبير.",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 0)
            });
            magnificationCard.Child = magnificationSp;
            sp.Children.Add(magnificationCard);

            sp.Children.Add(BuildNotificationsCard(pal));

            // Inline Updates Card (Inside Settings, no extra window, supports Mandatory Update)
            Border updCard = PanelCard(pal);
            if (_mandatoryUpdateLock)
            {
                updCard.BorderBrush = AppTheme.Brush(pal.AccentOrange);
                updCard.BorderThickness = new Thickness(1.5);
            }
            StackPanel uSp = new StackPanel();
            uSp.Children.Add(new TextBlock
            {
                Text = _mandatoryUpdateLock ? "⚠  التحديثات (تحديث إجباري مطلوب)" : "التحديثات",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(_mandatoryUpdateLock ? pal.AccentOrange : pal.AccentBlue),
                Margin = new Thickness(0, 0, 0, 10)
            });

            Grid infoGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 4; r++) infoGrid.RowDefinitions.Add(new RowDefinition());

            string lastChecked = string.IsNullOrEmpty(st.LastCheckedAt) ? "لم يتم الفحص بعد" : FormatUpdateIsoDate(st.LastCheckedAt);
            string latestText = _inlineUpdateInfo != null
                ? ("\u200ev" + _inlineUpdateInfo.Version + " (build " + _inlineUpdateInfo.VersionCode + ")\u200e")
                : "—";
            string statusHex = string.IsNullOrEmpty(_inlineUpdateStatusColor) ? pal.TextMuted : _inlineUpdateStatusColor;

            Action<int, string, string, string> addInfoRow = delegate(int rowIdx, string k, string v, string colorHex)
            {
                TextBlock tk = new TextBlock { Text = k, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.TextMuted), Margin = new Thickness(0, 2, 0, 2) };
                TextBlock tv = new TextBlock { Text = v, FontSize = 12, Foreground = AppTheme.Brush(colorHex), Margin = new Thickness(0, 2, 0, 2), TextWrapping = TextWrapping.Wrap };
                Grid.SetRow(tk, rowIdx); Grid.SetColumn(tk, 0);
                Grid.SetRow(tv, rowIdx); Grid.SetColumn(tv, 2);
                infoGrid.Children.Add(tk);
                infoGrid.Children.Add(tv);
            };

            addInfoRow(0, "الإصدار الحالي:", "\u200ev" + UpdateConfig.CurrentVersion + " (build " + UpdateConfig.CurrentVersionCode + ")\u200e", pal.TextPrimary);
            addInfoRow(1, "أحدث إصدار:", latestText, pal.AccentGreen);
            addInfoRow(2, "آخر فحص:", lastChecked, pal.TextMuted);
            addInfoRow(3, "الحالة:", _inlineUpdateStatusText, statusHex);
            uSp.Children.Add(infoGrid);

            _inlineDlProgressBar = null;
            _inlineDlDetailBlock = null;
            if (_inlineUpdateDownloading)
            {
                _inlineDlProgressBar = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = Math.Max(0, Math.Min(100, _inlineDownloadPct)),
                    Height = 10,
                    Margin = new Thickness(0, 2, 0, 4)
                };
                uSp.Children.Add(_inlineDlProgressBar);
                _inlineDlDetailBlock = new TextBlock
                {
                    Text = _inlineDownloadDetail,
                    FontSize = 11.5,
                    Foreground = AppTheme.Brush(pal.TextMuted),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                uSp.Children.Add(_inlineDlDetailBlock);
            }

            WrapPanel uBtns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 8) };
            Button checkBtn = AppEnv.MakeStyledButton(_inlineUpdateChecking ? "جاري الفحص..." : "🔍  فحص التحديثات الآن", "#1F6FEB", "#FFFFFF", 12, new Thickness(14, 8, 14, 8), null, 36);
            checkBtn.IsEnabled = !_inlineUpdateChecking && !_inlineUpdateDownloading;
            checkBtn.Margin = new Thickness(0, 4, 8, 4);
            checkBtn.Click += delegate { StartInlineUpdateCheck(); };
            uBtns.Children.Add(checkBtn);

            if (_inlineUpdateReadyToInstall && !string.IsNullOrEmpty(_inlineDownloadedPath))
            {
                Button installBtn = AppEnv.MakeStyledButton("✓  تثبيت التحديث وإعادة التشغيل", "#238636", "#FFFFFF", 12, new Thickness(14, 8, 14, 8), null, 36);
                installBtn.Margin = new Thickness(0, 4, 8, 4);
                installBtn.Click += delegate
                {
                    try { UpdateDownloader.InstallAndRestart(_inlineDownloadedPath); }
                    catch (Exception ex) { ApplyInlineUpdateCheckResult(null, ex.Message); }
                };
                uBtns.Children.Add(installBtn);
            }
            else if (_inlineUpdateInfo != null && _inlineUpdateInfo.HasUpdate)
            {
                Button dlBtn = AppEnv.MakeStyledButton(
                    _inlineUpdateDownloading ? "جاري التحميل..." : (_inlineUpdateInfo.IsMandatory ? "⬇  تحميل التحديث الإجباري الآن" : "⬇  تحميل التحديث"),
                    _inlineUpdateInfo.IsMandatory ? "#D97706" : "#238636",
                    "#FFFFFF", 12, new Thickness(14, 8, 14, 8), null, 36);
                dlBtn.IsEnabled = !_inlineUpdateDownloading;
                dlBtn.Margin = new Thickness(0, 4, 8, 4);
                dlBtn.Click += delegate { StartInlineUpdateDownload(); };
                uBtns.Children.Add(dlBtn);
            }

            if (_inlineUpdateDownloading && _inlineDownloader != null)
            {
                Button cancelBtn = AppEnv.MakeStyledButton("إلغاء", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 36);
                cancelBtn.Margin = new Thickness(0, 4, 0, 4);
                cancelBtn.Click += delegate { if (_inlineDownloader != null) _inlineDownloader.Cancel(); };
                uBtns.Children.Add(cancelBtn);
            }
            uSp.Children.Add(uBtns);

            if (_inlineUpdateInfo != null && _inlineUpdateInfo.HasUpdate)
            {
                Border notesBox = new Border
                {
                    Background = AppTheme.Brush(pal.InputBg),
                    BorderBrush = AppTheme.Brush(pal.CardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                StackPanel nSp = new StackPanel();
                nSp.Children.Add(new TextBlock
                {
                    Text = "تفاصيل الإصدار: " + _inlineUpdateInfo.Title + (_inlineUpdateInfo.FileSizeBytes > 0 ? "  ·  " + DownloadProgress.FormatBytesAr(_inlineUpdateInfo.FileSizeBytes) : ""),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = AppTheme.Brush(pal.AccentBlue),
                    Margin = new Thickness(0, 0, 0, 4)
                });
                foreach (string note in _inlineUpdateInfo.ReleaseNotesList)
                {
                    nSp.Children.Add(new TextBlock
                    {
                        Text = "• " + note,
                        FontSize = 11.5,
                        Foreground = AppTheme.Brush(pal.TextSecondary),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 1, 0, 1)
                    });
                }
                notesBox.Child = nSp;
                uSp.Children.Add(notesBox);
            }

            CheckBox autoUpdChk = new CheckBox
            {
                Content = "فحص التحديثات تلقائياً عند فتح التطبيق",
                IsChecked = st.AutoCheckEnabled,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                FontSize = 12
            };
            autoUpdChk.Checked += delegate { UpdateService.SetAutoCheck(true); };
            autoUpdChk.Unchecked += delegate { UpdateService.SetAutoCheck(false); };
            uSp.Children.Add(autoUpdChk);

            updCard.Child = uSp;
            sp.Children.Add(updCard);
            return sp;
        }

        // ===== 13. HELP & APP INFO =====
        private UIElement BuildHelpSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("مساعدة", "معلومات المبرمج والتطبيق والتواصل المباشر", pal));

            // Programmer Brand Card (ibrix + custom logo)
            Border devCard = PanelCard(pal);
            Grid devGrid = new Grid();
            devGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            devGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            devGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            ImageSource logoSrc = AppEnv.LoadEmbeddedLogo();
            if (logoSrc != null)
            {
                Image logoImg = new Image { Source = logoSrc, Height = 58, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                Border logoBadge = new Border
                {
                    Background = Brushes.White,
                    BorderBrush = AppTheme.Brush(pal.CardBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12, 8, 12, 8),
                    Child = logoImg,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(logoBadge, 0);
                devGrid.Children.Add(logoBadge);
            }

            StackPanel devText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            devText.Children.Add(new TextBlock
            {
                Text = AppEnv.AppName + "  v" + UpdateConfig.CurrentVersion,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.Brush(pal.TextPrimary),
                FlowDirection = FlowDirection.LeftToRight,
                HorizontalAlignment = HorizontalAlignment.Left
            });
            devText.Children.Add(new TextBlock
            {
                Text = "تطوير وبرمجة: " + AppEnv.DeveloperName,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.Brush(pal.AccentGreen),
                Margin = new Thickness(0, 4, 0, 0)
            });
            devText.Children.Add(new TextBlock
            {
                Text = "لوحة تحكم عربية متكاملة لإدارة محاكي أندرويد 17 بكفاءة وسرعة عالية.",
                FontSize = 12,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            Grid.SetColumn(devText, 2);
            devGrid.Children.Add(devText);
            devCard.Child = devGrid;
            sp.Children.Add(devCard);

            Border waCard = new Border
            {
                Background = AppTheme.Brush(pal.WhatsAppCardBg),
                BorderBrush = AppTheme.Brush(pal.WhatsAppBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel wSp = new StackPanel();
            wSp.Children.Add(new TextBlock { Text = "التواصل والدعم الفني عبر واتساب", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.WhatsAppBtnFg), Margin = new Thickness(0, 0, 0, 10) });

            WrapPanel wRow = new WrapPanel { Orientation = Orientation.Horizontal };
            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(24));
            waContent.Children.Add(new TextBlock { Text = "تواصل عبر واتساب", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
            Button waBtn = AppEnv.MakeStyledButton(waContent, "#1F9D55", "#FFFFFF", 13, new Thickness(18, 9, 18, 9), null, 46);
            waBtn.MinWidth = 220;
            waBtn.ToolTip = "التواصل عبر واتساب";
            waBtn.Margin = new Thickness(0, 2, 0, 2);
            waBtn.Click += delegate { AppEnv.OpenWhatsApp(); };
            wRow.Children.Add(waBtn);

            wSp.Children.Add(wRow);
            waCard.Child = wSp;
            sp.Children.Add(waCard);

            Border mailCard = PanelCard(pal);
            StackPanel mSp = new StackPanel();
            mSp.Children.Add(new TextBlock { Text = "التواصل عبر البريد الإلكتروني", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.AccentBlue), Margin = new Thickness(0, 0, 0, 10) });

            WrapPanel mRow = new WrapPanel { Orientation = Orientation.Horizontal };
            StackPanel mailContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            mailContent.Children.Add(AppEnv.MakeGmailIcon(24));
            mailContent.Children.Add(new TextBlock { Text = "راسلنا عبر Gmail", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
            Button mailBtn = AppEnv.MakeStyledButton(mailContent, "#D93025", "#FFFFFF", 13, new Thickness(18, 9, 18, 9), null, 46);
            mailBtn.MinWidth = 220;
            mailBtn.ToolTip = "إرسال رسالة بريد إلكتروني";
            mailBtn.Margin = new Thickness(0, 2, 0, 2);
            mailBtn.Click += delegate { AppEnv.OpenEmail(); };
            mRow.Children.Add(mailBtn);

            mSp.Children.Add(mRow);
            mailCard.Child = mSp;
            sp.Children.Add(mailCard);

            return sp;
        }
    }
}
