using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace AndroidOsX.Updater
{
    public class AppNotificationItem
    {
        public string Id { get; set; }
        public bool Active { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public string Type { get; set; }
        public bool ShowInBanner { get; set; }
        public bool ShowToast { get; set; }
        public string ActionText { get; set; }
        public string ActionUrl { get; set; }

        public AppNotificationItem()
        {
            Id = "";
            Active = true;
            Title = "";
            Message = "";
            Type = "info";
            ShowInBanner = true;
            ShowToast = true;
            ActionText = "";
            ActionUrl = "";
        }
    }

    public static class NotificationService
    {
        private static readonly object _sync = new object();
        private static List<AppNotificationItem> _cached = new List<AppNotificationItem>();
        private static DateTime _lastFetchUtc = DateTime.MinValue;

        public static List<AppNotificationItem> Cached
        {
            get
            {
                lock (_sync)
                {
                    return new List<AppNotificationItem>(_cached);
                }
            }
        }

        public static List<AppNotificationItem> FetchNotifications(bool bypassCache)
        {
            lock (_sync)
            {
                if (!bypassCache && _lastFetchUtc != DateTime.MinValue && (DateTime.UtcNow - _lastFetchUtc).TotalMinutes < 5)
                {
                    return new List<AppNotificationItem>(_cached);
                }
            }

            UpdateSettingsState st = UpdateService.State;
            if (!UpdateConfig.IsValidRepo(st.GithubOwner, st.Repository))
            {
                return new List<AppNotificationItem>();
            }

            string url = UpdateConfig.GetNotificationsJsonUrl(st.GithubOwner, st.Repository);
            if (bypassCache)
            {
                url += "?t=" + DateTime.UtcNow.Ticks;
            }

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = UpdateConfig.UserAgent;
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;
            req.AllowAutoRedirect = true;

            string body;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(stream, Encoding.UTF8))
            {
                body = sr.ReadToEnd();
            }

            List<AppNotificationItem> parsed = ParseNotificationsJson(body);
            lock (_sync)
            {
                _cached = parsed;
                _lastFetchUtc = DateTime.UtcNow;
                return new List<AppNotificationItem>(_cached);
            }
        }

        public static List<AppNotificationItem> ParseNotificationsJson(string json)
        {
            List<AppNotificationItem> result = new List<AppNotificationItem>();
            if (string.IsNullOrWhiteSpace(json)) return result;

            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(json);
            if (root == null) return result;

            if (root.ContainsKey("enabled") && !AsBool(root["enabled"], true))
            {
                return result;
            }

            if (root.ContainsKey("notifications") && root["notifications"] is ArrayList)
            {
                ArrayList arr = (ArrayList)root["notifications"];
                int idx = 0;
                foreach (object entry in arr)
                {
                    idx++;
                    Dictionary<string, object> dict = entry as Dictionary<string, object>;
                    if (dict == null) continue;
                    AppNotificationItem item = ParseOne(dict, "notif-" + idx);
                    if (item != null && item.Active && (!string.IsNullOrEmpty(item.Title) || !string.IsNullOrEmpty(item.Message)))
                    {
                        result.Add(item);
                    }
                }
            }
            else if (root.ContainsKey("title") || root.ContainsKey("message"))
            {
                AppNotificationItem single = ParseOne(root, "notif-single");
                if (single != null && single.Active)
                {
                    result.Add(single);
                }
            }

            return result;
        }

        private static AppNotificationItem ParseOne(Dictionary<string, object> d, string fallbackId)
        {
            AppNotificationItem n = new AppNotificationItem();
            string id = AsString(d, "id");
            n.Id = string.IsNullOrWhiteSpace(id) ? fallbackId : id.Trim();
            n.Active = d.ContainsKey("active") ? AsBool(d["active"], true) : true;
            n.Title = AsString(d, "title").Trim();
            n.Message = AsString(d, "message").Trim();
            string typ = AsString(d, "type").Trim().ToLowerInvariant();
            n.Type = string.IsNullOrEmpty(typ) ? "info" : typ;
            n.ShowInBanner = d.ContainsKey("showInBanner") ? AsBool(d["showInBanner"], true) : true;
            n.ShowToast = d.ContainsKey("showToast") ? AsBool(d["showToast"], true) : true;
            n.ActionText = AsString(d, "actionText").Trim();
            n.ActionUrl = AsString(d, "actionUrl").Trim();
            return n;
        }

        public static bool IsDismissed(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            List<string> list = UpdateService.State.DismissedNotificationIds;
            if (list == null) return false;
            foreach (string s in list)
            {
                if (string.Equals(s, id.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static void DismissNotification(string id)
        {
            UpdateService.DismissNotificationId(id);
        }

        private static string AsString(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return d[key].ToString();
        }

        private static bool AsBool(object val, bool fallback)
        {
            if (val == null) return fallback;
            if (val is bool) return (bool)val;
            bool b;
            return bool.TryParse(val.ToString(), out b) ? b : fallback;
        }
    }
}
