using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--a Light2D added with AddComponent at runtime
    public static class LightUtil
    {
        public static Light2D Create(Transform parent, string itemName)
        {
            Light2D template = null;
            foreach (Light2D l in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
            {
                if (l.lightType != Light2D.LightType.Point) continue;
                if (template == null) template = l;
                //--better a "clean" light
                if (l.GetComponents<Component>().Length == 2 && l.transform.childCount == 0) { template = l; break; }
            }

            GameObject g;
            Light2D lamp;
            if (template != null)
            {
                g = Object.Instantiate(template.gameObject, parent, false);
                foreach (Transform child in g.transform) Object.Destroy(child.gameObject);
                foreach (MonoBehaviour m in g.GetComponents<MonoBehaviour>())
                    if (!(m is Light2D)) Object.Destroy(m);
                foreach (Renderer r in g.GetComponents<Renderer>()) Object.Destroy(r);
                foreach (Collider2D c in g.GetComponents<Collider2D>()) Object.Destroy(c);
                lamp = g.GetComponent<Light2D>();
            }
            else
            {
                g = new GameObject();
                g.transform.SetParent(parent, false);
                lamp = g.AddComponent<Light2D>();
                lamp.lightType = Light2D.LightType.Point;
            }
            g.name = itemName;
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = Vector3.one;
            lamp.enabled = true;
            return lamp;
        }
    }
}
