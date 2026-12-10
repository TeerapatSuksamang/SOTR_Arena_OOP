using System.Collections.Generic;
using UnityEngine;

namespace SOTR
{
    // Samples only the instantiated bow hierarchy. The tribute Animator keeps its own clock.
    public sealed class BowModelPose : MonoBehaviour
    {
        private readonly Dictionary<GameObject,AnimationClip> clips=new Dictionary<GameObject,AnimationClip>();
        private float lastTime=-1f;
        private float holdTime;
        private Vector3 undrawnScale;
        private bool capturedScale;
        public void Initialize(WeaponConfigSO config)
        {
            AnimationClip overrideClip=config.BowModelClip;
            holdTime=config.HoldTime;
            foreach(var animator in GetComponentsInChildren<Animator>(true))
            {
                var controller=animator.runtimeAnimatorController;
                if(animator.isActiveAndEnabled && controller)
                {
                    animator.Update(0f);
                    animator.Play(0,0,0f);
                    animator.Update(0f);
                }
                if(controller && controller.animationClips.Length>0)
                    clips[animator.gameObject]=overrideClip ? overrideClip : controller.animationClips[0];
                else if(overrideClip) clips[animator.gameObject]=overrideClip;
                animator.speed=0f;
                animator.enabled=false;
            }
            foreach(var legacy in GetComponentsInChildren<Animation>(true))
            {
                AnimationClip clip=overrideClip ? overrideClip : legacy.clip;
                if(!clip) foreach(AnimationState state in legacy){clip=state.clip;break;}
                if(clip) clips[legacy.gameObject]=clip;
                legacy.Stop();
                legacy.playAutomatically=false;
                legacy.enabled=false;
            }
            if(clips.Count==0 && overrideClip) clips[gameObject]=overrideClip;
            Sample(0f);
        }

        public void Sample(float normalized)
        {
            normalized=Mathf.Clamp01(normalized);
            if(normalized==lastTime) return;
            lastTime=normalized;
            // Rigid bow prefabs can still flex when no animation clip was supplied.
            if(clips.Count==0)
            {
                if(!capturedScale && normalized>0f){undrawnScale=transform.localScale;capturedScale=true;}
                if(capturedScale)
                {
                    float tension=normalized<=holdTime?normalized/holdTime:(1f-normalized)/(1f-holdTime);
                    transform.localScale=Vector3.Scale(undrawnScale,new Vector3(1f,1f-0.055f*tension,1f+0.12f*tension));
                }
                return;
            }
            Vector3 position=transform.localPosition, scale=transform.localScale;
            Quaternion rotation=transform.localRotation;
            foreach(var pair in clips)
                pair.Value.SampleAnimation(pair.Key,normalized*pair.Value.length);
            transform.SetLocalPositionAndRotation(position,rotation);
            transform.localScale=scale;
        }
    }
}
