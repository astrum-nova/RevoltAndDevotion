using HarmonyLib;
using TeamCherry.Localization;

namespace RevoltAndDevotion;

[HarmonyPatch(typeof(Language), "Get")]
[HarmonyPatch([typeof(string), typeof(string)])]
public class TitleNamePatch
{
    private static void Postfix(string key, string sheetTitle, ref string __result)
    {
        __result = key switch
        {
            "FIRST_WEAVER_SUPER" or "SPINNER_SUPER" => "First Sinner and Widow",
            "FIRST_WEAVER_MAIN" or "SPINNER_MAIN" => "Revolt and Devotion",
            _ => __result
        };
    }
}