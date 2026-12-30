using UnityEngine;
using UnityEngine.InputSystem;

namespace Repercusion
{
    //--debug tools
    public class DebugTools : MonoBehaviour
    {
        public static bool GodMode;
        public static bool DoorsOpen;
        private static DebugTools instance;
        private bool visible;
        private string prompt = ""; private float warningEnd;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            GameObject go = new GameObject("DebugTools");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DebugTools>();
        }
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { GodMode = false; DoorsOpen = false; instance = null; }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame) visible = !visible;
                if (kb.f2Key.wasPressedThisFrame) ToggleGodMode();
                if (kb.f3Key.wasPressedThisFrame) CreateEcho();
                if (kb.f4Key.wasPressedThisFrame) ClearEchoes();
                if (kb.f5Key.wasPressedThisFrame) ToggleDoors();
                if (kb.f6Key.wasPressedThisFrame) GoToRoom(1);
                if (kb.f7Key.wasPressedThisFrame) GoToRoom(2);
                if (kb.f8Key.wasPressedThisFrame) GoToRoom(3);
                if (kb.f9Key.wasPressedThisFrame) GoToRoom(4);
                if (kb.f10Key.wasPressedThisFrame) ForceLose();
                if (kb.f11Key.wasPressedThisFrame) ForceWin();
                if (kb.kKey.wasPressedThisFrame && visible) TakeKey();
            }
            if (GodMode && EcoLight.Player != null && EcoLight.Player.NormalizedLight < 0.99f) EcoLight.Player.Fill();
        }

        private void Notify(string t) { prompt = t; warningEnd = Time.unscaledTime + 2f; Debug.Log("Debug: " + t); }

        private void OnGUI()
        {
            float esc = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1f));
            float height = Screen.height / esc;

            string state = (GodMode ? "MODO DIOS  " : "") + (DoorsOpen ? "PUERTAS ABIERTAS" : "");
            if (state.Length > 0) GUI.Label(new Rect(10, height - 26, 400, 24), "<color=yellow><b>" + state + "</b></color>");
            if (Time.unscaledTime < warningEnd) GUI.Label(new Rect(10, height - 48, 400, 24), "<color=white>" + prompt + "</color>");
            if (!visible) { GUI.Label(new Rect(Screen.width / esc - 90, height - 24, 90, 20), "<color=#ffffff40>F1: debug</color>"); return; }

            GUILayout.BeginArea(new Rect(10, 10, 240, 395), GUI.skin.box);
            GUILayout.Label("<b>DEBUG</b>  (F1 cierra)");
            GUILayout.Label("Ir a la sala (F6-F9):");
            GUILayout.BeginHorizontal();
            for (int i = 1; i <= 4; i++) if (GUILayout.Button(i.ToString(), GUILayout.Height(28))) GoToRoom(i);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Modo dios: " + (GodMode ? "SÍ" : "NO") + "  (F2)", GUILayout.Height(28))) ToggleGodMode();
            if (GUILayout.Button("Crear eco  (F3)", GUILayout.Height(28))) CreateEcho();
            if (GUILayout.Button("Borrar ecos  (F4)", GUILayout.Height(28))) ClearEchoes();
            if (GUILayout.Button("Puertas abiertas: " + (DoorsOpen ? "SÍ" : "NO") + "  (F5)", GUILayout.Height(28))) ToggleDoors();
            if (GUILayout.Button("Perder ahora  (F10)", GUILayout.Height(28))) ForceLose();
            if (GUILayout.Button("Ganar ahora  (F11)", GUILayout.Height(28))) ForceWin();
            if (GUILayout.Button("Tomar llave Sala 3  (K)", GUILayout.Height(28))) TakeKey();
            GUILayout.EndArea();
        }

        //--game over in the current room, to check the screen and the retry
        private void ForceLose()
        {
            RoomSanity room = RoomSanity.Active != null ? RoomSanity.Active : RoomSanity.Last;
            if (room == null) room = FindAnyObjectByType<RoomSanity>(FindObjectsInactive.Include);
            if (room == null) { Notify("No hay sala para perder"); return; }
            GodMode = false;
            visible = false;
            EcoLight.Cause = "";
            room.LoseSanity();
            Notify("Derrota forzada");
        }

        private void TakeKey()
        {
            FailureRoom r = FindAnyObjectByType<FailureRoom>();
            if (r == null) { Notify("Ve primero a la Sala 3 (F8)"); return; }
            r.DebugTakeKey();
            Notify("Llave tomada");
        }

        //--jumps to the end screen, to check stats and credits
        private void ForceWin()
        {
            ChaseRoom chase = FindAnyObjectByType<ChaseRoom>(FindObjectsInactive.Include);
            EnemyEcho.ClearAll();
            visible = false;
            EndScreen.Show(chase != null ? chase.sceneOnFinish : "MenuPrincipal");
            Notify("Victoria forzada");
        }

        private void ToggleGodMode()
        {
            GodMode = !GodMode;
            if (GodMode && EcoLight.Player != null) EcoLight.Player.Fill();
            Notify("Modo dios " + (GodMode ? "activado" : "desactivado"));
        }

        private void ToggleDoors()
        {
            DoorsOpen = !DoorsOpen;
            if (DoorsOpen)
                foreach (Door p in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                { p.manual = true; p.SetOpen(true); }
            Notify(DoorsOpen ? "Todas las puertas abiertas" : "Las puertas vuelven a cerrarse normal");
        }

        private void GoToRoom(int n)
        {
            EcoLight j = EcoLight.Player;
            if (j == null) { Notify("No encontré a Eco"); return; }
            Vector3? target = null;
            switch (n)
            {
                case 1:
                    GameObject ps = GameObject.Find("PlayerStart");
                    if (ps != null) target = ps.transform.position;
                    else { TorchOrderRoom s1 = FindAnyObjectByType<TorchOrderRoom>(); if (s1 != null) target = s1.transform.position; }
                    break;
                case 2: { InsecurityRoom s = FindAnyObjectByType<InsecurityRoom>(FindObjectsInactive.Include); if (s != null && s.entryPoint != null) target = s.entryPoint.position; break; }
                case 3: { FailureRoom s = FindAnyObjectByType<FailureRoom>(FindObjectsInactive.Include); if (s != null && s.entryPoint != null) target = s.entryPoint.position; break; }
                case 4: { ChaseRoom s = FindAnyObjectByType<ChaseRoom>(FindObjectsInactive.Include); if (s != null && s.entryPoint != null) target = s.entryPoint.position; break; }
            }
            if (target == null) { Notify("No encontré la Sala " + n); return; }
            ClearEchoes(false);
            if (n > 1) Checkpoint.Save(n, target.Value);
            GameManager.Teleport(j.gameObject, target.Value);
            Camera cam = Camera.main;
            if (cam != null) cam.transform.position = new Vector3(target.Value.x, target.Value.y, cam.transform.position.z);
            j.Fill();
            Notify("Sala " + n);
        }

        private void CreateEcho()
        {
            EcoLight j = EcoLight.Player;
            if (j == null) { Notify("No encontré a Eco"); return; }
            RoomSanity c = RoomSanity.Active != null ? RoomSanity.Active : FindAnyObjectByType<RoomSanity>();
            //--puts it 3.5 m away in a free direction
            Vector2 since = j.transform.position, pos = since + Vector2.right * 3.5f;
            for (int i = 0; i < 8; i++)
            {
                Vector2 dir = Quaternion.Euler(0, 0, i * 45f + Random.Range(0f, 45f)) * Vector2.right;
                RaycastHit2D h = Physics2D.Raycast(since, dir, 3.5f, ~0);
                if (h.collider == null || h.collider.isTrigger || h.collider.transform.IsChildOf(j.transform)) { pos = since + dir * 3.5f; break; }
            }
            Transform parent = c != null ? c.transform : null;
            EnemyEcho e = c != null ? EnemyEcho.Create(j, pos, parent, c.echoFront, c.echoBack, c.echoRight, c.echoLeft) : EnemyEcho.Create(j, pos, null);
            Notify(e != null ? "Eco creado" : "No se pudo crear el eco");
        }

        private void ClearEchoes() { ClearEchoes(true); }
        private void ClearEchoes(bool warn)
        {
            EnemyEcho.ClearAll();
            foreach (EnemyEcho e in FindObjectsByType<EnemyEcho>(FindObjectsSortMode.None)) Destroy(e.gameObject);
            foreach (WatcherEcho v in FindObjectsByType<WatcherEcho>(FindObjectsSortMode.None)) Destroy(v.gameObject);
            if (warn) Notify("Ecos borrados");
        }
    }
}
