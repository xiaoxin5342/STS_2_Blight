using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;

namespace BlightMod.Localization
{
    internal static class BlightLocalization
    {
        private const string MissingLocalizationFallback = "error本地化错误";
        private const string AllLocalizationFileName = "all.loc";
        private static readonly string[] ModLocalizationRoots =
        {
            "res://localization",
            "res://blight/localization",
            "res://mods/blight/localization",
            "res://mods/Blight/localization",
        };

        private static readonly Dictionary<string, Dictionary<string, string>> ExternalLanguagePackCache =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyDictionary<string, string> GetRelics(string language)
        {
            return GetMergedLocalizationPack(language);
        }

        public static IReadOnlyDictionary<string, string> GetEnchantments(string language)
        {
            return GetMergedLocalizationPack(language);
        }

        public static IReadOnlyDictionary<string, string> GetModifiers(string language)
        {
            return GetMergedLocalizationPack(language);
        }

        public static IReadOnlyDictionary<string, string> GetPowers(string language)
        {
            return GetMergedLocalizationPack(language);
        }

        public static IReadOnlyDictionary<string, string> GetCards(string language)
        {
            return GetMergedLocalizationPack(language);
        }

        public static string GetText(string key)
        {
            string language = LocManager.Instance?.Language ?? "eng";
            Dictionary<string, string> pack = GetMergedLocalizationPack(language);
            if (pack.TryGetValue(key, out string? text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            Dictionary<string, string> englishPack = GetMergedLocalizationPack("eng");
            if (englishPack.TryGetValue(key, out text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
            Log.Info($"[Blight][Loc] GetText miss: lang={language}, key={key}, packHas={pack.ContainsKey(key)}, engHas={englishPack.ContainsKey(key)}");
            return MissingLocalizationFallback;
        }

        public static void ClearExternalCache()
        {
            ExternalLanguagePackCache.Clear();
        }

        public static string Format(string key, params (string Name, string Value)[] replacements)
        {
            string text = GetText(key);
            foreach ((string name, string value) in replacements)
            {
                text = text.Replace("{" + name + "}", value ?? string.Empty, StringComparison.Ordinal);
            }

            return text;
        }

        private static Dictionary<string, string> GetMergedLocalizationPack(string language)
        {
            string cacheKey = string.IsNullOrWhiteSpace(language) ? "eng" : language;
            if (ExternalLanguagePackCache.TryGetValue(cacheKey, out Dictionary<string, string>? cached))
            {
                return cached;
            }

            Dictionary<string, string> merged = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string folder in GetLanguageFolderFallbackChain(language))
            {
                foreach (string root in ModLocalizationRoots)
                {
                    string path = root + "/" + folder + "/" + AllLocalizationFileName;
                    MergeInto(merged, LoadExternalTableFile(path));
                }

                foreach (string absolutePath in GetAbsoluteLocalizationPaths(folder))
                {
                    MergeInto(merged, LoadExternalTableFile(absolutePath));
                }
            }

            if (merged.Count == 0)
            {
                Log.Warn($"[Blight][Loc] Loaded 0 localization keys for language='{cacheKey}'. Check localization file paths.");
            }

            ExternalLanguagePackCache[cacheKey] = merged;
            Log.Info($"[Blight][Loc] Cached localization pack for language='{cacheKey}', entries={merged.Count}");
            return merged;
        }

        private static IEnumerable<string> GetAbsoluteLocalizationPaths(string folder)
        {
            string? assemblyLocation = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrWhiteSpace(assemblyLocation))
            {
                yield break;
            }

            string? modDir = Path.GetDirectoryName(assemblyLocation);
            if (string.IsNullOrWhiteSpace(modDir))
            {
                yield break;
            }

            yield return Path.Combine(modDir, "localization", folder, AllLocalizationFileName);
            yield return Path.Combine(modDir, "blight", "localization", folder, AllLocalizationFileName);
        }

        private static bool IsChineseLanguage(string? language)
        {
            return string.Equals(language, "zhs", StringComparison.OrdinalIgnoreCase)
                || string.Equals(language, "zht", StringComparison.OrdinalIgnoreCase)
                || string.Equals(language, "chi", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRussianLanguage(string? language)
        {
            return string.Equals(language, "ru", StringComparison.OrdinalIgnoreCase)
                || string.Equals(language, "rus", StringComparison.OrdinalIgnoreCase)
                || string.Equals(language, "russian", StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> GetLanguageFolderFallbackChain(string? language)
        {
            List<string> folders = new List<string>();
            AddUniqueFolder(folders, "eng");

            if (IsChineseLanguage(language))
            {
                AddUniqueFolder(folders, "zhs");
                return folders;
            }

            if (IsRussianLanguage(language))
            {
                AddUniqueFolder(folders, "rus");
                return folders;
            }

            if (!string.IsNullOrWhiteSpace(language))
            {
                AddUniqueFolder(folders, language.ToLowerInvariant());
            }

            return folders;
        }

        private static void AddUniqueFolder(List<string> folders, string folder)
        {
            foreach (string existing in folders)
            {
                if (string.Equals(existing, folder, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            folders.Add(folder);
        }

        private static Dictionary<string, string> LoadExternalTableFile(string path)
        {
            Dictionary<string, string> empty = new Dictionary<string, string>(StringComparer.Ordinal);

            bool isResourcePath = path.StartsWith("res://", StringComparison.OrdinalIgnoreCase);
            if (isResourcePath && !Godot.FileAccess.FileExists(path))
            {
                return empty;
            }

            if (!isResourcePath && !File.Exists(path))
            {
                return empty;
            }

            try
            {
                string json;
                if (isResourcePath)
                {
                    using Godot.FileAccess file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
                    if (file == null)
                    {
                        return empty;
                    }

                    json = file.GetAsText();
                }
                else
                {
                    json = File.ReadAllText(path);
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    return empty;
                }

                return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                    ?? new Dictionary<string, string>(StringComparer.Ordinal);
            }
            catch (Exception ex)
            {
                Log.Warn($"[Blight][Loc] Failed to load external table={path}: {ex.Message}");
                return empty;
            }
        }

        private static void MergeInto(Dictionary<string, string> target, Dictionary<string, string> source)
        {
            foreach (KeyValuePair<string, string> pair in source)
            {
                target[pair.Key] = pair.Value;
            }
        }
    }
}
