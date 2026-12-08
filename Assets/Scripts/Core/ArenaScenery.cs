using UnityEngine;
namespace SOTR
{
    public sealed class ArenaScenery : MonoBehaviour
    {
#if UNITY_EDITOR
        private System.Func<string,Color,Material> materialFor;
        private readonly System.Collections.Generic.Dictionary<string,Material> palette = new System.Collections.Generic.Dictionary<string,Material>();
        private static int ObstacleLayer => Mathf.Max(0,LayerMask.NameToLayer("Obstacle"));
        private Transform Shape(string title,PrimitiveType type,Vector3 p,Vector3 size,Color color,bool solid)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.name=title;
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition=p;
            obj.transform.localScale=size;
            obj.GetComponent<Collider>().enabled=solid;
            var renderer=obj.GetComponent<Renderer>();
            if(!palette.TryGetValue(title,out Material material))
            {
                material=materialFor(title,color);
                palette.Add(title,material);
            }
            renderer.sharedMaterial=material;
            if(solid) obj.layer=ObstacleLayer;
            return obj.transform;
        }
        private bool Place(GameObject prefab,Vector3 p,bool obstacle=true)
        {
            if(!prefab) return false;
            var obj = Instantiate(prefab,p,Quaternion.identity,transform);
            if (obstacle)
            {
                bool solid=false;
                foreach(var collider in obj.GetComponentsInChildren<Collider>())
                {
                    collider.gameObject.layer=ObstacleLayer;
                    solid |= collider.enabled && !collider.isTrigger;
                }
                if(!solid)
                {
                    var bounds=new Bounds();
                    bool first=true;
                    foreach(var renderer in obj.GetComponentsInChildren<Renderer>())
                    {
                        if(first) bounds=renderer.bounds; else bounds.Encapsulate(renderer.bounds);
                        first=false;
                    }
                    var blocker=new GameObject("Obstacle collider");
                    blocker.layer=ObstacleLayer;
                    blocker.transform.position=first?p+Vector3.up:bounds.center;
                    blocker.transform.SetParent(obj.transform,true);
                    blocker.AddComponent<BoxCollider>().size=first?Vector3.one*2f:bounds.size;
                }
            }
            return true;
        }
        private static GameObject Pick(GameObject[] options) => options==null || options.Length==0?null:options[Random.Range(0,options.Length)];
        public void Bake(SOTRAssetAndBalanceConfigSO c,System.Func<string,Color,Material> materials)
        {
            materialFor=materials;
            Color gold=new Color(0.94f,0.61f,0.09f), pine=new Color(0.10f,0.32f,0.19f);
            Shape("Flower meadow",PrimitiveType.Cube,Vector3.down*0.5f,new Vector3(234,1f,234),new Color(0.41f,0.57f,0.25f),true);
            if(!Place(c.cornucopiaPrefab,Vector3.zero))
            {
                var horn=new GameObject("Golden Cornucopia").transform;
                horn.SetParent(transform,false);
                for(int i=0;i<12;i++)
                {
                    float t=i/11f, r=0.22f+1.5f*t;
                    var p=new Vector3(0,0.6f+1.6f*t*t,(t-0.5f)*5f);
                    for(int j=0;j<14;j++)
                    {
                        float a=j*2f*Mathf.PI/14f;
                        Shape("Golden horn",PrimitiveType.Sphere,p+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*r,
                            new Vector3(0.22f+r*0.43f,0.22f+r*0.43f,0.60f),gold,false).SetParent(horn,true);
                    }
                }
                var barrier=new GameObject("Cornucopia collision").AddComponent<BoxCollider>();
                barrier.transform.SetParent(horn,false);
                barrier.gameObject.layer=ObstacleLayer;
                barrier.center=Vector3.up*1.3f; barrier.size=new Vector3(2.5f,2.6f,5.6f);
            }
            for(int i=0;i<176;i++)
            {
                float angle=i*137.5f;
                Vector3 p=Quaternion.Euler(0,angle,0)*Vector3.forward*(i<96?Random.Range(57f,108f):Random.Range(17f,97f));
                if(Mathf.Abs(p.magnitude-38f)<4f) p+=p.normalized*8f;
                if(i<96)
                {
                    if(Place(Pick(c.treePrefabs),p)) continue;
                    var tree=Shape("Pine trunk",PrimitiveType.Cylinder,p+Vector3.up*1.5f,new Vector3(0.7f,1.5f,0.7f),new Color(0.3f,0.19f,0.1f),true);
                    for(int j=0;j<3;j++) Shape("Pine crown",PrimitiveType.Sphere,p+Vector3.up*(2.4f+j),new Vector3(3-j,2.4f,3-j),pine,false).SetParent(tree,true);
                }
                else if(i%2==0)
                {
                    if(!Place(Pick(c.rockPrefabs),p)) Shape("Boulder",PrimitiveType.Sphere,p+Vector3.up*1.2f,new Vector3(5,4,4),Color.gray,true);
                }
                else if(!Place(Pick(c.pillarPrefabs),p)) Shape("Stone pillar",PrimitiveType.Cylinder,p+Vector3.up*1.8f,new Vector3(1.5f,1.8f,1.5f),Color.gray,true);
            }
            for(int i=0;i<180;i++)
            {
                Vector2 v=Random.insideUnitCircle*104f;
                Vector3 p=new Vector3(v.x,0,v.y);
                if(!Place(Pick(c.flowerPrefabs),p,false)) Shape(i%2==0?"Golden wildflowers":"Pink wildflowers",PrimitiveType.Sphere,p+Vector3.up*0.14f,new Vector3(0.45f,0.27f,0.45f),i%2==0?Color.yellow:Color.magenta,false);
            }
            for(int i=0;i<64;i++)
            {
                Quaternion rotation=Quaternion.Euler(0,i*360f/64,0);
                Vector3 p=rotation*Vector3.forward*115f;
                var wall=new GameObject("Forcefield").AddComponent<BoxCollider>();
                wall.transform.SetParent(transform,false);
                wall.transform.SetPositionAndRotation(p+Vector3.up*4,rotation);
                wall.size=new Vector3(11.5f,8,0.35f);
                Shape("Forcefield beacon",PrimitiveType.Cylinder,p+Vector3.up*2,new Vector3(0.14f,2,0.14f),Color.cyan,false);
                Shape("Forcefield band",PrimitiveType.Cube,p+Vector3.up*2.8f,new Vector3(11.5f,0.07f,0.1f),Color.cyan,false).rotation=rotation;
            }
            for(int i=0;i<7;i++) Shape(i==6?"Volcano crater":"Volcano",PrimitiveType.Cylinder,new Vector3(25,i*3,153),new Vector3(48-i*5,2,48-i*5),i==6?new Color(1,0.27f,0.04f):Color.gray,false);
        }
#endif
    }
}
