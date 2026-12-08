using UnityEngine;
using System.Collections.Generic;
namespace SOTR
{
    [DefaultExecutionOrder(-200)]
    public sealed class MatchManager : MonoBehaviour
    {
        public SOTRAssetAndBalanceConfigSO config;
        public TributeCharacter[] tributes;
        public PlayerTribute player;
        public static MatchManager Instance {get;private set;}
        public static SOTRAssetAndBalanceConfigSO Config => Instance ? Instance.config : null;
        public int Alive {get;private set;}
        public bool Finished {get;private set;}
        public bool Victory => Finished && player.IsAlive;
        private float startAt;
        private Pose[] starts;
        public float TimeUntilStart => startAt - Time.time;
        public bool CountingDown => TimeUntilStart > 0f;
        private void Awake() { Instance=this; }
        private void Start()
        {
            starts=new Pose[tributes.Length];
            for(int i=0;i<tributes.Length;i++)
            {
                var actor=tributes[i];
                starts[i]=new Pose(actor.transform.position,actor.transform.rotation);
                actor.Stats.Died+=()=>Eliminate(actor);
            }
            BeginRound();
        }
        private void Eliminate(TributeCharacter actor)
        {
            if(Finished) return;
            Alive--;
            SpatialAudioManager.Play(SoundCue.CapitolCannon,actor.transform.position);
            if(actor!=player)
            {
                var inv=actor.Inventory;
                for(int i=0;i<2;i++) { inv.Select(i); inv.Drop(); }
                ArenaLootSpawner.Supply(actor.transform.position+Vector3.left*0.6f,true,inv.Arrows);
                ArenaLootSpawner.Supply(actor.transform.position+Vector3.right*0.6f,false,inv.Medkits);
                actor.gameObject.SetActive(false);
            }
            if(actor!=player && Alive>1) return;
            Finished=true;
            foreach(var tribute in tributes) tribute.enabled=false;
            ClearProjectiles();
            if(Victory) SpatialAudioManager.Play(SoundCue.VictoryFanfare,player.transform.position);
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        public void Restart()
        {
            ClearProjectiles();
            foreach(var item in new List<PickupItemBase>(PickupItemBase.Available))
            {
                if(item.gameObject.scene!=gameObject.scene || !item.IsRoundLoot) continue;
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            BeginRound();
        }

        private void ClearProjectiles()
        {
            foreach(var shot in new List<BallisticProjectile>(BallisticProjectile.Flying))
            {
                if(shot.gameObject.scene!=gameObject.scene) continue;
                shot.gameObject.SetActive(false);
                Destroy(shot.gameObject);
            }
        }

        private void BeginRound()
        {
            Finished=false;
            Alive=tributes.Length;
            startAt=Time.time+5f;
            for(int i=0;i<tributes.Length;i++)
            {
                var actor=tributes[i];
                actor.gameObject.SetActive(true);
                actor.enabled=true;
                actor.ResetRound(starts[i],actor==player?config.playerHP:config.botHP,config.stamina);
            }
            Physics.SyncTransforms();
            GetComponent<ArenaLootSpawner>().Populate(config);
        }
        private void OnDestroy(){ if(Instance==this) Instance=null; }
    }
}
