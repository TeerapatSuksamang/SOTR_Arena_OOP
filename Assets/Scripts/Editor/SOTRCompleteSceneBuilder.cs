using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SOTR.Editor
{
    public static class SOTRCompleteSceneBuilder
    {
        private const string Folder="Assets/Config";
        [MenuItem("SOTR Tools/Build Complete SOTR Game Scene")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets","Config");
            var config=Asset<SOTRAssetAndBalanceConfigSO>("Arena Balance");
            if(!config.arenaSkybox)
                config.arenaSkybox=AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Fantasy Skybox FREE/Panoramics/FS003/FS003_Snowy.mat");
            if(!config.panoramaTexture && config.arenaSkybox)
                config.panoramaTexture=config.arenaSkybox.mainTexture as Texture2D;
            if(!config.panoramaShader)
                config.panoramaShader=AssetDatabase.LoadAssetAtPath<Shader>(
                    "Assets/Shaders/SOTR_WebGLPanoramicSkybox.shader");
            if(!config.soundBank) config.soundBank=Asset<SoundBankSO>("Arena Sound Bank");
            System.Array.Resize(ref config.weapons,4);
            for(int i=0;i<4;i++)
            {
                if(config.weapons[i]) continue;
                var kind=(WeaponKind)i;
                string path=Folder+"/"+kind+".asset";
                var weapon=AssetDatabase.LoadAssetAtPath<WeaponConfigSO>(path);
                if(!weapon)
                {
                    weapon=ScriptableObject.CreateInstance<WeaponConfigSO>();
                    weapon.SetDefaults(kind);
                    AssetDatabase.CreateAsset(weapon,path);
                }
                config.weapons[i]=weapon;
            }
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var match=new GameObject("SOTR Arena").AddComponent<MatchManager>();
            match.config=config;
            match.tributes=new TributeCharacter[11];
            match.gameObject.AddComponent<ArenaLootSpawner>();
            var environment = new GameObject("Environment");
            environment.transform.SetParent(match.transform,false);
            var scenery = environment.AddComponent<ArenaScenery>();
            scenery.Bake(config,(name,color) => SOTRStep1Builder.MakeMaterial(Folder,name,color));
            match.gameObject.AddComponent<SpatialAudioManager>().bank=config.soundBank;
            var sun=new GameObject("Afternoon sun").AddComponent<Light>();
            sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
            sun.transform.rotation=Quaternion.Euler(43,-32,0);
            RenderSettings.sun=sun;
            if(config.arenaSkybox) RenderSettings.skybox=config.arenaSkybox;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.64f,.67f,.65f);
            var blue=SOTRStep1Builder.MakeMaterial(Folder,"Tribute blue",new Color(.12f,.38f,.55f));
            var crimson=SOTRStep1Builder.MakeMaterial(Folder,"District crimson",new Color(.56f,.19f,.17f));
            var gold=SOTRStep1Builder.MakeMaterial(Folder,"Capitol gold",new Color(.86f,.65f,.25f));
            for(int i=0;i<11;i++)
            {
                Vector3 point=Quaternion.Euler(0,i*360f/11,0)*Vector3.back*38f;
                var stand=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(stand.GetComponent<Collider>());
                stand.AddComponent<BoxCollider>().size=new Vector3(0.86f,2f,0.86f);
                stand.transform.SetParent(match.transform,false);
                stand.name="Tribute pedestal "+(i+1);
                stand.transform.position=point+Vector3.up*.18f;stand.transform.localScale=new Vector3(2,.18f,2);
                stand.GetComponent<Renderer>().sharedMaterial=gold;
                var root=new GameObject(i==0?"Player":"District "+i);
                root.transform.SetPositionAndRotation(point+Vector3.up*.38f,Quaternion.LookRotation(-point));
                var motor=root.AddComponent<CharacterController>();
                motor.height=1.85f;motor.center=Vector3.up*.925f;motor.radius=.34f;
                SOTRStep1Builder.MakeBody(root.transform,i==0?blue:crimson,gold);
                root.AddComponent<TributeInventory>();
                if(i==0) match.tributes[i]=match.player=root.AddComponent<PlayerTribute>();
                else
                {
                    var bot=root.AddComponent<SmartBotTribute>();bot.district=i;
                    match.tributes[i]=bot;root.AddComponent<WorldSpaceTagManager>();
                }
            }
            var cam=new GameObject("Shoulder Camera").AddComponent<Camera>();
            cam.tag="MainCamera";cam.fieldOfView=63;cam.nearClipPlane=.08f;
            cam.backgroundColor=new Color(.62f,.76f,.86f);cam.clearFlags=CameraClearFlags.Skybox;
            cam.gameObject.AddComponent<AudioListener>();
            var rig=cam.gameObject.AddComponent<ThirdPersonCameraRig>();
            rig.Follow(match.player.transform);match.player.SetCamera(rig);
            var canvas=new GameObject("Arena HUD",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.gameObject.AddComponent<GameHUDController>();
            string scenePath=AssetDatabase.GenerateUniqueAssetPath("Assets/Scripts/SOTRComplete.unity");
            if(!EditorSceneManager.SaveScene(scene,scenePath)) throw new System.IO.IOException(scenePath);
            Selection.activeObject=config;
            Debug.Log("Saved "+scenePath+". Press Play to start the match.");
        }
        private static T Asset<T>(string name) where T:ScriptableObject
        {
            string path=Folder+"/"+name+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(asset) return asset;
            asset=ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }
    }
}
