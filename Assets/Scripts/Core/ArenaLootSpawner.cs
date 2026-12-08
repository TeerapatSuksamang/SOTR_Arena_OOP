using UnityEngine;
namespace SOTR
{
    public sealed class ArenaLootSpawner : MonoBehaviour
    {
        public static void Supply(Vector3 position,bool arrows,int count)
        {
            if(count<=0) return;
            var obj=new GameObject(arrows?"Arrow pack":"Medkit");
            obj.transform.position=position+Vector3.up*0.4f;
            var pickup=obj.AddComponent<SupplyPickup>();
            pickup.IsRoundLoot=true;
            pickup.Configure(arrows,count);
        }

        public void Populate(SOTRAssetAndBalanceConfigSO config)
        {
            for(int zone=0;zone<3;zone++)
            {
                int count=zone==0?28:zone==1?20:12;
                for(int i=0;i<count;i++)
                {
                    float angle=(i+Random.value)*360f/count;
                    float radius=zone==0?Random.Range(5f,15f):zone==1?Random.Range(20f,55f):Random.Range(60f,100f);
                    Vector3 spot=Quaternion.Euler(0,angle,0)*Vector3.forward*radius;
                    if(Physics.CheckSphere(spot+Vector3.up*0.65f,0.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    int pick=zone==0?1+i%5:zone==1?Random.Range(0,6):i%3==0?0:4+i%2;
                    if(pick>=4) { Supply(spot,pick==4,pick==4?8:1); continue; }
                    var weapon=config.weapons[pick];
                    WeaponPickup.Spawn(weapon,pick==2?config.axeBundle:1,spot);
                    if(pick==3) Supply(spot+Vector3.right*0.65f,true,8);
                }
            }
        }
    }
}
