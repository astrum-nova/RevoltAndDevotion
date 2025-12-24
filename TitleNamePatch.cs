using HarmonyLib;
using TeamCherry.Localization;

namespace RevoltAndDevotion;

[HarmonyPatch(typeof(Language), "Get")]
[HarmonyPatch([typeof(string), typeof(string)])]
public class TitleNamePatch
{
    private static void Postfix(string key, string sheetTitle, ref string __result)
    {
        if (key == "FIRST_WEAVER_SUPER") __result = "First Sinner and Widow";
        if (key == "SPINNER_SUPER") __result = "First Sinner and Widow";
        if (key == "FIRST_WEAVER_MAIN") __result = "Revolt and Devotion";
        if (key == "SPINNER_MAIN") __result = "Revolt and Devotion";
    }
}