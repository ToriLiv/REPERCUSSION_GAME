using UnityEngine;

namespace Repercusion
{
    //--remembers which room the player reached this run
    public static class Checkpoint
    {
        public static int Room;   //--0 = from the start
        public static Vector3 Position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart()
        {
            Room = 0; Position = Vector3.zero;
#if UNITY_EDITOR
            //--"Probar desde la Sala 2" menu
            int test = UnityEditor.EditorPrefs.GetInt("Repercusion_ProbarSala", 0);
            if (test > 0) { Room = test; UnityEditor.EditorPrefs.SetInt("Repercusion_ProbarSala", 0); }
#endif
        }

        public static void Save(int room, Vector3 position)
        {
            //--always the room she is in now, so a retry brings her back right there
            Room = room;
            Position = position;
        }

        public static void Forget() { Room = 0; }
    }
}
