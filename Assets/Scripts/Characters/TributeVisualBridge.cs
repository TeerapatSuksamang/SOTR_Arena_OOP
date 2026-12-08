using UnityEngine;

namespace SOTR
{
    [DisallowMultipleComponent]
    public sealed class TributeVisualBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform leftFist;
        [SerializeField] private Transform rightFist;
        [SerializeField] private Transform rightHandSocket;

        private Vector3 restPosition, leftRest, rightRest;
        private Quaternion restRotation;
        private Renderer[] surfaces;
        private MaterialPropertyBlock[] originalTints;
        private MaterialPropertyBlock tint;
        private float walkPhase, punchTime, flashTime;
        private bool punchRight;
        private const float PunchDuration = 0.28f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public Transform RightHandSocket => rightHandSocket;
        private bool Animated => animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;

        public void Configure(Transform left, Transform right, Transform socket)
        {
            leftFist = left;
            rightFist = right;
            rightHandSocket = socket;
        }

        private void Awake()
        {
            var cfg=MatchManager.Config;
            var prefab=cfg==null?null:GetComponentInParent<PlayerTribute>()!=null?cfg.playerVisualPrefab:cfg.botVisualPrefab;
            if(prefab)
            {
                foreach(Transform child in transform) child.gameObject.SetActive(false);
                var model=WeaponVisuals.Attach(transform,prefab);
                model.localPosition=Vector3.down*transform.localPosition.y;
                animator=model.GetComponentInChildren<Animator>();
                rightHandSocket=null;
                leftFist=rightFist=null;
                if(animator && animator.isHuman)
                {
                    leftFist=animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    rightFist=animator.GetBoneTransform(HumanBodyBones.RightHand);
                }
            }
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if(cfg!=null && cfg.animatorController!=null)
            {
                if(!animator) animator=gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=cfg.animatorController;
                animator.applyRootMotion=false;
            }
            else if(cfg!=null && animator) animator.enabled=false;
            if (rightHandSocket == null)
            {
                Transform hand = animator != null && animator.isHuman
                    ? animator.GetBoneTransform(HumanBodyBones.RightHand) : rightFist;
                rightHandSocket = new GameObject("RightHandSocket").transform;
                rightHandSocket.SetParent(hand != null ? hand : transform, false);
            }
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            if (leftFist != null) leftRest = leftFist.localPosition;
            if (rightFist != null) rightRest = rightFist.localPosition;
            surfaces = GetComponentsInChildren<Renderer>();
            originalTints = new MaterialPropertyBlock[surfaces.Length];
            for (int i = 0; i < surfaces.Length; i++)
                originalTints[i] = new MaterialPropertyBlock();
            tint = new MaterialPropertyBlock();
        }

        public void ResetRound()
        {
            walkPhase=punchTime=0f;
            if(Animated) animator.Rebind();
            Pose(0f,-1f,0f);
        }

        public void Punch()
        {
            punchRight = !punchRight;
            punchTime = PunchDuration;
            if (Animated) animator.SetTrigger(punchRight ? "PunchRight" : "PunchLeft");
        }

        public void BeginRoll()
        {
            punchTime = 0f;
            if (Animated) animator.SetTrigger("Roll");
        }

        public void FlashHit()
        {
            for (int i = 0; i < surfaces.Length; i++)
            {
                Renderer surface = surfaces[i];
                if (flashTime <= 0f) surface.GetPropertyBlock(originalTints[i]);
                surface.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, Color.red);
                tint.SetColor(ColorId, Color.red);
                surface.SetPropertyBlock(tint);
            }
            flashTime = 0.12f;
        }

        private void Update()
        {
            if (flashTime <= 0f) return;
            flashTime -= Time.deltaTime;
            if (flashTime <= 0f)
                for (int i = 0; i < surfaces.Length; i++)
                    surfaces[i].SetPropertyBlock(originalTints[i].isEmpty ? null : originalTints[i]);
        }

        // VisualRoot pivots at body height. Its local X axis is the roll axis.
        public void Pose(float speed, float rollProgress, float deltaTime)
        {
            if (Animated)
            {
                animator.SetFloat("Speed", speed);
                return;
            }
            walkPhase += speed * deltaTime * 2.4f;
            float bob = rollProgress < 0f ? Mathf.Sin(walkPhase) * 0.045f * Mathf.Clamp01(speed) : 0f;
            transform.localPosition = restPosition + Vector3.up * bob;
            transform.localRotation = restRotation * Quaternion.Euler(360f * Mathf.Max(0f, rollProgress), 0f, 0f);
            punchTime = Mathf.Max(0f, punchTime - deltaTime);
            float reach = Mathf.Sin(Mathf.PI * punchTime / PunchDuration) * 0.52f;
            if (leftFist != null) leftFist.localPosition = leftRest + Vector3.forward * (punchRight ? 0f : reach);
            if (rightFist != null) rightFist.localPosition = rightRest + Vector3.forward * (punchRight ? reach : 0f);
        }
    }
}
