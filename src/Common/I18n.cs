using System;
using System.Drawing;
using System.IO;
using System.Text;

namespace SpeedThree
{
    // ==========================================
    // Localization & Internationalization (I18n)
    // ==========================================
    public enum AppLanguage
    {
        Persian,
        English
    }

    public static class I18n
    {
        public static AppLanguage Current = AppLanguage.Persian;

        private static string ConfigPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "speedthree");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "app_config.ini");
            }
        }

        public static void LoadPreference()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("Language=", StringComparison.OrdinalIgnoreCase))
                        {
                            string val = line.Substring("Language=".Length).Trim();
                            if (val.Equals("English", StringComparison.OrdinalIgnoreCase))
                                Current = AppLanguage.English;
                            else
                                Current = AppLanguage.Persian;
                        }
                    }
                }
            }
            catch { }
        }

        public static void SavePreference()
        {
            try
            {
                File.WriteAllText(ConfigPath, "Language=" + Current.ToString() + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsFa { get { return Current == AppLanguage.Persian; } }

        public static string T(string fa, string en)
        {
            return Current == AppLanguage.Persian ? fa : en;
        }

        public static Font UIFont(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style);
        }

        public static Font UIFont(float size)
        {
            return UIFont(size, FontStyle.Regular);
        }
    }
}
