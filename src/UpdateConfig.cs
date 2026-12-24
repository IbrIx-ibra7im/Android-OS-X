using System;
using System.IO;

namespace AndroidOsX.Updater
{
    public static class UpdateConfig
    {
        public const string AppName = "Android emulator-5554";
        public const string DeveloperName = "ibrix";
        public const string CurrentVersion = AndroidOsX.BuildVersion.CurrentVersion;
        public const int CurrentVersionCode = 24;
        public const bool AlwaysForceUpdates = true;

        // Internal update source coordinates (not exposed in UI)
        public const string DefaultGithubOwner = "IbrIx-ibra7im";
        public const string DefaultRepository = "Android-OS-X";

        public const string UserAgent = "androidos_x-Updater";
        public const string ManifestAssetName = "update.json";
        public const int RequestTimeoutSeconds = 15;
        public const int CacheTtlMinutes = 30;
        public const int MaxHistoryItems = 10;

        public static string DataDirectory
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string dir = Path.Combine(local, "androidos_x");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string UpdatesDirectory
        {
            get
            {
                string dir = Path.Combine(DataDirectory, "updates");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string SettingsFilePath
        {
            get { return Path.Combine(DataDirectory, "update_settings.json"); }
        }

        public static string GetReleasesUrl(string owner, string repo)
        {
            return "https://github.com/" + owner + "/" + repo + "/releases";
        }

        public static string GetLatestReleaseApiUrl(string owner, string repo)
        {
            return "https://api.github.com/repos/" + owner + "/" + repo + "/releases/latest";
        }

        public static string GetReleasesListApiUrl(string owner, string repo)
        {
            return "https://api.github.com/repos/" + owner + "/" + repo + "/releases?per_page=15";
        }

        public static string GetNotificationsJsonUrl(string owner, string repo)
        {
            return "https://raw.githubusercontent.com/" + owner + "/" + repo + "/main/notifications.json";
        }

        public static bool IsValidRepo(string owner, string repo)
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repo)) return false;
            string o = owner.Trim();
            string r = repo.Trim();
            return !o.Contains(" ") && !r.Contains(" ") && !o.Contains("/") && !r.Contains("/");
        }
    }
}
