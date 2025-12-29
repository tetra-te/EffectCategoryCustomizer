using HarmonyLib;
using System.IO;
using System.Reflection;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Effects;

namespace EffectCategoryCustomizer
{
    public class Patch : IPlugin
    {
        public string Name => "エフェクトカテゴリカスタマイズ";

        public Patch()
        {
            var harmony = new Harmony("EffectCategoryCustomizer");

            var updatePluginOrderMethod = typeof(PluginLoader).GetMethod("UpdatePluginOrder", BindingFlags.NonPublic | BindingFlags.Static);
            var postfix = typeof(Patch).GetMethod(nameof(Postfix), BindingFlags.Public | BindingFlags.Static);

            var videoEffectFactory_get_Categories = typeof(VideoEffectFactory).PropertyGetter("Categories");
            var videoEffectPrefix = typeof(Patch).GetMethod(nameof(VideoEffectPrefix), BindingFlags.Public | BindingFlags.Static);

            var audioEffectFactory_get_Categories = typeof(AudioEffectFactory).PropertyGetter("Categories");
            var audioEffectPrefix = typeof(Patch).GetMethod(nameof(AudioEffectPrefix), BindingFlags.Public | BindingFlags.Static);

            harmony.Patch(updatePluginOrderMethod, postfix: new HarmonyMethod(postfix));
            harmony.Patch(videoEffectFactory_get_Categories, prefix: new HarmonyMethod(videoEffectPrefix));
            harmony.Patch(audioEffectFactory_get_Categories, prefix: new HarmonyMethod(audioEffectPrefix));
        }

        public static void Postfix()
        {
            Data.InitVideoEffect();
            Data.InitAudioEffect();
        }

        public static bool VideoEffectPrefix(VideoEffectFactory __instance, ref string[] __result)
        {
            var name = __instance.Name;

            if (!Data.VideoEffectCategories.ContainsKey(name))
            {
                return true;
            }

            var result = Data.VideoEffectCategories[name];

            foreach (var r in result)
            {
                if (string.IsNullOrWhiteSpace(r))
                {
                    return true;
                }
            }

            __result = result;
            return false;
        }

        public static bool AudioEffectPrefix(AudioEffectFactory __instance, ref string[] __result)
        {
            var name = __instance.Name;

            if (!Data.AudioEffectCategories.ContainsKey(name))
            {
                return true;
            }

            var result = Data.AudioEffectCategories[name];

            foreach (var r in result)
            {
                if (string.IsNullOrWhiteSpace(r))
                {
                    return true;
                }
            }

                __result = result;
            return false;
        }
    }

    public static class Data
    {
        private static readonly string dir = Path.Combine(AppDirectories.PluginDirectory, "EffectCategoryCustomizer");
        private static readonly string videoEffectSettingFile = Path.Combine(dir, "映像エフェクト.txt");
        private static readonly string audioEffectSettingFile = Path.Combine(dir, "音声エフェクト.txt");

        public static Dictionary<string, string[]> VideoEffectCategories;
        public static Dictionary<string, string[]> AudioEffectCategories;

        public static void InitVideoEffect()
        {
            var types = PluginLoader.VideoEffects;

            var defaultCategories = new Dictionary<string, string[]>();

            foreach (var type in types)
            {
                var attribute = type.GetCustomAttribute<VideoEffectAttribute>();

                if (attribute is null)
                {
                    continue;
                }

                defaultCategories[attribute.GetName()] = attribute.GetCategories();
            }

            if (!File.Exists(videoEffectSettingFile))
            {
                File.WriteAllLines(videoEffectSettingFile, DictionaryToLines(defaultCategories));
                VideoEffectCategories = defaultCategories;
                return;
            }

            var lines = File.ReadAllLines(videoEffectSettingFile);
            var dictionary = LinesToDictionary(lines);

            foreach (var d in dictionary)
            {
                defaultCategories[d.Key] = d.Value;
            }

            File.WriteAllLines(videoEffectSettingFile, DictionaryToLines(defaultCategories));
            VideoEffectCategories = defaultCategories;
        }

        public static void InitAudioEffect()
        {
            var types = PluginLoader.AudioEffects;

            var defaultCategories = new Dictionary<string, string[]>();

            foreach (var type in types)
            {
                var attribute = type.GetCustomAttribute<AudioEffectAttribute>();

                if (attribute is null)
                {
                    continue;
                }

                defaultCategories[attribute.GetName()] = attribute.GetCategories();
            }

            if (!File.Exists(audioEffectSettingFile))
            {
                File.WriteAllLines(audioEffectSettingFile, DictionaryToLines(defaultCategories));
                AudioEffectCategories = defaultCategories;
                return;
            }

            var lines = File.ReadAllLines(audioEffectSettingFile);
            var dictionary = LinesToDictionary(lines);

            foreach (var d in dictionary)
            {
                defaultCategories[d.Key] = d.Value;
            }

            File.WriteAllLines(audioEffectSettingFile, DictionaryToLines(defaultCategories));
            AudioEffectCategories = defaultCategories;
        }

        public static IEnumerable<string> DictionaryToLines(Dictionary<string, string[]> data)
        {
            foreach (var item in data)
            {
                if (string.IsNullOrWhiteSpace(item.Key) || item.Key.Contains('='))
                {
                    continue;
                }

                var valueResult = "";

                var toContinue = false;

                foreach (var v in item.Value)
                {
                    if (v.Contains('=') || v.Contains(',') || string.IsNullOrWhiteSpace(v))
                    {
                        toContinue = true;
                        break;
                    }
                    valueResult += v + ",";
                }

                if (toContinue) continue;

                if (valueResult.EndsWith(','))
                {
                    valueResult = valueResult.Substring(0, valueResult.Length - 1);
                }

                var result = item.Key + "=" + valueResult;

                yield return result;
            }
        }

        public static Dictionary<string, string[]> LinesToDictionary(string[] lines)
        {
            var result = new Dictionary<string, string[]>();

            foreach (var line in lines)
            {
                var splitedInHalf = line.Split('=');

                if (splitedInHalf.Length != 2)
                {
                    continue;
                }

                var key = splitedInHalf[0];

                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                var values = splitedInHalf[1];

                if (string.IsNullOrWhiteSpace(values))
                {
                    result[key] = [];
                    continue;
                }

                var splited = values.Split(',');

                var toContinue = false;

                foreach (var s in splited)
                {
                    if (string.IsNullOrWhiteSpace(s))
                    {
                        toContinue = true;
                        break;
                    }
                }

                if (toContinue) continue;

                result[key] = splited;
            }

            return result;
        }
    }
}
