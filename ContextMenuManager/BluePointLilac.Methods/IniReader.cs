using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BluePointLilac.Methods
{
    public sealed class IniReader
    {
        public IniReader() { }

        public IniReader(StringBuilder sb) => LoadStringBuilder(sb);

        public IniReader(string filePath) => LoadFile(filePath);

        private readonly Dictionary<string, Dictionary<string, string>> RootDic
            = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public string[] Sections => RootDic.Keys.ToArray();

        public void LoadStringBuilder(StringBuilder sb)
        {
            RootDic.Clear();
            if(sb == null || sb.Length == 0) return;
            using(var reader = new StringReader(sb.ToString()))
            {
                ReadLines(reader);
            }
        }

        public void LoadFile(string filePath)
        {
            RootDic.Clear();
            if(!File.Exists(filePath)) return;
            using(var reader = new StreamReader(filePath, EncodingType.GetType(filePath)))
            {
                ReadLines(reader);
            }
        }

        private void ReadLines(TextReader reader)
        {
            Dictionary<string, string> keyValues = null;
            string rawLine;
            while((rawLine = reader.ReadLine()) != null)
            {
                string line = rawLine.Trim();
                if(line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal)
                    || line.StartsWith("#", StringComparison.Ordinal)) continue;

                if(line.StartsWith("[", StringComparison.Ordinal))
                {
                    keyValues = null;
                    int closingBracket = line.IndexOf(']');
                    if(closingBracket < 1) continue;
                    string section = line.Substring(1, closingBracket - 1);
                    // Keep the existing first-section and first-key priority.
                    if(RootDic.ContainsKey(section)) continue;
                    keyValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    RootDic.Add(section, keyValues);
                    continue;
                }

                int equals = line.IndexOf('=');
                if(keyValues == null || equals < 0) continue;
                string key = line.Substring(0, equals).TrimEnd();
                if(!keyValues.ContainsKey(key))
                    keyValues.Add(key, line.Substring(equals + 1).TrimStart());
            }
        }

        public string GetValue(string section, string key)
        {
            if(RootDic.TryGetValue(section, out Dictionary<string, string> sectionDic))
                if(sectionDic.TryGetValue(key, out string value))
                    return value;
            return string.Empty;
        }

        public bool TryGetValue(string section, string key, out string value)
        {
            value = GetValue(section, key);
            return value != string.Empty;
        }

        public string[] GetSectionKeys(string section)
        {
            if(!RootDic.ContainsKey(section)) return null;
            else return RootDic[section].Keys.ToArray();
        }

        public bool RemoveSection(string section)
        {
            return RootDic.Remove(section);
        }

        public bool RemoveKey(string section, string key)
        {
            if(RootDic.ContainsKey(section))
            {
                return RootDic[section].Remove(key);
            }
            return false;
        }

        public void AddValue(string section, string key, string value)
        {
            if(RootDic.ContainsKey(section))
            {
                if(RootDic[section].ContainsKey(key))
                {
                    RootDic[section][key] = value;
                }
                else
                {
                    RootDic[section].Add(key, value);
                }
            }
            else
            {
                var dic = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                RootDic.Add(section, dic);
                dic.Add(key, value);
            }
        }

        public void SaveFile(string filePath)
        {
            List<string> lines = new List<string>();
            foreach(var item in RootDic)
            {
                lines.Add("[" + item.Key + "]");
                foreach(var key in item.Value)
                {
                    lines.Add(key.Key + " = " + key.Value);
                }
                lines.Add("");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
            FileAttributes attributes = FileAttributes.Normal;
            Encoding encoding = Encoding.Unicode;
            if(File.Exists(filePath))
            {
                encoding = EncodingType.GetType(filePath);
                attributes = File.GetAttributes(filePath);
                File.SetAttributes(filePath, FileAttributes.Normal);
            }
            File.WriteAllLines(filePath, lines.ToArray(), encoding);
            File.SetAttributes(filePath, attributes);
        }
    }
}