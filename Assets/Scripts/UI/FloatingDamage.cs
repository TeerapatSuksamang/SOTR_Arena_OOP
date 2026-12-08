using UnityEngine;
namespace SOTR
{
    public sealed class FloatingDamage : MonoBehaviour
    {
        private void Start()=>Destroy(gameObject,0.8f);
        private void LateUpdate()
        {
            transform.position+=Vector3.up*Time.deltaTime;
            if(Camera.main) transform.rotation=Camera.main.transform.rotation;
        }
    }
}
