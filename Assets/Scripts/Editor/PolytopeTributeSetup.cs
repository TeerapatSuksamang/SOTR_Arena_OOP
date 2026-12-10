using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SOTR.Editor
{
    internal static class PolytopeTributeSetup
    {
        [MenuItem("SOTR Tools/Setup Animations, Polytope Weapons & Bake 10 Unique Bots (Keep Current Scene)")]
        internal static void Run()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("Open a saved SOTR match scene in Edit Mode.");
            var match=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MatchManager>(true)).SingleOrDefault();
            if(!match || !match.player || !match.config) throw new InvalidOperationException("The active scene needs its SOTR MatchManager and Player.");
            var bots=match.tributes.OfType<SmartBotTribute>().OrderBy(b=>b.district).ToArray();
            if(!bots.Select(b=>b.district).SequenceEqual(Enumerable.Range(1,10)))
                throw new InvalidOperationException("Expected ten tributes from District 1 through District 10.");
            foreach(var actor in match.tributes)
                if(!actor || actor.gameObject.scene!=scene || !actor.GetComponentInChildren<TributeVisualBridge>(true))
                    throw new InvalidOperationException("Each tribute needs a VisualRoot bridge in the current scene.");
            if(!AssetDatabase.IsValidFolder("Assets/Config")) AssetDatabase.CreateFolder("Assets","Config");
            var male=PolytopeAssetPreparation.Prefab(PolytopeAssetPreparation.Characters,"PT_Lowpoly_Armors_Male_Moduar_Free");
            var female=PolytopeAssetPreparation.Prefab(PolytopeAssetPreparation.Characters,"PT_Lowpoly_Armors_Female_Moduar_Free");
            var clips=PolytopeAssetPreparation.PrepareClips();
            var controller=TributeControllerBuilder.Build(clips);
            PolytopeAssetPreparation.PrepareMaterials();
            Equip(match.config);
            Configure(match.player,male,female,0,controller,clips);
            foreach(var bot in bots) Configure(bot,male,female,bot.district,controller,clips);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed: "+scene.path);
            Debug.Log("Baked ten district outfits and bound the humanoid controller in "+scene.path);
        }

        private static void Equip(SOTRAssetAndBalanceConfigSO config)
        {
            GameObject Asset(string name)=>PolytopeAssetPreparation.Prefab(PolytopeAssetPreparation.Weapons,name);
            config.daggerVisualPrefab=Asset("PT_Sword_01_a");
            config.tridentVisualPrefab=Asset("PT_Pike_01_a");
            config.axeVisualPrefab=Asset("PT_ShortWaraxe_01_a");
            config.bowVisualPrefab=Asset("PT_Bow_01_a");
            config.arrowVisualPrefab=Asset("PT_Arrow_03_a");
            foreach(var weapon in config.weapons)
            {
                weapon.AssignModel(config.Model(weapon.Kind));
                EditorUtility.SetDirty(weapon);
            }
            EditorUtility.SetDirty(config);
        }

        private static Transform Named(Transform root,string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);

        private static void Configure(TributeCharacter actor,GameObject male,GameObject female,int district,
            RuntimeAnimatorController controller,Dictionary<string,AnimationClip> clips)
        {
            var bridge=actor.GetComponentInChildren<TributeVisualBridge>(true);
            var visual=bridge.transform;
            Transform right=Named(visual,"PT_RightHand");
            bool existing=right!=null;
            var prefab=district%2==0?male:female;
            Transform model;
            if(existing)
            {
                model=right;
                while(model.parent!=visual && model!=visual && !model.GetComponent<Animator>()) model=model.parent;
                // Existing player outfit, local transforms and socket offsets are authored scene data.
            }
            else
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,visual);
                Undo.RegisterCreatedObjectUndo(instance,"Bake Polytope tribute");
                model=instance.transform;
                model.localPosition=visual.InverseTransformPoint(actor.transform.position);
                foreach(Transform part in visual)
                    if(new[]{"Torso","Head","Left Fist","Right Fist","Boot"}.Contains(part.name))
                    {
                        Undo.RecordObject(part.gameObject,"Hide placeholder");
                        part.gameObject.SetActive(false);
                    }
                right=Named(model,"PT_RightHand");
            }
            var left=Named(model,"PT_LeftHand");
            if(!right || !left) throw new InvalidOperationException("Missing PT hand bones on "+actor.name);
            var rig=model.GetComponent<Animator>() ?? Undo.AddComponent<Animator>(model.gameObject);
            Undo.RecordObject(rig,"Bind humanoid controller");
            if(!rig.avatar || !rig.avatar.isHuman || !rig.avatar.isValid)
            {
                bool isFemale=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>r.name.IndexOf("female",StringComparison.OrdinalIgnoreCase)>=0);
                rig.avatar=(isFemale?female:male).GetComponentInChildren<Animator>(true).avatar;
            }
            if(!rig.avatar || !rig.avatar.isHuman || !rig.avatar.isValid) throw new InvalidOperationException("Invalid Polytope Avatar on "+actor.name);
            rig.runtimeAnimatorController=controller;
            rig.applyRootMotion=false;
            rig.enabled=true;
            // Reuse an authored player socket even if it is outside the standard bone hierarchy.
            var socket=district==0 && existing ? Named(right,"RightHandSocket") ?? bridge.RightHandSocket ?? Named(visual,"RightHandSocket") : null;
            socket=socket ?? Socket(right,"RightHandSocket");
            var leftSocket=Socket(left,"LeftHandSocket");
            if(district!=0)
            {
                foreach(Transform part in visual)
                    if(part.name=="Torso" || part.name=="Head" || part.name=="Left Fist" || part.name=="Right Fist" || part.name=="Boot")
                        part.gameObject.SetActive(false);
                Outfit(model,district);
            }
            Undo.RecordObject(bridge,"Bind sockets and poses");
            bridge.BindHumanoid(rig,socket,leftSocket,clips.ContainsKey("DodgeRoll"),clips.ContainsKey("Death"),
                clips.ContainsKey("HealChannel"),clips.ContainsKey("AxeAim"),clips.ContainsKey("BowAim"));
            foreach(Object obj in new Object[]{rig,bridge})
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                EditorUtility.SetDirty(obj);
            }
        }

        private static Transform Socket(Transform hand,string name)
        {
            var existing=hand.Find(name);
            if(existing) return existing;
            var obj=new GameObject(name);
            Undo.RegisterCreatedObjectUndo(obj,"Create hand socket");
            obj.transform.SetParent(hand,false);
            return obj.transform;
        }
        private static void Outfit(Transform model,int district)
        {
            var meshes=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r=>r.name,StringComparer.Ordinal).ToArray();
            var heads=meshes.Where(r=>r.name.Contains("_head_")).ToArray();
            var hairs=meshes.Where(r=>r.name.Contains("_hair_")).ToArray();
            var beards=meshes.Where(r=>r.name.Contains("_beard_")).ToArray();
            bool Chosen(SkinnedMeshRenderer[] list,int index,SkinnedMeshRenderer part)=>list.Length>0 && list[index%list.Length]==part;
            foreach(var part in meshes)
            {
                string name=part.name.ToLowerInvariant();
                bool cloth=name.Contains("_cloth_") && (name.EndsWith("_body") || name.EndsWith("_legs") || name.EndsWith("_boots"));
                bool bareHands=name.Contains("_naked_") && name.Contains("gauntlets");
                bool active=cloth || bareHands || Chosen(heads,(district-1)/2,part) || Chosen(hairs,(district-1)/4,part) ||
                    district%4==0 && Chosen(beards,district/4,part);
                Undo.RecordObject(part.gameObject,"Bake cloth outfit");
                part.gameObject.SetActive(active);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
                if(!cloth) continue;
                Undo.RecordObject(part,"Tint district cloth");
                var mats=part.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var original=mats[i];
                    if(!original) continue;
                    if(original.name.StartsWith("DistrictCloth_"))
                    {
                        var source=PrefabUtility.GetCorrespondingObjectFromSource(part);
                        if(source && i<source.sharedMaterials.Length && source.sharedMaterials[i] &&
                            original.HasProperty("_BaseMap") && original.mainTexture!=source.sharedMaterials[i].mainTexture)
                        {
                            original.SetTexture("_BaseMap",source.sharedMaterials[i].mainTexture);
                            EditorUtility.SetDirty(original);
                        }
                        continue;
                    }
                    string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original));
                    string path=$"Assets/Config/DistrictCloth_{district}_{id}.mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!mat)
                    {
                        mat=new Material(original);
                        mat.color*=Color.Lerp(Color.white,Color.HSVToRGB(district/10f,.48f,.95f),.46f);
                        AssetDatabase.CreateAsset(mat,path);
                    }
                    mats[i]=mat;
                }
                part.sharedMaterials=mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            }
        }
    }
}
