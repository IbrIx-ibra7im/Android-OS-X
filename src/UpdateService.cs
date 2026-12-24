using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace AndroidOsX.Updater
{
    public class UpdateService
    {
        private static readonly object _sync = new object();
        private static UpdateSettingsState _state;
        private static bool _checkInProgress;

        public static event Action<UpdateSettingsState> SettingsChanged;

        public static UpdateSettingsState State
        {
            get
            {
                lock (_sync)
                {
                    if (_state == null) _state = LoadSettingsInternal();
                    return _state;
                }
            }
        }

        public static void Initialize()
        {
            // Force TLS 1.2 for GitHub API & Downloads on .NET Framework 4.x
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }

            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
            }
        }

        public static bool IsConfigured()
        {
            return UpdateConfig.IsValidRepo(State.GithubOwner, State.Repository);
        }

        public static void SaveRepository(string owner, string repo)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                string newOwner = (owner ?? "").Trim();
                string newRepo = (repo ?? "").Trim();
                if (!string.Equals(_state.GithubOwner, newOwner, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(_state.Repository, newRepo, StringComparison.OrdinalIgnoreCase))
                {
                    _state.CachedReleaseJson = "";
                    _state.CachedReleaseAt = "";
                }
                _state.GithubOwner = newOwner;
                _state.Repository = newRepo;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void SetAutoCheck(bool enabled)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.AutoCheckEnabled = enabled;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void SetLightMode(bool lightMode)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.LightMode = lightMode;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void SaveEmulatorSettings(
            string sizePreset, int scalePercent, int customW, int customH,
            string displayPreset, int dispW, int dispH, int dispDpi,
            bool autoApply)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.EmulatorSizePreset = string.IsNullOrWhiteSpace(sizePreset) ? "default" : sizePreset;
                _state.EmulatorScalePercent = Math.Max(45, Math.Min(100, scalePercent));
                _state.CustomEmuWidth = customW > 200 ? customW : 460;
                _state.CustomEmuHeight = customH > 300 ? customH : 860;
                _state.EmulatorDisplayPreset = string.IsNullOrWhiteSpace(displayPreset) ? "default" : displayPreset;
                _state.CustomDispWidth = dispW >= 320 ? dispW : 1080;
                _state.CustomDispHeight = dispH >= 480 ? dispH : 2400;
                _state.CustomDispDpi = dispDpi >= 120 ? dispDpi : 420;
                _state.AutoApplySizeOnStart = autoApply;
                SaveSettingsInternal(_state);
            }
        }

        public static void SetAllowBuiltInEmuSettings(bool allow)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.AllowBuiltInEmuSettings = allow;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void SetScreenMagnificationEnabled(bool enabled)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.ScreenMagnificationConfigured = true;
                _state.ScreenMagnificationEnabled = enabled;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void SetDisableDirectEmulatorLaunch(bool disable)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.DisableDirectEmulatorLaunch = disable;
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void DismissVersion(string version)
        {
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                _state.DismissedVersion = CleanVersion(version);
                SaveSettingsInternal(_state);
            }
            RaiseSettingsChanged();
        }

        public static void DismissNotificationId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            string clean = id.Trim();
            lock (_sync)
            {
                if (_state == null) _state = LoadSettingsInternal();
                if (_state.DismissedNotificationIds == null) _state.DismissedNotificationIds = new List<string>();
                bool exists = false;
                foreach (string s in _state.DismissedNotificationIds)
                {
                    if (string.Equals(s, clean, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                }
                if (!exists)
                {
                    _state.DismissedNotificationIds.Add(clean);
                    if (_state.DismissedNotificationIds.Count > 40)
                    {
                        _state.DismissedNotificationIds.RemoveRange(0, _state.DismissedNotificationIds.Count - 40);
                    }
                    SaveSettingsInternal(_state);
                }
            }
        }

        public static bool IsVersionDismissed(string version)
        {
            return !string.IsNullOrEmpty(State.DismissedVersion) &&
                   string.Equals(State.DismissedVersion, CleanVersion(version), StringComparison.OrdinalIgnoreCase);
        }

        private static void RaiseSettingsChanged()
        {
            Action<UpdateSettingsState> handler = SettingsChanged;
            if (handler != null) handler(State);
        }

        private static UpdateSettingsState LoadSettingsInternal()
        {
            try
            {
                string path = UpdateConfig.SettingsFilePath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    UpdateSettingsState s = ser.Deserialize<UpdateSettingsState>(json);
                    if (s != null)
                    {
                        if (s.ReleaseHistory == null) s.ReleaseHistory = new List<ReleaseHistoryEntry>();
                        if (string.IsNullOrWhiteSpace(s.EmulatorSizePreset)) s.EmulatorSizePreset = "default";
                        if (s.EmulatorScalePercent < 45 || s.EmulatorScalePercent > 100) s.EmulatorScalePercent = 85;
                        if (s.CustomEmuWidth <= 200) s.CustomEmuWidth = 460;
                        if (s.CustomEmuHeight <= 300) s.CustomEmuHeight = 860;
                        if (string.IsNullOrWhiteSpace(s.EmulatorDisplayPreset)) s.EmulatorDisplayPreset = "default";
                        if (s.CustomDispWidth < 320) s.CustomDispWidth = 1080;
                        if (s.CustomDispHeight < 480) s.CustomDispHeight = 2400;
                        if (s.CustomDispDpi < 120) s.CustomDispDpi = 420;
                        s.GithubOwner = UpdateConfig.DefaultGithubOwner;
                        s.Repository = UpdateConfig.DefaultRepository;
                        return s;
                    }
                }
            }
            catch { }
            return new UpdateSettingsState();
        }

        private static void SaveSettingsInternal(UpdateSettingsState s)
        {
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(s);
                File.WriteAllText(UpdateConfig.SettingsFilePath, json, Encoding.UTF8);
            }
            catch { }
        }

        public static string CleanVersion(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return "0.0.0";
            string s = v.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int plusIdx = s.IndexOf('+');
            if (plusIdx >= 0) s = s.Substring(0, plusIdx);
            return s.Trim();
        }

        private static int ParseBuildNumber(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return 0;
            int plusIdx = v.IndexOf('+');
            if (plusIdx < 0) return 0;
            int n = 0;
            int.TryParse(v.Substring(plusIdx + 1).Trim(), out n);
            return n;
        }

        private static int[] ParseSemVerParts(string v)
        {
            string cleaned = CleanVersion(v);
            int dash = cleaned.IndexOf('-');
            if (dash >= 0) cleaned = cleaned.Substring(0, dash);
            string[] raw = cleaned.Split('.');
            int[] parts = new int[3];
            for (int i = 0; i < 3 && i < raw.Length; i++)
            {
                int val = 0;
                int.TryParse(raw[i], out val);
                parts[i] = val;
            }
            return parts;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] pa = ParseSemVerParts(a);
            int[] pb = ParseSemVerParts(b);
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] != pb[i]) return pa[i].CompareTo(pb[i]);
            }
            int ba = ParseBuildNumber(a);
            int bb = ParseBuildNumber(b);
            return ba.CompareTo(bb);
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            return CompareVersions(candidate, current) > 0;
        }

        private static bool IsValidSemVer(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return false;
            return Regex.IsMatch(v.Trim(), @"^v?\d+\.\d+\.\d+$");
        }

        private static bool IsValidSha256(string h)
        {
            if (string.IsNullOrWhiteSpace(h)) return false;
            return Regex.IsMatch(h.Trim(), @"^[a-fA-F0-9]{64}$");
        }

        private static bool IsValidGithubDownloadUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            string u = url.Trim();
            return u.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) &&
                   u.IndexOf("/releases/download/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string HttpGetString(string url, bool githubApi)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = UpdateConfig.UserAgent;
            req.Timeout = UpdateConfig.RequestTimeoutSeconds * 1000;
            req.ReadWriteTimeout = UpdateConfig.RequestTimeoutSeconds * 1000;
            req.AllowAutoRedirect = true;
            if (githubApi)
            {
                req.Accept = "application/vnd.github+json";
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream st = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private static Dictionary<string, object> FetchLatestReleaseJson(string owner, string repo)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> bestRel = null;
            string bestVer = "";

            try
            {
                string listUrl = UpdateConfig.GetReleasesListApiUrl(owner, repo);
                string listBody = HttpGetString(listUrl, true);
                ArrayList list = ser.Deserialize<ArrayList>(listBody);
                if (list != null)
                {
                    foreach (object item in list)
                    {
                        Dictionary<string, object> rel = item as Dictionary<string, object>;
                        if (rel == null) continue;
                        if (GetBool(rel, "draft") || GetBool(rel, "prerelease")) continue;
                        string ver = CleanVersion(GetString(rel, "tag_name"));
                        if (bestRel == null || CompareVersions(ver, bestVer) > 0)
                        {
                            bestRel = rel;
                            bestVer = ver;
                        }
                    }
                }
            }
            catch { }

            if (bestRel != null) return bestRel;

            string latestUrl = UpdateConfig.GetLatestReleaseApiUrl(owner, repo);
            string body = HttpGetString(latestUrl, true);
            Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(body);
            if (obj != null) return obj;

            throw new NoPublishedReleaseException("لا يوجد أي إصدار منشور ومستقر حالياً.");
        }

        public static AppUpdateInfo CheckForUpdates(bool bypassCache)
        {
            lock (_sync)
            {
                if (_checkInProgress)
                {
                    throw new InvalidOperationException("هناك عملية فحص تحديثات قيد التنفيذ بالفعل.");
                }
                _checkInProgress = true;
            }

            try
            {
                Initialize();
                UpdateSettingsState st = State;
                if (!UpdateConfig.IsValidRepo(st.GithubOwner, st.Repository))
                {
                    throw new InvalidOperationException("إعدادات التحديث غير مكتملة.");
                }

                // Check 30-minute cache unless bypassed
                if (!bypassCache && !string.IsNullOrEmpty(st.CachedReleaseJson) && !string.IsNullOrEmpty(st.CachedReleaseAt))
                {
                    DateTime cachedTime;
                    if (DateTime.TryParse(st.CachedReleaseAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out cachedTime))
                    {
                        if ((DateTime.UtcNow - cachedTime.ToUniversalTime()).TotalMinutes < UpdateConfig.CacheTtlMinutes)
                        {
                            JavaScriptSerializer ser = new JavaScriptSerializer();
                            AppUpdateInfo cached = ser.Deserialize<AppUpdateInfo>(st.CachedReleaseJson);
                            if (cached != null)
                            {
                                RecomputeUpdateFlags(cached);
                                return cached;
                            }
                        }
                    }
                }

                Dictionary<string, object> rel = FetchLatestReleaseJson(st.GithubOwner, st.Repository);
                AppUpdateInfo info = ParseReleaseAndManifest(rel);

                // Save timestamp, cache, and history
                lock (_sync)
                {
                    _state.LastCheckedAt = DateTime.UtcNow.ToString("o");
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    _state.CachedReleaseJson = ser.Serialize(info);
                    _state.CachedReleaseAt = DateTime.UtcNow.ToString("o");

                    AddHistoryEntry(_state, info);
                    SaveSettingsInternal(_state);
                }
                RaiseSettingsChanged();
                return info;
            }
            finally
            {
                lock (_sync)
                {
                    _checkInProgress = false;
                }
            }
        }

        private static void AddHistoryEntry(UpdateSettingsState st, AppUpdateInfo info)
        {
            if (string.IsNullOrEmpty(info.Version)) return;
            st.ReleaseHistory.RemoveAll(delegate(ReleaseHistoryEntry e)
            {
                return string.Equals(e.Version, info.Version, StringComparison.OrdinalIgnoreCase);
            });
            st.ReleaseHistory.Insert(0, new ReleaseHistoryEntry
            {
                Version = info.Version,
                VersionCode = info.VersionCode,
                Title = info.Title,
                PublishedAt = info.PublishedAt,
                HtmlUrl = info.HtmlUrl,
                RecordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            });
            if (st.ReleaseHistory.Count > UpdateConfig.MaxHistoryItems)
            {
                st.ReleaseHistory.RemoveRange(UpdateConfig.MaxHistoryItems, st.ReleaseHistory.Count - UpdateConfig.MaxHistoryItems);
            }
        }

        private static AppUpdateInfo ParseReleaseAndManifest(Dictionary<string, object> rel)
        {
            AppUpdateInfo info = new AppUpdateInfo();
            info.TagName = GetString(rel, "tag_name");
            info.Version = CleanVersion(info.TagName);
            info.Title = GetString(rel, "name");
            if (string.IsNullOrWhiteSpace(info.Title)) info.Title = info.TagName;
            info.ReleaseNotes = GetString(rel, "body");
            info.HtmlUrl = GetString(rel, "html_url");
            info.PublishedAt = GetString(rel, "published_at");
            info.CurrentVersion = UpdateConfig.CurrentVersion;
            info.CurrentVersionCode = UpdateConfig.CurrentVersionCode;

            // Inspect assets
            ArrayList assets = rel.ContainsKey("assets") ? rel["assets"] as ArrayList : null;
            Dictionary<string, object> manifestAsset = null;
            Dictionary<string, object> chosenAsset = null;
            int chosenPriority = 999;

            if (assets != null)
            {
                foreach (object item in assets)
                {
                    Dictionary<string, object> a = item as Dictionary<string, object>;
                    if (a == null) continue;
                    string name = GetString(a, "name");
                    if (string.Equals(name, UpdateConfig.ManifestAssetName, StringComparison.OrdinalIgnoreCase))
                    {
                        manifestAsset = a;
                        continue;
                    }

                    int pr = GetWindowsAssetPriority(name);
                    if (pr < chosenPriority)
                    {
                        chosenPriority = pr;
                        chosenAsset = a;
                    }
                }
            }

            if (chosenAsset != null)
            {
                info.AssetName = GetString(chosenAsset, "name");
                info.DownloadUrl = GetString(chosenAsset, "browser_download_url");
                info.AssetApiUrl = GetString(chosenAsset, "url");
                info.FileSizeBytes = GetLong(chosenAsset, "size");
            }

            // Try downloading & strictly validating update.json
            Dictionary<string, object> manifest = null;
            if (manifestAsset != null)
            {
                string mUrl = GetString(manifestAsset, "browser_download_url");
                if (mUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                {
                    string mJson = HttpGetString(mUrl, false);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    manifest = ser.Deserialize<Dictionary<string, object>>(mJson);
                    if (manifest != null)
                    {
                        ValidateManifestStrict(manifest, info.TagName);
                        ApplyManifest(info, manifest);
                    }
                }
                else
                {
                    throw new InvalidDataException("مصدر بيانات التحديث غير موثوق.");
                }
            }

            // Fallback SHA-256 priority:
            // 1. windowsSha256 from update.json (already applied)
            // 2. asset digest field starting with "sha256:"
            if (!IsValidSha256(info.ExpectedSha256) && chosenAsset != null)
            {
                string digest = GetString(chosenAsset, "digest");
                if (digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                {
                    string hex = digest.Substring(7).Trim();
                    if (IsValidSha256(hex)) info.ExpectedSha256 = hex.ToLowerInvariant();
                }
            }

            // 3. regex from release body
            if (!IsValidSha256(info.ExpectedSha256) && !string.IsNullOrEmpty(info.ReleaseNotes))
            {
                Match m = Regex.Match(info.ReleaseNotes, @"sha256[:\s=]+([a-fA-F0-9]{64})", RegexOptions.IgnoreCase);
                if (m.Success) info.ExpectedSha256 = m.Groups[1].Value.ToLowerInvariant();
            }

            if (info.ReleaseNotesList.Count == 0 && !string.IsNullOrWhiteSpace(info.ReleaseNotes))
            {
                string[] lines = info.ReleaseNotes.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string t = line.Trim().TrimStart('-', '*', '•').Trim();
                    if (t.Length > 0 && t.IndexOf("sha256", StringComparison.OrdinalIgnoreCase) < 0)
                        info.ReleaseNotesList.Add(t);
                }
            }

            RecomputeUpdateFlags(info);

            // Reject offering an update without a valid SHA-256 hash
            if (info.HasUpdate && !IsValidSha256(info.ExpectedSha256))
            {
                throw new InvalidDataException("تم رفض التحديث أمنياً: بصمة التحقق SHA-256 غير متوفرة أو غير صالحة في الإصدار.");
            }
            if (info.HasUpdate && string.IsNullOrEmpty(info.DownloadUrl))
            {
                throw new InvalidDataException("لم يتم العثور على ملف تثبيت Windows صالح (.exe أو .zip أو .msi) في الإصدار.");
            }

            return info;
        }

        private static void ValidateManifestStrict(Dictionary<string, object> m, string tagName)
        {
            string ver = GetString(m, "version");
            if (!IsValidSemVer(ver))
                throw new InvalidDataException("قيمة version في update.json غير صالحة (المطلوب X.Y.Z).");

            if (!string.Equals(CleanVersion(ver), CleanVersion(tagName), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("قيمة version في update.json لا تطابق tag_name للإصدار (" + tagName + ").");

            if (m.ContainsKey("minimumSupportedVersion"))
            {
                string minVer = GetString(m, "minimumSupportedVersion");
                if (!string.IsNullOrEmpty(minVer) && !IsValidSemVer(minVer))
                    throw new InvalidDataException("قيمة minimumSupportedVersion في update.json غير صالحة.");
            }

            int vCode = GetInt(m, "versionCode");
            if (vCode <= 0)
                throw new InvalidDataException("قيمة versionCode في update.json يجب أن تكون رقماً صحيحاً موجباً.");

            if (m.ContainsKey("forceUpdate") && !(m["forceUpdate"] is bool))
                throw new InvalidDataException("قيمة forceUpdate في update.json يجب أن تكون منطقية (true/false).");

            if (m.ContainsKey("releaseNotes"))
            {
                ArrayList rn = m["releaseNotes"] as ArrayList;
                if (rn == null)
                    throw new InvalidDataException("قيمة releaseNotes في update.json يجب أن تكون مصفوفة نصوص.");
                foreach (object item in rn)
                {
                    if (!(item is string))
                        throw new InvalidDataException("جميع عناصر releaseNotes في update.json يجب أن تكون نصوصاً.");
                }
            }

            string winUrl = GetString(m, "windowsUrl");
            if (!string.IsNullOrEmpty(winUrl) && !IsValidGithubDownloadUrl(winUrl))
                throw new InvalidDataException("رابط ملف التحديث غير صالح أو غير موثوق.");

            string winSha = GetString(m, "windowsSha256");
            if (!string.IsNullOrEmpty(winSha) && !IsValidSha256(winSha))
                throw new InvalidDataException("بصمة التحقق غير صالحة (المطلوب 64 حرفاً سداسياً عشرياً).");

            string apkUrl = GetString(m, "apkUrl");
            if (!string.IsNullOrEmpty(apkUrl) && !IsValidGithubDownloadUrl(apkUrl))
                throw new InvalidDataException("رابط حزمة التحديث غير صالح أو غير موثوق.");

            string apkSha = GetString(m, "sha256");
            if (!string.IsNullOrEmpty(apkSha) && !IsValidSha256(apkSha))
                throw new InvalidDataException("بصمة التحقق غير صالحة (المطلوب 64 حرفاً سداسياً عشرياً).");
        }

        private static void ApplyManifest(AppUpdateInfo info, Dictionary<string, object> m)
        {
            info.HasManifest = true;
            info.Version = CleanVersion(GetString(m, "version"));
            info.VersionCode = GetInt(m, "versionCode");
            info.MinimumSupportedVersion = CleanVersion(GetString(m, "minimumSupportedVersion"));
            if (string.IsNullOrEmpty(GetString(m, "minimumSupportedVersion")))
                info.MinimumSupportedVersion = "";
            info.ForceUpdate = GetBool(m, "forceUpdate");

            string title = GetString(m, "title");
            if (!string.IsNullOrWhiteSpace(title)) info.Title = title;

            string desc = GetString(m, "description");
            if (!string.IsNullOrWhiteSpace(desc)) info.Description = desc;

            ArrayList notes = m.ContainsKey("releaseNotes") ? m["releaseNotes"] as ArrayList : null;
            if (notes != null)
            {
                info.ReleaseNotesList = new List<string>();
                foreach (object n in notes)
                {
                    string s = n as string;
                    if (!string.IsNullOrWhiteSpace(s)) info.ReleaseNotesList.Add(s.Trim());
                }
            }

            string winUrl = GetString(m, "windowsUrl");
            if (!string.IsNullOrEmpty(winUrl))
            {
                info.DownloadUrl = winUrl;
                try
                {
                    info.AssetName = Path.GetFileName(new Uri(winUrl).LocalPath);
                }
                catch { }
            }

            string winSha = GetString(m, "windowsSha256");
            if (!string.IsNullOrEmpty(winSha))
            {
                info.ExpectedSha256 = winSha.ToLowerInvariant();
            }
        }

        private static void RecomputeUpdateFlags(AppUpdateInfo info)
        {
            info.CurrentVersion = UpdateConfig.CurrentVersion;
            info.CurrentVersionCode = UpdateConfig.CurrentVersionCode;

            int cmp = CompareVersions(info.Version, info.CurrentVersion);
            if (info.HasManifest)
            {
                info.HasUpdate = (info.VersionCode > info.CurrentVersionCode) && (cmp >= 0);
            }
            else
            {
                info.HasUpdate = cmp > 0;
            }

            bool belowMin = !string.IsNullOrEmpty(info.MinimumSupportedVersion) &&
                            CompareVersions(info.CurrentVersion, info.MinimumSupportedVersion) < 0;
            info.IsMandatory = info.HasUpdate && (info.ForceUpdate || belowMin || UpdateConfig.AlwaysForceUpdates);
        }

        private static int GetWindowsAssetPriority(string name)
        {
            string lower = (name ?? "").ToLowerInvariant();
            if (lower.EndsWith(".exe")) return 1;
            if (lower.EndsWith(".zip")) return 2;
            if (lower.EndsWith(".msi")) return 3;
            return 999;
        }

        private static string GetString(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return d[key].ToString();
        }

        private static bool GetBool(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return false;
            if (d[key] is bool) return (bool)d[key];
            bool b;
            bool.TryParse(d[key].ToString(), out b);
            return b;
        }

        private static int GetInt(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return 0;
            int n;
            int.TryParse(d[key].ToString(), out n);
            return n;
        }

        private static long GetLong(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return 0;
            long n;
            long.TryParse(d[key].ToString(), out n);
            return n;
        }
    }
}
