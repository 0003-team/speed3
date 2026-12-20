using System;

namespace SpeedThree
{
    public static class FormatUtils
    {
        public static string FormatDataSize(ulong bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024.0) return string.Format("{0:0.0} KB", kb);
            double mb = kb / 1024.0;
            if (mb < 1024.0) return string.Format("{0:0.0} MB", mb);
            double gb = mb / 1024.0;
            if (gb < 1024.0) return string.Format("{0:0.00} GB", gb);
            double tb = gb / 1024.0;
            return string.Format("{0:0.00} TB", tb);
        }

        public static string FormatSpeed(double bytesPerSec)
        {
            if (bytesPerSec <= 0) return "0.0 KB/s";
            double kb = bytesPerSec / 1024.0;
            if (kb >= 1024.0)
            {
                return string.Format("{0:0.0} MB/s", kb / 1024.0);
            }
            return string.Format("{0:0.0} KB/s", kb);
        }

        public static string SanitizeCsvCell(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";
            string clean = value.Replace("\r", " ").Replace("\n", " ");
            string trimmed = clean.TrimStart();
            if (clean[0] == '\t' ||
                (trimmed.Length > 0 && (trimmed[0] == '=' || trimmed[0] == '+' || trimmed[0] == '-' || trimmed[0] == '@')))
            {
                clean = "'" + clean;
            }
            return "\"" + clean.Replace("\"", "\"\"") + "\"";
        }
    }
}
