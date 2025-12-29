using System;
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
    //! private static readonly ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("<<<<<<<<<<Revolt And Devotion>>>>>>>>>>");
    //! public static void log(string msg) => logger.LogInfo(msg);
    //! DEBUG
    private static RevoltAndDevotionPlugin Instance { get; set; } = null!;
    public static bool foundWidowControl;
    public static bool foundSinnerControl;
    private static bool p2ForBoth;
    private static int lastSinnerHp;
    private static int PHASE_1_HP = 1300;
    private static int PHASE_2_HP = 1000;
    private static int PHASE_3_HP = 630;
    private const float WIDOW_GROUND = 18.5f;
    public static PlayMakerFSM widowControl;
    public static PlayMakerFSM sinnerControl;
    private static HealthManager widowHealthManager;
    private static HealthManager sinnerHealthManager;
    private static Transform? widowTransform;
    private static GameObject widowClone;
    private void Awake()
    {
        Instance = this;
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        PHASE_1_HP = Config.Bind(
            "Revolt And Devotion",
            "Phase 1 HP",
            1300,
            "Sets the starting HP"
        ).Value;
        PHASE_2_HP = Config.Bind(
            "Revolt And Devotion",
            "Phase 2 HP",
            1000,
            "Sets the HP where widow unlocks the mass bells attack"
        ).Value;
        PHASE_3_HP = Config.Bind(
            "Revolt And Devotion",
            "Phase 3 HP",
            630,
            "Sets the HP for phase 2"
        ).Value;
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
        widowClone = await WidowSceneLoader.LoadWidowIntoScene(
            sourceScene: "Belltown_Shrine", 
            targetScene: SceneManager.GetSceneByName("Slab_10b"));
        SetupWidow();
    }
    private static void SetupWidow()
    {
        widowClone.transform.position = new Vector3(47, WIDOW_GROUND, 0f);
        var websBehind = WidowSceneLoader.FindGameObjectInChildren("Bellshrine Sequence Bellhart", widowClone);
        websBehind.transform.position = new Vector3(websBehind.transform.position.x, websBehind.transform.position.y, 0.3f);
        var spinnerBoss = WidowSceneLoader.FindGameObjectInChildren("Spinner Boss", widowClone);
        var bindBox = spinnerBoss.GetComponent<ConstrainPosition>();
        bindBox.constrainX = true;
        bindBox.xMin = 23.4001f;
        bindBox.xMax = 53.5146f;
        var harpShots = WidowSceneLoader.FindGameObjectInChildren("HarpShots", widowClone);
        var bellShot1 = WidowSceneLoader.FindGameObjectInChildren("Spinner BellShot 1", harpShots);
        var bellShot2 = WidowSceneLoader.FindGameObjectInChildren("Spinner BellShot 2", harpShots);
        bellShot1.LocateMyFSM("Control").GetFirstActionOfType<FloatClamp>("Pos R")!.maxValue = 49;
        bellShot1.LocateMyFSM("Control").GetFirstActionOfType<FloatClamp>("Pos L")!.minValue = 28;
        bellShot2.LocateMyFSM("Control").GetFirstActionOfType<FloatClamp>("Pos R")!.maxValue = 49;
        bellShot2.LocateMyFSM("Control").GetFirstActionOfType<FloatClamp>("Pos L")!.minValue = 28;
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
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams L"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams L 2"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams R"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams R 2"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Mid"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Mid 2"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Outer"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Slams Outer 2"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 1"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 2"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 3"));
        ShiftSlams(widowControl.GetActionsOfType<SpawnObjectFromGlobalPoolDelay>("Ptn 4"));
        
        widowControl.GetLastActionOfType<CompareHP>("Phase Check")!.integer2 = PHASE_2_HP;
        widowClone.SetActive(true);
        PlayerData.instance.encounteredFirstWeaver = true;
    }
    private static void ShiftSlams(SpawnObjectFromGlobalPoolDelay[] bells)
    {
        foreach (var t in bells) t.position.Value -= new Vector3(14.5f, 0, 0);
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
    private static void OnFsmStart(PlayMakerFSM __instance)
    {
        if (!__instance.name.StartsWith("Spinner AtkBell")) return;
        __instance.gameObject.AddComponent<BellStunner>();
        RemoveEventFromState(__instance, "Air", "WALL L");
        RemoveEventFromState(__instance, "Air", "WALL R");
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
            case "First Weaver" when !foundSinnerControl && __instance.name is "Refight Appear" or "Intro Flourish":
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
                widowTransform = widowControl.gameObject.transform;
                widowHealthManager.hp = PHASE_1_HP;
                sinnerHealthManager.hp = PHASE_1_HP;
                break;
            }
            case "Spinner Boss" when __instance.name == "Death Stagger":
                widowControl.Fsm.manualUpdate = true;
                Instance.StartCoroutine(StopWidowAfterDeath());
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
    private static IEnumerator StopWidowAfterDeath()
    {
        yield return new WaitForSeconds(3f);
        widowControl.Fsm.manualUpdate = false;
        widowControl.SetState("Tele Out");
        yield return new WaitForSeconds(0.25f);
        widowControl.Fsm.manualUpdate = true;
    }
    private void LateUpdate()
    {
        if (!foundWidowControl || !foundSinnerControl) return;
        if (widowTransform!.position.y < 12)
        {
            widowTransform.position = new Vector3(widowControl.gameObject.transform.position.x, 12, 0);
            if (widowControl.ActiveStateName.StartsWith("DashSlash") && !widowControl.ActiveStateName.EndsWith("Land")) widowControl.SetState("DashSlash Land");
        }
        var sinnerHp = sinnerHealthManager.hp;
        var widowHp = widowHealthManager.hp;
        var sharedHp = lastSinnerHp >= sinnerHp ? Math.Min(sinnerHp, widowHp) : Math.Max(sinnerHp, widowHp);
        if (!p2ForBoth && sharedHp < PHASE_3_HP)
        {
            sinnerControl.SetState("Death Stagger F");
            widowControl.SetState("Death Stagger F");
            p2ForBoth = true;
            sharedHp = PHASE_3_HP;
        }
        if (sinnerHp <= 0 || widowHp <= 0)
        {
            sinnerHealthManager.Die(0, AttackTypes.Generic, false);
            widowHealthManager.Die(0, AttackTypes.Generic, false);
            foundWidowControl = false;
            foundSinnerControl = false;
            p2ForBoth = false;
        }
        sinnerHealthManager.hp = sharedHp;
        widowHealthManager.hp = sharedHp;
        lastSinnerHp = sinnerHp;
    }
}
//! Slab_10b
//! Belltown_Shrine
//! 23.40009
//! 53.51461
