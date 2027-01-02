using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Repercusion
{
    //--automatic playtest: walks Eco through the rooms and writes what happened to Playtest/playtest.txt
    //--runs only in the editor, when the file Playtest/run.flag exists (the flag is deleted when it starts)
    public class PlaytestBot : MonoBehaviour
    {
        private static string Folder => Path.Combine(Application.dataPath, "..", "Playtest");
        private readonly StringBuilder log = new StringBuilder();
        private int passed, failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Ensure()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => TryStart();
            TryStart();
        }

        private static void TryStart()
        {
#if UNITY_EDITOR
            string flag = Path.Combine(Folder, "run.flag");
            if (!File.Exists(flag) || Object.FindAnyObjectByType<EcoLight>() == null) return;
            File.Delete(flag);
            new GameObject("PlaytestBot").AddComponent<PlaytestBot>();
#endif
        }

        private void Start() { StartCoroutine(Run()); }

        private IEnumerator Run()
        {
            DebugTools.GodMode = false;
            InstructionCard.Disabled = true;   //--no instruction cards while the bot plays (nobody closes them)
            yield return new WaitForSeconds(1f);
            Line("== Playtest " + System.DateTime.Now);
            Check("No game over left from last time", !GameOverScreen.Visible && !EndScreen.Visible, "");

            yield return Movement();
            yield return Room1Drain();
            yield return Room1Top();
            yield return EchoChases();
            yield return FireBurnsEcho();
            yield return Room2Memories();
            yield return Room2TakeMemory();
            yield return Room2WatcherHit();
            yield return Room3Escape();
            yield return Room4Shadow();
            yield return Room4Crossing();
            yield return GameOverCheck();
            yield return EndScreenFont();

            Line("== Result: " + passed + " ok, " + failed + " failed");
            TopDownMovement.BotInput = null;
            Save();
        }

        //--1) Eco moves with input
        private IEnumerator Movement()
        {
            EcoLight j = EcoLight.Player;
            Vector2 start = j.transform.position;
            yield return Walk(Vector2.right, 0.8f);
            yield return Walk(Vector2.left, 0.8f);
            Vector2 mid = j.transform.position;
            yield return Walk(Vector2.down, 0.5f);
            Check("Movement", Vector2.Distance(start, j.transform.position) > 0.3f || Vector2.Distance(start, mid) > 0.3f,
                  "moved " + Vector2.Distance(start, j.transform.position).ToString("0.00"));
        }

        //--2) sanity drains in room 1 away from fire
        private IEnumerator Room1Drain()
        {
            EcoLight j = EcoLight.Player;
            GameObject ps = GameObject.Find("PlayerStart");
            if (ps != null) GameManager.Teleport(j.gameObject, ps.transform.position);
            yield return Walk(Vector2.up, 0.6f);
            j.Fill();
            float before = j.NormalizedLight;
            yield return new WaitForSeconds(3f);
            float after = j.NormalizedLight;
            bool fire = EnemyEcho.InFire(Feet(j));
            Check("Room 1 sanity drains", after < before || fire,
                  "room " + (RoomSanity.Active != null ? RoomSanity.Active.name : "none") + ", " + before.ToString("0.00") + " -> " + after.ToString("0.00") + (fire ? " (standing in fire)" : ""));
        }

        //--2a) the trigger of room 1 covers its whole floor (y 36 to 48): echoes don't vanish at the top
        private IEnumerator Room1Top()
        {
            TorchOrderRoom room = Object.FindAnyObjectByType<TorchOrderRoom>();
            if (room == null) yield break;
            Bounds b = room.GetComponent<BoxCollider2D>().bounds;
            Check("Room 1 area covers the whole floor", b.min.y <= 36.1f && b.max.y >= 47.9f, "y " + b.min.y.ToString("0.0") + " to " + b.max.y.ToString("0.0"));
        }

        //--2b) away from fire, an echo comes for her and stays alive (it doesn't vanish on its own)
        private IEnumerator EchoChases()
        {
            EcoLight j = EcoLight.Player;
            EnemyEcho.ClearAll();
            yield return null;
            RoomSanity room = RoomSanity.Active;
            if (room == null) { Line("   (not inside a room, echo test skipped)"); yield break; }
            Vector2 feet = Feet(j);
            Vector2 spawn = feet + Vector2.right * 3.5f;
            if (!EchoNavGrid.Free(spawn)) spawn = feet + Vector2.left * 3.5f;
            EnemyEcho e = EnemyEcho.Create(j, spawn, room.transform);
            float start = Vector2.Distance(e.transform.position, j.transform.position);
            yield return new WaitForSeconds(2.5f);
            bool alive = e != null;
            float end = alive ? Vector2.Distance(e.transform.position, j.transform.position) : -1f;
            Check("Echo stays alive away from fire", alive, alive ? "ok" : "it vanished");
            Check("Echo moves toward her", alive && end < start, start.ToString("0.0") + " -> " + end.ToString("0.0") + " m");
            EnemyEcho.ClearAll();
        }

        //--2c) next to a lit fire: the echo burns, and the fire does not heal
        private IEnumerator FireBurnsEcho()
        {
            EcoLight j = EcoLight.Player;
            Vector2 fire;
            if (!TorchOrderRoom.NearestFire(Feet(j), out fire)) { Line("   (no lit fire, fire test skipped)"); yield break; }
            GameManager.Teleport(j.gameObject, fire + Vector2.down * 0.6f - (Feet(j) - (Vector2)j.transform.position));
            yield return new WaitForSeconds(0.3f);
            bool inFire = EnemyEcho.Repels(Feet(j));
            j.Drain(40f);
            float before = j.NormalizedLight;
            RoomSanity room = RoomSanity.Active;
            EnemyEcho e = EnemyEcho.Create(j, Feet(j) + Vector2.right * 2.5f, room != null ? room.transform : null);
            yield return new WaitForSeconds(5f);
            Check("Standing in fire", inFire, "");
            Check("Fire burns the echo", e == null, e == null ? "burned" : "still there");
            Check("Fire does not heal", j.NormalizedLight <= before + 0.001f, before.ToString("0.00") + " -> " + j.NormalizedLight.ToString("0.00"));
            j.Fill();
            EnemyEcho.ClearAll();
        }

        //--3) room 2 memories: same look, they hop away, never leave the room, never bunch up
        private IEnumerator Room2Memories()
        {
            InsecurityRoom room = Object.FindAnyObjectByType<InsecurityRoom>(FindObjectsInactive.Include);
            if (room == null || room.entryPoint == null) { Check("Room 2 found", false, "no InsecurityRoom/entryPoint"); yield break; }
            EcoLight j = EcoLight.Player;
            Checkpoint.Save(2, room.entryPoint.position);
            GameManager.Teleport(j.gameObject, room.entryPoint.position);
            yield return new WaitForSeconds(0.5f);
            yield return Walk(Vector2.right, 0.8f);
            yield return new WaitForSeconds(3f);   //--room title time

            MemoryPickup[] mem = Object.FindObjectsByType<MemoryPickup>(FindObjectsInactive.Exclude);
            Check("Room 2 has 3 memories", mem.Length == 3, mem.Length + " found");
            HashSet<string> looks = new HashSet<string>();
            foreach (MemoryPickup m in mem)
            {
                SpriteRenderer sr = m.GetComponentInChildren<SpriteRenderer>();
                looks.Add((sr != null && sr.sprite != null ? sr.sprite.name : "-") + " @" + m.transform.lossyScale.x.ToString("0.00"));
            }
            Check("Memories look the same", looks.Count == 1, string.Join(" | ", looks));
            foreach (MemoryPickup m in mem)
                Check(m.name + " starts visible (no prop on top)", !m.UnderProp(m.transform.position), "at " + (Vector2)m.transform.position);

            Bounds box = room.GetComponent<BoxCollider2D>().bounds;
            foreach (MemoryPickup m in mem)
            {
                for (int k = 0; k < 3; k++)
                {
                    if (m == null || !m.gameObject.activeInHierarchy) break;
                    j.Fill(); EnemyEcho.ClearAll();   //--this test is about the papers, not about surviving
                    Vector2 before = m.transform.position;
                    Vector2 toward = ((Vector2)box.center - before).normalized;
                    Vector2 stand = before + toward * 1.8f;   //--inside the fear radius, outside the pick-up radius
                    GameManager.Teleport(j.gameObject, stand - (Feet(j) - (Vector2)j.transform.position));
                    yield return new WaitForSeconds(1.2f);
                    if (m == null || !m.gameObject.activeInHierarchy) { Line("   " + m.name + " was taken"); break; }
                    Vector2 after = m.transform.position;
                    bool inside = after.x > box.min.x && after.x < box.max.x && after.y > box.min.y && after.y < box.max.y;
                    Check(m.name + " hop " + (k + 1) + " not under a prop", !m.UnderProp(after), "at " + after);
                    Check(m.name + " hop " + (k + 1) + " stays in room", inside,
                          "moved " + Vector2.Distance(before, after).ToString("0.00") + (inside ? "" : " OUTSIDE at " + after));
                    GameManager.Teleport(j.gameObject, room.entryPoint.position);
                    yield return new WaitForSeconds(0.8f);
                }
            }
            float closest = 999f;
            foreach (MemoryPickup a in mem) foreach (MemoryPickup b in mem)
                if (a != b && a != null && b != null && a.gameObject.activeInHierarchy && b.gameObject.activeInHierarchy)
                    closest = Mathf.Min(closest, Vector2.Distance(a.transform.position, b.transform.position));
            Check("Memories keep apart", closest >= 3.9f, "closest " + closest.ToString("0.00"));
        }

        //--3b) taking a memory sends a watcher after her
        private IEnumerator Room2TakeMemory()
        {
            EcoLight j = EcoLight.Player;
            j.Fill(); EnemyEcho.ClearAll();
            MemoryPickup target = null;
            foreach (MemoryPickup m in Object.FindObjectsByType<MemoryPickup>(FindObjectsInactive.Exclude)) { target = m; break; }
            if (target == null) { Check("Take memory", false, "no memory left"); yield break; }
            bool chased = false;
            //--if a watcher sees her the memory hides somewhere else (a rule of the room): follow it, up to 3 tries
            for (int attempt = 0; attempt < 3 && target.gameObject.activeInHierarchy; attempt++)
            {
                yield return new WaitForSeconds(attempt == 0 ? 0f : 0.9f);   //--let it finish moving
                GameManager.Teleport(j.gameObject, (Vector2)target.transform.position - (Feet(j) - (Vector2)j.transform.position));
                for (float t = 0f; t < 1.5f && target.gameObject.activeInHierarchy; t += Time.deltaTime)
                {
                    foreach (WatcherEcho w in Object.FindObjectsByType<WatcherEcho>(FindObjectsInactive.Exclude)) if (w.IsChasing) chased = true;
                    yield return null;
                }
            }
            //--a moment more so the watcher reacts to the taken memory
            for (float t = 0f; t < 1f && !chased; t += Time.deltaTime)
            {
                foreach (WatcherEcho w in Object.FindObjectsByType<WatcherEcho>(FindObjectsInactive.Exclude)) if (w.IsChasing) chased = true;
                yield return null;
            }
            Check("Taking a memory", !target.gameObject.activeInHierarchy, "");
            Check("A watcher chases her after taking it", chased, "");
            yield return new WaitForSeconds(0.5f);
        }

        //--4) a watcher catching her blinks her and lets an echo out
        private IEnumerator Room2WatcherHit()
        {
            EcoLight j = EcoLight.Player;
            j.Fill();
            WatcherEcho w = null;
            foreach (WatcherEcho v in Object.FindObjectsByType<WatcherEcho>(FindObjectsInactive.Exclude)) { w = v; break; }
            if (w == null) { Check("Watcher hit", false, "no active watcher"); yield break; }
            int echoesBefore = EnemyEcho.All.Count;
            float sanityBefore = j.NormalizedLight;
            bool blinked = false;
            w.Alert(6f);
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                GameManager.Teleport(j.gameObject, (Vector2)w.transform.position + Vector2.right * 0.3f - (Feet(j) - (Vector2)j.transform.position));
                if (HitFeedback.Blinking) blinked = true;
                if (blinked && EnemyEcho.All.Count > echoesBefore) break;
                yield return null;
            }
            Check("Watcher hit drains", j.NormalizedLight < sanityBefore, sanityBefore.ToString("0.00") + " -> " + j.NormalizedLight.ToString("0.00"));
            Check("Watcher hit blinks red", blinked, "");
            Check("Watcher hit lets an echo out", EnemyEcho.All.Count > echoesBefore, echoesBefore + " -> " + EnemyEcho.All.Count);
            EnemyEcho.ClearAll();
        }

        //--4b) room 3: take the key and run straight to the exit. does she meet echoes and rubble on the way?
        private IEnumerator Room3Escape()
        {
            FailureRoom room = Object.FindAnyObjectByType<FailureRoom>(FindObjectsInactive.Include);
            if (room == null || room.entryPoint == null || room.key == null || room.exit == null) { Check("Room 3 found", false, ""); yield break; }
            EcoLight j = EcoLight.Player;
            EnemyEcho.ClearAll();
            Checkpoint.Save(3, room.entryPoint.position);
            GameManager.Teleport(j.gameObject, room.entryPoint.position);
            yield return Walk(Vector2.right, 0.6f);
            yield return new WaitForSeconds(3f);
            j.Fill();
            //--stand on the key
            GameManager.Teleport(j.gameObject, (Vector2)room.key.position - (Feet(j) - (Vector2)j.transform.position));
            //--the key breaks: walk into each piece of furniture that hides a half
            yield return new WaitForSeconds(1.5f);
            Collider2D[] spots = room.HalfSpots;
            Check("Room 3: key breaks (1 half hidden, 1 stolen by an echo)", spots.Length == 1 && room.Thief != null, spots.Length + " hidden, thief " + (room.Thief != null));
            yield return VisitHalves(j, spots);
            //--the thief: she stands by the torch closest to it; it follows her into the fire and burns
            if (room.Thief != null)
            {
                Transform torch = null;
                float best = float.MaxValue;
                foreach (UnityEngine.Rendering.Universal.Light2D l in room.roomLights)
                {
                    if (l == null || l.transform.parent == null || l.transform.IsChildOf(room.key)) continue;
                    float d = Vector2.Distance(l.transform.parent.position, room.Thief.transform.position);
                    if (d < best) { best = d; torch = l.transform.parent; }
                }
                yield return new WaitForSeconds(2f);   //--its grace after appearing
                if (torch != null)
                {
                    //--just in front of the torch (below it), inside the fire circle
                    Vector2 spot = (Vector2)torch.position + Vector2.down * 1f;
                    GameManager.Teleport(j.gameObject, spot - (Feet(j) - (Vector2)j.transform.position));
                }
                for (float t = 0f; t < 10f && room.Thief != null; t += Time.deltaTime) yield return null;
            }
            //--she stands right there, so she may pick the fallen half up at once: only the burn is checked here
            Check("Room 3: the thief follows her to the fire and burns", room.Thief == null, room.HalfSpots.Length + " half on the floor");
            yield return new WaitForSeconds(1f);   //--the half lands
            yield return VisitHalves(j, room.HalfSpots);
            Check("Room 3: both halves found", room.HalfSpots.Length == 0, room.HalfSpots.Length + " left");
            float keyToExit = Vector2.Distance(room.key.position, room.exit.position);
            float start = Time.time, firstEcho = -1f;
            int rubble = 0; bool blinked = false;
            //--run toward the exit the way a player would (straight line, Eco speed 4)
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                Vector2 to = (Vector2)room.exit.position - Feet(j);
                if (to.magnitude < 1.2f) break;
                TopDownMovement.BotInput = to.normalized;
                if (firstEcho < 0f && EnemyEcho.All.Count > 0) firstEcho = Time.time - start;
                if (HitFeedback.Blinking && !blinked) { blinked = true; rubble++; }
                if (!HitFeedback.Blinking) blinked = false;
                if (GameOverScreen.Visible) break;
                yield return null;
            }
            TopDownMovement.BotInput = null;
            float escape = Time.time - start;
            Line("   key to exit: " + keyToExit.ToString("0.0") + " m, escape took " + escape.ToString("0.0") + " s, first echo at " + (firstEcho < 0 ? "never" : firstEcho.ToString("0.0") + " s") + ", hits taken " + rubble + ", sanity " + j.NormalizedLight.ToString("0.00"));
            Check("Room 3: echoes show up before she escapes", firstEcho >= 0f, "");
            EnemyEcho.ClearAll();
        }

        //--walks into each spot that holds a half (from below, like a player touching it)
        private IEnumerator VisitHalves(EcoLight j, Collider2D[] spots)
        {
            foreach (Collider2D spot in spots)
            {
                if (spot == null) continue;
                Vector2 below = new Vector2(spot.bounds.center.x, spot.bounds.min.y - 0.5f);
                GameManager.Teleport(j.gameObject, below - (Feet(j) - (Vector2)j.transform.position));
                yield return Walk(Vector2.up, 0.5f);
                yield return new WaitForSeconds(0.5f);
            }
        }

        //--5) room 4: the shadow reaches her standing still, she blinks
        private IEnumerator Room4Shadow()
        {
            ChaseRoom room = Object.FindAnyObjectByType<ChaseRoom>(FindObjectsInactive.Include);
            if (room == null || room.entryPoint == null) { Check("Room 4 found", false, ""); yield break; }
            EcoLight j = EcoLight.Player;
            Checkpoint.Save(4, room.entryPoint.position);
            GameManager.Teleport(j.gameObject, room.entryPoint.position);
            j.Fill();
            yield return Walk(Vector2.right, 1f);
            Check("Room 4 entered", RoomSanity.Active != null && RoomSanity.Active.GetComponent<ChaseRoom>() != null, "");   //--the old chapter banner is gone: the card (off during tests) carries it
            float before = j.NormalizedLight;
            bool blinked = false;
            for (float t = 0f; t < 12f && !blinked; t += Time.deltaTime)
            {
                if (HitFeedback.Blinking) blinked = true;
                if (GameOverScreen.Visible) break;
                yield return null;
            }
            float atTouch = j.NormalizedLight;
            yield return new WaitForSeconds(2f);   //--how much 2 seconds inside the shadow cost
            Check("Room 4 shadow hits (blink + sound)", blinked, "sanity " + before.ToString("0.00") + " -> " + atTouch.ToString("0.00") + ", 2 s later " + j.NormalizedLight.ToString("0.00"));
            EnemyEcho.ClearAll();
        }

        //--5b) the end of room 4 can be crossed: no invisible wall where the room used to end (x 39-40)
        private IEnumerator Room4Crossing()
        {
            ChaseRoom room = Object.FindAnyObjectByType<ChaseRoom>(FindObjectsInactive.Include);
            if (room == null || room.goal == null) yield break;
            EcoLight j = EcoLight.Player;
            EnemyEcho.ClearAll();
            DebugTools.GodMode = true;   //--this test only checks the way, not the damage
            j.Fill();
            //--middle lane (below the props that stand near the top wall), past barricade 7 and the old end wall
            Vector2 start = new Vector2(room.goal.position.x - 13f, room.goal.position.y - 2.5f);
            Vector2 target = new Vector2(room.goal.position.x - 6f, room.goal.position.y - 2.5f);
            GameManager.Teleport(j.gameObject, start - (Feet(j) - (Vector2)j.transform.position));
            yield return new WaitForSeconds(0.3f);
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                Vector2 to = target - Feet(j);
                if (to.magnitude < 0.6f) break;
                TopDownMovement.BotInput = to.normalized;
                yield return null;
            }
            TopDownMovement.BotInput = null;
            Check("Room 4: no invisible wall before the goal", Feet(j).x > target.x - 1f, "reached x " + Feet(j).x.ToString("0.0") + " (target " + target.x.ToString("0.0") + ")");
            DebugTools.GodMode = false;
            EnemyEcho.ClearAll();
        }

        //--6) empty sanity = game over, with nothing on top
        private IEnumerator GameOverCheck()
        {
            EcoLight j = EcoLight.Player;
            if (!GameOverScreen.Visible) j.Drain(9999f);
            yield return new WaitForSecondsRealtime(1.5f);
            Check("Game over shows at 0 sanity", GameOverScreen.Visible, "");
            Check("No quote over game over", !QuoteScroll.Visible, "");
        }

        //--7) both end screens use the game font (Cormorant)
        private IEnumerator EndScreenFont()
        {
            TMPro.TMP_Text over = null, end = null;
            foreach (TMPro.TMP_Text t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
                if (t.name == "Title" && t.transform.root.name == "GameOverCanvas") over = t;
            EndScreen.Show("MenuPrincipal");
            yield return new WaitForSecondsRealtime(4f);
            foreach (TMPro.TMP_Text t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
                if (t.name == "Title" && t.transform.root.name == "EndingCanvas") end = t;
            Check("Game over font is Cormorant", over != null && over.font != null && over.font.name.Contains("Cormorant"), over != null && over.font != null ? over.font.name : "-");
            Check("Victory font is Cormorant", end != null && end.font != null && end.font.name.Contains("Cormorant"), end != null && end.font != null ? end.font.name : "-");
        }

        private IEnumerator Walk(Vector2 dir, float seconds)
        {
            TopDownMovement.BotInput = dir;
            yield return new WaitForSeconds(seconds);
            TopDownMovement.BotInput = null;
        }

        private static Vector2 Feet(EcoLight j)
        {
            FootMarker f = j.GetComponent<FootMarker>();
            return f != null ? f.FeetPoint : (Vector2)j.transform.position;
        }

        private void Check(string what, bool ok, string detail)
        {
            if (ok) passed++; else failed++;
            Line((ok ? "OK    " : "FAIL  ") + what + (string.IsNullOrEmpty(detail) ? "" : "  (" + detail + ")"));
        }

        private void Line(string s) { log.AppendLine(s); Debug.Log("Playtest: " + s); Save(); }

        private void Save()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "playtest.txt"), log.ToString());
        }
    }
}
