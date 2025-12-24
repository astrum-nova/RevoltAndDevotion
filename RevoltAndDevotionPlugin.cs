using System;
using System.Collections;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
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
    private static bool foundWidowControl;
    private static bool foundSinnerControl;
    private static PlayMakerFSM widowControl;
    private static PlayMakerFSM sinnerControl;
    private static HealthManager widowHealthManager;
    private static HealthManager sinnerHealthManager;
    private const float WIDOW_GROUND = 18.5f;
    private const int WIDOW_PHASE_1 = 1300;
    private const int WIDOW_PHASE_2 = 1000;
    private const int WIDOW_PHASE_3 = 630;
    private static bool p2ForBoth;
    private static GameObject widowClone;
    private void Awake()
    {
        Instance = this;
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        Harmony.CreateAndPatchAll(typeof(RevoltAndDevotionPlugin));
    }
    public IEnumerator Start()
    {
        yield return new WaitForSeconds(2f);
        Harmony.CreateAndPatchAll(typeof(TitleNamePatch));
    }
    public void OnEnable() => SceneManager.sceneLoaded += sceneLoadSetup;
    public void OnDisable() => SceneManager.sceneLoaded -= sceneLoadSetup;
    private void sceneLoadSetup(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Slab_10b")
        {
            DeathReset();
            return;
        }
        SpawnWidow();
    }
    private static async void SpawnWidow()
    {
        var widow = await WidowSceneLoader.LoadWidowIntoScene(
            sourceScene: "Belltown_Shrine", 
            targetScene: SceneManager.GetSceneByName("Slab_10b"));
        SetupWidow(widow);
    }
    private static void SetupWidow(GameObject widowCloneP)
    {
        widowClone = widowCloneP;
        widowClone.transform.position = new Vector3(47, WIDOW_GROUND, 0f);
        var websBehind = WidowSceneLoader.FindGameObjectInChildren("Bellshrine Sequence Bellhart", widowClone);
        websBehind.transform.position = new Vector3(websBehind.transform.position.x, websBehind.transform.position.y, 0.3f);
        var spinnerBoss = WidowSceneLoader.FindGameObjectInChildren("Spinner Boss", widowClone);
        var bindBox = spinnerBoss.GetComponent<ConstrainPosition>();
        bindBox.constrainX = true;
        bindBox.xMin = 23.4001f;
        bindBox.xMax = 53.5146f;
        widowControl = spinnerBoss.LocateMyFSM("Control");
        widowHealthManager = widowControl.gameObject.GetComponent<HealthManager>();
        foundWidowControl = true;
        widowControl.GetFirstActionOfType<RandomFloat>("Random Pos")!.min = 25;
        widowControl.GetFirstActionOfType<RandomFloat>("Random Pos")!.max = 52;
        widowControl.GetFirstActionOfType<RandomFloat>("Close Pos")!.min = 25;
        widowControl.GetFirstActionOfType<RandomFloat>("Close Pos")!.max = 52;
        widowControl.GetFirstActionOfType<RandomFloat>("Close Pos Low")!.min = 25;
        widowControl.GetFirstActionOfType<RandomFloat>("Close Pos Low")!.max = 52;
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
        widowControl.GetLastActionOfType<Wait>("Death Stagger F")!.time = 1.2f;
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
        
        widowHealthManager.hp = WIDOW_PHASE_1;
        widowControl.GetLastActionOfType<CompareHP>("Phase Check")!.integer2 = WIDOW_PHASE_2;
        widowClone.SetActive(true);
        PlayerData.instance.encounteredFirstWeaver = true;
    }
    private static void shiftSlams(SpawnObjectFromGlobalPoolDelay[] bells)
    {
        foreach (var t in bells) t.position.Value -= new Vector3(14.5f, 0, 0);
    }
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
    private static void FixBellAirBounce(PlayMakerFSM __instance)
    {
        if (__instance.name.StartsWith("Spinner AtkBell"))
        {
            log("WE HAVE DONE IT ONCE BROMINE NITRATE BROCHACHO BODIE");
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
        if (removedCount > 0) state.Transitions = transitions.ToArray();
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(FsmState), "OnEnter")]
    private static void OnFsmStateEntered(FsmState __instance)
    {
        if (__instance.name == "Hornet Dead") DeathReset();
        switch (__instance.Fsm.FsmComponent.name)
        {
            case "First Weaver":
                if (!foundSinnerControl && __instance.name is "Refight Appear" or "Intro Flourish")
                {
                    sinnerControl = __instance.Fsm.FsmComponent;
                    sinnerHealthManager = sinnerControl.gameObject.GetComponent<HealthManager>();
                    foundSinnerControl = true;
                    widowControl.SetState("Intro In");
                    widowControl.gameObject.transform.position = new Vector3(32, 12, 0f);
                    widowControl.Fsm.manualUpdate = false;
                    Destroy(sinnerControl.gameObject.LocateMyFSM("Fake Death"));
                    Destroy(sinnerControl.gameObject.LocateMyFSM("Stun Control"));
                    Destroy(widowControl.gameObject.LocateMyFSM("Fake Death"));
                    Destroy(widowControl.gameObject.LocateMyFSM("Stun Control"));
                    widowControl.GetState("Death Stagger F")!.RemoveAction(14);
                    widowControl.GetState("Death Stagger")!.RemoveAction(18);
                }
                SinnerHandler(__instance.name);
                break;
            case "Spinner Boss":
                WidowHandler(__instance.name);
                break;
        }
    }
    private static void DeathReset()
    {
        foundWidowControl = false;
        foundSinnerControl = false;
        p2ForBoth = false;
        Destroy(widowClone);
    }
    private static void SinnerHandler(string stateName)
    {
        switch (stateName)
        {
            
        }
    }
    private static void WidowHandler(string stateName)
    {
        switch (stateName)
        {
            case "Death Stagger":
                widowControl.SetState("Tele Out");
                Instance.StartCoroutine(StopWidowAfterDeath());
                break;
        }
    }
    private static IEnumerator StopWidowAfterDeath()
    {
        yield return new WaitForSeconds(0.25f);
        widowControl.Fsm.manualUpdate = true;
    }
    private static void SetWidowPos(Vector3 newPos) => widowControl.gameObject.transform.position = newPos;
    private static int lastSinnerHp;
    private void LateUpdate()
    {
        if (!foundWidowControl || !foundSinnerControl) return;
        if (widowControl.gameObject.transform.position.y < 12)
        {
            SetWidowPos(new Vector3(widowControl.gameObject.transform.position.x, 12, 0));
            if (widowControl.ActiveStateName.StartsWith("DashSlash") && !widowControl.ActiveStateName.EndsWith("Land")) widowControl.SetState("DashSlash Land");
        }
        if (sinnerHealthManager.hp == widowHealthManager.hp) return;
        var sharedHp = lastSinnerHp >= sinnerHealthManager.hp
            ? Math.Min(sinnerHealthManager.hp, widowHealthManager.hp)
            : Math.Max(sinnerHealthManager.hp, widowHealthManager.hp);
        if (!p2ForBoth && sharedHp < WIDOW_PHASE_3)
        {
            sinnerControl.SetState("Death Stagger F");
            widowControl.SetState("Death Stagger F");
            p2ForBoth = true;
        }
        if (sinnerHealthManager.hp <= 0 || widowHealthManager.hp <= 0)
        {
            sinnerHealthManager.Die(0, AttackTypes.Generic, false);
            widowHealthManager.Die(0, AttackTypes.Generic, false);
            foundWidowControl = false;
            foundSinnerControl = false;
            p2ForBoth = false;
        }
        sinnerHealthManager.hp = sharedHp;
        widowHealthManager.hp = sharedHp;
        lastSinnerHp = sinnerHealthManager.hp;
    }
}
//! Slab_10b
//! Belltown_Shrine
//! 23.40009
//! 53.51461
