using UnityEngine;
using UnityEngine.UI;

namespace SOTR
{
    [RequireComponent(typeof(Canvas))]
    public sealed class CornucopiaTimerDisplay : MonoBehaviour
    {
        [SerializeField] private Text seconds;
        [SerializeField, HideInInspector] private bool built;

        internal void EnsureHierarchy()
        {
            if (built && Application.isPlaying) return;
            if (!seconds)
                seconds = ArenaUILayout.Label(transform, "Seconds", "5", 0, 0, 640, 400, 288, ArenaUILayout.Gold);
            built = true;
        }

        private void Start()
        {
            if (seconds) GameHUDController.ApplyFont(seconds);
        }

        private void LateUpdate()
        {
            var match = MatchManager.Instance;
            if (!seconds) return;
            seconds.text = match && match.CountingDown ? match.CountdownSeconds.ToString() : "";
        }
    }
}
