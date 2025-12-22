using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HutongGames.PlayMaker.Actions;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Silksong.FsmUtil;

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

    public static async Task<GameObject> LoadWidowIntoScene(
        string sourceScene,
        string widowRootName,
        Scene targetScene
    )
    {
        // 1. Load scene bundle
        string bundlePath = Path.Combine(sceneFolder, $"{sourceScene}.bundle".ToLower());
        string bundleBells = Path.Combine(bellsFolder, $"localpoolprefabs_assets_areabell.bundle".ToLower());
        AssetBundle bundlePathLoad = AssetBundle.LoadFromFile(bundlePath);
        AssetBundle bundleBellsLoad = AssetBundle.LoadFromFile(bundleBells);

        //GameObject projectilePrefab = bundleBellsLoad.LoadAsset<GameObject>("Spinner_Harp_Projectile");
        var AllBellAssets = bundleBellsLoad.LoadAllAssets();
        var SpinnerAtkBellControl = (AllBellAssets.FirstOrDefault(asset => asset.name == "Spinner AtkBell") as GameObject)!.GetComponent<PlayMakerFSM>();
        
        // 2. Load scene additively
        await SceneManager.LoadSceneAsync(sourceScene, LoadSceneMode.Additive);

        Scene widowScene = SceneManager.GetSceneByName(sourceScene);
        if (!widowScene.isLoaded)
        {
            Debug.LogError($"Scene {sourceScene} failed to load");
            return null;
        }

        // 4. Instantiate + move
        GameObject widowClone = Object.Instantiate( 
                FindGameObjectInChildren("Boss Scene", 
                FindGameObjectInChildren("Normal World", 
                widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "Black Thread States Thread Only Variant")!)));
        GameObject _Managers = widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "_Managers")!;
        GameObject.Destroy(FindGameObjectInChildren("Gates", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("CamLock B", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Intro Spinner", widowClone));
        /*
        GameObject.Destroy(FindGameObjectInChildren("Bellshrine Sequence Bellhart", widowClone));
        */
        GameObject.Destroy(FindGameObjectInChildren("Bell Bench", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Challenge Region", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Speak Region", widowClone));
        var spinnerBoss = FindGameObjectInChildren("Spinner Boss", widowClone);
        var bindBox = spinnerBoss.GetComponent<ConstrainPosition>();
        bindBox.constrainX = false;

        SceneManager.MoveGameObjectToScene(widowClone, targetScene);
        SceneManager.MoveGameObjectToScene(_Managers, targetScene);

        // 5. Unload scene + bundle
        var keepObjects = new Hook(typeof(AssetBundle).GetMethod(nameof(AssetBundle.UnloadAsync)),
            to: (RuntimeILReferenceBag.FastDelegateInvokers.Func<AssetBundle, bool, AssetBundleUnloadOperation> orig, AssetBundle self, bool _) => orig(self, false));
        await SceneManager.UnloadSceneAsync(sourceScene);
        //await bundle.UnloadAsync(false);

        return widowClone;
    }

    public static GameObject FindGameObjectInChildren(string gameObjectName, GameObject parent)
    {
        GameObject result = null;
        foreach (Transform child in parent.transform) if (child.gameObject.name == gameObjectName) result = child.gameObject;
        return result;
    }
}

/*
Black Thread States Thread Only Variant
Normal World
Boss Scene
Spinner Boss
*/