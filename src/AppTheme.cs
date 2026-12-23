using System;
using System.Windows.Media;

namespace AndroidOsX.Updater
{
    public class ThemePalette
    {
        public bool IsLight { get; set; }
        public string WindowBg { get; set; }
        public string CardBg { get; set; }
        public string CardBorder { get; set; }
        public string InputBg { get; set; }
        public string LogBg { get; set; }
        public string LogFg { get; set; }
        public string TextPrimary { get; set; }
        public string TextSecondary { get; set; }
        public string TextMuted { get; set; }
        public string NeutralBtnBg { get; set; }
        public string NeutralBtnFg { get; set; }
        public string NeutralBtnBorder { get; set; }
        public string AccentBlue { get; set; }
        public string AccentGreen { get; set; }
        public string AccentPurple { get; set; }
        public string AccentOrange { get; set; }
        public string AccentRed { get; set; }
        public string StatusRunningBg { get; set; }
        public string StatusRunningFg { get; set; }
        public string StatusStoppedBg { get; set; }
        public string StatusStoppedFg { get; set; }
        public string BadgeBg { get; set; }
        public string InfoBadgeBg { get; set; }
        public string VerifyBadgeBg { get; set; }
        public string SuccessCardBg { get; set; }
        public string SuccessCardBorder { get; set; }
        public string SuccessText { get; set; }
        public string WarnCardBg { get; set; }
        public string WarnCardBorder { get; set; }
        public string ErrorCardBg { get; set; }
        public string ErrorCardBorder { get; set; }
        public string ErrorText { get; set; }
        public string WhatsAppCardBg { get; set; }
        public string WhatsAppBtnBg { get; set; }
        public string WhatsAppBtnFg { get; set; }
        public string WhatsAppBorder { get; set; }
        public string DropZoneBg { get; set; }
        public string ComboHoverBg { get; set; }
        public string ComboHoverFg { get; set; }
    }

    public static class AppTheme
    {
        public static readonly ThemePalette Dark = new ThemePalette
        {
            IsLight = false,
            WindowBg = "#121417",
            CardBg = "#1B1F24",
            CardBorder = "#30363D",
            InputBg = "#0D1117",
            LogBg = "#0D1117",
            LogFg = "#8B949E",
            TextPrimary = "#E6EDF3",
            TextSecondary = "#C9D1D9",
            TextMuted = "#8B949E",
            NeutralBtnBg = "#30363D",
            NeutralBtnFg = "#FFFFFF",
            NeutralBtnBorder = "#3D444D",
            AccentBlue = "#58A6FF",
            AccentGreen = "#7EE787",
            AccentPurple = "#D2A8FF",
            AccentOrange = "#F0883E",
            AccentRed = "#F85149",
            StatusRunningBg = "#163322",
            StatusRunningFg = "#7EE787",
            StatusStoppedBg = "#21262D",
            StatusStoppedFg = "#8B949E",
            BadgeBg = "#1B1F24",
            InfoBadgeBg = "#182B44",
            VerifyBadgeBg = "#2A2240",
            SuccessCardBg = "#112419",
            SuccessCardBorder = "#25D366",
            SuccessText = "#7EE787",
            WarnCardBg = "#2D1A12",
            WarnCardBorder = "#F0883E",
            ErrorCardBg = "#2B1416",
            ErrorCardBorder = "#DA3633",
            ErrorText = "#FFA198",
            WhatsAppCardBg = "#112419",
            WhatsAppBtnBg = "#112419",
            WhatsAppBtnFg = "#25D366",
            WhatsAppBorder = "#25D366",
            DropZoneBg = "#161B22",
            ComboHoverBg = "#1F6FEB",
            ComboHoverFg = "#FFFFFF"
        };

        public static readonly ThemePalette Light = new ThemePalette
        {
            IsLight = true,
            WindowBg = "#F3F6FA",
            CardBg = "#FFFFFF",
            CardBorder = "#D0D7DE",
            InputBg = "#F6F8FA",
            LogBg = "#F8FAFC",
            LogFg = "#24292F",
            TextPrimary = "#1F2328",
            TextSecondary = "#32383F",
            TextMuted = "#57606A",
            NeutralBtnBg = "#EAECEF",
            NeutralBtnFg = "#1F2328",
            NeutralBtnBorder = "#D0D7DE",
            AccentBlue = "#0969DA",
            AccentGreen = "#1A7F37",
            AccentPurple = "#8250DF",
            AccentOrange = "#BC4C00",
            AccentRed = "#CF222E",
            StatusRunningBg = "#DAFBE1",
            StatusRunningFg = "#1A7F37",
            StatusStoppedBg = "#EAECEF",
            StatusStoppedFg = "#57606A",
            BadgeBg = "#F6F8FA",
            InfoBadgeBg = "#DDF4FF",
            VerifyBadgeBg = "#FBEFFF",
            SuccessCardBg = "#EBFBEE",
            SuccessCardBorder = "#25D366",
            SuccessText = "#116329",
            WarnCardBg = "#FFF8C5",
            WarnCardBorder = "#D4A72C",
            ErrorCardBg = "#FFEBE9",
            ErrorCardBorder = "#CF222E",
            ErrorText = "#A40E26",
            WhatsAppCardBg = "#EBFBEE",
            WhatsAppBtnBg = "#EBFBEE",
            WhatsAppBtnFg = "#116329",
            WhatsAppBorder = "#1F9D55",
            DropZoneBg = "#F6F8FA",
            ComboHoverBg = "#0969DA",
            ComboHoverFg = "#FFFFFF"
        };

        public static ThemePalette Current
        {
            get { return UpdateService.State.LightMode ? Light : Dark; }
        }

        public static SolidColorBrush Brush(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }
    }
}
