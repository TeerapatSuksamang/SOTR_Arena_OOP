using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SOTR.Editor
{
    internal static class PolytopeAssetPreparation
    {
        internal const string Characters="Assets/Polytope Studio/Lowpoly_Characters";
        internal const string Weapons="Assets/Polytope Studio/Lowpoly_Weapons";
        private const string Animations="Assets/DoubleL/FBX Unity";

        internal static GameObject Prefab(string folder,string name)
        {
            string path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{folder}).Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==name);
            if(path==null) throw new InvalidOperationException("Missing Polytope prefab "+name);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        internal static Dictionary<string,AnimationClip> PrepareClips()
        {
            var files=new Dictionary<string,AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach(string guid in AssetDatabase.FindAssets("t:Model",new[]{Animations}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(!path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)) continue;
                string name=Path.GetFileNameWithoutExtension(path);
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                bool change=importer.animationType!=ModelImporterAnimationType.Human || !importer.importAnimation;
                importer.animationType=ModelImporterAnimationType.Human;
                importer.importAnimation=true;
                var clips=importer.clipAnimations;
                if(clips.Length==0) clips=importer.defaultClipAnimations;
                bool loopsChanged=false;
                foreach(var clip in clips)
                {
                    string label=(name+" "+clip.name).ToLowerInvariant();
                    bool loop=!label.Contains("attack") && !label.Contains("hit") && !label.Contains("death") &&
                        new[]{"idle","walk","run","sprint","aim","hold"}.Any(label.Contains);
                    if(clip.loopTime!=loop){clip.loopTime=loop;loopsChanged=true;}
                }
                if(loopsChanged) importer.clipAnimations=clips;
                if(change || loopsChanged) importer.SaveAndReimport();
                var motion=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .FirstOrDefault(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal));
                if(motion && motion.humanMotion) files[name]=motion;
            }
            var result=new Dictionary<string,AnimationClip>();
            void Bind(string state,string file)
            {
                if(!files.TryGetValue(file,out var clip)) throw new InvalidOperationException("Missing Humanoid clip: "+file);
                result[state]=clip;
            }
            Bind("Idle","1Hand_Up_Stand_Idle_A_2");Bind("Walk","1Hand_Up_Walk_A_F_InPlace");
            Bind("Sprint","1Hand_Up_Sprint_A_F_InPlace");Bind("Jump","1Hand_Up_Jump_B_InPlace");
            Bind("GetHit","Hit_B_4_InPlace");Bind("BowAim","Bow_Idle_B");Bind("BowShoot","Bow_Attack_B_1_All");
            Bind("Unarmed","Enemy_Attack_1_InPlace");Bind("DaggerSlash","1Hand_Up_Attack_A_1_InPlace");
            Bind("TridentThrust","1Hand_Up_Attack_B_1_InPlace");Bind("AxeChop","1Hand_Up_Attack_A_3_InPlace");
            Bind("AxeThrow","1Hand_Up_Attack_B_3_InPlace");
            void Optional(string state,string keyword)
            {
                var pair=files.OrderBy(p=>p.Key,StringComparer.Ordinal).FirstOrDefault(p=>p.Key.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0);
                if(pair.Value) result[state]=pair.Value;
            }
            Optional("DodgeRoll","roll");Optional("Death","death");Optional("HealChannel","heal");Optional("Fall","fall");Optional("AxeAim","axe_aim");
            return result;
        }

        internal static void PrepareMaterials()
        {
            Shader lit=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if(!lit) throw new InvalidOperationException("Missing Lit shader");
            foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Weapons,Characters}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(!path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase)) continue;
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isUrp=mat.shader && mat.shader.name.StartsWith("Universal Render Pipeline/",StringComparison.Ordinal);
                var savedMap=isUrp && mat.HasProperty("_BaseMap")?mat.GetTexture("_BaseMap"):null;
                bool maskedAtlas=path.StartsWith(Characters,StringComparison.Ordinal) && mat.name.StartsWith("PT_Armors_Material",StringComparison.Ordinal);
                if(isUrp && (!mat.HasProperty("_BaseMap") || (savedMap && !(maskedAtlas && savedMap.name=="PT_Armors_Base_Texture")))) continue;
                var saved=new SerializedObject(mat);
                var env=FindSaved(saved,"m_TexEnvs","_MainTex");
                if(env?.FindPropertyRelative("m_Texture").objectReferenceValue==null)
                    env=FindSaved(saved,"m_TexEnvs",path.StartsWith(Characters,StringComparison.Ordinal)?"_Texture2":"_TextureSample2") ?? env;
                var tint=FindSaved(saved,"m_Colors",isUrp?"_BaseColor":"_Color");
                var texture=env?.FindPropertyRelative("m_Texture").objectReferenceValue as Texture;
                if(maskedAtlas && texture && texture.name=="PT_Armors_Base_Texture")
                    texture=BakePalette(saved,mat.name,texture);
                var scale=env?.FindPropertyRelative("m_Scale").vector2Value ?? Vector2.one;
                var offset=env?.FindPropertyRelative("m_Offset").vector2Value ?? Vector2.zero;
                var color=tint?.colorValue ?? Color.white;
                Undo.RecordObject(mat,"Convert Polytope material");
                mat.shader=lit;
                string map=mat.HasProperty("_BaseMap")?"_BaseMap":"_MainTex";
                mat.SetTexture(map,texture);mat.SetTextureScale(map,scale);mat.SetTextureOffset(map,offset);
                mat.SetColor(mat.HasProperty("_BaseColor")?"_BaseColor":"_Color",color);
                EditorUtility.SetDirty(mat);
            }
        }
        // The modular character shader stores skin, hair and cloth colors in inverted RGB masks.
        // Flatten those masks into Lit albedo without changing texture import settings or mesh selections.
        private static Texture2D BakePalette(SerializedObject saved,string name,Texture baseMap)
        {
            string path="Assets/Config/"+name+"_Albedo.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(existing) return existing;
            Texture2D Read(Texture source)
            {
                var copy=new Texture2D(2,2,TextureFormat.RGBA32,false);
                copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
                return copy;
            }
            var atlas=Read(baseMap);
            var pixels=atlas.GetPixels32();
            var albedo=(Color32[])pixels.Clone();
            void Apply(string slot,string red,string green,string blue)
            {
                var source=FindSaved(saved,"m_TexEnvs",slot)?.FindPropertyRelative("m_Texture").objectReferenceValue as Texture;
                if(!source) return;
                var mask=Read(source);
                var channels=mask.GetPixels32();
                Color Tint(string property)=>FindSaved(saved,"m_Colors",property)?.colorValue ?? Color.white;
                var r=Tint(red);var g=Tint(green);var b=Tint(blue);
                for(int y=0;y<atlas.height;y++)
                for(int x=0;x<atlas.width;x++)
                {
                    var m=channels[(y*mask.height/atlas.height)*mask.width+x*mask.width/atlas.width];
                    if(m.r>15 && m.g>15 && m.b>15) continue;
                    int i=y*atlas.width+x;
                    Color shade=((Color)pixels[i]).linear*(m.r<=15?r:m.g<=15?g:b);
                    shade=shade.gamma;shade.a=1f;
                    albedo[i]=shade;
                }
                UnityEngine.Object.DestroyImmediate(mask);
            }
            Apply("_Texture7","_GEMS1COLOR","_GEMS2COLOR","_GEMS3COLOR");
            Apply("_Texture4","_FEATHERS1COLOR","_FEATHERS2COLOR","_FEATHERS3COLOR");
            Apply("_Texture5","_CLOTH1COLOR","_CLOTH2COLOR","_CLOTH3COLOR");
            Apply("_Texture3","_LEATHER1COLOR","_LEATHER2COLOR","_LEATHER3COLOR");
            Apply("_Texture6","_METAL1COLOR","_METAL2COLOR","_METAL3COLOR");
            Apply("_Texture1","_SCLERACOLOR","_LIPSCOLOR","_SCARSCOLOR");
            Apply("_Texture0","_SKINCOLOR","_HAIRCOLOR","_EYESCOLOR");
            atlas.name=name+"_Albedo";atlas.SetPixels32(albedo);atlas.Apply();
            AssetDatabase.CreateAsset(atlas,path);
            return atlas;
        }
        private static SerializedProperty FindSaved(SerializedObject material,string group,string key)
        {
            var list=material.FindProperty("m_SavedProperties."+group);
            for(int i=0;list!=null && i<list.arraySize;i++)
            {
                var entry=list.GetArrayElementAtIndex(i);
                if(entry.FindPropertyRelative("first").stringValue==key) return entry.FindPropertyRelative("second");
            }
            return null;
        }
    }
}
