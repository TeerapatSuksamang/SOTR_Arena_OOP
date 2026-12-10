using UnityEngine;
using UnityEngine.Rendering;

namespace SOTR
{
    public static class WeaponVisuals
    {
        private static Material material;
        private static readonly Color Steel = new Color(0.73f, 0.79f, 0.84f);
        private static readonly Color Grip = new Color(0.38f, 0.23f, 0.13f);

        public static Material SharedMaterial
        {
            get
            {
                if (material != null) return material;
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (GraphicsSettings.currentRenderPipeline == null) shader = Shader.Find("Standard") ?? shader;
                material = new Material(shader) { name = "SOTR Greybox" };
                return material;
            }
        }

        public static Transform Make(Transform parent, WeaponConfigSO config)
        {
            if (config.VisualPrefab != null)
            {
                Transform model = Object.Instantiate(config.VisualPrefab, parent, false).transform;
                model.localPosition = Vector3.zero;
                foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (Rigidbody r in model.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;
                if(config.Kind==WeaponKind.Bow) model.gameObject.AddComponent<BowModelPose>().Initialize(config);
                return model;
            }

            Transform root = new GameObject(config.Kind.ToString()).transform;
            root.SetParent(parent, false);
            switch (config.Kind)
            {
                case WeaponKind.Dagger:
                    Rod(root, Vector3.back * 0.15f, Vector3.forward * 0.12f, 0.065f, Grip);
                    Box(root, Vector3.forward * 0.1f, new Vector3(0.23f, 0.055f, 0.05f), Steel);
                    Box(root, Vector3.forward * 0.35f, new Vector3(0.085f, 0.035f, 0.47f), Steel);
                    break;
                case WeaponKind.Trident:
                    Rod(root, Vector3.back * 0.4f, Vector3.forward, 0.055f, Grip);
                    Box(root, Vector3.forward, new Vector3(0.36f, 0.06f, 0.08f), Steel);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 basePoint = new Vector3(i * 0.15f, 0f, 1f);
                        Rod(root, basePoint, basePoint + Vector3.forward * (i == 0 ? 0.4f : 0.29f), 0.045f, Steel);
                    }
                    break;
                case WeaponKind.Axe:
                    Rod(root, Vector3.down * 0.27f, Vector3.up * 0.38f, 0.07f, Grip);
                    Transform blade = Box(root, new Vector3(0.13f, 0.29f, 0f), new Vector3(0.31f, 0.22f, 0.09f), Steel);
                    blade.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    break;
                case WeaponKind.Bow:
                    Vector3 top = new Vector3(0f, 0.57f, -0.24f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 bend = new Vector3(0f, 0.32f * side, -0.04f);
                        Rod(root, Vector3.zero, bend, 0.055f, Grip);
                        Rod(root, bend, new Vector3(0f, top.y * side, top.z), 0.038f, Grip);
                    }
                    Rod(root, new Vector3(0f, -top.y, top.z), top, 0.012f, Steel);
                    break;
            }
            if(config.Kind==WeaponKind.Bow) root.gameObject.AddComponent<BowModelPose>().Initialize(config);
            return root;
        }

        public static Transform Attach(Transform parent,GameObject prefab)
        {
            var root=Object.Instantiate(prefab,parent,false);
            foreach(var c in root.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            foreach(var r in root.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic=true;
            return root.transform;
        }
        public static void Arrow(Transform parent)
        {
            if(MatchManager.Config?.arrowVisualPrefab != null) { Attach(parent,MatchManager.Config.arrowVisualPrefab); return; }
            Rod(parent, Vector3.back * 0.38f, Vector3.forward * 0.28f, 0.027f, Grip);
            Box(parent, Vector3.forward * 0.30f, new Vector3(0.065f, 0.045f, 0.1f), Steel);
            Box(parent, Vector3.back * 0.31f, new Vector3(0.11f, 0.022f, 0.13f), Color.white);
        }

        public static Transform Box(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            Transform part = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = SharedMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
            return part;
        }

        private static void Rod(Transform parent, Vector3 a, Vector3 b, float width, Color color)
        {
            Transform rod = Box(parent, (a + b) * 0.5f, new Vector3(width, width, (b - a).magnitude), color);
            rod.localRotation = Quaternion.FromToRotation(Vector3.forward, (b - a).normalized);
        }
    }
}
