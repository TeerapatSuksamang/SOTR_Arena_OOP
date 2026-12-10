using UnityEngine;
namespace SOTR
{
    public sealed class WorldSpaceTagManager : MonoBehaviour
    {
        private SmartBotTribute bot;
        private TextMesh badge;
        private Transform fill;
        private void Start()
        {
            bot=GetComponent<SmartBotTribute>();
            badge=Label("District "+bot.district,transform.position+Vector3.up*2.5f);
            badge.transform.SetParent(transform,true);
            var back=WeaponVisuals.Box(badge.transform,Vector3.down*.23f,new Vector3(1.2f,.09f,.04f),Color.black);
            fill=WeaponVisuals.Box(back,Vector3.back*.6f,Vector3.one,new Color(.38f,.86f,.4f));
            bot.Hurt+=Damage;
        }
        private static TextMesh Label(string value,Vector3 position)
        {
            var label=new GameObject("World label").AddComponent<TextMesh>();
            label.transform.position=position;
            label.font=GameHUDController.DisplayFont;
            label.GetComponent<Renderer>().sharedMaterial=label.font.material;
            label.fontSize=46;label.characterSize=.035f;label.anchor=TextAnchor.MiddleCenter;label.text=value;
            return label;
        }
        private void LateUpdate()
        {
            badge.gameObject.SetActive(bot.IsAlive);
            if(!bot.IsAlive || !Camera.main) return;
            badge.transform.rotation=Camera.main.transform.rotation;
            badge.text=$"D{bot.district}   {bot.CurrentTacticalStatusText}";
            float hp=(float)bot.Stats.Health/bot.Stats.HealthLimit;
            fill.localScale=new Vector3(hp,0.8f,1);
            fill.localPosition=new Vector3((hp-1)*.5f,0,-.6f);
        }
        private void Damage(int amount)
        {
            var label=Label("-"+amount,transform.position+Vector3.up*2f);
            label.color=new Color(1,.68f,.29f);
            label.gameObject.AddComponent<FloatingDamage>();
        }
        private void OnDestroy(){if(bot) bot.Hurt-=Damage;}
    }
}
