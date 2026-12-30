using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--brazier: refills light while Eco is close
    [RequireComponent(typeof(Collider2D))]
    public class LightSource : MonoBehaviour
    {
        public enum Kind { Brazier, Potion }

        [FormerlySerializedAs("tipo")] public Kind kind = Kind.Brazier;

        [Tooltip("Potion: light given")]
        [FormerlySerializedAs("cantidad")] public float amount = 35f;

        [Tooltip("Brazier: light per second while Eco is close")]
        [FormerlySerializedAs("recargaPorSegundo")] public float rechargePerSecond = 25f;

        public static readonly System.Collections.Generic.List<LightSource> Braziers = new System.Collections.Generic.List<LightSource>();
        private void OnEnable() { if (kind == Kind.Brazier) Braziers.Add(this); }
        private void OnDisable() { Braziers.Remove(this); }

        //--is this point inside a lit brazier area?
        public static bool HasLightAt(Vector2 point)
        {
            foreach (LightSource f in Braziers)
            {
                if (f == null) continue;
                Collider2D c = f.GetComponent<Collider2D>();
                if (c != null && c.enabled && c.OverlapPoint(point)) return true;
            }
            return false;
        }

        private bool used;
        private bool warned;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            EcoLight lamp = other.GetComponentInParent<EcoLight>();
            if (lamp == null) return;

            if (kind == Kind.Potion)
            {
                if (used) return;
                used = true;
                lamp.Restore(amount);
                GameManager.Message("+ Luz");
                gameObject.SetActive(false);
            }
            else if (!warned && !InSanityRoom())
            {
                warned = true;
                GameManager.Message("El fuego recarga tu luz");
            }
        }

        //--inside a sanity room the fire doesn't refill
        private bool InSanityRoom()
        {
            if (GetComponentInParent<RoomSanity>() != null) return true;
            RoomSanity a = RoomSanity.Active;
            return a != null;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (kind != Kind.Brazier) return;
            EcoLight lamp = other.GetComponentInParent<EcoLight>();
            if (lamp != null && !InSanityRoom()) lamp.Restore(rechargePerSecond * Time.deltaTime);
        }
    }
}
