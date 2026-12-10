using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SOTR
{
    public static class ArenaInterface
    {
        public static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component) return component;
            }
            return null;
        }

        private static Transform NamedRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        public static ThirdPersonCameraRig Ensure(MatchManager match)
        {
            Scene scene = match.gameObject.scene;
            var rig = match.player.CameraRig ? match.player.CameraRig : Find<ThirdPersonCameraRig>(scene);
            if (rig && !rig.MenuCameraAnchor)
            {
                var anchor = NamedRoot(scene, "MenuCameraAnchor");
                if (!anchor)
                {
                    anchor = new GameObject("MenuCameraAnchor").transform;
                    anchor.position = match.ArenaCenter + new Vector3(-14f, 12f, -29f);
                    anchor.LookAt(match.ArenaCenter + Vector3.up * 2f);
                }
                rig.MenuCameraAnchor = anchor;
            }
            if (Application.isPlaying && rig) match.player.SetCamera(rig);

            EnsureEvents(scene);
            var hud = Find<GameHUDController>(scene);
            if (!hud)
            {
                var root = NamedRoot(scene, "Arena HUD");
                if (!root) root = new GameObject("Arena HUD", typeof(RectTransform), typeof(Canvas)).transform;
                hud = root.gameObject.AddComponent<GameHUDController>();
            }
            EnsureComponent<Canvas>(hud.gameObject).renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = EnsureComponent<CanvasScaler>(hud.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            scaler.enabled = true;
            EnsureComponent<GraphicRaycaster>(hud.gameObject).enabled = true;
            hud.EnsureHierarchy();

            var timer = Find<CornucopiaTimerDisplay>(scene);
            if (!timer)
            {
                var root = NamedRoot(scene, "CornucopiaTimerDisplay");
                if (!root)
                {
                    root = new GameObject("CornucopiaTimerDisplay", typeof(RectTransform), typeof(Canvas)).transform;
                    root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                    root.position = match.ArenaCenter + new Vector3(0f, 7.5f, -4f);
                    root.localScale = Vector3.one * .026f;
                    ((RectTransform)root).sizeDelta = new Vector2(640, 400);
                }
                timer = root.gameObject.AddComponent<CornucopiaTimerDisplay>();
            }
            EnsureComponent<Canvas>(timer.gameObject).renderMode = RenderMode.WorldSpace;
            timer.EnsureHierarchy();
            return rig;
        }

        internal static T EnsureComponent<T>(GameObject target) where T : Component
        {
            var existing = target.GetComponent<T>();
            return existing ? existing : target.AddComponent<T>();
        }

        private static void EnsureEvents(Scene scene)
        {
            var primary = EventSystem.current;
            if (!primary || primary.gameObject.scene != scene) primary = Find<EventSystem>(scene);
            if (!primary || (primary.transform.parent && !primary.transform.parent.gameObject.activeInHierarchy))
                primary = new GameObject("EventSystem").AddComponent<EventSystem>();
            var preferredInput = primary.GetComponent<InputSystemUIInputModule>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var system in root.GetComponentsInChildren<EventSystem>(true))
                {
                    foreach (var module in system.GetComponents<BaseInputModule>())
                    {
                        if (module == preferredInput) continue;
                        module.enabled = false;
                        if (Application.isPlaying) Object.Destroy(module);
                        else Object.DestroyImmediate(module);
                    }
                    if (system == primary) continue;
                    system.enabled = false;
                    if (Application.isPlaying) Object.Destroy(system);
                    else Object.DestroyImmediate(system);
                }
            }
            primary.gameObject.SetActive(true);
            primary.enabled = true;
            var input = EnsureComponent<InputSystemUIInputModule>(primary.gameObject);
            if (!input.actionsAsset || !input.point || input.point.action == null ||
                !input.leftClick || input.leftClick.action == null)
                input.AssignDefaultActions();
            input.enabled = true;
        }
    }
}
