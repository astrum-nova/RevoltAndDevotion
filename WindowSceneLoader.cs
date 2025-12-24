using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using RevoltAndDevotion;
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
    private static bool loadedAssets;
    public static async Task<GameObject> LoadWidowIntoScene(
        string sourceScene,
        Scene targetScene
    )
    {
        sceneBundle?.Unload(true); 
        sceneBundle = null;
        sceneBundle = AssetBundle.LoadFromFile(Path.Combine(sceneFolder, $"{sourceScene}.bundle".ToLower()));

        //? Ground bell telegraph, the animation with threads pulling bells up
        LoadAsset(@"atlases_assets_assets\sprites\_atlases\spinner_thread_pull.spriteatlas.bundle");
        LoadAsset("materials_assets_areabell.bundle");
        LoadAsset("tk2dcollections_assets_areabell.bundle");
        LoadAsset("localpoolprefabs_assets_areabell.bundle");
        LoadAsset("enemycorpses_assets_areabell.bundle");
        LoadAsset("tk2danimations_assets_areabell.bundle");
        LoadAsset("fsmtemplates_assets_areabell.bundle");
        LoadAsset("animations_assets_areabell.bundle");
        LoadAsset("textures_assets_areabell.bundle");
        LoadAsset("sfxdynamic_assets_areabell.bundle");
        LoadAsset("audiocuesdynamic_assets_areabell.bundle");
        LoadAsset("sfxstatic_assets_areabell.bundle");
        LoadAsset("audiocuesstatic_assets_areabell.bundle");

        //TODO: FIX ERRORS WHEN LOADING THESE EVERY TIME, MAYBE STORE THEM AND UNLOAD THEM ALL ON DEATH OR SCENE EXIT OR SOMETHING IDK
        
        await SceneManager.LoadSceneAsync(sourceScene, LoadSceneMode.Additive);
        Scene widowScene = SceneManager.GetSceneByName(sourceScene);
        
        var widowClone = Object.Instantiate( 
             FindGameObjectInChildren("Boss Scene", 
              FindGameObjectInChildren("Normal World", 
              widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "Black Thread States Thread Only Variant")!)));

        GameObject.Destroy(FindGameObjectInChildren("Gates", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("CamLock B", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Intro Spinner", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Bell Bench", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Challenge Region", widowClone));
        GameObject.Destroy(FindGameObjectInChildren("Speak Region", widowClone));

        SceneManager.MoveGameObjectToScene(widowClone, targetScene);
        SceneManager.MoveGameObjectToScene(Object.Instantiate(widowScene.GetRootGameObjects().FirstOrDefault(go => go.name == "_Managers")!), targetScene);
        await SceneManager.UnloadSceneAsync(sourceScene);
        
        if (!loadedAssets)
        {
            var keepObjects = new Hook(typeof(AssetBundle).GetMethod(nameof(AssetBundle.UnloadAsync)), to: (RuntimeILReferenceBag.FastDelegateInvokers.Func<AssetBundle, bool, AssetBundleUnloadOperation> orig, AssetBundle self, bool _) => orig(self, false));
            loadedAssets = true;
        }
        return widowClone;
    }
    private static void LoadAsset(string assetPath) => AssetBundle.LoadFromFile(Path.Combine(bellsFolder, assetPath.ToLower()));
    public static GameObject FindGameObjectInChildren(string gameObjectName, GameObject parent)
    {
        GameObject result = null;
        foreach (Transform child in parent.transform) if (child.gameObject.name == gameObjectName) result = child.gameObject;
        return result!;
    }
}