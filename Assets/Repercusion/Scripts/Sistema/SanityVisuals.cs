using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--the world looks worse as sanity drops: dark edges and colors fading out
    public class SanityVisuals : MonoBehaviour
    {
        [FormerlySerializedAs("empiezaEn")] public float startsAt = 0.6f;
        private Vignette vignette;
        private ColorAdjustments color;
        private float current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene s, LoadSceneMode m)
        {
            if (Object.FindAnyObjectByType<EcoLight>() == null) return;
            new GameObject("SanityVisual").AddComponent<SanityVisuals>();
        }

        private void Start()
        {
            Volume v = gameObject.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 50;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vignette = profile.Add<Vignette>(true);
            vignette.color.Override(Color.black);
            vignette.smoothness.Override(0.6f);
            vignette.intensity.Override(0f);
            color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(0f);
            v.profile = profile;
            if (Camera.main != null)
            {
                UniversalAdditionalCameraData d = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (d != null) d.renderPostProcessing = true;
            }
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            float c = j != null ? j.NormalizedLight : 1f;
            float goal = Mathf.Clamp01(1f - c / Mathf.Max(0.01f, startsAt));   //--0 = fine, 1 = almost gone
            current = Mathf.MoveTowards(current, goal, Time.unscaledDeltaTime * 0.8f);
            //--a slow pulse when it's really low
            float pulse = current > 0.7f ? 0.05f * Mathf.Sin(Time.time * 5f) : 0f;
            vignette.intensity.Override(Mathf.Lerp(0f, 0.5f, current) + pulse);
            color.saturation.Override(Mathf.Lerp(0f, -70f, current));
        }
    }
}
