using System.Collections;
using UnityEngine;

namespace Repercusion
{
    //--corridors: every so often a soft, far away sound (a whisper, steps, metal, stones)
    //--quiet and natural, never scary: it's a place to breathe
    public class CorridorWhispers : MonoBehaviour
    {
        public float minWait = 7f, maxWait = 14f;
        [Range(0f, 1f)] public float volume = 0.25f;

        private AudioSource source;
        private AudioClip whisper, gate, stones;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            //--only in the game scene (the one with rooms)
            if (Object.FindAnyObjectByType<RoomSanity>() == null) return;
            new GameObject("CorridorWhispers").AddComponent<CorridorWhispers>();
        }

        private void Start()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            //--far away: muffled and with some room
            AudioLowPassFilter low = gameObject.AddComponent<AudioLowPassFilter>();
            low.cutoffFrequency = 1800f;
            AudioReverbFilter reverb = gameObject.AddComponent<AudioReverbFilter>();
            reverb.reverbPreset = AudioReverbPreset.Hallway;
            whisper = Resources.Load<AudioClip>("Sonidos/susurro");
            gate = Resources.Load<AudioClip>("Sonidos/reja");
            stones = Resources.Load<AudioClip>("Sonidos/derrumbe");
            StartCoroutine(Loop());
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(minWait, maxWait));
                if (!InCorridor() || Time.timeScale == 0f) continue;
                source.panStereo = Random.Range(-0.7f, 0.7f);
                source.pitch = Random.Range(0.97f, 1.06f);   //--never pitched down
                switch (Random.Range(0, 4))
                {
                    case 0: Play(whisper, 1f); break;
                    case 1: yield return Steps(); break;
                    case 2: Play(gate, 0.45f); break;
                    default: Play(stones, 0.35f); break;
                }
            }
        }

        private bool InCorridor() => EcoLight.Player != null && RoomSanity.Active == null;

        private void Play(AudioClip clip, float extra)
        {
            if (clip != null) source.PlayOneShot(clip, volume * extra);
        }

        //--a few steps somewhere else in the place
        private IEnumerator Steps()
        {
            Footsteps f = EcoLight.Player != null ? EcoLight.Player.GetComponentInChildren<Footsteps>() : null;
            if (f == null || f.steps == null || f.steps.Length == 0) yield break;
            int count = Random.Range(3, 6);
            for (int i = 0; i < count; i++)
            {
                Play(f.steps[Random.Range(0, f.steps.Length)], 0.6f);
                yield return new WaitForSeconds(Random.Range(0.42f, 0.5f));
            }
        }
    }
}
