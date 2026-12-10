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
        private float punchTime, flashTime;
        [SerializeField] private Transform leftHandSocket;
        [SerializeField] private bool baked, hasRollClip, hasDeathClip, hasHealClip, hasAxeAimClip, hasBowAimClip;
        private bool dead, axeAim, bowAim, heal;
        [Header("Melee attack playback")]
        [SerializeField, Range(0f,0.9f)] private float attackStartNormalizedTime=0.28f;
        [SerializeField, Min(0.1f)] private float attackAnimSpeed=1.5f;
        [Header("Axe throw")]
        [SerializeField, Min(0.05f)] private float axeThrowSeconds=0.36f;
        [SerializeField] private Vector3 axeWindup=new Vector3(0.28f,0.30f,-0.22f);
        [SerializeField] private Vector3 axeRelease=new Vector3(0.18f,0.10f,0.68f);
        private TributeInventory inventory;
        private WeaponConfigSO bow;
        private int actionState;
        private static readonly int Thrust=Animator.StringToHash("UpperBody.TridentThrust");
        private float actionTime,actionRate,bowTime,throwPhase=-1f;
        private bool releasingBow,lastAimWasAxe;
        private static readonly int Free=Animator.StringToHash("UpperBody.Free");
        private static readonly int BowCycle=Animator.StringToHash("UpperBody.BowShoot");
        private float deathTime, pitch, aimWeight, healWeight;
        public bool AnimatesWeapon => baked && Animated;
        public Transform LeftHandSocket => leftHandSocket;
        public void BindHumanoid(Animator rig, Transform right, Transform left, bool roll, bool death, bool healing, bool axe, bool bow)
        {
            animator=rig;
            rightHandSocket=right;
            leftHandSocket=left;
            baked=true;
            hasRollClip=roll;
            hasDeathClip=death;
            hasHealClip=healing;
            hasAxeAimClip=axe;
            hasBowAimClip=bow;
        }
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
            if(prefab && !baked && !GetComponentInChildren<SkinnedMeshRenderer>())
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
            if(!baked && cfg!=null && cfg.animatorController!=null)
            {
                if(!animator) animator=gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=cfg.animatorController;
                animator.applyRootMotion=false;
            }
            if(animator) animator.applyRootMotion=false;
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
            dead=axeAim=bowAim=heal=false;
            aimWeight=healWeight=punchTime=0f;
            transform.localPosition=restPosition;
            transform.localRotation=restRotation;
            if(baked && Animated) animator.SetLayerWeight(1,1f);
            if(Animated) animator.Rebind();
            Pose(0f,-1f,0f);
        }

        public void Punch()
        {
            punchRight = !punchRight;
            punchTime = PunchDuration;
            if (!baked && Animated) animator.SetTrigger(punchRight ? "PunchRight" : "PunchLeft");
        }

        public void BeginRoll()
        {
            punchTime = 0f;
            if (Animated) animator.SetTrigger(baked ? "DodgeRoll" : "Roll");
        }

        public void FlashHit()
        {
            if(baked && Animated) animator.SetTrigger("GetHit");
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

        public void Attack(WeaponBase weapon,bool aiming)
        {
            if(!baked || !Animated)
            {
                if(weapon is BowWeapon){bow=weapon.Config;bowTime=bow.HoldTime;releasingBow=true;inventory?.SampleBow(bowTime);}
                return;
            }
            string action=weapon is AxeWeapon ? (aiming?"AxeThrow":"AxeChop") :
                weapon is BowWeapon?"BowShoot":weapon is DaggerWeapon?"DaggerSlash":weapon is TridentWeapon?"TridentThrust":"Unarmed";
            if(weapon is BowWeapon)
            {
                bow=weapon.Config;
                bowTime=bow.HoldTime;
                releasingBow=true;
                inventory?.SampleBow(bowTime);
                SampleUpper(BowCycle,bowTime);
                return;
            }
            actionState=Animator.StringToHash("UpperBody."+action);
            actionTime=attackStartNormalizedTime;
            if(weapon is AxeWeapon && aiming)
            {
                throwPhase=0f;
                actionTime=0f;
                axeAim=false;
                animator.SetBool("AxeAim",false);
            }
            SampleUpper(actionState,actionTime);
            AnimatorStateInfo state=animator.GetCurrentAnimatorStateInfo(1);
            actionRate=throwPhase>=0f ? 1f/axeThrowSeconds :
                attackAnimSpeed/Mathf.Max(0.05f,state.length);
        }

        private void SampleUpper(int state,float time)
        {
            animator.SetLayerWeight(1,1f);
            animator.Play(state,1,Mathf.Min(time,0.999f));
            animator.Update(0f);
        }

        public void WeaponChanged()
        {
            axeAim=bowAim=releasingBow=false;
            bow=null;
            aimWeight=bowTime=0f;
            throwPhase=-1f;
            actionState=0;
            if(!AnimatesWeapon || dead) return;
            animator.SetBool("AxeAim",false);
            animator.SetBool("BowAim",false);
            if(heal) return;
            animator.Play(Free,1,0f);
            animator.SetLayerWeight(1,0f);
            animator.Update(0f);
        }

        private void UpdateWeaponPose(bool rolling)
        {
            if(!inventory) inventory=GetComponentInParent<TributeInventory>();
            if(rolling || heal)
            {
                actionState=0;
                throwPhase=-1f;
                releasingBow=false;
                bowTime=0;
                inventory?.SampleBow(0);
                return;
            }
            if(actionState!=0)
            {
                actionTime+=Time.deltaTime*actionRate;
                if(throwPhase>=0f) throwPhase=actionTime;
                if(actionTime<1f)
                {
                    SampleUpper(actionState,actionTime);
                    return;
                }
                actionState=0;
                throwPhase=-1f;
                animator.Play(Free,1,0f);
            }
            if(bow!=null && (bowAim || bowTime>0 || releasingBow))
            {
                AdvanceBow();
                if(bowTime>0f)
                {
                    SampleUpper(BowCycle,bowTime);
                    return;
                }
                animator.Play(Free,1,0f);
            }
            animator.SetLayerWeight(1,axeAim?1f:lastAimWasAxe?aimWeight:0f);
        }

        private void AdvanceBow()
        {
            float target=releasingBow?1f:bowAim?bow.HoldTime:0f;
            float rate=releasingBow?bow.ReleaseRate:bowAim?bow.DrawRate:bow.CancelRate;
            bowTime=Mathf.MoveTowards(bowTime,target,Time.deltaTime*rate);
            if(releasingBow && bowTime>=1f){releasingBow=false;bowTime=0f;}
            inventory?.SampleBow(bowTime);
        }

        private void TickBowWithoutRig(bool interrupted)
        {
            if(!inventory) inventory=GetComponentInParent<TributeInventory>();
            if(interrupted){releasingBow=false;bowTime=0f;inventory?.SampleBow(0f);}
            else if(bow!=null) AdvanceBow();
        }

        public void SetActionPose(bool airborne,float vertical,bool rolling,WeaponBase aimed,Vector3 direction,bool healing)
        {
            axeAim=!rolling && aimed is AxeWeapon && throwPhase<0f;
            if(axeAim) lastAimWasAxe=true;
            bowAim=!rolling && aimed is BowWeapon;
            if(bowAim){bow=aimed.Config;lastAimWasAxe=false;}
            heal=healing && !rolling;
            pitch=Mathf.Asin(Mathf.Clamp(direction.normalized.y,-1f,1f))*Mathf.Rad2Deg;
            if(!baked || !Animated)
            {
                TickBowWithoutRig(rolling || heal);
                return;
            }
            animator.SetBool("Airborne",airborne);
            animator.SetFloat("VerticalSpeed",vertical);
            animator.SetBool("Rolling",rolling);
            animator.SetBool("AxeAim",axeAim);
            animator.SetBool("BowAim",false); // The shared draw clock samples the full bow action.
            animator.SetBool("Healing",heal);
            animator.SetLayerWeight(1,rolling?0f:1f);
            UpdateWeaponPose(rolling);
        }

        public void Die()
        {
            dead=true;
            deathTime=Time.time;
            if(baked && Animated)
            {
                animator.SetBool("Dead",true);
                animator.SetLayerWeight(1,0f);
            }
        }

        private void LateUpdate()
        {
            if(dead)
            {
                if(!baked || !hasDeathClip || !Animated)
                {
                    float t=Mathf.SmoothStep(0f,1f,(Time.time-deathTime)/0.58f);
                    transform.localRotation=restRotation*Quaternion.Euler(-88f*t,0,0);
                    transform.localPosition=restPosition+Vector3.down*(0.66f*t);
                }
                return;
            }
            if(!baked || !Animated || !animator.isHuman) return;
            float step=Time.deltaTime*9f;
            float bowWeight=bow!=null ? Mathf.Clamp01(bowTime/bow.HoldTime) : 0f;
            if(releasingBow && bow!=null) bowWeight=1f-Mathf.InverseLerp(bow.HoldTime,1f,bowTime);
            aimWeight=Mathf.MoveTowards(aimWeight,axeAim || throwPhase>=0f ? 1f : bowWeight,step);
            healWeight=Mathf.MoveTowards(healWeight,heal && !hasHealClip?1:0,step);
            if(aimWeight+healWeight<=0 && throwPhase<0f && actionState!=Thrust) return;
            Transform chest=animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            if(!chest) return;
            Vector3 right=transform.right, up=transform.up, front=transform.forward;
            if(!lastAimWasAxe && bow!=null)
                chest.rotation=Quaternion.AngleAxis(bow.TorsoYaw*aimWeight,up)*chest.rotation;
            chest.rotation=Quaternion.AngleAxis(-pitch*0.55f*aimWeight,right)*chest.rotation;
            Vector3 sight=Quaternion.AngleAxis(-pitch,right)*front;
            if(healWeight>0)
            {
                Vector3 wrist=chest.position+front*0.29f-up*0.12f;
                BendArm(true,wrist-right*0.06f,healWeight);
                float wave=Time.time*10f;
                BendArm(false,wrist+right*0.04f+(up*Mathf.Sin(wave)+front*Mathf.Cos(wave))*0.055f,healWeight);
            }
            else if(actionState==Thrust)
            {
                float stroke=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(attackStartNormalizedTime,1f,actionTime));
                BendArm(false,chest.position+right*0.18f+front*Mathf.Lerp(0.25f,0.72f,stroke),stroke);
            }
            else if(throwPhase>=0f)
            {
                float extension=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.12f,0.7f,throwPhase));
                Vector3 offset=Vector3.Lerp(axeWindup,axeRelease,extension);
                float blend=1f-Mathf.InverseLerp(0.75f,1f,throwPhase);
                BendArm(false,chest.position+right*offset.x+up*offset.y+sight*offset.z,blend);
            }
            else if(lastAimWasAxe && !hasAxeAimClip)
            {
                BendArm(false,chest.position+right*axeWindup.x+up*axeWindup.y+sight*axeWindup.z,aimWeight);
            }
            else if(bowAim && !hasBowAimClip)
            {
                BendArm(false,chest.position+right*0.24f+up*(axeAim?0.31f:0.14f)-sight*0.13f,aimWeight);
                BendArm(true,chest.position-right*0.12f+sight*(bowAim?0.66f:0.31f),aimWeight);
            }
            else
            {
                foreach(var bone in aimingArms)
                {
                    Transform arm=animator.GetBoneTransform(bone);
                    if(arm) arm.rotation=Quaternion.AngleAxis(-pitch*0.45f*aimWeight,right)*arm.rotation;
                }
            }
        }
        private static readonly HumanBodyBones[] aimingArms={HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm};
        private void BendArm(bool left,Vector3 target,float weight)
        {
            var upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            if(!upper || !lower || !hand) return;
            Vector3 elbow=Vector3.Lerp(upper.position,target,0.55f)-transform.up*0.16f+transform.right*(left?-0.12f:0.12f);
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position),weight)*upper.rotation;
            lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(hand.position-lower.position,target-lower.position),weight)*lower.rotation;
        }

        // VisualRoot pivots at body height. Its local X axis is the roll axis.
        public void Pose(float speed, float rollProgress, float deltaTime)
        {
            if (Animated)
            {
                animator.SetFloat(baked ? "MoveSpeed" : "Speed",speed,0.09f,deltaTime);
                if(!baked || hasRollClip) return;
            }
            transform.localRotation = restRotation * Quaternion.Euler(360f * Mathf.Max(0f, rollProgress), 0f, 0f);
            punchTime = Mathf.Max(0f, punchTime - deltaTime);
            float reach = Mathf.Sin(Mathf.PI * punchTime / PunchDuration) * 0.52f;
            if (baked) return;
            if (leftFist != null) leftFist.localPosition = leftRest + Vector3.forward * (punchRight ? 0f : reach);
            if (rightFist != null) rightFist.localPosition = rightRest + Vector3.forward * (punchRight ? reach : 0f);
        }
    }
}
