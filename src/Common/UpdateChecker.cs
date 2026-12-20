using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace SpeedThree
{
    public class UpdateInfo
    {
        public bool Success = false;
        public bool IsUpdateAvailable = false;
        public string CurrentVersion = "";
        public string LatestTag = "";
        public string LatestVersion = "";
        public string ReleaseUrl = "https://github.com/0003-team/speed3/releases";
        public string InstallerUrl = "";
        public string PortableUrl = "";
        public string ReleaseNotes = "";
        public string ErrorMessage = "";
    }

    public static class UpdateChecker
    {
        public const string RepoOwner = "0003-team";
        public const string RepoName = "speed3";
        public const string ReleasesPageUrl = "https://github.com/0003-team/speed3/releases";
        private const string LatestReleaseApiUrl = "https://api.github.com/repos/0003-team/speed3/releases/latest";

        public static UpdateInfo CheckForUpdates(string currentVersion)
        {
            UpdateInfo info = new UpdateInfo();
            info.CurrentVersion = NormalizeVersionString(currentVersion);
            info.ReleaseUrl = ReleasesPageUrl;

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch { }

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                req.Method = "GET";
                req.UserAgent = "speedthree/" + (string.IsNullOrEmpty(info.CurrentVersion) ? "1.0" : info.CurrentVersion);
                req.Accept = "application/vnd.github+json";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    return ParseReleaseJson(json, currentVersion);
                }
            }
            catch (WebException wex)
            {
                info.ErrorMessage = wex.Message;
                return info;
            }
            catch (Exception ex)
            {
                info.ErrorMessage = ex.Message;
                return info;
            }
        }

        public static UpdateInfo ParseReleaseJson(string json, string currentVersion)
        {
            UpdateInfo info = new UpdateInfo();
            info.CurrentVersion = NormalizeVersionString(currentVersion);
            info.ReleaseUrl = ReleasesPageUrl;

            Dictionary<string, object> root = SimpleJsonHelper.ParseObject(json);
            if (root == null)
            {
                info.ErrorMessage = "Invalid JSON response from GitHub API.";
                return info;
            }

            string tag = SimpleJsonHelper.GetString(root, "tag_name");
            if (string.IsNullOrEmpty(tag))
            {
                info.ErrorMessage = "No release tag found.";
                return info;
            }

            info.LatestTag = tag;
            info.LatestVersion = NormalizeVersionString(tag);

            string htmlUrl = SimpleJsonHelper.GetString(root, "html_url");
            if (IsSafeHttpsUrl(htmlUrl))
            {
                info.ReleaseUrl = htmlUrl;
            }

            info.ReleaseNotes = SimpleJsonHelper.GetString(root, "body");

            object rawAssets;
            if (root.TryGetValue("assets", out rawAssets))
            {
                List<object> assets = rawAssets as List<object>;
                if (assets != null)
                {
                    for (int i = 0; i < assets.Count; i++)
                    {
                        Dictionary<string, object> asset = assets[i] as Dictionary<string, object>;
                        if (asset == null) continue;

                        string name = SimpleJsonHelper.GetString(asset, "name");
                        string dlUrl = SimpleJsonHelper.GetString(asset, "browser_download_url");
                        if (string.IsNullOrEmpty(name) || !IsSafeHttpsUrl(dlUrl)) continue;

                        string lower = name.ToLowerInvariant();
                        if (lower.Contains("setup") && lower.EndsWith(".exe"))
                        {
                            info.InstallerUrl = dlUrl;
                        }
                        else if (lower.EndsWith(".zip") || lower.EndsWith(".exe"))
                        {
                            if (string.IsNullOrEmpty(info.PortableUrl))
                            {
                                info.PortableUrl = dlUrl;
                            }
                        }
                    }
                }
            }

            info.Success = true;
            info.IsUpdateAvailable = CompareVersions(info.LatestVersion, info.CurrentVersion) > 0;
            return info;
        }

        public static string NormalizeVersionString(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "0.0.0";
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(1).Trim();
            }
            int dashIdx = s.IndexOf('-');
            if (dashIdx > 0) s = s.Substring(0, dashIdx);
            int plusIdx = s.IndexOf('+');
            if (plusIdx > 0) s = s.Substring(0, plusIdx);
            return s;
        }

        public static int CompareVersions(string left, string right)
        {
            int[] a = ParseNumericSegments(NormalizeVersionString(left));
            int[] b = ParseNumericSegments(NormalizeVersionString(right));
            int len = Math.Max(a.Length, b.Length);
            for (int i = 0; i < len; i++)
            {
                int va = i < a.Length ? a[i] : 0;
                int vb = i < b.Length ? b[i] : 0;
                if (va != vb) return va.CompareTo(vb);
            }
            return 0;
        }

        private static int[] ParseNumericSegments(string version)
        {
            if (string.IsNullOrEmpty(version)) return new int[] { 0 };
            string[] parts = version.Split('.');
            List<int> nums = new List<int>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                int n = 0;
                if (int.TryParse(parts[i].Trim(), out n) && n >= 0)
                {
                    nums.Add(n);
                }
                else
                {
                    nums.Add(0);
                }
            }
            return nums.Count > 0 ? nums.ToArray() : new int[] { 0 };
        }

        private static bool IsSafeHttpsUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase);
        }
    }
}
