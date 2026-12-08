using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SOTR.Editor
{
    public static class SOTRStep1Builder
    {
        [MenuItem("SOTR Tools/Build Step 1 Player Test Scene")]
        public static void Build() => BuildScene(false);

        [MenuItem("SOTR Tools/Build Step 2 Weapons & Inventory Test Scene")]
        public static void BuildWeaponsTest() => BuildScene(true);

        private static void BuildScene(bool weapons)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = weapons ? "Step2Test" : "Step1Test";
            string output = "Assets/Scripts/" + folder;
            if (!AssetDatabase.IsValidFolder(output)) AssetDatabase.CreateFolder("Assets/Scripts", folder);
            Material grass = MakeMaterial(output, "Meadow", new Color(0.26f, 0.42f, 0.22f));
            Material stone = MakeMaterial(output, "Stone", new Color(0.32f, 0.35f, 0.36f));
            Material gold = MakeMaterial(output, "CornucopiaGold", new Color(0.87f, 0.61f, 0.17f));
            Material blue = MakeMaterial(output, "TributeBlue", new Color(0.12f, 0.35f, 0.58f));
            Material straw = MakeMaterial(output, "TargetStraw", new Color(0.69f, 0.37f, 0.18f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform arena = new GameObject("Training Meadow").transform;
            Shape(arena, "Ground", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(30f, 0.5f, 30f), grass, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape(arena, "Boundary", PrimitiveType.Cube, new Vector3(side * 15f, 0.65f, 0f), new Vector3(0.5f, 1.3f, 30f), stone, true);
                Shape(arena, "Boundary", PrimitiveType.Cube, new Vector3(0f, 0.65f, side * 15f), new Vector3(30f, 1.3f, 0.5f), stone, true);
                Shape(arena, "Cover Pillar", PrimitiveType.Cylinder, new Vector3(side * 5f, 1.5f, 3f), new Vector3(1.3f, 1.5f, 1.3f), stone, true);
            }
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.61f, 0.65f);

            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.03f, weapons ? -8f : -4f);
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.85f;
            controller.center = Vector3.up * 0.925f;
            controller.radius = 0.34f;
            MakeBody(player.transform, blue, gold);
            player.AddComponent<TributeInventory>();
            PlayerTribute tribute = player.AddComponent<PlayerTribute>();

            Camera camera = new GameObject("Shoulder Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.08f;
            camera.fieldOfView = 63f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.57f, 0.73f, 0.82f);
            camera.gameObject.AddComponent<AudioListener>();
            ThirdPersonCameraRig rig = camera.gameObject.AddComponent<ThirdPersonCameraRig>();
            rig.Follow(player.transform);
            tribute.SetCamera(rig);

            if (weapons)
            {
                Vector3 start = new Vector3(0f, 0f, player.transform.position.z);
                PlaceRange(arena, start, output, stone, straw, gold);
                player.AddComponent<TrainingLoadoutDisplay>();
            }
            else
            {
                MakeDummy("Practice Target A", new Vector3(-1.5f, 0f, 0f), straw, gold);
                MakeDummy("Practice Target B", new Vector3(2f, 0f, 2f), straw, gold);
            }
            string sceneName = weapons ? "Step2WeaponsTest" : "Step1PlayerTest";
            string path = AssetDatabase.GenerateUniqueAssetPath($"{output}/{sceneName}.unity");
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new System.IO.IOException($"Unable to save the test scene at {path}.");
            Selection.activeGameObject = player;
            Debug.Log($"Test scene saved at {path}. Press Play and click the Game view to capture the mouse.");
        }

        private static void PlaceRange(Transform arena, Vector3 start, string output, Material stone, Material straw, Material gold)
        {
            // Separate shooting lanes, with each target the labelled distance from the gold starting mark.
            Shape(arena, "Firing Mark", PrimitiveType.Cylinder, start + Vector3.up * 0.005f,
                new Vector3(0.9f, 0.005f, 0.9f), gold);
            MakeDummy("Near target", start + Quaternion.Euler(0f, 35f, 0f) * Vector3.forward * 2f, straw, gold, "2 m");
            MakeDummy("Thrust target", start + Quaternion.Euler(0f, -18f, 0f) * Vector3.forward * 9f, straw, gold, "9 m");
            MakeDummy("Archery target", start + Vector3.forward * 20f, straw, gold, "20 m");
            WeaponKind[] kinds = { WeaponKind.Dagger, WeaponKind.Trident, WeaponKind.Axe, WeaponKind.Bow };
            for (int i = 0; i < kinds.Length; i++)
            {
                WeaponKind kind = kinds[i];
                string path = $"{output}/{kind}.asset";
                var config = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>(path);
                if (config == null)
                {
                    config = ScriptableObject.CreateInstance<WeaponConfigSO>();
                    config.SetDefaults(kind);
                    AssetDatabase.CreateAsset(config, path);
                }
                string label = kind == WeaponKind.Axe ? "Axe x2" : kind.ToString();
                Pedestal(arena, start, i, label, stone).AddComponent<WeaponPickup>()
                    .Configure(config, kind == WeaponKind.Axe ? 2 : 1);
            }
            Pedestal(arena, start, 4, "Arrows x12", stone).AddComponent<SupplyPickup>().Configure(true, 12);
            Pedestal(arena, start, 5, "Medkits x2", stone).AddComponent<SupplyPickup>().Configure(false, 2);
        }

        private static GameObject Pedestal(Transform arena, Vector3 start, int index, string title, Material stone)
        {
            Transform stand = new GameObject(title + " Stand").transform;
            stand.SetParent(arena, false);
            float side = index % 2 == 0 ? -1f : 1f;
            stand.position = start + new Vector3(side * (1.45f + 0.8f * (index / 2)), 0f, -1.8f * (index / 2));
            Shape(stand, "Plinth", PrimitiveType.Cylinder, Vector3.up * 0.16f, new Vector3(1.2f, 0.16f, 1.2f), stone, true);
            Label(stand, "Contents", 1.48f, Color.white).text = title;
            var item = new GameObject(title);
            item.transform.SetParent(stand, false);
            item.transform.localPosition = Vector3.up * 0.91f;
            return item;
        }

        public static Material MakeMaterial(string output, string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            bool builtIn = GraphicsSettings.currentRenderPipeline == null;
            if (builtIn) shader = Shader.Find("Standard") ?? shader;
            if (shader == null) throw new System.InvalidOperationException("A Lit or Standard shader is required.");
            string path = $"{output}/{name}_{(builtIn ? "Standard" : "URP")}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void MakeDummy(string name, Vector3 position, Material body, Material trim, string distance = "")
        {
            GameObject root = new GameObject(name);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            CapsuleCollider hitbox = root.AddComponent<CapsuleCollider>();
            hitbox.center = Vector3.up * 0.92f;
            hitbox.height = 1.84f;
            hitbox.radius = 0.43f;
            MakeBody(root.transform, body, trim);
            TextMesh hp = Label(root.transform, "Health", 2.12f, Color.white);
            hp.text = $"{TributeStats.MaxHealth} / {TributeStats.MaxHealth} HP";
            TextMesh damage = Label(root.transform, "Damage", 2.46f, new Color(1f, 0.78f, 0.25f));
            damage.text = "";
            root.AddComponent<TrainingDummy>().SetLabels(hp, damage, distance);
        }

        private static TextMesh Label(Transform parent, string name, float height, Color color)
        {
            TextMesh label = new GameObject(name).AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = Vector3.up * height;
            label.transform.rotation = Quaternion.identity;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 52;
            label.characterSize = 0.045f;
            label.color = color;
            return label;
        }

        public static void MakeBody(Transform root, Material body, Material trim)
        {
            Transform visual = new GameObject("VisualRoot").transform;
            visual.SetParent(root, false);
            visual.localPosition = Vector3.up * 0.92f;
            Shape(visual, "Torso", PrimitiveType.Capsule, Vector3.down * 0.05f, new Vector3(0.60f, 0.6f, 0.44f), body);
            Shape(visual, "Head", PrimitiveType.Sphere, Vector3.up * 0.65f, Vector3.one * 0.43f, trim);
            Transform left = Shape(visual, "Left Fist", PrimitiveType.Sphere, new Vector3(-0.37f, 0.08f, 0.14f), Vector3.one * 0.22f, trim);
            Transform right = Shape(visual, "Right Fist", PrimitiveType.Sphere, new Vector3(0.37f, 0.08f, 0.14f), Vector3.one * 0.22f, trim);
            Transform socket = new GameObject("RightHandSocket").transform;
            socket.SetParent(right, false);
            socket.localScale = Vector3.one / right.localScale.x;
            for (int side = -1; side <= 1; side += 2)
                Shape(visual, "Boot", PrimitiveType.Capsule, new Vector3(side * 0.15f, -0.65f, 0.035f), new Vector3(0.23f, 0.27f, 0.27f), body);
            visual.gameObject.AddComponent<TributeVisualBridge>().Configure(left, right, socket);
        }

        private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, bool solid = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape.transform;
        }
    }
}
