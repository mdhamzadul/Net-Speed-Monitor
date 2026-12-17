using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NetSpeedMonitor
{
    internal enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        NoReleases,
        Error
    }

    internal sealed class UpdateCheckResult
    {
        public UpdateCheckStatus Status;
        public string LatestVersion;
        public string DownloadUrl;
        public string ErrorMessage;
    }

    internal static class Updater
    {
        public const string CurrentVersion = "1.0.0";
        public static readonly TimeSpan AutoCheckInterval = TimeSpan.FromDays(7);

        private const string LatestReleaseApiUrl =
            "https://api.github.com/repos/mdhamzadul/Net-Speed-Monitor/releases/latest";

        public static void CleanupOldUpdateFiles()
        {
            try
            {
                string exePath = Application.ExecutablePath;
                string oldPath = exePath + ".old";
                if (File.Exists(oldPath)) File.Delete(oldPath);
                string newPath = exePath + ".new";
                if (File.Exists(newPath)) File.Delete(newPath);
            }
            catch
            {
                // Ignore cleanup errors if file is still locked briefly
            }
        }

        public static bool ShouldAutoCheck(AppConfig config)
        {
            if (config == null || !config.AutoUpdate) return false;
            if (config.LastUpdateCheckUtc == DateTime.MinValue) return true;
            return (DateTime.UtcNow - config.LastUpdateCheckUtc) >= AutoCheckInterval;
        }

        public static UpdateCheckResult CheckForUpdate()
        {
            try
            {
                EnsureTls12();

                var req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                req.Method = "GET";
                req.UserAgent = "NetSpeedMonitor/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;

                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    json = reader.ReadToEnd();
                }

                var serializer = new JavaScriptSerializer();
                var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
                if (root == null)
                {
                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.Error,
                        ErrorMessage = "Invalid response from GitHub."
                    };
                }

                object tagObj;
                string rawTag = root.TryGetValue("tag_name", out tagObj) ? Convert.ToString(tagObj) : string.Empty;
                Version remoteVer = ParseVersion(rawTag);
                Version localVer = ParseVersion(CurrentVersion);

                if (remoteVer == null || localVer == null)
                {
                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.Error,
                        ErrorMessage = "Could not parse release version."
                    };
                }

                string cleanTag = rawTag.Trim().TrimStart('v', 'V');
                if (remoteVer <= localVer)
                {
                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.UpToDate,
                        LatestVersion = cleanTag
                    };
                }

                string downloadUrl = FindExeAssetUrl(root);
                if (string.IsNullOrEmpty(downloadUrl))
                {
                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.Error,
                        ErrorMessage = "No .exe asset found in release v" + cleanTag + "."
                    };
                }

                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.UpdateAvailable,
                    LatestVersion = cleanTag,
                    DownloadUrl = downloadUrl
                };
            }
            catch (WebException ex)
            {
                var httpResp = ex.Response as HttpWebResponse;
                if (httpResp != null && httpResp.StatusCode == HttpStatusCode.NotFound)
                {
                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.NoReleases,
                        LatestVersion = CurrentVersion
                    };
                }

                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Error,
                    ErrorMessage = ex.Message
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Error,
                    ErrorMessage = ex.Message
                };
            }
        }

        public static bool DownloadAndApplyUpdate(string downloadUrl, out string errorMessage)
        {
            errorMessage = null;
            string exePath = Application.ExecutablePath;
            string newPath = exePath + ".new";
            string oldPath = exePath + ".old";

            try
            {
                EnsureTls12();

                if (File.Exists(newPath)) File.Delete(newPath);

                using (var client = new WebClient())
                {
                    client.Headers.Add(HttpRequestHeader.UserAgent, "NetSpeedMonitor/" + CurrentVersion);
                    client.DownloadFile(downloadUrl, newPath);
                }

                var info = new FileInfo(newPath);
                if (!info.Exists || info.Length < 10240)
                {
                    if (File.Exists(newPath)) File.Delete(newPath);
                    errorMessage = "Downloaded update file is invalid.";
                    return false;
                }

                if (File.Exists(oldPath)) File.Delete(oldPath);

                // Windows allows renaming a running executable, then placing the new binary at exePath
                File.Move(exePath, oldPath);
                try
                {
                    File.Move(newPath, exePath);
                }
                catch
                {
                    if (!File.Exists(exePath) && File.Exists(oldPath))
                    {
                        File.Move(oldPath, exePath);
                    }
                    throw;
                }

                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                try
                {
                    if (File.Exists(newPath)) File.Delete(newPath);
                }
                catch { }
                return false;
            }
        }

        private static string FindExeAssetUrl(Dictionary<string, object> root)
        {
            object assetsObj;
            if (!root.TryGetValue("assets", out assetsObj)) return null;
            var assets = assetsObj as object[];
            if (assets == null)
            {
                var list = assetsObj as ArrayList;
                if (list != null) assets = list.ToArray();
            }
            if (assets == null) return null;

            string fallbackExeUrl = null;
            foreach (object item in assets)
            {
                var asset = item as Dictionary<string, object>;
                if (asset == null) continue;

                object nameObj, urlObj;
                string name = asset.TryGetValue("name", out nameObj) ? Convert.ToString(nameObj) : string.Empty;
                string url = asset.TryGetValue("browser_download_url", out urlObj) ? Convert.ToString(urlObj) : string.Empty;

                if (string.IsNullOrEmpty(url)) continue;
                if (string.Equals(name, "NetSpeedMonitor.exe", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }
                if (fallbackExeUrl == null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    fallbackExeUrl = url;
                }
            }

            return fallbackExeUrl;
        }

        private static Version ParseVersion(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim().TrimStart('v', 'V');
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            Version v;
            return Version.TryParse(s, out v) ? v : null;
        }

        private static void EnsureTls12()
        {
            // SecurityProtocolType.Tls12 = 3072 (works even when targeting older .NET 4.x)
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        }
    }
}
