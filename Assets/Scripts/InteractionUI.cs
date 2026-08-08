using UnityEngine;
using UnityEngine.UI;

namespace JapaneseGarden
{
    /// <summary>
    /// Interfaccia a schermo dell'interazione: il prompt in basso
    /// ("[E] Raccogli Katana") e il pannello informativo con nome e descrizione.
    ///
    /// Se non trova un Canvas gia' pronto se lo costruisce da solo a runtime,
    /// cosi' non serve montare la UI a mano nell'editor. Se preferisci una
    /// grafica curata puoi comunque creare i tuoi elementi e assegnarli nei
    /// campi qui sotto: in quel caso la costruzione automatica non parte.
    /// </summary>
    public class InteractionUI : MonoBehaviour
    {
        [Header("Riferimenti (lascia vuoto per la UI automatica)")]
        [SerializeField] private Text promptLabel;
        [SerializeField] private GameObject infoPanel;
        [SerializeField] private Text infoTitle;
        [SerializeField] private Text infoBody;
        [SerializeField] private Graphic crosshair;

        [Header("Aspetto della UI automatica")]
        [SerializeField] private int promptFontSize = 22;
        [SerializeField] private int titleFontSize = 28;
        [SerializeField] private int bodyFontSize = 18;
        [SerializeField] private Color panelColor = new Color(0f, 0f, 0f, 0.72f);

        private void Awake()
        {
            if (promptLabel == null || infoPanel == null)
            {
                BuildRuntimeUI();
            }

            HidePrompt();
            HideInfo();
        }

        // ---------------------------------------------------------------- API pubblica

        public void ShowPrompt(string text)
        {
            if (promptLabel == null) return;
            promptLabel.text = text;
            promptLabel.enabled = true;
        }

        public void HidePrompt()
        {
            if (promptLabel == null) return;
            promptLabel.enabled = false;
        }

        public void ShowInfo(string title, string body)
        {
            if (infoPanel == null) return;
            // NB: non si puo' usare "infoTitle?.text = title" — in C# l'operatore
            // di accesso condizionale non e' ammesso a sinistra di un assegnamento
            if (infoTitle != null) infoTitle.text = title;
            if (infoBody != null) infoBody.text = body;
            infoPanel.SetActive(true);
        }

        public void HideInfo()
        {
            if (infoPanel == null) return;
            infoPanel.SetActive(false);
        }

        public bool IsInfoVisible => infoPanel != null && infoPanel.activeSelf;

        // ---------------------------------------------------------------- costruzione automatica

        private void BuildRuntimeUI()
        {
            Font font = GetDefaultFont();

            // --- Canvas ---
            GameObject canvasGo = new GameObject("InteractionCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // --- mirino ---
            if (crosshair == null)
            {
                GameObject dot = NewUIObject("Crosshair", canvasGo.transform);
                Image dotImage = dot.AddComponent<Image>();
                dotImage.color = new Color(1f, 1f, 1f, 0.6f);
                dotImage.raycastTarget = false;

                RectTransform dotRect = dot.GetComponent<RectTransform>();
                Center(dotRect);
                dotRect.sizeDelta = new Vector2(6f, 6f);

                crosshair = dotImage;
            }

            // --- prompt in basso ---
            GameObject promptGo = NewUIObject("PromptLabel", canvasGo.transform);
            promptLabel = promptGo.AddComponent<Text>();
            promptLabel.font = font;
            promptLabel.fontSize = promptFontSize;
            promptLabel.alignment = TextAnchor.MiddleCenter;
            promptLabel.color = Color.white;
            promptLabel.raycastTarget = false;
            AddOutline(promptGo);

            RectTransform promptRect = promptGo.GetComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.pivot = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 90f);
            promptRect.sizeDelta = new Vector2(900f, 40f);

            // --- pannello informativo ---
            GameObject panelGo = NewUIObject("InfoPanel", canvasGo.transform);
            Image panelBg = panelGo.AddComponent<Image>();
            panelBg.color = panelColor;
            panelBg.raycastTarget = false;

            RectTransform panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 150f);
            panelRect.sizeDelta = new Vector2(820f, 220f);

            // titolo
            GameObject titleGo = NewUIObject("Title", panelGo.transform);
            infoTitle = titleGo.AddComponent<Text>();
            infoTitle.font = font;
            infoTitle.fontSize = titleFontSize;
            infoTitle.fontStyle = FontStyle.Bold;
            infoTitle.alignment = TextAnchor.UpperLeft;
            infoTitle.color = new Color(1f, 0.92f, 0.78f);
            infoTitle.raycastTarget = false;

            RectTransform titleRect = titleGo.GetComponent<RectTransform>();
            Stretch(titleRect, new Vector4(24f, 0f, 24f, 18f));
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(24f, -60f);
            titleRect.offsetMax = new Vector2(-24f, -18f);

            // corpo
            GameObject bodyGo = NewUIObject("Body", panelGo.transform);
            infoBody = bodyGo.AddComponent<Text>();
            infoBody.font = font;
            infoBody.fontSize = bodyFontSize;
            infoBody.alignment = TextAnchor.UpperLeft;
            infoBody.color = new Color(0.92f, 0.92f, 0.92f);
            infoBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            infoBody.verticalOverflow = VerticalWrapMode.Truncate;
            infoBody.raycastTarget = false;

            RectTransform bodyRect = bodyGo.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(24f, 20f);
            bodyRect.offsetMax = new Vector2(-24f, -66f);

            infoPanel = panelGo;
        }

        private static GameObject NewUIObject(string objectName, Transform parent)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Center(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector4 padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding.x, padding.y);
            rect.offsetMax = new Vector2(-padding.z, -padding.w);
        }

        private static void AddOutline(GameObject go)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        /// <summary>
        /// Recupera il font di sistema incluso in Unity. In Unity 6 si chiama
        /// LegacyRuntime.ttf (nelle versioni piu' vecchie era Arial.ttf):
        /// proviamo entrambi prima di arrenderci.
        /// </summary>
        private static Font GetDefaultFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            if (font == null)
            {
                string[] osFonts = Font.GetOSInstalledFontNames();
                if (osFonts != null && osFonts.Length > 0)
                {
                    font = Font.CreateDynamicFontFromOSFont(osFonts[0], 16);
                }
            }

            return font;
        }
    }
}
