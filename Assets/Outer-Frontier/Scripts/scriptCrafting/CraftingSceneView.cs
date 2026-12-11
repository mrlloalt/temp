using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Page 11 composition; the existing recipe and dialogue controls remain live.</summary>
public sealed class CraftingSceneView : MonoBehaviour
{
    [SerializeField] private GameObject interfacePrefab;
    [SerializeField] private Texture2D adultPortrait;
    [SerializeField] private Sprite optionBrush;
    [SerializeField] private Sprite dialogueBrush;
    private RectTransform page;
    private RectTransform canvasRect;
    private RectTransform conversationStrip;
    private Vector2 lastCanvasSize = Vector2.zero;
    private float lastPageScale = -1f;
    private static readonly Vector2 DesignSize = new Vector2(1920f, 1080f);

    public GameObject CreateInterface()
    {
        if (interfacePrefab == null) interfacePrefab = Resources.Load<GameObject>("UI/CraftingNpcUI");
        if (adultPortrait == null) adultPortrait = Resources.Load<Texture2D>("UI/Crafting/AdultPortrait");
        if (optionBrush == null) optionBrush = Resources.Load<Sprite>("UI/Crafting/OptionBrush");
        if (dialogueBrush == null) dialogueBrush = Resources.Load<Sprite>("UI/Crafting/DialogueBrush");
        if (interfacePrefab == null) return null;

        GameObject root = Instantiate(interfacePrefab);
        root.name = "CraftingNpcCanvas";
        SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        root.SetActive(false);
        CraftingNpcUIReferences ui = root.GetComponent<CraftingNpcUIReferences>();
        if (ui == null) { Destroy(root); return null; }
        canvasRect = root.GetComponent<RectTransform>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        // Disable the previous decorative containers, retaining their referenced controls below.
        for (int i = 0; i < root.transform.childCount; i++) root.transform.GetChild(i).gameObject.SetActive(false);
        Image backdrop = Image("SceneBackground", root.transform, null, Color.white);
        Stretch(backdrop.rectTransform);
        backdrop.raycastTarget = true;
        page = Rect("Page11", root.transform);
        page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
        page.sizeDelta = DesignSize;

        RectTransform portraitRect = Rect("AdultPortrait", page);
        // Crop white export margins in the source asset so the character occupies the left third.
        Position(portraitRect, 12f, -24f, 1010f, 2466f);
        RawImage portrait = portraitRect.gameObject.AddComponent<RawImage>();
        portrait.texture = adultPortrait;
        portrait.uvRect = new Rect(0f, 0f, 1f, 1f);
        portrait.raycastTarget = false;

        ReparentPanel(ui.homePanel, page);
        Stretch(ui.homePanel.GetComponent<RectTransform>());
        Button[] choices = { ui.shareFoodButton, ui.craftButton, ui.questionsButton, ui.talkButton, ui.exitButton };
        string[] labels = { "Dividir a comida", "Craft", "Informações", "Conversar", "Até logo!" };
        for (int i = 0; i < choices.Length; i++)
        {
            Button button = choices[i];
            button.transform.SetParent(ui.homePanel.transform, false);
            button.gameObject.SetActive(true);
            Position(button.GetComponent<RectTransform>(), 920f, 38f + i * 142f, 960f, 108f);
            StyleButton(button, labels[i]);
        }

        ReparentPanel(ui.recipesPanel, page);
        Position(ui.recipesPanel.GetComponent<RectTransform>(), 920f, 38f, 960f, 610f);
        ReparentPanel(ui.recipeDetailsPanel, page);
        Position(ui.recipeDetailsPanel.GetComponent<RectTransform>(), 920f, 38f, 960f, 610f);
        foreach (GameObject panel in new[] { ui.recipesPanel, ui.recipeDetailsPanel })
        {
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage == null) panelImage = panel.AddComponent<Image>();
            panelImage.enabled = true;
            panelImage.sprite = dialogueBrush;
            panelImage.color = Color.white;
        }
        ui.messageText.transform.SetParent(page, false);
        ui.messageText.gameObject.SetActive(true);
        Position(ui.messageText.rectTransform, 950f, 15f, 900f, 50f);
        ui.messageText.color = Color.black;
        ui.messageText.fontSize = 30f;
        ui.messageText.enableAutoSizing = true;
        ui.messageText.fontSizeMin = 20f;
        ui.messageText.fontSizeMax = 30f;

