using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SOTR.Editor
{
    public static class SOTRFinalSetup
    {
        private const string Folder = "Assets/Prefabs/Pickups";

        [MenuItem("SOTR Tools/Setup Final UI, Timer & Pickups")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Open the arena in Edit Mode to run SOTR setup.");
                return;
            }
            var scene = SceneManager.GetActiveScene();
            var match = ArenaInterface.Find<MatchManager>(scene);
            var config = AssetDatabase.LoadAssetAtPath<SOTRAssetAndBalanceConfigSO>("Assets/Config/Arena Balance.asset");
            if (!match || !match.player || !ArenaInterface.Find<ThirdPersonCameraRig>(scene) || !config)
            {
                Debug.LogError("Setup requires an arena MatchManager, Player, Shoulder Camera and Arena Balance.");
                return;
            }
            var weapons = new WeaponConfigSO[4];
            for (int i = 0; i < weapons.Length; i++)
            {
                var kind = (WeaponKind)i;
                weapons[i] = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>($"Assets/Config/{kind}.asset");
                if (weapons[i] && weapons[i].Kind == kind) continue;
                Debug.LogError($"Missing or mismatched weapon config for {kind}.");
                return;
            }
            if (!TryImportIcons(out var icons)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Pickups");
            foreach (var weapon in weapons)
                SavePickup(weapon.Kind.ToString(), config, weapon);
            SavePickup("Arrows", config, null);
            SavePickup("Medkit", config, null);

            MarkHierarchy(match.EnsureBoundaryWalls());
            var rig = ArenaInterface.Ensure(match);
            EditorUtility.SetDirty(rig);
            if (rig.MenuCameraAnchor) EditorUtility.SetDirty(rig.MenuCameraAnchor);
            var hud = ArenaInterface.Find<GameHUDController>(scene);
            if (hud)
            {
                hud.BindItemIcons(icons["Fist"], icons["Dagger"], icons["trident"], icons["Axe"],
                    icons["bow"], icons["arrow"], icons["medkit"]);
                MarkHierarchy(hud);
            }
            MarkHierarchy(ArenaInterface.Find<CornucopiaTimerDisplay>(scene));
            var events = ArenaInterface.Find<EventSystem>(scene);
            if (events)
                foreach (var component in events.GetComponents<Component>())
                    if (component) EditorUtility.SetDirty(component);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("SOTR UI and pickup setup complete. Save the scene to retain the layout.");
        }

        private static bool TryImportIcons(out Dictionary<string, Sprite> icons)
        {
            const string folder = "Assets/UI-img";
            var comparer = System.StringComparer.OrdinalIgnoreCase;
            icons = new Dictionary<string, Sprite>(comparer);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogError($"Missing HUD icon folder {folder}.");
                return false;
            }

            string[] required = { "Fist", "Dagger", "trident", "Axe", "bow", "arrow", "medkit" };
            var paths = new Dictionary<string, string>(comparer);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string key = Path.GetFileNameWithoutExtension(path);
                if (!System.Array.Exists(required, name => comparer.Equals(name, key))) continue;
                if (paths.TryGetValue(key, out var other) && other != path)
                {
                    Debug.LogError($"Duplicate HUD icon '{key}' at {other} and {path}.");
                    return false;
                }
                paths[key] = path;
            }

            foreach (string key in required)
            {
                if (!paths.TryGetValue(key, out var path) || !(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    Debug.LogError($"Missing importable texture '{key}' in {folder}.");
                    return false;
                }
                if (importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single || !importer.alphaIsTransparency)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite)
                {
                    Debug.LogError($"Unity could not load the HUD sprite at {path}.");
                    return false;
                }
                icons[key] = sprite;
            }
            return true;
        }

        private static void MarkHierarchy(Component root)
        {
            if (!root) return;
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (!component) continue;
                EditorUtility.SetDirty(component);
                if (PrefabUtility.IsPartOfPrefabInstance(component))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }

        private static void SavePickup(string itemName, SOTRAssetAndBalanceConfigSO config, WeaponConfigSO weapon)
        {
            string name = "Pickup_" + itemName;
            string path = $"{Folder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing && (weapon ? !existing.GetComponent<WeaponPickup>() : !existing.GetComponent<SupplyPickup>()))
            {
                Debug.LogWarning($"Preserved unrelated prefab at {path}.");
                return;
            }
            bool updating = existing != null;
            GameObject root = updating ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                var pickup = root.GetComponent<PickupItemBase>();
                if (!pickup)
                {
                    if (weapon) pickup = root.AddComponent<WeaponPickup>();
                    else pickup = root.AddComponent<SupplyPickup>();
                }
                pickup.MarkAsManual();
                var trigger = root.GetComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = .35f;
                int count = itemName == "Arrows" ? 8 : itemName == "Axe" ? config.axeBundle : 1;
                if (pickup is WeaponPickup equipment) equipment.Configure(weapon, count);
                else if (pickup is SupplyPickup supply) supply.Configure(itemName == "Arrows", count);

                // The placement proxy is stripped in builds. Runtime models always follow the live config.
                var oldPreview = root.transform.Find("Placement Preview");
                if (oldPreview && oldPreview.CompareTag("EditorOnly")) Object.DestroyImmediate(oldPreview.gameObject);
                var preview = new GameObject("Placement Preview") { tag = "EditorOnly" };
                preview.transform.SetParent(root.transform, false);
                GameObject model = weapon ? config.Model(weapon.Kind) : itemName == "Arrows"
                    ? config.arrowVisualPrefab : config.medkitVisualPrefab;
                if (!model && weapon) model = weapon.VisualPrefab;
                if (model)
                {
                    int copies = itemName == "Arrows" ? 3 : itemName == "Axe" && count > 1 ? 2 : 1;
                    float spacing = itemName == "Arrows" ? .08f : .38f;
                    for (int i = 0; i < copies; i++)
                    {
                        var part = WeaponVisuals.Attach(preview.transform, model);
                        part.localPosition = Vector3.right * ((i - (copies - 1) * .5f) * spacing);
                        foreach (var animator in part.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                        foreach (var animation in part.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
                    }
                }
                else
                {
                    PreviewBox(preview.transform, Vector3.zero, new Vector3(.45f, .3f, .22f), "Pickup Red", new Color(.78f, .18f, .13f));
                    if (itemName == "Medkit")
                    {
                        PreviewBox(preview.transform, Vector3.up * .16f, new Vector3(.22f, .02f, .06f), "Pickup White", Color.white);
                        PreviewBox(preview.transform, Vector3.up * .16f, new Vector3(.06f, .02f, .16f), "Pickup White", Color.white);
                    }
                }
                EditorUtility.SetDirty(pickup);
                EditorUtility.SetDirty(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new System.IO.IOException($"Could not save {path}");
            }
            finally
            {
                if (updating) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static void PreviewBox(Transform parent, Vector3 position, Vector3 size, string name, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.GetComponent<Renderer>().sharedMaterial = SOTRStep1Builder.MakeMaterial("Assets/Config", name, color);
        }
    }
}
