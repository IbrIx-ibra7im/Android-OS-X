using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace AndroidOsX.Updater
{
    public class UpdateDownloader
    {
        private static readonly object _dlSync = new object();
        private static bool _downloadInProgress;

        private volatile bool _cancelRequested;
        private HttpWebRequest _activeRequest;

        public string FinalFilePath { get; private set; }

        public event Action<UpdateStatus, string> StatusChanged;
        public event Action<DownloadProgress> ProgressChanged;

        public void Cancel()
        {
            _cancelRequested = true;
            try
            {
                if (_activeRequest != null) _activeRequest.Abort();
            }
            catch { }
        }

        private void RaiseStatus(UpdateStatus status, string msg)
        {
            Action<UpdateStatus, string> h = StatusChanged;
            if (h != null) h(status, msg);
        }

        private void RaiseProgress(DownloadProgress p)
        {
            Action<DownloadProgress> h = ProgressChanged;
            if (h != null) h(p);
        }

        public static string ComputeFileSha256(string filePath)
        {
            using (FileStream fs = File.OpenRead(filePath))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static bool VerifyFile(string filePath, long expectedSize, string expectedSha256)
        {
            if (!File.Exists(filePath)) return false;
            FileInfo fi = new FileInfo(filePath);
            if (expectedSize > 0 && fi.Length != expectedSize) return false;
            if (string.IsNullOrWhiteSpace(expectedSha256)) return false;
            string actual = ComputeFileSha256(filePath);
            return string.Equals(actual, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public void DownloadAndVerify(AppUpdateInfo info)
        {
            lock (_dlSync)
            {
                if (_downloadInProgress)
                {
                    RaiseStatus(UpdateStatus.Error, "هناك عملية تنزيل قيد التنفيذ بالفعل.");
                    return;
                }
                _downloadInProgress = true;
            }

            _cancelRequested = false;
            try
            {
                string fileName = string.IsNullOrWhiteSpace(info.AssetName) ? "Android emulator_update.exe" : Path.GetFileName(info.AssetName);
                string finalPath = Path.Combine(UpdateConfig.UpdatesDirectory, fileName);
                string partPath = finalPath + ".part";
                FinalFilePath = finalPath;

                // Pre-check final file or complete .part file
                if (VerifyFile(finalPath, info.FileSizeBytes, info.ExpectedSha256))
                {
                    RaiseStatus(UpdateStatus.ReadyToInstall, "الملف جاهز وتم التحقق من سلامته مسبقاً.");
                    return;
                }
                if (VerifyFile(partPath, info.FileSizeBytes, info.ExpectedSha256))
                {
                    if (File.Exists(finalPath)) File.Delete(finalPath);
                    File.Move(partPath, finalPath);
                    RaiseStatus(UpdateStatus.ReadyToInstall, "تم التحقق من سلامة الملف بنجاح.");
                    return;
                }

                bool restartFromScratch = false;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    long existingLen = 0;
                    if (restartFromScratch && File.Exists(partPath))
                    {
                        File.Delete(partPath);
                        restartFromScratch = false;
                    }
                    else if (File.Exists(partPath))
                    {
                        existingLen = new FileInfo(partPath).Length;
                    }

                    RaiseStatus(UpdateStatus.Downloading, existingLen > 0 ? "جاري استكمال التنزيل..." : "جاري تنزيل التحديث...");

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(info.DownloadUrl);
                    req.Method = "GET";
                    req.UserAgent = UpdateConfig.UserAgent;
                    req.AllowAutoRedirect = true;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    if (existingLen > 0)
                    {
                        req.AddRange(existingLen);
                    }
                    _activeRequest = req;

                    HttpWebResponse resp = null;
                    try
                    {
                        resp = (HttpWebResponse)req.GetResponse();
                    }
                    catch (WebException wex)
                    {
                        if (_cancelRequested)
                        {
                            RaiseStatus(UpdateStatus.Cancelled, "تم إلغاء التنزيل مع حفظ الجزء المحمّل للاستكمال لاحقاً.");
                            return;
                        }
                        HttpWebResponse errResp = wex.Response as HttpWebResponse;
                        if (errResp != null && (int)errResp.StatusCode == 416)
                        {
                            // Requested range not satisfiable -> restart cleanly
                            errResp.Close();
                            restartFromScratch = true;
                            continue;
                        }
                        throw;
                    }

                    using (resp)
                    {
                        bool append = false;
                        long totalBytes = info.FileSizeBytes;

                        if (existingLen > 0 && resp.StatusCode == HttpStatusCode.PartialContent)
                        {
                            append = true;
                            if (resp.ContentLength > 0) totalBytes = existingLen + resp.ContentLength;
                        }
                        else if (existingLen > 0 && resp.StatusCode == HttpStatusCode.OK)
                        {
                            // Server ignored Range -> restart from zero
                            append = false;
                            existingLen = 0;
                            if (resp.ContentLength > 0) totalBytes = resp.ContentLength;
                        }
                        else
                        {
                            if (resp.ContentLength > 0) totalBytes = resp.ContentLength;
                        }

                        FileMode mode = append ? FileMode.Append : FileMode.Create;
                        long received = existingLen;
                        byte[] buf = new byte[65536];
                        Stopwatch sw = Stopwatch.StartNew();
                        long bytesSinceStart = 0;
                        long lastNotifyMs = 0;

                        using (Stream net = resp.GetResponseStream())
                        using (FileStream fs = new FileStream(partPath, mode, FileAccess.Write, FileShare.None))
                        {
                            int read;
                            while ((read = net.Read(buf, 0, buf.Length)) > 0)
                            {
                                if (_cancelRequested)
                                {
                                    fs.Flush();
                                    RaiseStatus(UpdateStatus.Cancelled, "تم إلغاء التنزيل مع حفظ التقدم للاستكمال لاحقاً.");
                                    return;
                                }
                                fs.Write(buf, 0, read);
                                received += read;
                                bytesSinceStart += read;

                                long elapsedMs = sw.ElapsedMilliseconds;
                                if (elapsedMs - lastNotifyMs >= 120 || received == totalBytes)
                                {
                                    lastNotifyMs = elapsedMs;
                                    double bps = elapsedMs > 0 ? (bytesSinceStart * 1000.0) / elapsedMs : 0;
                                    RaiseProgress(new DownloadProgress
                                    {
                                        BytesReceived = received,
                                        TotalBytes = totalBytes,
                                        BytesPerSecond = bps
                                    });
                                }
                            }
                        }
                    }

                    // Completed download loop successfully
                    break;
                }

                // Verify downloaded file
                RaiseStatus(UpdateStatus.Verifying, "جاري التحقق من سلامة الملف وبصمة SHA-256...");
                if (!File.Exists(partPath))
                {
                    RaiseStatus(UpdateStatus.Error, "لم يتم العثور على ملف التحديث بعد التنزيل.");
                    return;
                }

                if (info.FileSizeBytes > 0)
                {
                    long actualLen = new FileInfo(partPath).Length;
                    if (actualLen != info.FileSizeBytes)
                    {
                        File.Delete(partPath);
                        RaiseStatus(UpdateStatus.Error, "حجم الملف المحمّل لا يطابق الحجم المتوقع. تم حذف الملف غير المكتمل.");
                        return;
                    }
                }

                string sha = ComputeFileSha256(partPath);
                if (!string.Equals(sha, (info.ExpectedSha256 ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(partPath);
                    RaiseStatus(UpdateStatus.Error, "فشل التحقق الأمني من بصمة SHA-256! تم حذف الملف لحمايتك.");
                    return;
                }

                if (File.Exists(finalPath)) File.Delete(finalPath);
                File.Move(partPath, finalPath);
                FinalFilePath = finalPath;
                RaiseStatus(UpdateStatus.ReadyToInstall, "تم التحقق من بصمة SHA-256 بنجاح. التحديث جاهز للتثبيت.");
            }
            catch (Exception ex)
            {
                if (_cancelRequested)
                {
                    RaiseStatus(UpdateStatus.Cancelled, "تم إلغاء التنزيل مع حفظ الجزء المحمّل للاستكمال لاحقاً.");
                }
                else
                {
                    RaiseStatus(UpdateStatus.Error, "حدث خطأ أثناء التنزيل: " + ex.Message);
                }
            }
            finally
            {
                _activeRequest = null;
                lock (_dlSync)
                {
                    _downloadInProgress = false;
                }
            }
        }

        public static void InstallAndRestart(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("ملف التحديث غير موجود.", filePath);

            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            string currentExe = Process.GetCurrentProcess().MainModule.FileName;
            string currentName = Path.GetFileName(currentExe).ToLowerInvariant();
            string downloadedName = Path.GetFileName(filePath).ToLowerInvariant();

            if (ext == ".exe")
            {
                // If it's a direct replacement executable named Android emulator*.exe (not a setup installer)
                bool looksLikeSetup = downloadedName.Contains("setup") || downloadedName.Contains("installer");
                if (!looksLikeSetup && downloadedName.StartsWith("android emulator"))
                {
                    int pid = Process.GetCurrentProcess().Id;
                    string cmdPath = Path.Combine(UpdateConfig.DataDirectory, "apply_update.cmd");
                    string script =
                        "@echo off\r\n" +
                        ":waitloop\r\n" +
                        "tasklist /FI \"PID eq " + pid + "\" | find \"" + pid + "\" >nul\r\n" +
                        "if not errorlevel 1 (\r\n" +
                        "  timeout /t 1 /nobreak >nul\r\n" +
                        "  goto waitloop\r\n" +
                        ")\r\n" +
                        "copy /Y \"" + filePath + "\" \"" + currentExe + "\" >nul\r\n" +
                        "del /Q \"" + filePath + "\" >nul 2>&1\r\n" +
                        "start \"\" \"" + currentExe + "\"\r\n" +
                        "del /Q \"%~f0\" >nul 2>&1\r\n";
                    File.WriteAllText(cmdPath, script, Encoding.Default);
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmdPath + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                else
                {
                    ProcessStartInfo psi = new ProcessStartInfo(filePath);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }

                Thread.Sleep(600);
                Environment.Exit(0);
            }
            else
            {
                ProcessStartInfo psi = new ProcessStartInfo(filePath);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }
    }
}
