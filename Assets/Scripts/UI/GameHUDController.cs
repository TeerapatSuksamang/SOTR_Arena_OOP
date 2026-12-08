using UnityEngine;
namespace SOTR
{
    public sealed class GameHUDController : MonoBehaviour
    {
        public static TributeCharacter Sighted {get;private set;}
        public static Font DisplayFont {get;private set;}
        private PickupItemBase nearby;
        private float scanAt;
        private static Rect Controls => new Rect(Screen.width-224,10,214,36);
        public static bool PointerOnButtons(Vector2 position) => MatchManager.Instance &&
            Controls.Contains(new Vector2(position.x,Screen.height-position.y));
        private void Awake()
        {
            DisplayFont=Font.CreateDynamicFontFromOSFont(new[]{"Leelawadee UI","Tahoma","Noto Sans Thai","Arial"},18);
        }
        private void Update()
        {
            var m=MatchManager.Instance;
            if(!m || !Camera.main) return;
            Ray ray=Camera.main.ViewportPointToRay(new Vector3(.5f,.5f,0));
            Sighted=Physics.Raycast(ray,out var hit,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?
                hit.collider.GetComponentInParent<TributeCharacter>():null;
            if(Time.time<scanAt) return;
            scanAt=Time.time+0.12f;
            nearby=null;
            foreach(var p in PickupItemBase.Available)
                if(p.CanInteract(m.player)){nearby=p;break;}
        }
        private static void Meter(Rect r,float ratio,Color color,string text)
        {
            GUI.color=new Color(.12f,.13f,.14f); GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=color; GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(ratio),r.height),Texture2D.whiteTexture);
            GUI.color=Color.white; GUI.Label(r,"  "+text);
        }
        private static string Slot(WeaponBase weapon)
        {
            if(weapon==null) return $"มือเปล่า ({MatchManager.Config.punchMin}-{MatchManager.Config.punchMax})";
            if(weapon is AxeWeapon) return $"ขวาน (x{weapon.StackCount})";
            return weapon is BowWeapon?"ธนู":weapon is TridentWeapon?"ตรีศูล":"มีดสั้น";
        }
        private void OnGUI()
        {
            var m=MatchManager.Instance;
            if(!m || !m.player.Inventory) return;
            Font previous=GUI.skin.font;
            if(DisplayFont) GUI.skin.font=DisplayFont;
            var player=m.player; var stats=player.Stats; var inv=player.Inventory;
            float x=Screen.width*0.5f,y=Screen.height*0.5f;
            GUI.Box(new Rect(x-96,10,192,32),$"ผู้รอดชีวิต: {m.Alive} / {m.tributes.Length}");
            var audioManager=m.GetComponent<SpatialAudioManager>();
            if(GUI.Button(new Rect(Controls.x,10,106,36),audioManager.Muted?"เปิดเสียง":"ปิดเสียง")) audioManager.ToggleMute();
            if(GUI.Button(new Rect(Controls.x+110,10,104,36),"เริ่มใหม่")) m.Restart();
            Meter(new Rect(16,14,200,23),(float)stats.Health/stats.HealthLimit,new Color(.49f,.15f,.17f),$"HP  {stats.Health} / {stats.HealthLimit}");
            Meter(new Rect(16,40,200,22),stats.Stamina/stats.StaminaLimit,new Color(.24f,.46f,.34f),$"Stamina  {stats.Stamina:0}");
            string status=player.IsRolling?"ม้วนตัวหลบ!":player.IsUsingMedicine?"ใช้ยา":stats.IsExhausted?"เหนื่อยหอบ!":inv.ActiveWeapon is UnarmedFist?$"มือเปล่า (+{MatchManager.Config.unarmedSpeedBonus:P0} วิ่งไว)":"";
            GUI.Label(new Rect(18,66,220,28),status);
            float gap=player.IsAiming?3:7;
            GUI.color=Sighted && Sighted!=player?Color.red:Color.white;
            foreach(int s in new[]{-1,1})
            {
                GUI.DrawTexture(new Rect(x+s*gap-(s<0?5:0),y,5,2),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x,y+s*gap-(s<0?5:0),2,5),Texture2D.whiteTexture);
            }
            GUI.color=Color.white;
            if(Time.time-player.LastHitTime<0.2f) GUI.Label(new Rect(x-5,y-11,22,24),"×");
            for(int i=0;i<2;i++)
            {
                GUI.color=i==inv.ActiveSlot?new Color(1,.83f,.46f):Color.white;
                GUI.Box(new Rect(x-190+i*190,Screen.height-84,185,34),$"{i+1}   {Slot(inv.InSlot(i))}");
            }
            GUI.color=Color.white;
            GUI.Box(new Rect(x-190,Screen.height-47,375,34),$"Q  ยา x{inv.Medkits}      ลูกธนู x{inv.Arrows}");
            if(player.IsUsingMedicine) Meter(new Rect(x-105,y+65,210,22),player.MedicineProgress,Color.green,"กำลังพันแผล...");
            if(nearby) GUI.Box(new Rect(x-90,y+32,180,25),"[E] เก็บ / สลับ");
            if (!m.Finished && m.TimeUntilStart > -0.75f)
            {
                var style = new GUIStyle(GUI.skin.box) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
                string message = m.CountingDown ? Mathf.CeilToInt(m.TimeUntilStart).ToString() : "เริ่ม!";
                GUI.Box(new Rect(x-84,y-42,168,84),message,style);
            }
            if(m.Finished)
            {
                GUI.Box(new Rect(x-130,y-65,260,130),m.Victory?"ชัยชนะ • Victory":"พ่ายแพ้ • Defeat");
                if(GUI.Button(new Rect(x-85,y,170,38),"เล่นอีกครั้ง")) m.Restart();
            }
            GUI.skin.font=previous;
        }
        private void OnDestroy(){Sighted=null;if(DisplayFont) Destroy(DisplayFont);}
    }
}
