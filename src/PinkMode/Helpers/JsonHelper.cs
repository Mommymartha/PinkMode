using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace PinkMode.Helpers
{
    public static class JsonHelper
    {
        private const int MaxJsonLength = 16 * 1024 * 1024; // 16 MB safety cap

        public static string Serialize<T>(T value)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = MaxJsonLength };
            string raw = serializer.Serialize(value);
            return FormatPretty(raw);
        }

        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return default(T);
            }

            var serializer = new JavaScriptSerializer { MaxJsonLength = MaxJsonLength };
            return serializer.Deserialize<T>(json);
        }

        public static void SaveToFile<T>(string path, T value)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("JSON file path cannot be empty.", nameof(path));
            }

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string content = Serialize(value);
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, content, new UTF8Encoding(false));

            if (File.Exists(path))
            {
                string backupTemp = path + ".bak_tmp";
                try
                {
                    if (File.Exists(backupTemp))
                    {
                        File.Delete(backupTemp);
                    }
                    File.Replace(tempPath, path, backupTemp, true);
                    if (File.Exists(backupTemp))
                    {
                        File.Delete(backupTemp);
                    }
                }
                catch
                {
                    // Fallback for cross-volume or locked-file edge cases
                    File.Copy(tempPath, path, true);
                    File.Delete(tempPath);
                }
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        public static T LoadFromFile<T>(string path)
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            return Deserialize<T>(json);
        }

        public static string FormatPretty(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(json.Length * 2);
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];

                if (inString)
                {
                    sb.Append(ch);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                switch (ch)
                {
                    case '"':
                        inString = true;
                        sb.Append(ch);
                        break;
                    case '{':
                    case '[':
                        sb.Append(ch);
                        if (i + 1 < json.Length && ((ch == '{' && json[i + 1] == '}') || (ch == '[' && json[i + 1] == ']')))
                        {
                            sb.Append(json[++i]);
                        }
                        else
                        {
                            sb.AppendLine();
                            indent++;
                            AppendIndent(sb, indent);
                        }
                        break;
                    case '}':
                    case ']':
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        AppendIndent(sb, indent);
                        sb.Append(ch);
                        break;
                    case ',':
                        sb.Append(ch);
                        sb.AppendLine();
                        AppendIndent(sb, indent);
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        if (!char.IsWhiteSpace(ch))
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }

            return sb.ToString();
        }

        private static void AppendIndent(StringBuilder sb, int indent)
        {
            for (int i = 0; i < indent; i++)
            {
                sb.Append("  ");
            }
        }
    }
}
