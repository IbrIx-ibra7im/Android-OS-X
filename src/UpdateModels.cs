using System;
using System.Collections.Generic;

namespace AndroidOsX.Updater
{
    public enum UpdateStatus
    {
        Idle,
        Checking,
        UpdateAvailable,
        UpToDate,
        Downloading,
        Paused,
        Verifying,
        ReadyToInstall,
        Installing,
        Completed,
        Error,
        Cancelled
    }

    public class NoPublishedReleaseException : Exception
    {
        public NoPublishedReleaseException(string message) : base(message) { }
    }

    public class DownloadProgress
    {
        public long BytesReceived { get; set; }
        public long TotalBytes { get; set; }
        public double BytesPerSecond { get; set; }
        public double ProgressPercent
        {
            get
            {
                if (TotalBytes <= 0) return 0;
                double pct = (BytesReceived * 100.0) / TotalBytes;
                if (pct < 0) return 0;
                if (pct > 100) return 100;
                return pct;
            }
        }

        public TimeSpan? EstimatedRemaining
        {
            get
            {
                if (TotalBytes <= 0 || BytesPerSecond <= 1) return null;
                long left = TotalBytes - BytesReceived;
                if (left <= 0) return TimeSpan.Zero;
                double sec = left / BytesPerSecond;
                if (sec > 86400) sec = 86400;
                return TimeSpan.FromSeconds(sec);
            }
        }

        public static string FormatBytesAr(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes < 1024) return bytes + " ب";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0") + " ك.ب";
            if (bytes < 1024L * 1024L * 1024L) return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " م.ب";
            return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.00") + " ج.ب";
        }

        public static string FormatBytesEn(long bytes)
        {
            if (bytes < 0) bytes = 0;
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0") + " KB";
            if (bytes < 1024L * 1024L * 1024L) return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " MB";
            return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.00") + " GB";
        }

        public string FormatSpeedAr()
        {
            if (BytesPerSecond <= 0) return "0 ك.ب/ث";
            if (BytesPerSecond < 1024.0 * 1024.0) return (BytesPerSecond / 1024.0).ToString("0.0") + " ك.ب/ث";
            return (BytesPerSecond / (1024.0 * 1024.0)).ToString("0.00") + " م.ب/ث";
        }

        public string FormatRemainingAr()
        {
            TimeSpan? rem = EstimatedRemaining;
            if (!rem.HasValue) return "جاري الحساب...";
            TimeSpan t = rem.Value;
            if (t.TotalSeconds < 60) return ((int)Math.Ceiling(t.TotalSeconds)) + " ث";
            if (t.TotalMinutes < 60) return ((int)t.TotalMinutes) + " د " + t.Seconds + " ث";
            return ((int)t.TotalHours) + " س " + t.Minutes + " د";
        }
    }

    public class AppUpdateInfo
    {
        public string TagName { get; set; }
        public string Version { get; set; }
        public string Title { get; set; }
        public string ReleaseNotes { get; set; }
        public List<string> ReleaseNotesList { get; set; }
        public string Description { get; set; }
        public string HtmlUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string AssetApiUrl { get; set; }
        public string AssetName { get; set; }
        public long FileSizeBytes { get; set; }
        public string PublishedAt { get; set; }
        public string CurrentVersion { get; set; }
        public int VersionCode { get; set; }
        public int CurrentVersionCode { get; set; }
        public string MinimumSupportedVersion { get; set; }
        public bool ForceUpdate { get; set; }
        public string ExpectedSha256 { get; set; }
        public bool HasManifest { get; set; }
        public bool HasUpdate { get; set; }
        public bool IsMandatory { get; set; }

        public AppUpdateInfo()
        {
            TagName = "";
            Version = "";
            Title = "";
            ReleaseNotes = "";
            ReleaseNotesList = new List<string>();
            Description = "";
            HtmlUrl = "";
            DownloadUrl = "";
            AssetApiUrl = "";
            AssetName = "";
            PublishedAt = "";
            CurrentVersion = UpdateConfig.CurrentVersion;
            CurrentVersionCode = UpdateConfig.CurrentVersionCode;
            MinimumSupportedVersion = "";
            ExpectedSha256 = "";
        }
    }

    public class ReleaseHistoryEntry
    {
        public string Version { get; set; }
        public int VersionCode { get; set; }
        public string Title { get; set; }
        public string PublishedAt { get; set; }
        public string HtmlUrl { get; set; }
        public string RecordedAt { get; set; }
    }

    public class UpdateSettingsState
    {
        public bool AutoCheckEnabled { get; set; }
        public bool LightMode { get; set; }
        public string EmulatorSizePreset { get; set; }
        public int EmulatorScalePercent { get; set; }
        public int CustomEmuWidth { get; set; }
        public int CustomEmuHeight { get; set; }
        public string EmulatorDisplayPreset { get; set; }
        public int CustomDispWidth { get; set; }
        public int CustomDispHeight { get; set; }
        public int CustomDispDpi { get; set; }
        public bool AutoApplySizeOnStart { get; set; }
        public bool AllowBuiltInEmuSettings { get; set; }
        public bool ScreenMagnificationConfigured { get; set; }
        public bool ScreenMagnificationEnabled { get; set; }
        public bool DisableDirectEmulatorLaunch { get; set; }
        public string DismissedVersion { get; set; }
        public string LastCheckedAt { get; set; }
        public string CachedReleaseJson { get; set; }
        public string CachedReleaseAt { get; set; }
        public string GithubOwner { get; set; }
        public string Repository { get; set; }
        public List<ReleaseHistoryEntry> ReleaseHistory { get; set; }
        public List<string> DismissedNotificationIds { get; set; }

        public UpdateSettingsState()
        {
            AutoCheckEnabled = true;
            LightMode = false;
            EmulatorSizePreset = "default";
            EmulatorScalePercent = 85;
            CustomEmuWidth = 460;
            CustomEmuHeight = 860;
            EmulatorDisplayPreset = "default";
            CustomDispWidth = 1080;
            CustomDispHeight = 2400;
            CustomDispDpi = 420;
            AutoApplySizeOnStart = true;
            ScreenMagnificationConfigured = false;
            ScreenMagnificationEnabled = false;
            DismissedVersion = "";
            LastCheckedAt = "";
            CachedReleaseJson = "";
            CachedReleaseAt = "";
            GithubOwner = UpdateConfig.DefaultGithubOwner;
            Repository = UpdateConfig.DefaultRepository;
            ReleaseHistory = new List<ReleaseHistoryEntry>();
            DismissedNotificationIds = new List<string>();
        }
    }
}
