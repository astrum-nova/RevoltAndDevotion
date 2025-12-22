using System.Collections;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RevoltAndDevotion;

[BepInAutoPlugin(id: "io.github.astrum-nova.revoltanddevotion")]
[BepInDependency("org.silksong-modding.fsmutil")]
public partial class RevoltAndDevotionPlugin : BaseUnityPlugin
{
    //! DEBUG
    private static readonly ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("<<<<<<<<<<Revolt And Devotion>>>>>>>>>>");
    public static void log(string msg) => logger.LogInfo(msg);
    //! DEBUG
    private static RevoltAndDevotionPlugin Instance { get; set; } = null!;
    private const float WIDOW_GROUND = 18.5f;
    private static bool foundWidowControl;
    private static bool foundSinnerControl;
    private void Awake()
    {
        Instance = this;
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        Harmony.CreateAndPatchAll(typeof(RevoltAndDevotionPlugin));
        Harmony.CreateAndPatchAll(typeof(PlayMakerUpdatePatch));
    }
    public void OnEnable() => SceneManager.sceneLoaded += sceneLoadSetup;
    public void OnDisable() => SceneManager.sceneLoaded -= sceneLoadSetup;
    private void sceneLoadSetup(Scene scene, LoadSceneMode mode)
    {
        log("Loaded scene: " + scene.name);

        switch (scene.name)
        {
            case "Slab_10b":
                SpawnWidow();
                return;
        }
    }
    private static async void SpawnWidow()
    {
        var widow = await WidowSceneLoader.LoadWidowIntoScene(
            sourceScene: "Belltown_Shrine", 
            widowRootName: "Spinner Boss", 
            targetScene: SceneManager.GetSceneByName("Slab_10b"));
        SetupWidow(widow);
    }
    private static PlayMakerFSM widowControl;
    private static PlayMakerFSM sinnerControl;
    private static void SetupWidow(GameObject widowClone)
    {
        widowClone.transform.position = new Vector3(47, WIDOW_GROUND, 0f);
        var spinnerBoss = WidowSceneLoader.FindGameObjectInChildren("Spinner Boss", widowClone);
        widowControl = spinnerBoss.LocateMyFSM("Control");
        foundWidowControl = true;
        widowControl.GetFirstActionOfType<RandomFloat>("Random Pos")!.min = 25;
        widowControl.GetFirstActionOfType<RandomFloat>("Random Pos")!.max = 52;
        widowControl.GetFirstActionOfType<CheckXPosition>("Set Scuttle")!.compareTo = 38.5f;
        widowControl.GetFirstActionOfType<CheckXPosition>("Scream Side")!.compareTo = 38.5f;
        widowControl.GetFirstActionOfType<CheckXPosition>("Ptn Choice")!.compareTo = 33;
        widowControl.GetLastActionOfType<CheckXPosition>("Ptn Choice")!.compareTo = 43;
        widowControl.GetFirstActionOfType<FloatClamp>("SlamString 1")!.minValue = 25;
        widowControl.GetFirstActionOfType<FloatClamp>("SlamString 1")!.maxValue = 52;
        widowControl.GetFirstActionOfType<FloatClamp>("SlamString 3")!.minValue = 25;
        widowControl.GetFirstActionOfType<FloatClamp>("SlamString 3")!.maxValue = 52;
        widowControl.GetFirstActionOfType<FloatCompare>("Aim SlamString")!.float2 = 52;
        widowControl.GetLastActionOfType<FloatCompare>("Aim SlamString")!.float2 = 25;
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams L"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams L 2"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams R"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams R 2"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Mid"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Mid 2"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Outer"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Outer 2"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 1"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 2"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 3"));
        shiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 4"));
        widowControl.Fsm.manualUpdate = true;
        widowClone.SetActive(true);
    }
    private static void shiftSlams(SpawnObjectFromGlobalPoolDelay[] bells)
    {
        for (var index = 0; index < bells.Length; index++)
        { 
            bells[index].position.Value -= new Vector3(14.5f, 0, 0);
        }
    }
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
    private static void FixBellAirBounce(PlayMakerFSM __instance)
    {
        if (__instance.name.StartsWith("Spinner AtkBell"))
        {
            RemoveEventFromState(__instance, "Air", "WALL L");
            RemoveEventFromState(__instance, "Air", "WALL R");
        }
    }
    public static void RemoveEventFromState(PlayMakerFSM fsm, string stateName, string eventName)
    {
        var state = fsm.Fsm.GetState(stateName);
        if (state?.Transitions == null) return;
        var transitions = state.Transitions.ToList();
        var removedCount = transitions.RemoveAll(t => t.EventName == eventName);
        if (removedCount > 0)
        {
            state.Transitions = transitions.ToArray();
            Debug.Log($"[Mod] Removed {removedCount} transition(s) for event '{eventName}' from state '{stateName}'");
        }
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(FsmState), "OnEnter")]
    private static void OnFsmStateEntered(FsmState __instance)
    {
        if (__instance.Fsm.FsmComponent.name == "First Weaver" && __instance.name is "Refight Appear" or "Intro Flourish")
        {
            sinnerControl = __instance.Fsm.FsmComponent;
            foundSinnerControl = true;
            widowControl.SetState("Set Intro Pos");
            widowControl.gameObject.transform.position = new Vector3(32, 12, 0f);
            widowControl.Fsm.manualUpdate = false;
            Instance.StartCoroutine(FixWidowScream());
        }
        switch (__instance.Fsm.FsmComponent.name)
        {
            case "First Weaver":
                SinnerHandler(__instance.name);
                break;
            case "Spinner Boss":
                WidowHandler(__instance.name);
                break;
        }
    }
    private static void SinnerHandler(string stateName)
    {
        //log("SINNER STATE ENTERED: " + stateName);
        switch (stateName)
        {

        }
    }
    private static void WidowHandler(string stateName)
    {
        //log("WIDOW STATE ENTERED: " + stateName);
        switch (stateName)
        {
            
        }
    }
    private static void SetWidowPos(Vector3 newPos) => widowControl.gameObject.transform.position = newPos;
    private static IEnumerator FixWidowScream()
    {
        yield return new WaitForSeconds(0.1f);
        widowControl.SetState("Scream Start");
    }
    private void LateUpdate()
    {
        if (foundWidowControl && widowControl.gameObject.transform.position.y < 12)
        {
            SetWidowPos(new Vector3(widowControl.gameObject.transform.position.x, 12, 0));
            if (widowControl.ActiveStateName.StartsWith("DashSlash") && !widowControl.ActiveStateName.EndsWith("Land")) widowControl.SetState("DashSlash Land");
        }
    }
}
public static class PlayMakerUpdatePatch
{

}
//! Slab_10b
//! Belltown_Shrine
//! 23.40009
//! 53.51461
