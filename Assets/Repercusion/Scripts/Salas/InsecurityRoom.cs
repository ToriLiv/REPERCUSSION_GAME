using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 2 - insecurity
    [RequireComponent(typeof(BoxCollider2D))]
    public class InsecurityRoom : MonoBehaviour
    {
        [FormerlySerializedAs("rejaEntrada")] public Door entranceGate;
        [FormerlySerializedAs("rejaSalida")] public Door exitGate;
        [FormerlySerializedAs("puntoEntrada")] public Transform entryPoint;
        [FormerlySerializedAs("recuerdosTotales")] public int totalMemories = 3;

        [Header("Tension")]
        [Tooltip("Room watchers. Disabled ones wake up with each memory")]
        [FormerlySerializedAs("vigias")] public WatcherEcho[] watchers;
        [Tooltip("Crowd silhouettes: if they see her in the light they send the nearest watcher")]
        [FormerlySerializedAs("publico")] public CrowdSilhouette[] crowd;
        private float nextGossip;

        [Header("How many echoes and laughs")]
        [Tooltip("Max watchers awake at once")]
        [Range(0, 6)] [FormerlySerializedAs("vigiasMaximos")] public int maxWatchers = 2;
        [Tooltip("Laughs that burst out when taking a memory")]
        [Range(0, 10)] [FormerlySerializedAs("risasPorRecuerdo")] public int laughsPerMemory = 2;
        [Tooltip("Min seconds between laughs while in the light")]
        [FormerlySerializedAs("risasCada")] public float laughEvery = 3f;
        [Tooltip("Laughs on screen at once")]
        [Range(0, 8)] [FormerlySerializedAs("risasMaximas")] public int maxLaughs = 2;
        private int laughsOnScreen;

        private int memories;
        private bool inside, entranceClosed, lightHint, inRoom;
        private float lastSeen = -10f;
        private TMP_Text goal;
        private float timeInLight, lastWarning = -10f, nextLaugh;
        private static readonly string[] laughs =
        {
            "jajaja…", "…mírala…", "jaja", "…va a fallar…", "…qué vergüenza…", "jajajaja", "…todos lo saben…", "…¿quién se cree?…",
        };

        //--floating text near Eco, goes up and fades
        private void Laugh(Vector3 near)
        {
            GameObject g = new GameObject("Laugh");
            g.transform.position = near + new Vector3(Random.Range(-3f, 3f), Random.Range(0.8f, 2.5f), 0f);
            TextMeshPro t = g.AddComponent<TextMeshPro>();
            GameObject m = GameObject.Find("Message");
            TMP_Text reference = m != null ? m.GetComponentInChildren<TMP_Text>(true) : null;
            if (reference != null) t.font = reference.font;
            t.text = laughs[Random.Range(0, laughs.Length)];
            t.fontSize = 3f;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(6f, 1f);
            t.color = new Color(0.85f, 0.85f, 0.95f, 0f);
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 30000;
            laughsOnScreen++;
            StartCoroutine(Float(t));
        }

        private System.Collections.IEnumerator Float(TextMeshPro t)
        {
            for (float k = 0f; k < 1f; k += Time.deltaTime / 1.8f)
            {
                if (t == null) { laughsOnScreen--; yield break; }
                t.transform.position += Vector3.up * Time.deltaTime * 0.4f;
                Color c = t.color; c.a = Mathf.Sin(k * Mathf.PI) * 0.9f; t.color = c;
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
            laughsOnScreen--;
        }
        private EcoLightVisual ownLight;
        private float originalMinRadius = -1f;
        private bool showingIntro => false;
        private Light2D hiddenGlow;
        private SpriteRenderer[] body;

        private void Start()
        {
            //--entrance gate is the room 1 one
            if (exitGate != null) { exitGate.manual = true; exitGate.SetOpen(false); }

            //--retry from a later room
            if (Checkpoint.Room >= 3)
            {
                if (exitGate != null) exitGate.SetOpen(true);
                if (watchers != null) foreach (WatcherEcho v in watchers) if (v != null) v.gameObject.SetActive(false);
                RoomSanity c3 = GetComponent<RoomSanity>(); if (c3 != null) c3.enabled = false;
                enabled = false;
                return;
            }

            //--retry from this room
            if (Checkpoint.Room == 2 && EcoLight.Player != null && entryPoint != null)
            {
                Vector3 p = entryPoint.position;
                Rigidbody2D rb = EcoLight.Player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position = p;
                EcoLight.Player.transform.position = p;
                if (Camera.main != null) Camera.main.transform.position = new Vector3(p.x, p.y, Camera.main.transform.position.z);
                CloseEntrance();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!enabled) return;
            EcoLight who = other.GetComponentInParent<EcoLight>();
            if (who == null) return;
            inRoom = true;
            if (ownLight == null) ownLight = who.GetComponentInChildren<EcoLightVisual>();
            if (ownLight != null && originalMinRadius < 0f) { originalMinRadius = ownLight.minRadius; ownLight.minRadius = 3f; }
            if (inside) return;
            inside = true;
            who.Fill();   //--each room starts with sanity
            EnemyEcho.ClearAll();   //--no room 1 echo follows her to
            if (entryPoint != null) Checkpoint.Save(2, entryPoint.position);
            StartCoroutine(Instructions());
            UpdateGoal();
        }

        private System.Collections.IEnumerator Instructions()
        {
            yield return new WaitForSeconds(RoomTitle.Duration);
            GameManager.Message("La inseguridad: sientes que todos te miran.", 3.5f);
            yield return new WaitForSeconds(3.8f);
            GameManager.Message("Atrapa 3 recuerdos sin que te vean.\nHuyen de ti… pero se cansan.", 4.5f);
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            if (j == null || !inside) return;

            //--entrance gate closes behind her when she gets in
            if (!entranceClosed && entryPoint != null && j.transform.position.y > entryPoint.position.y + 0.6f)
                CloseEntrance();

            bool inLight = SpotlightPool.Lights(j.transform.position);
            Hidden(j, false);

            //--the crowd gives her away
            if (inRoom && inLight && crowd != null && Time.time > nextGossip)
                foreach (CrowdSilhouette s in crowd)
                {
                    if (s == null || !s.SeesIt) continue;
                    WatcherEcho v = NearestWatcher(j.transform.position);
                    if (v != null) v.Investigate(j.transform.position);
                    nextGossip = Time.time + 2.5f;
                    break;
                }

            //--in the light there's laughing and whispers around her
            if (inRoom && inLight && Time.time > nextLaugh && laughsOnScreen < maxLaughs)
            {
                nextLaugh = Time.time + laughEvery * Random.Range(0.8f, 1.3f);
                Laugh(j.transform.position);
            }

            if (!lightHint && SpotlightPool.Lights(j.transform.position))
            {
                lightHint = true;
                if (Time.timeSinceLevelLoad > 1f && !showingIntro) GameManager.Message("Bajo los reflectores el público se ríe… y avisa a los ecos.", 3f);
            }
        }

        //--in the shadow Eco looks "hidden"
        private void Hidden(EcoLight j, bool si)
        {
            if (hiddenGlow == null)
            {
                hiddenGlow = LightUtil.Create(j.transform, "HiddenGlow");
                hiddenGlow.color = new Color(0.55f, 0.65f, 1f);
                hiddenGlow.pointLightInnerRadius = 0.2f;
                hiddenGlow.pointLightOuterRadius = 2f;
                body = j.GetComponentsInChildren<SpriteRenderer>();
            }
            float heartbeat = (Mathf.Sin(Time.time * 5f) + 1f) * 0.5f;
            hiddenGlow.enabled = si;
            hiddenGlow.intensity = 0.8f + 0.4f * heartbeat;
            //--always looks solid
            foreach (SpriteRenderer r in body)
            {
                if (r == null || r.GetComponent<DirectionSprites>() == null || HitFeedback.Blinking) continue;
                Color c = si ? Color.Lerp(Color.white, new Color(0.75f, 0.82f, 1f), heartbeat) : Color.white;
                c.a = 1f;
                r.color = c;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            EcoLight j = other.GetComponentInParent<EcoLight>();
            if (j == null) return;
            inRoom = false;
            Hidden(j, false);
            if (ownLight != null && originalMinRadius >= 0f) { ownLight.minRadius = originalMinRadius; originalMinRadius = -1f; }
        }

        private void CloseEntrance()
        {
            entranceClosed = true;
            if (entranceGate != null) { entranceGate.manual = true; entranceGate.stayOpen = false; }
            if (entranceGate != null) entranceGate.SetOpen(false);
        }

        public void MemoryTaken(MemoryPickup r)
        {
            memories++;
            if (r != null && !string.IsNullOrEmpty(r.quote)) QuoteScroll.Show("<i>" + r.quote + "</i>", 3.5f);
            if (EcoLight.Player != null) EcoLight.Player.Restore(5f);
            UpdateGoal();
            ScaleTo();
            //--taking a memory is noisy: the nearest watcher comes after her right away, longer with each memory
            if (memories < totalMemories && EcoLight.Player != null)
            {
                WatcherEcho w = NearestWatcher(EcoLight.Player.transform.position);
                if (w != null && w.gameObject.activeInHierarchy) w.Alert(3f + memories * 1.5f);
            }
            if (memories >= totalMemories)
            {
                if (exitGate != null) exitGate.SetOpen(true);
                RoomSanity c = GetComponent<RoomSanity>();
                if (c != null) c.enabled = false;
            }
        }

        private WatcherEcho NearestWatcher(Vector2 p)
        {
            WatcherEcho best = null; float d = float.MaxValue;
            if (watchers == null) return null;
            foreach (WatcherEcho v in watchers)
            {
                if (v == null || !v.gameObject.activeInHierarchy) continue;
                float dv = Vector2.Distance(v.transform.position, p);
                if (dv < d) { d = dv; best = v; }
            }
            return best;
        }

        //--each memory raises the tension
        private void ScaleTo()
        {
            if (watchers == null) return;
            bool wokeUp = false;
            int awake = 0;
            foreach (WatcherEcho v in watchers) if (v != null && v.gameObject.activeSelf) awake++;
            foreach (WatcherEcho v in watchers)
            {
                if (v == null) continue;
                if (!v.gameObject.activeSelf)
                {
                    if (wokeUp || awake >= maxWatchers) continue;
                    v.gameObject.SetActive(true);
                    wokeUp = true;
                    continue;
                }
                v.patrolSpeed *= 1.25f;
                v.chaseSpeed *= 1.15f;
            }

            EcoLight j = EcoLight.Player;
            if (j != null) for (int i = 0; i < laughsPerMemory; i++) Laugh(j.transform.position);

            if (memories >= totalMemories)
            {
                foreach (WatcherEcho v in watchers)
                    if (v != null && v.gameObject.activeInHierarchy) v.Alert(7f);
                TopDownCamera.Kick(0.25f);
                GameManager.Message("¡Todos te miran! Corre a la salida.", 3f);
            }

        }

        public void Spotted()
        {
            if (Time.time - lastSeen < 4f) return;
            lastSeen = Time.time;
            GameManager.Message("¡Te vieron! Tus recuerdos se esconden de las miradas.", 2.2f);
            ViewCamera();
            foreach (MemoryPickup r in GetComponentsInChildren<MemoryPickup>()) r.Hide();
        }

        private void ViewCamera() { }

        private void UpdateGoal()
        {
            if (goal == null)
            {
                GameObject o = GameObject.Find("ObjectiveLabel");
                if (o == null)
                {
                    GameObject label = GameObject.Find("LightLabel");
                    if (label != null)
                    {
                        o = Instantiate(label, label.transform.parent);
                        o.name = "ObjectiveLabel";
                        RectTransform rt = o.GetComponent<RectTransform>();
                        rt.anchoredPosition += new Vector2(0f, -46f);
                        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 700f), rt.sizeDelta.y);
                    }
                }
                if (o != null) goal = o.GetComponent<TMP_Text>();
            }
            if (goal != null)
                goal.text = memories >= totalMemories ? "Sal de aquí" : "Recuerdos   " + memories + "/" + totalMemories;
        }
    }
}
