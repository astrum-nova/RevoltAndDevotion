using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HutongGames.PlayMaker.Actions;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Silksong.FsmUtil;
using Object = UnityEngine.Object;

internal static class WidowSceneLoader
{
    private static readonly string sceneFolder = Path.Combine(
        Application.streamingAssetsPath,
        "aa",
        Application.platform switch
        {
            RuntimePlatform.WindowsPlayer => "StandaloneWindows64",
            RuntimePlatform.OSXPlayer => "StandaloneOSX",
            RuntimePlatform.LinuxPlayer => "StandaloneLinux64",
            _ => ""
        },
        "scenes_scenes_scenes"
    );
    private static readonly string bellsFolder = Path.Combine(
        Application.streamingAssetsPath,
        "aa",
        Application.platform switch
        {
            RuntimePlatform.WindowsPlayer => "StandaloneWindows64",
            RuntimePlatform.OSXPlayer => "StandaloneOSX",
            RuntimePlatform.LinuxPlayer => "StandaloneLinux64",
            _ => ""
        }
    );
    private static AssetBundle? sceneBundle;
    private static AssetBundle? bellsBundle;
    private static GameObject? _Managers;
    private static GameObject? widowClone;
    public static async Task<GameObject> LoadWidowIntoScene(
        string sourceScene,
        Scene targetScene
    )
    {
        sceneBundle?.Unload(true); 
        bellsBundle?.Unload(true);
        sceneBundle = null;
        bellsBundle = null;
        string bundlePath = Path.Combine(sceneFolder, $"{sourceScene}.bundle".ToLower());
        sceneBundle = AssetBundle.LoadFromFile(bundlePath);
        string bundleBells = Path.Combine(bellsFolder, "localpoolprefabs_assets_areabell.bundle".ToLower());
        bellsBundle = AssetBundle.LoadFromFile(bundleBells);
        await SceneManager.LoadSceneAsync(sourceScene, LoadSceneMode.Additive);
        Scene widowScene = SceneManager.GetSceneByName(sourceScene);
        widowClone = Object.Instantiate( 
             FindGameObjectInChildren("Boss Scene", 
              FindGameObjectInChildren("Normal World", 
              widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "Black Thread States Thread Only Variant")!)));
        _Managers = widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "_Managers")!;

        GameObject.Destroy(FindGameObjectInChildren("Gates", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("CamLock B", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Intro Spinner", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Bell Bench", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Challenge Region", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Speak Region", widowClone));
        var spinnerBoss = FindGameObjectInChildren("Spinner Boss", widowClone);
        var bindBox = spinnerBoss.GetComponent<ConstrainPosition>();
        bindBox.constrainX = false;

        SceneManager.MoveGameObjectToScene(widowClone, targetScene);
        SceneManager.MoveGameObjectToScene(Object.Instantiate(_Managers), targetScene);

        var keepObjects = new Hook(typeof(AssetBundle).GetMethod(nameof(AssetBundle.UnloadAsync)), to: (RuntimeILReferenceBag.FastDelegateInvokers.Func<AssetBundle, bool, AssetBundleUnloadOperation> orig, AssetBundle self, bool _) => orig(self, false));
        
        await SceneManager.UnloadSceneAsync(sourceScene);

        return widowClone;
    }
    public static GameObject FindGameObjectInChildren(string gameObjectName, GameObject parent)
    {
        GameObject result = null;
        foreach (Transform child in parent.transform) if (child.gameObject.name == gameObjectName) result = child.gameObject;
        return result!;
    }
}

/*
Black Thread States Thread Only Variant
Normal World
Boss Scene
Spinner Boss
*/