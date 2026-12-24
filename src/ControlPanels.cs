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
        private ComboBox _avdCombo;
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
        private StackPanel _secondaryListHost;
        private WrapPanel _arrangementPreviewHost;

        private ComboBox _bootCombo;
        private ComboBox _gpuCombo;

        private void RenderActiveSection()
        {
            if (_sectionHost == null) return;
            _avdCombo = null;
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
                case 12: _sectionHost.Content = BuildSettingsSection(); break;
                case 13: _sectionHost.Content = BuildHelpSection(); break;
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

        // ===== 0. DISPLAYS & LAUNCH (Matches Extended Controls Displays + Arrangement Layout) =====
        private UIElement BuildDisplaysSection()
        {
            ThemePalette pal = AppTheme.Current;
            UpdateSettingsState st = UpdateService.State;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Main 2-column area
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Apply button

            Grid cols = new Grid();
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });

            // LEFT/RIGHT PRIMARY CONFIG COLUMN
            StackPanel leftCol = new StackPanel();
            leftCol.Children.Add(SectionHeader("الشاشة الرئيسية والتشغيل", "إعداد الجهاز الافتراضي ودقة العرض وحجم نافذة المحاكي والشاشات الثانوية", pal));

            // AVD + Boot + GPU compact card
            Border avdCard = PanelCard(pal);
            StackPanel avdSp = new StackPanel();
            avdSp.Children.Add(FieldLabel("الجهاز الافتراضي (AVD)", pal));
            Grid avdRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            avdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _avdCombo = DarkLightCombo(FlowDirection.LeftToRight, pal);
            foreach (string a in _cachedAvds) _avdCombo.Items.Add(a);
            if (_avdCombo.Items.Count > 0) _avdCombo.SelectedIndex = Math.Min(_savedAvdIndex, _avdCombo.Items.Count - 1);
            _avdCombo.SelectionChanged += delegate { if (_avdCombo.SelectedIndex >= 0) _savedAvdIndex = _avdCombo.SelectedIndex; };
            Grid.SetColumn(_avdCombo, 0);
            avdRow.Children.Add(_avdCombo);

            Button refAvdBtn = AppEnv.MakeStyledButton("تحديث", pal.NeutralBtnBg, pal.NeutralBtnFg, 12, new Thickness(14, 5, 14, 5), pal.NeutralBtnBorder, 34);
            refAvdBtn.Click += delegate { RefreshAvdsAsync(); };
            Grid.SetColumn(refAvdBtn, 2);
            avdRow.Children.Add(refAvdBtn);
            avdSp.Children.Add(avdRow);

            Grid bootGpu = new Grid();
            bootGpu.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bootGpu.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            bootGpu.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel bootCol = new StackPanel();
            bootCol.Children.Add(FieldLabel("وضع الإقلاع (Boot)", pal));
            _bootCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            _bootCombo.Items.Add("Quick Boot (سريع)");
            _bootCombo.Items.Add("Cold Boot (بارد)");
            _bootCombo.SelectedIndex = _savedBootIndex;
            _bootCombo.SelectionChanged += delegate { if (_bootCombo.SelectedIndex >= 0) _savedBootIndex = _bootCombo.SelectedIndex; };
            bootCol.Children.Add(_bootCombo);
            Grid.SetColumn(bootCol, 0);
            bootGpu.Children.Add(bootCol);

            StackPanel gpuCol = new StackPanel();
            gpuCol.Children.Add(FieldLabel("معالج الرسوميات (GPU)", pal));
            _gpuCombo = DarkLightCombo(FlowDirection.LeftToRight, pal);
            _gpuCombo.Items.Add("auto");
            _gpuCombo.Items.Add("host");
            _gpuCombo.Items.Add("swiftshader_indirect");
            _gpuCombo.SelectedIndex = _savedGpuIndex;
            _gpuCombo.SelectionChanged += delegate { if (_gpuCombo.SelectedIndex >= 0) _savedGpuIndex = _gpuCombo.SelectedIndex; };
            gpuCol.Children.Add(_gpuCombo);
            Grid.SetColumn(gpuCol, 2);
            bootGpu.Children.Add(gpuCol);

            avdSp.Children.Add(bootGpu);
            avdCard.Child = avdSp;
            leftCol.Children.Add(avdCard);

            // Primary Display & Window Size card
            Border dispCard = PanelCard(pal);
            StackPanel dispSp = new StackPanel();

            dispSp.Children.Add(FieldLabel("الشاشة الافتراضية (Primary display)", pal));
            _dispPresetCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            _dispPresetCombo.Items.Add("الافتراضي — 1080×2400 (420dpi)");
            _dispPresetCombo.Items.Add("قياسي خفيف — 720×1600 (320dpi)");
            _dispPresetCombo.Items.Add("تابلت — 1600×2560 (320dpi)");
            _dispPresetCombo.Items.Add("سطح مكتب — 1920×1080 (240dpi)");
            _dispPresetCombo.Items.Add("دقة مخصصة");
            int dIdx = Array.IndexOf(DispKeys, st.EmulatorDisplayPreset);
            _dispPresetCombo.SelectedIndex = dIdx >= 0 ? dIdx : 0;
            _dispPresetCombo.Margin = new Thickness(0, 0, 0, 10);
            dispSp.Children.Add(_dispPresetCombo);

            _customDispPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 10),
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
            _customDispPanel.Children.Add(_customDispDpiBox);
            dispSp.Children.Add(_customDispPanel);

            // Window size preset + Drag slider
            dispSp.Children.Add(FieldLabel("حجم نافذة المحاكي (أندرويد 17)", pal));
            _sizePresetCombo = DarkLightCombo(FlowDirection.RightToLeft, pal);
            _sizePresetCombo.Items.Add("القياسي - شاشة أندرويد 17 (~85%)");
            _sizePresetCombo.Items.Add("هاتف صغير (~62%)");
            _sizePresetCombo.Items.Add("متوسط (~78%)");
            _sizePresetCombo.Items.Add("كبير (~92%)");
            _sizePresetCombo.Items.Add("ملء الشاشة (100%)");
            _sizePresetCombo.Items.Add("حسب شريط السحب (%)");
            _sizePresetCombo.Items.Add("حجم مخصص (بكسل)");
            int sIdx = Array.IndexOf(SizeKeys, st.EmulatorSizePreset);
            _sizePresetCombo.SelectedIndex = sIdx >= 0 ? sIdx : 0;
            _sizePresetCombo.Margin = new Thickness(0, 0, 0, 8);
            dispSp.Children.Add(_sizePresetCombo);

            Grid sliderRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            sliderRow.Children.Add(new TextBlock { Text = "سحب لتغيير الحجم:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center });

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
            dispSp.Children.Add(sliderRow);

            _customSizePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 4, 0, 6),
                Visibility = (_sizePresetCombo.SelectedIndex == 6) ? Visibility.Visible : Visibility.Collapsed
            };
            _customSizePanel.Children.Add(new TextBlock { Text = "العرض:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            _customEmuWBox = MakeSmallNumBox(st.CustomEmuWidth.ToString(), pal);
            _customSizePanel.Children.Add(_customEmuWBox);
            _customSizePanel.Children.Add(new TextBlock { Text = "× الارتفاع:", FontSize = 11.5, Foreground = AppTheme.Brush(pal.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 6, 0) });
            _customEmuHBox = MakeSmallNumBox(st.CustomEmuHeight.ToString(), pal);
            _customSizePanel.Children.Add(_customEmuHBox);
            dispSp.Children.Add(_customSizePanel);

            dispCard.Child = dispSp;
            leftCol.Children.Add(dispCard);

            // Secondary Displays Card (Just like "Add secondary display (Max 3)")
            Border secCard = PanelCard(pal);
            StackPanel secSp = new StackPanel();
            Button addSecBtn = AppEnv.MakeStyledButton("⊞  إضافة شاشة ثانوية (بحد أقصى 3)", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(12, 9, 12, 9), pal.CardBorder, 38);
            addSecBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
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
            secSp.Children.Add(addSecBtn);

            _secondaryListHost = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            secSp.Children.Add(_secondaryListHost);
            secCard.Child = secSp;
            leftCol.Children.Add(secCard);

            Grid.SetColumn(leftCol, 0);
            cols.Children.Add(leftCol);

            // RIGHT/ARRANGEMENT PREVIEW COLUMN (Exact match to screenshot's Arrangement card)
            StackPanel rightCol = new StackPanel();
            rightCol.Children.Add(SectionHeader("ترتيب الشاشات (Arrangement)", "معاينة حية للشاشة الأساسية والشاشات الإضافية", pal));

            Border arrBox = new Border
            {
                Background = AppTheme.Brush(pal.ArrangementBg),
                BorderBrush = AppTheme.Brush(pal.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18),
                MinHeight = 420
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
                Text = "هذه معاينة تخطيطية. اضغط على «تطبيق التغييرات» لتطبيق الإعدادات على نافذة المحاكي.",
                FontSize = 11.5,
                Foreground = AppTheme.Brush(pal.TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(8, 14, 8, 0)
            };
            Grid.SetRow(simNote, 1);
            arrGrid.Children.Add(simNote);

            arrBox.Child = arrGrid;
            rightCol.Children.Add(arrBox);
            Grid.SetColumn(rightCol, 2);
            cols.Children.Add(rightCol);

            Grid.SetRow(cols, 0);
            root.Children.Add(cols);

            // Bottom Apply Changes Button
            StackPanel applyRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0) };
            Button applyBtn = AppEnv.MakeStyledButton("تطبيق التغييرات", "#238636", "#FFFFFF", 13, new Thickness(22, 9, 22, 9), null, 38);
            applyBtn.Click += delegate
            {
                SaveDisplaysFromUi();
                ApplyAllDisplayChanges();
            };
            applyRow.Children.Add(applyBtn);

            Button rotateBtn = AppEnv.MakeStyledButton("⟳  تدوير الشاشة 90°", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(16, 9, 16, 9), pal.NeutralBtnBorder, 38);
            rotateBtn.Margin = new Thickness(10, 0, 0, 0);
            rotateBtn.Click += delegate { RunBg("Rotate", delegate { return AppEnv.RunEmu("rotate", 8000); }); };
            applyRow.Children.Add(rotateBtn);

            Grid.SetRow(applyRow, 1);
            root.Children.Add(applyRow);

            // Wire live events
            _dispPresetCombo.SelectionChanged += delegate
            {
                _customDispPanel.Visibility = (_dispPresetCombo.SelectedIndex == 4) ? Visibility.Visible : Visibility.Collapsed;
                SaveDisplaysFromUi();
                RefreshArrangementPreview();
            };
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
                SaveDisplaysFromUi();
                if (AppEnv.IsEmulatorRunning()) ApplySelectedWindowSize(false);
            };
            _sizeSlider.ValueChanged += delegate
            {
                int val = (int)Math.Round(_sizeSlider.Value);
                _sizeSliderLbl.Text = "\u200e" + val + "%\u200e";
                if (_suppressSizeEvents) return;
                _suppressSizeEvents = true;
                _sizePresetCombo.SelectedIndex = 5;
                _customSizePanel.Visibility = Visibility.Collapsed;
                _suppressSizeEvents = false;
                SaveDisplaysFromUi();
                if (AppEnv.IsEmulatorRunning()) ApplySelectedWindowSize(false);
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
            if (_sizePresetCombo == null || _dispPresetCombo == null) return;
            string sKey = (_sizePresetCombo.SelectedIndex >= 0 && _sizePresetCombo.SelectedIndex < SizeKeys.Length) ? SizeKeys[_sizePresetCombo.SelectedIndex] : "default";
            string dKey = (_dispPresetCombo.SelectedIndex >= 0 && _dispPresetCombo.SelectedIndex < DispKeys.Length) ? DispKeys[_dispPresetCombo.SelectedIndex] : "default";
            int pct = (_sizeSlider != null) ? (int)Math.Round(_sizeSlider.Value) : UpdateService.State.EmulatorScalePercent;
            int cw = ParseIntOr(_customEmuWBox != null ? _customEmuWBox.Text : "", UpdateService.State.CustomEmuWidth);
            int ch = ParseIntOr(_customEmuHBox != null ? _customEmuHBox.Text : "", UpdateService.State.CustomEmuHeight);
            int dw = ParseIntOr(_customDispWBox != null ? _customDispWBox.Text : "", UpdateService.State.CustomDispWidth);
            int dh = ParseIntOr(_customDispHBox != null ? _customDispHBox.Text : "", UpdateService.State.CustomDispHeight);
            int dd = ParseIntOr(_customDispDpiBox != null ? _customDispDpiBox.Text : "", UpdateService.State.CustomDispDpi);
            UpdateService.SaveEmulatorSettings(sKey, pct, cw, ch, dKey, dw, dh, dd, _savedAutoMax);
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
            sp.Children.Add(SectionHeader("الشبكة الخلوية والواي فاي (Cellular & Wi-Fi)", "التحكم في سرعة الشبكة وقوة الإشارة وحالة التجوال والبيانات", pal));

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
            sp.Children.Add(SectionHeader("البطارية والطاقة (Battery)", "التحكم في نسبة الشحن وحالة الشاحن وصحة البطارية", pal));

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
            sp.Children.Add(SectionHeader("الموقع الجغرافي (Location / GPS)", "إرسال إحداثيات GPS مباشرة إلى المحاكي", pal));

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
            sp.Children.Add(SectionHeader("الهاتف والرسائل (Phone & SMS)", "محاكاة المكالمات الواردة وإرسال رسائل SMS إلى المحاكي", pal));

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
            sp.Children.Add(SectionHeader("لوحة الأزرار والتحكم (Directional pad & Keys)", "التحكم في أزرار التنقل والنظام والصوت والدوران عن بُعد", pal));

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
            sp.Children.Add(SectionHeader("الميكروفون والصوت (Microphone & Audio)", "تفعيل أو تعطيل إدخال ميكروفون الكمبيوتر والتحكم بالصوت", pal));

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
            sp.Children.Add(SectionHeader("البصمة والأمان (Fingerprint)", "محاكاة لمس مستشعر البصمة أثناء التسجيل أو التحقق داخل التطبيقات", pal));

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
            sp.Children.Add(SectionHeader("المستشعرات الافتراضية (Virtual sensors)", "ضبط الإضاءة والقرب والحرارة والاتجاه (Accelerometer)", pal));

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
            sp.Children.Add(SectionHeader("تقرير الأخطاء وسجل العمليات (Bug report & Logs)", "سجل العمليات الحي، فحص أجهزة ADB، وتصدير تقارير النظام", pal));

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
            sp.Children.Add(SectionHeader("اللقطات السريعة (Snapshots)", "حفظ حالة المحاكي الحالية أو استعادتها فوراً", pal));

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
            sp.Children.Add(SectionHeader("التسجيل وتثبيت التطبيقات (Record & APK)", "التقاط صور الشاشة وتسجيل الفيديو وتثبيت ملفات APK", pal));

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

            rBtns.Children.Add(ssBtn); rBtns.Children.Add(recBtn); rBtns.Children.Add(openFolderBtn);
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

        // ===== 12. SETTINGS & UPDATES =====
        private UIElement BuildSettingsSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("الإعدادات والتحديثات (Settings)", "خيارات التشغيل واللغة العربية والمظهر وإدارة التحديثات", pal));

            Border optCard = PanelCard(pal);
            StackPanel optSp = new StackPanel();

            CheckBox autoMaxChk = new CheckBox { Content = "تطبيق حجم الشاشة المختار تلقائياً عند التشغيل (أندرويد 17)", IsChecked = _savedAutoMax, Foreground = AppTheme.Brush(pal.AccentGreen), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 6) };
            autoMaxChk.Checked += delegate { _savedAutoMax = true; UpdateService.SaveEmulatorSettings(UpdateService.State.EmulatorSizePreset, UpdateService.State.EmulatorScalePercent, UpdateService.State.CustomEmuWidth, UpdateService.State.CustomEmuHeight, UpdateService.State.EmulatorDisplayPreset, UpdateService.State.CustomDispWidth, UpdateService.State.CustomDispHeight, UpdateService.State.CustomDispDpi, true); };
            autoMaxChk.Unchecked += delegate { _savedAutoMax = false; UpdateService.SaveEmulatorSettings(UpdateService.State.EmulatorSizePreset, UpdateService.State.EmulatorScalePercent, UpdateService.State.CustomEmuWidth, UpdateService.State.CustomEmuHeight, UpdateService.State.EmulatorDisplayPreset, UpdateService.State.CustomDispWidth, UpdateService.State.CustomDispHeight, UpdateService.State.CustomDispDpi, false); };

            CheckBox directLaunchChk = new CheckBox { Content = "تشغيل المحاكي مباشرة عند فتح أيقونة التطبيق وإظهار زر الثلاث نقاط (•••) يمين المحاكي", IsChecked = !UpdateService.State.DisableDirectEmulatorLaunch, Foreground = AppTheme.Brush(pal.AccentGreen), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 6) };
            directLaunchChk.Checked += delegate { UpdateService.SetDisableDirectEmulatorLaunch(false); };
            directLaunchChk.Unchecked += delegate { UpdateService.SetDisableDirectEmulatorLaunch(true); };

            CheckBox suppressEmuUiChk = new CheckBox { Content = "إلغاء شاشة إعدادات المحاكي المدمجة والشريط الجانبي (استخدام لوحة التحكم العربية فقط)", IsChecked = !UpdateService.State.AllowBuiltInEmuSettings, Foreground = AppTheme.Brush(pal.AccentOrange), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 6) };
            suppressEmuUiChk.Checked += delegate { UpdateService.SetAllowBuiltInEmuSettings(false); AppEnv.EnforceEmulatorFullScreenAndSuppressSettings(true); };
            suppressEmuUiChk.Unchecked += delegate { UpdateService.SetAllowBuiltInEmuSettings(true); };

            CheckBox noSkinChk = new CheckBox { Content = "إخفاء إطار الهاتف (-no-skin) لتوافق أفضل مع جميع الشاشات", IsChecked = _savedNoSkin, Foreground = AppTheme.Brush(pal.AccentBlue), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 6) };
            noSkinChk.Checked += delegate { _savedNoSkin = true; }; noSkinChk.Unchecked += delegate { _savedNoSkin = false; };

            CheckBox arabicChk = new CheckBox { Content = "تشغيل اللغة العربية تلقائياً داخل المحاكي (ar-EG)", IsChecked = _savedArabic, Foreground = AppTheme.Brush(pal.AccentPurple), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 6) };
            arabicChk.Checked += delegate { _savedArabic = true; }; arabicChk.Unchecked += delegate { _savedArabic = false; };

            CheckBox wipeChk = new CheckBox { Content = "مسح البيانات عند التشغيل القادم (-wipe-data)", IsChecked = _savedWipe, Foreground = AppTheme.Brush(pal.AccentOrange), FontSize = 12.5, Margin = new Thickness(0, 4, 0, 8) };
            wipeChk.Checked += delegate { _savedWipe = true; }; wipeChk.Unchecked += delegate { _savedWipe = false; };

            optSp.Children.Add(autoMaxChk); optSp.Children.Add(directLaunchChk); optSp.Children.Add(suppressEmuUiChk); optSp.Children.Add(noSkinChk); optSp.Children.Add(arabicChk); optSp.Children.Add(wipeChk);

            WrapPanel sBtns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            Button arNowBtn = AppEnv.MakeStyledButton("🌐  تفعيل العربية الآن (ar-EG)", "#6E40C9", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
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

            Button themeBtn = AppEnv.MakeStyledButton(pal.IsLight ? "🌙  التبديل للوضع الداكن" : "☀  التبديل للوضع الفاتح", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 38);
            themeBtn.Margin = new Thickness(0, 4, 8, 4);
            themeBtn.Click += delegate { ToggleTheme(); };
            sBtns.Children.Add(themeBtn);

            Button updBtn = AppEnv.MakeStyledButton("⟳  إدارة التحديثات", "#1F6FEB", "#FFFFFF", 12.5, new Thickness(14, 8, 14, 8), null, 38);
            updBtn.Margin = new Thickness(0, 4, 0, 4);
            updBtn.Click += delegate
            {
                UpdateScreen screen = new UpdateScreen(this);
                screen.ShowDialog();
            };
            sBtns.Children.Add(updBtn);

            optSp.Children.Add(sBtns);
            optCard.Child = optSp;
            sp.Children.Add(optCard);
            return sp;
        }

        // ===== 13. HELP & APP INFO =====
        private UIElement BuildHelpSection()
        {
            ThemePalette pal = AppTheme.Current;
            StackPanel sp = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(SectionHeader("المساعدة ومعلومات التطبيق (Help & About)", "نبذة عن التطبيق والتواصل والدعم الفني", pal));

            Border infoCard = PanelCard(pal);
            StackPanel iSp = new StackPanel();
            iSp.Children.Add(new TextBlock { Text = AppEnv.AppName + "  v" + UpdateConfig.CurrentVersion, FontSize = 17, FontWeight = FontWeights.Bold, Foreground = AppTheme.Brush(pal.TextPrimary), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Right });
            iSp.Children.Add(new TextBlock
            {
                Text = "لوحة تحكم متكاملة وسريعة لإدارة وتشغيل محاكي أندرويد، تدعم التحكم في الشاشات والدقة، الشبكة، البطارية، الموقع الجغرافي، الهاتف والرسائل، أزرار التنقل، الميكروفون، البصمة، المستشعرات، اللقطات السريعة، تسجيل الفيديو، وتثبيت ملفات APK.",
                FontSize = 12.5,
                Foreground = AppTheme.Brush(pal.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20,
                Margin = new Thickness(0, 8, 0, 0)
            });
            infoCard.Child = iSp;
            sp.Children.Add(infoCard);

            Border waCard = new Border
            {
                Background = AppTheme.Brush(pal.WhatsAppCardBg),
                BorderBrush = AppTheme.Brush(pal.WhatsAppBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14)
            };
            StackPanel wSp = new StackPanel();
            wSp.Children.Add(new TextBlock { Text = "التواصل والدعم الفني عبر واتساب", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.Brush(pal.WhatsAppBtnFg), Margin = new Thickness(0, 0, 0, 10) });

            WrapPanel wRow = new WrapPanel { Orientation = Orientation.Horizontal };
            StackPanel waContent = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            waContent.Children.Add(AppEnv.MakeWhatsAppIcon(19));
            waContent.Children.Add(new TextBlock { Text = "  " + AppEnv.WhatsAppDisplay, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            Button waBtn = AppEnv.MakeStyledButton(waContent, "#1F9D55", "#FFFFFF", 13, new Thickness(16, 8, 16, 8), null, 38);
            waBtn.Margin = new Thickness(0, 2, 8, 2);
            waBtn.Click += delegate { AppEnv.OpenWhatsApp(); };
            wRow.Children.Add(waBtn);

            Button copyBtn = AppEnv.MakeStyledButton("نسخ الرقم", pal.NeutralBtnBg, pal.NeutralBtnFg, 12.5, new Thickness(14, 8, 14, 8), pal.NeutralBtnBorder, 38);
            copyBtn.Margin = new Thickness(0, 2, 0, 2);
            copyBtn.Click += delegate
            {
                Clipboard.SetText(AppEnv.WhatsAppNumber);
                copyBtn.Content = "تم النسخ ✓";
            };
            wRow.Children.Add(copyBtn);
            wSp.Children.Add(wRow);
            waCard.Child = wSp;
            sp.Children.Add(waCard);

            return sp;
        }
    }
}
