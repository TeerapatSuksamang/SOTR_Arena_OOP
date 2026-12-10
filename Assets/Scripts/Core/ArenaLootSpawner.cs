using UnityEngine;
namespace SOTR
{
    public sealed class ArenaLootSpawner : MonoBehaviour
    {
        [Header("Runtime ground pickups")]
        [SerializeField, Min(0f)] private float pickupHoverHeight=0.35f;
        [SerializeField, Min(1f)] private float pickupProbeHeight=150f;
        [SerializeField] private LayerMask pickupSurfaceLayers=Physics.DefaultRaycastLayers;
        [SerializeField] private Vector3 pickupDisplayTilt=new Vector3(12f,20f,8f);

        public static void PlacePickup(PickupItemBase item,Vector3 requested)
        {
            var settings=MatchManager.Instance ? MatchManager.Instance.GetComponent<ArenaLootSpawner>() : null;
            float height=settings?settings.pickupProbeHeight:150f;
            int mask=settings?settings.pickupSurfaceLayers.value:Physics.DefaultRaycastLayers;
            Vector3 origin=requested+Vector3.up*height;
            Vector3 surface=requested;
            float nearest=float.PositiveInfinity;
            foreach(var hit in Physics.RaycastAll(origin,Vector3.down,height*2f,mask,QueryTriggerInteraction.Ignore))
            {
                if(hit.distance>=nearest || hit.normal.y<=0f || hit.collider.GetComponentInParent<TributeCharacter>() ||
                    hit.collider.GetComponentInParent<PickupItemBase>()) continue;
                nearest=hit.distance;
                surface=hit.point;
            }
            item.IsRoundLoot=true;
            item.SetDisplaySurface(surface,settings?settings.pickupHoverHeight:0.35f,
                settings?settings.pickupDisplayTilt:new Vector3(12f,20f,8f));
        }

        public static void Supply(Vector3 position,bool arrows,int count)
        {
            if(count<=0) return;
            var obj=new GameObject(arrows?"Arrow pack":"Medkit");
            var pickup=obj.AddComponent<SupplyPickup>();
            PlacePickup(pickup,position);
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
