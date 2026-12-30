using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--tells the player where to go in the room
    public class GuideArrow : MonoBehaviour
    {
        [FormerlySerializedAs("tablilla")] public HintTablet tablet;
        [Tooltip("Tiles in the right order")]
        [FormerlySerializedAs("losas")] public PressurePlate[] tiles;
        [FormerlySerializedAs("reja")] public Door gate;
        [FormerlySerializedAs("llave")] public Transform key;
        [FormerlySerializedAs("losasEnOrden")] public TileOrderPuzzle tilesInOrder;

        [Header("Arrow")]
        [FormerlySerializedAs("flecha")] public Transform arrow;
        [Tooltip("Tablet is up on the wall: the arrow sits beside it")]
        [FormerlySerializedAs("ladoTablilla")] public Vector2 tabletSide = new Vector2(-1.4f, 0f);
        [FormerlySerializedAs("alturaLosa")] public float tileHeight = 1.4f;
        [FormerlySerializedAs("alturaLlave")] public float keyHeight = 1.3f;
        [FormerlySerializedAs("rebote")] public float bounce = 0.18f;
        [Tooltip("Distance to screen edge when the target is off screen (0..0.5)")]
        [FormerlySerializedAs("margen")] public float margin = 0.08f;

        [Header("Tile glow")]
        [FormerlySerializedAs("colorBrillo")] public Color glowColor = new Color(0.45f, 1f, 0.9f);
        [FormerlySerializedAs("intensidadBrillo")] public float glowIntensity = 1.6f;
        [FormerlySerializedAs("radioBrillo")] public float glowRadius = 1.6f;

        private Light2D[] glows;
        private SpriteRenderer[] flashes;   //--lit symbol pulsing on top
        private SpriteRenderer arrowSR;

        private void Start()
        {
            if (arrow != null) arrowSR = arrow.GetComponentInChildren<SpriteRenderer>();
            if (tiles == null) return;
            glows = new Light2D[tiles.Length];
            flashes = new SpriteRenderer[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                GameObject go = new GameObject("Glow");
                go.transform.SetParent(tiles[i].transform, false);

                //--copy of the lit symbol over the tile
                SpriteRenderer v = tiles[i].visual;
                if (v != null && tiles[i].pressedSprite != null)
                {
                    go.transform.position = v.transform.position;
                    go.transform.rotation = v.transform.rotation;
                    go.transform.localScale = Vector3.one;
                    SpriteRenderer d = go.AddComponent<SpriteRenderer>();
                    d.sprite = tiles[i].pressedSprite;
                    d.sharedMaterial = v.sharedMaterial;
                    d.sortingLayerID = v.sortingLayerID;
                    d.sortingOrder = v.sortingOrder + 1;
                    d.color = new Color(1f, 1f, 1f, 0f);
                    flashes[i] = d;
                }

                Light2D l = go.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = glowColor;
                l.intensity = 0f;
                l.pointLightInnerRadius = 0.3f;
                l.pointLightOuterRadius = glowRadius;
                glows[i] = l;
            }
        }

        private void Update()
        {
            bool inRoom = false;
            EcoLight player = EcoLight.Player;
            if (player != null)
            {
                EchoRecorder g = player.GetComponent<EchoRecorder>();
                inRoom = g != null && g.CurrentRoom != null && g.CurrentRoom.transform == transform;
            }

            bool tabletRead = tablet == null || tablet.Read;
            bool gateOpen = gate != null && gate.IsOpen;
            bool keyTaken = key == null || !key.gameObject.activeInHierarchy;

            //--tiles: pulse while free and gate still closed
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 3f);
            if (glows != null)
            {
                for (int i = 0; i < glows.Length; i++)
                {
                    if (glows[i] == null) continue;
                    bool shines = inRoom && tabletRead && !gateOpen && !tiles[i].Pressed;
                    glows[i].intensity = shines ? glowIntensity * pulse : 0f;
                    if (flashes[i] != null)
                        flashes[i].color = new Color(1f, 1f, 1f, shines ? 0.15f + 0.6f * pulse : 0f);
                }
            }

            //--where does the arrow point?
            Vector3? goal = null;
            if (inRoom)
            {
                if (gateOpen && !keyTaken)
                    goal = key.position + Vector3.up * keyHeight;
                else if (gateOpen)
                    goal = null;
                else if (!tabletRead && tablet != null)
                    goal = tablet.transform.position + (Vector3)tabletSide;
                //--tile order is NEVER marked
            }

            if (arrow == null) return;
            bool see = goal.HasValue;
            if (arrow.gameObject.activeSelf != see) arrow.gameObject.SetActive(see);
            if (!see) return;

            //--next to the tablet the arrow points sideways
            bool sideways = !gateOpen && !(tablet == null || tablet.Read);
            Vector3 bounceDir = sideways ? Vector3.left : Vector3.up;
            if (sideways && tabletSide.x > 0f) bounceDir = Vector3.right;
            float angle = sideways ? (tabletSide.x < 0f ? 90f : -90f) : 0f;
            Vector3 target = goal.Value;

            //--if the target is off screen, the arrow
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(target);
                if (vp.x < margin || vp.x > 1f - margin || vp.y < margin || vp.y > 1f - margin)
                {
                    Vector3 edge = new Vector3(Mathf.Clamp(vp.x, margin, 1f - margin),
                                                Mathf.Clamp(vp.y, margin, 1f - margin), vp.z);
                    Vector3 onEdge = cam.ViewportToWorldPoint(edge);
                    onEdge.z = target.z;
                    Vector2 toward = (Vector2)(target - onEdge);
                    if (toward.sqrMagnitude > 0.0001f)
                    {
                        //--drawing points down
                        angle = Mathf.Atan2(toward.x, -toward.y) * Mathf.Rad2Deg;
                        bounceDir = -(Vector3)toward.normalized;
                    }
                    target = onEdge;
                }
            }

            arrow.rotation = Quaternion.Euler(0f, 0f, angle);
            arrow.position = target + bounceDir * (Mathf.Sin(Time.time * 4f) * bounce);
            if (arrowSR != null)
            {
                Color c = arrowSR.color;
                c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
                arrowSR.color = c;
            }
        }

        //--first tile in order not pressed yet
        private PressurePlate NextTile()
        {
            if (tiles == null) return null;
            foreach (PressurePlate p in tiles)
            {
                if (p != null && !p.Pressed) return p;
            }
            return null;
        }
    }
}
