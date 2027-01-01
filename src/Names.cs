using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WardrobeRelay
{
    // Local labels only. Never use these keys to select the target of a game operation.
    internal sealed class Names
    {
        internal const int Limit = 36;
        private readonly string _path;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        private static string Digest(string input)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(input))).Replace("-", "");
        }

        // The game copies face parameters into scene actors but can drop the card filename.
        internal static string Profile(string name, byte sex, float[] face)
        {
            var data = new StringBuilder(name ?? "").Append('\0').Append(sex);
            foreach (float v in face) data.Append(':').Append(Math.Round(v * 10000).ToString(CultureInfo.InvariantCulture));
            return Digest(data.ToString());
        }

        internal static string Asset(string bundle, string asset) => Digest(bundle + "\0" + asset).Substring(0, 24);
        internal static string Item(int slot, string role, string assetId) => "s" + (slot + 1) + "." + role + "." + assetId;

        internal static string Clean(string text)
        {
            var value = new StringBuilder();
            foreach (char ch in text ?? "")
            {
                if (value.Length == Limit) break;
                value.Append(char.IsControl(ch) || ch == '\u2028' || ch == '\u2029' ? ' ' : ch);
            }
            if (value.Length > 0 && char.IsHighSurrogate(value[value.Length - 1])) value.Length--;
            return value.ToString().Trim();
        }

        internal Names() { } // Read-only fallback when the local file is inaccessible.

        internal Names(string folder, string profile)
        {
            _path = Path.Combine(folder, profile + ".txt");
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadAllLines(_path, Encoding.UTF8))
            {
                int separator = line.IndexOf('=');
                if (separator > 0) Set(line.Substring(0, separator), line.Substring(separator + 1));
            }
        }

        internal string Get(string key, string fallback = "") =>
            _values.TryGetValue(key, out var value) ? value : fallback;

        internal void Set(string key, string text)
        {
            string clean = Clean(text);
            if (clean.Length == 0) _values.Remove(key);
            else _values[key] = clean;
        }

        internal void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            var lines = new List<string>();
            foreach (var pair in _values) lines.Add(pair.Key + "=" + pair.Value);
            lines.Sort(StringComparer.Ordinal);
            var temp = _path + ".new";
            File.WriteAllLines(temp, lines.ToArray(), new UTF8Encoding(false));
            if (File.Exists(_path)) File.Replace(temp, _path, null);
            else File.Move(temp, _path);
        }
    }
}
