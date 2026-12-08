using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TrueStretchToggle
{
    public class ResolutionPreset
    {
        public string Name { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshRate { get; set; } // 0 = Auto (Highest Hz)
        public bool IsBuiltIn { get; set; }
        public bool IsHeader { get; set; }

        public ResolutionPreset() { }

        public ResolutionPreset(string name, int width, int height, bool isBuiltIn, int refreshRate = 0)
        {
            Name = name;
            Width = width;
            Height = height;
            RefreshRate = refreshRate;
            IsBuiltIn = isBuiltIn;
            IsHeader = false;
        }

        public static ResolutionPreset Header(string title)
        {
            return new ResolutionPreset { Name = title, IsHeader = true, IsBuiltIn = true };
        }
    }

    public class SavedPresetDto
    {
        public string Name { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Hz { get; set; } // 0 = Auto (Highest Hz)
    }

    public class AppConfig
    {
        public int LastWidth { get; set; }
        public int LastHeight { get; set; }
        public int LastHz { get; set; }
        public List<SavedPresetDto> CustomPresets { get; set; }

        public AppConfig()
        {
            LastWidth = 1280;
            LastHeight = 882;
            LastHz = 0;
            CustomPresets = new List<SavedPresetDto>();
        }
    }

    public static class ConfigManager
    {
        private static readonly Regex RxLastW = new Regex("\"LastWidth\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
        private static readonly Regex RxLastH = new Regex("\"LastHeight\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
        private static readonly Regex RxLastHz = new Regex("\"LastHz\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
        private static readonly Regex RxPresetObj = new Regex(
            "\\{\\s*\"Name\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"\\s*,\\s*\"Width\"\\s*:\\s*(\\d+)\\s*,\\s*\"Height\"\\s*:\\s*(\\d+)(?:\\s*,\\s*\"Hz\"\\s*:\\s*(\\d+))?\\s*\\}",
            RegexOptions.Compiled);

        public static string ConfigPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json"); }
        }

        public static List<ResolutionPreset> GetBuiltInPresets()
        {
            return new List<ResolutionPreset>
            {
                new ResolutionPreset("Subtle Stretch (High Clarity)", 1600, 1080, true),
                new ResolutionPreset("True Stretch ~1.45 (Meta)", 1568, 1080, true),
                new ResolutionPreset("True Stretch ~1.45 (Subtle)", 1566, 1080, true),
                new ResolutionPreset("4:3 Stretched (Sharpest)", 1440, 1080, true),
                new ResolutionPreset("True Stretch ~1.45 (Crisp)", 1440, 993, true),
                new ResolutionPreset("5:4 Stretched (Heavy)", 1350, 1080, true),
                new ResolutionPreset("True Stretch ~1.45 (High FPS)", 1280, 882, true)
            };
        }

        public static AppConfig Load(out string error)
        {
            error = null;
            if (!File.Exists(ConfigPath))
            {
                var def = new AppConfig();
                string saveErr;
                Save(def, out saveErr);
                return def;
            }

            try
            {
                string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                var cfg = new AppConfig();

                var mw = RxLastW.Match(json);
                if (mw.Success) cfg.LastWidth = int.Parse(mw.Groups[1].Value);

                var mh = RxLastH.Match(json);
                if (mh.Success) cfg.LastHeight = int.Parse(mh.Groups[1].Value);

                var mhz = RxLastHz.Match(json);
                if (mhz.Success) cfg.LastHz = int.Parse(mhz.Groups[1].Value);

                if (cfg.LastWidth < 320 || cfg.LastHeight < 200)
                {
                    cfg.LastWidth = 1280;
                    cfg.LastHeight = 882;
                }
                if (cfg.LastHz < 0 || cfg.LastHz > 1000) cfg.LastHz = 0;

                foreach (Match m in RxPresetObj.Matches(json))
                {
                    string name = UnescapeJson(m.Groups[1].Value);
                    int pw = int.Parse(m.Groups[2].Value);
                    int ph = int.Parse(m.Groups[3].Value);
                    int phz = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0;
                    if (phz < 0 || phz > 1000) phz = 0;
                    if (pw >= 320 && ph >= 200)
                    {
                        cfg.CustomPresets.Add(new SavedPresetDto { Name = name, Width = pw, Height = ph, Hz = phz });
                    }
                }
                return cfg;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return new AppConfig();
            }
        }

        public static bool Save(AppConfig config, out string error)
        {
            error = null;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"LastWidth\": " + config.LastWidth + ",");
                sb.AppendLine("  \"LastHeight\": " + config.LastHeight + ",");
                sb.AppendLine("  \"LastHz\": " + config.LastHz + ",");
                sb.Append("  \"CustomPresets\": [");
                if (config.CustomPresets != null && config.CustomPresets.Count > 0)
                {
                    sb.AppendLine();
                    for (int i = 0; i < config.CustomPresets.Count; i++)
                    {
                        var p = config.CustomPresets[i];
                        string comma = (i < config.CustomPresets.Count - 1) ? "," : "";
                        sb.AppendLine("    { \"Name\": \"" + EscapeJson(p.Name) + "\", \"Width\": " + p.Width + ", \"Height\": " + p.Height + ", \"Hz\": " + p.Hz + " }" + comma);
                    }
                    sb.Append("  ");
                }
                sb.AppendLine("]");
                sb.AppendLine("}");
                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        private static string UnescapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }
    }
}
