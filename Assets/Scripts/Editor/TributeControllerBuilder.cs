using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SOTR.Editor
{
    internal static class TributeControllerBuilder
    {
        private const string Path="Assets/Config/TributeHumanoidController.controller";
        internal static AnimatorController Build(Dictionary<string,AnimationClip> clips)
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
            if(controller) return controller;
            controller=AnimatorController.CreateAnimatorControllerAtPath(Path);
            foreach(string key in new[]{"MoveSpeed","VerticalSpeed"}) controller.AddParameter(key,AnimatorControllerParameterType.Float);
            foreach(string key in new[]{"Airborne","Rolling","Dead","Healing","AxeAim","BowAim"}) controller.AddParameter(key,AnimatorControllerParameterType.Bool);
            foreach(string key in new[]{"DodgeRoll","GetHit","Unarmed","DaggerSlash","TridentThrust","AxeChop","AxeThrow","BowShoot"}) controller.AddParameter(key,AnimatorControllerParameterType.Trigger);
            var baseLayer=controller.layers[0].stateMachine;
            var loco=baseLayer.AddState("Locomotion");
            var tree=new BlendTree{name="Ground speed",blendParameter="MoveSpeed",blendType=BlendTreeType.Simple1D,useAutomaticThresholds=false};
            AssetDatabase.AddObjectToAsset(tree,controller);
            tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],4);tree.AddChild(clips["Sprint"],7);
            loco.motion=tree;baseLayer.defaultState=loco;
            AnimatorState State(AnimatorStateMachine sm,string key,string fallback=null)
            {
                var state=sm.AddState(key);
                state.motion=clips.TryGetValue(key,out var motion)?motion:fallback!=null?clips[fallback]:null;
                state.writeDefaultValues=false;
                return state;
            }
            var jump=State(baseLayer,"Jump");
            var fall=State(baseLayer,"Fall","Jump");
            if(fall.motion==jump.motion){fall.speed=0;fall.cycleOffset=.75f;}
            Condition(loco.AddTransition(jump),"Airborne");
            var down=jump.AddTransition(fall);
            down.AddCondition(AnimatorConditionMode.Less,0,"VerticalSpeed");down.duration=.08f;
            Condition(jump.AddTransition(loco),"Airborne",false);
            Condition(fall.AddTransition(loco),"Airborne",false);
            var roll=State(baseLayer,"DodgeRoll","Idle");
            if(clips.ContainsKey("DodgeRoll")) roll.speed=roll.motion.averageDuration/.38f;
            Any(baseLayer,roll,"DodgeRoll");
            Condition(roll.AddTransition(loco),"Rolling",false);
            var flinch=State(baseLayer,"GetHit");
            Any(baseLayer,flinch,"GetHit");
            Exit(flinch,loco);
            var death=State(baseLayer,"Death","Idle");
            if(!clips.ContainsKey("Death")) death.speed=0;
            var die=baseLayer.AddAnyStateTransition(death);
            die.canTransitionToSelf=false;Condition(die,"Dead");

            var mask=new AvatarMask{name="Torso and arms"};
            for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)
            {
                var part=(AvatarMaskBodyPart)i;
                mask.SetHumanoidBodyPartActive(part,part==AvatarMaskBodyPart.Body || part==AvatarMaskBodyPart.Head ||
                    part==AvatarMaskBodyPart.LeftArm || part==AvatarMaskBodyPart.RightArm ||
                    part==AvatarMaskBodyPart.LeftFingers || part==AvatarMaskBodyPart.RightFingers);
            }
            AssetDatabase.AddObjectToAsset(mask,controller);
            controller.AddLayer("UpperBody");
            var layers=controller.layers;
            layers[1].avatarMask=mask;layers[1].defaultWeight=1;controller.layers=layers;
            var upper=layers[1].stateMachine;
            var empty=upper.AddState("Free");empty.writeDefaultValues=false;upper.defaultState=empty;
            foreach(string key in new[]{"Unarmed","DaggerSlash","TridentThrust","AxeChop","AxeThrow","BowShoot"})
            {
                var action=State(upper,key);
                Any(upper,action,key);
                Exit(action,empty);
            }
            foreach(string key in new[]{"AxeAim","BowAim","HealChannel"})
            {
                var hold=State(upper,key);
                string parameter=key=="HealChannel"?"Healing":key;
                Condition(empty.AddTransition(hold),parameter);
                Condition(hold.AddTransition(empty),parameter,false);
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }
        private static void Condition(AnimatorStateTransition transition,string key,bool on=true)
        {
            transition.hasExitTime=false;transition.duration=.075f;
            transition.AddCondition(on?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,key);
        }
        private static void Any(AnimatorStateMachine sm,AnimatorState state,string trigger)
        {
            var transition=sm.AddAnyStateTransition(state);
            transition.canTransitionToSelf=false;
            Condition(transition,trigger);
            transition.AddCondition(AnimatorConditionMode.IfNot,0,"Dead");
        }
        private static void Exit(AnimatorState state,AnimatorState rest)
        {
            var transition=state.AddTransition(rest);
            transition.hasExitTime=true;transition.exitTime=.90f;transition.duration=.08f;
        }
    }
}
