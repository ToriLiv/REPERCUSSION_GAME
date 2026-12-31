using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--shows light, keys, echoes and messages
    public class HUD : MonoBehaviour
    {
        [Header("Light")]
        [FormerlySerializedAs("barraLuz")] public UnityEngine.UI.Image lightBar;
        [FormerlySerializedAs("iconoLuz")] public UnityEngine.UI.Image lightIcon;
        [FormerlySerializedAs("colorLuz")] public Color lightColor = new Color(0.96f, 0.96f, 0.96f);
        [FormerlySerializedAs("colorLuzBaja")] public Color lowLightColor = new Color(0.35f, 0.35f, 0.35f);
        [Range(0f, 1f)] [FormerlySerializedAs("umbralLuzBaja")] public float lowLightThreshold = 0.25f;

        [Header("Keys")]
        [FormerlySerializedAs("iconosLlave")] public UnityEngine.UI.Image[] keyIcons;
        [FormerlySerializedAs("llaveApagada")] public Color keyOff = new Color(1f, 1f, 1f, 0.18f);
        [FormerlySerializedAs("llaveEncendida")] public Color keyOn = Color.white;

        [Header("Echoes")]
        [FormerlySerializedAs("panelEcos")] public GameObject echoesPanel;
        [FormerlySerializedAs("textoEcos")] public TMP_Text echoesText;

        [Header("Messages")]
        [FormerlySerializedAs("grupoMensaje")] public CanvasGroup messageGroup;
        [FormerlySerializedAs("textoMensaje")] public TMP_Text messageText;
        [FormerlySerializedAs("duracionMensaje")] public float messageDuration = 2.5f;

        private float targetLight = 1f;
        private float shownLight = 1f;
        private float messageEnd = -1f;

        private void OnEnable()
        {
            EcoLight.OnLightChanged += RefreshLight;
            GameManager.OnKeysChanged += RefreshKeys;
            GameManager.OnMessage += ShowMessage;
            GameManager.OnLongMessage += ShowMessage;
            if (messageText != null)
            {
                //--long texts shrink to fit the band
                messageText.enableAutoSizing = true;
                messageText.fontSizeMax = messageText.fontSize > 0 ? messageText.fontSize : 40f;
                messageText.fontSizeMin = 20f;
            }
            if (echoesPanel != null) echoesPanel.SetActive(false);   //--the old echo counter is no longer used
        }

        private void OnDisable()
        {
            EcoLight.OnLightChanged -= RefreshLight;
            GameManager.OnKeysChanged -= RefreshKeys;
            GameManager.OnMessage -= ShowMessage;
            GameManager.OnLongMessage -= ShowMessage;
        }

        private void Start()
        {
            //--the game UI a bit bigger (same reference as the screens made in code)
            UnityEngine.UI.CanvasScaler scaler = GetComponentInParent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null) scaler.referenceResolution = GameSettings.UIReference;
            if (messageGroup != null) messageGroup.alpha = 0f;
            SoftenMessageBand();

            GameManager gm = GameManager.Instance;
            RefreshKeys(gm != null ? gm.Keys : 0, gm != null ? gm.keysNeeded : 3);

            EcoLight lamp = FindAnyObjectByType<EcoLight>();
            targetLight = lamp != null ? lamp.NormalizedLight : 1f;
            shownLight = targetLight;
        }

        private void Update()
        {
            //--light bar: drops smooth and blinks when low
            shownLight = Mathf.MoveTowards(shownLight, targetLight, Time.unscaledDeltaTime * 1.5f);
            Color c = lightColor;
            if (targetLight <= lowLightThreshold)
                c = Color.Lerp(lightColor, lowLightColor, Mathf.PingPong(Time.unscaledTime * 3f, 1f));

            if (lightBar != null)
            {
                lightBar.fillAmount = shownLight;
                lightBar.color = c;
            }
            if (lightIcon != null) lightIcon.color = Color.Lerp(new Color(1f, 1f, 1f, 0.35f), Color.white, shownLight * 1.5f);

            //--message: shows up and fades
            if (messageGroup != null)
            {
                //--no messages on top of the game over or ending screens
                bool covered = GameOverScreen.Visible || EndScreen.Visible;
                float goal = !covered && Time.unscaledTime < messageEnd ? 1f : 0f;
                messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, goal, Time.unscaledDeltaTime * 4f);
            }
        }

        //--no hard box or lines, just a soft shade behind the text
        private void SoftenMessageBand()
        {
            if (messageGroup == null) return;
            UnityEngine.UI.Image bg = messageGroup.GetComponent<UnityEngine.UI.Image>();
            if (bg != null) bg.color = new Color(0f, 0f, 0f, 0.35f);
            foreach (Transform child in messageGroup.transform)
                if (messageText == null || child != messageText.transform) child.gameObject.SetActive(false);
            if (messageText != null) messageText.color = new Color(0.93f, 0.9f, 0.84f);
        }

        private void RefreshLight(float value)
        {
            targetLight = Mathf.Clamp01(value);
        }

        private void RefreshKeys(int current, int needed)
        {
            if (keyIcons == null) return;
            for (int i = 0; i < keyIcons.Length; i++)
            {
                if (keyIcons[i] == null) continue;
                keyIcons[i].gameObject.SetActive(i < needed);
                keyIcons[i].color = i < current ? keyOn : keyOff;
            }
        }

        public void ShowMessage(string text)
        {
            ShowMessage(text, messageDuration);
        }

        private RectTransform messageRT;
        private float messageBaseHeight;

        public void ShowMessage(string text, float duration)
        {
            //--band grows down if the text has many lines
            if (messageGroup != null)
            {
                if (messageRT == null)
                {
                    messageRT = messageGroup.GetComponent<RectTransform>();
                    if (messageRT != null) messageBaseHeight = messageRT.sizeDelta.y;
                }
                if (messageRT != null)
                {
                    int lines = string.IsNullOrEmpty(text) ? 1 : text.Split('\n').Length;
                    messageRT.sizeDelta = new Vector2(messageRT.sizeDelta.x, messageBaseHeight + (lines - 1) * 48f);
                }
            }
            if (messageText != null) messageText.text = text;
            messageEnd = Time.unscaledTime + duration;
        }
    }
}