        // Bind the live text through CraftingNpcUIReferences, independently of the layout hierarchy.
        RectTransform strip = Rect("ConversationStrip", root.transform);
        strip.SetParent(page, false);
        conversationStrip = strip;
        // The dialogue sits below the option rows and uses the brush's natural aspect ratio.
        Position(strip, 60f, 720f, 1280f, 340f);
        Image brush = strip.gameObject.AddComponent<Image>();
        brush.sprite = dialogueBrush;
        brush.color = Color.white;
        brush.raycastTarget = false;
        TMP_FontAsset font = choices[0].GetComponentInChildren<TextMeshProUGUI>(true).font;
        TextMeshProUGUI speaker = Text("Speaker", strip, "Adulto", font, 68f,
            new Vector2(145f, 48f), new Vector2(430f, 80f));
        speaker.alignment = TextAlignmentOptions.Left;
        RectTransform bubble = Rect("SpeechIcon", strip);
        Position(bubble, 55f, 35f, 65f, 65f);
        bubble.gameObject.AddComponent<CraftingSpeechBubble>().raycastTarget = false;
        TextMeshProUGUI dialogue = Text("DialogueText", strip, "Precisando de algo garoto?", TMP_Settings.defaultFontAsset, 60f,
            new Vector2(145f, 132f), new Vector2(1080f, 175f));
        dialogue.alignment = TextAlignmentOptions.Center;
        dialogue.textWrappingMode = TextWrappingModes.Normal;
        dialogue.overflowMode = TextOverflowModes.Overflow;
        dialogue.fontSizeMin = 24f;
        dialogue.fontSizeMax = 60f;
        ui.conversationText = dialogue;
        ui.homePanel.SetActive(true);
        ui.recipesPanel.SetActive(false);
        ui.recipeDetailsPanel.SetActive(false);
        strip.SetAsLastSibling();
        FitPage();
        return root;
    }

    private void LateUpdate() => FitPage();

    public void StyleGeneratedOptions(Transform content)
    {
        if (content == null) return;
        foreach (Button button in content.GetComponentsInChildren<Button>(true))
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(880f, 74f);
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = optionBrush;
                image.color = Color.white;
                image.type = UnityEngine.UI.Image.Type.Simple;
            }
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) continue;
            label.fontSize = 35f;
            label.fontSizeMin = 25f;
            label.fontSizeMax = 35f;
            label.enableAutoSizing = true;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform);
        }
    }

    private void FitPage()
    {
        if (page == null || canvasRect == null) return;
        Vector2 canvasSize = canvasRect.rect.size;
        if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;
        float scale = Mathf.Min(canvasSize.x / DesignSize.x, canvasSize.y / DesignSize.y);
        if (Mathf.Abs(scale - lastPageScale) < 0.0001f && canvasSize == lastCanvasSize) return;
        lastCanvasSize = canvasSize;
        lastPageScale = scale;
        page.localScale = new Vector3(scale, scale, 1f);
    }

    private void StyleButton(Button button, string label)
    {
        Image image = button.GetComponent<Image>();
        image.sprite = optionBrush;
        image.color = Color.white;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = false;
        foreach (Outline outline in button.GetComponents<Outline>()) outline.enabled = false;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.72f, 0.83f, 0.88f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.5f, 0.68f, 0.76f);
        button.colors = colors;
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        text.text = label;
        Stretch(text.rectTransform);
        text.color = Color.white;
        text.fontStyle = FontStyles.Normal;
        text.fontSize = 42f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 28f;
        text.fontSizeMax = 42f;
        text.alignment = TextAlignmentOptions.Center;
    }

    private static void ReparentPanel(GameObject panel, Transform parent)
    {
        panel.transform.SetParent(parent, false);
        Image background = panel.GetComponent<Image>();
        if (background != null) background.enabled = false;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Image Image(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Text(string name, Transform parent, string value, TMP_FontAsset font,
        float size, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = Rect(name, parent);
        Position(rect, position.x, position.y, dimensions.x, dimensions.y);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = 26f;
        text.fontSizeMax = size;
        return text;
    }

    private static void Position(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}

internal sealed class CraftingSpeechBubble : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        UnityEngine.Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center + new Vector2(0f, rect.height * 0.08f);
        Ellipse(vh, center, new Vector2(rect.width * 0.42f, rect.height * 0.34f), Color.white);
        int start = vh.currentVertCount;
        vh.AddVert(center + new Vector2(0f, -rect.height * 0.2f), Color.white, Vector2.zero);
        vh.AddVert(center + new Vector2(rect.width * 0.34f, -rect.height * 0.43f), Color.white, Vector2.zero);
        vh.AddVert(center + new Vector2(rect.width * 0.21f, -rect.height * 0.1f), Color.white, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        for (int i = -1; i <= 1; i++)
            Ellipse(vh, center + new Vector2(i * rect.width * 0.16f, 0f),
                Vector2.one * rect.width * 0.045f, Color.black);
    }

    private static void Ellipse(VertexHelper vh, Vector2 center, Vector2 radius, Color color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i <= 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32f;
            vh.AddVert(center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y), color, Vector2.zero);
            if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
