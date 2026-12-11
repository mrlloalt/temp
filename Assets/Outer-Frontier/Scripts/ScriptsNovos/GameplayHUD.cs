using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

[DisallowMultipleComponent]
public class GameplayHUD : MonoBehaviour
{
    public const float ReferenceWidth = 2400f;
    public const float ReferenceHeight = 1350f;
    public const float ReferenceMatch = 0.5f;

    [System.Serializable]
    public class SegmentedBar
    {
        public Image[] fills;
        public void SetPercent(float percent)
        {
            if (fills == null || fills.Length == 0) return;
            percent = Mathf.Clamp01(percent);
            int count = fills.Length;
            for (int i = 0; i < count; i++)
            {
                Image fill = fills[i];
                if (fill == null) continue;
                float segment = Mathf.Clamp01(percent * count - i);
                fill.fillAmount = segment;
                fill.enabled = segment > 0.001f;
            }
        }
    }

    [Header("Barras (3 fitas cada)")]
    public SegmentedBar oxygen = new SegmentedBar();
    public SegmentedBar cold = new SegmentedBar();
    public SegmentedBar hunger = new SegmentedBar();
    public SegmentedBar sanity = new SegmentedBar();

    [Header("Retrato do player (dentro do anel)")]
    public Image portrait;
    public Image staminaRing;

    [Header("Hotbar")]
    public Image[] slotFrames;
    public Image[] slotIcons;

    [Header("Nome do Item (Estilo Minecraft)")]
    public TMP_Text activeItemNameText;
    public float nameDisplayDuration = 2f;
    public float nameFadeDuration = 1f;

    [Tooltip("-1 = nenhum slot selecionado (todos brancos).")]
    public int selectedSlot = -1;

    [Range(0f, 1f)] public float unselectedAlpha = 0.55f;

    [Header("Visibilidade")]
    public CanvasGroup canvasGroup;
    public bool hideDuringGameOver = true;
    public string[] hiddenInScenes = { "MainMenu" };

    private PlayerOxygen playerOxygen;
    private PlayerWarmth playerWarmth;
    private PlayerHunger playerHunger;
    private PlayerSanity playerSanity;
    private PlayerMovement playerMovement;

    private float nextLookupTime;
    private bool inHiddenScene;
    private float nameTimer = 0f;

    private bool canShowHUD = false; // <-- NOVA VARIÁVEL DE CONTROLE

    void Awake()
    {
        ForceCanvasScale();

        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

        oxygen.SetPercent(1f);
        cold.SetPercent(1f);
        hunger.SetPercent(1f);
        sanity.SetPercent(1f);

        RefreshSlots();
        UpdateSceneVisibility(SceneManager.GetActiveScene());

        if (activeItemNameText != null)
        {
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
        }
    }

    void Start()
    {
        // Começa invisível e espera o fade
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        StartCoroutine(WaitForFade());
    }

    IEnumerator WaitForFade()
    {
        yield return null; // Espera 1 frame para o FadeManager inicializar
        if (FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
        {
            // Enquanto a tela estiver escura (alpha do fade > 0.9)
            while (FadeManager.Instance.fadeImage.color.a > 0.9f)
            {
                yield return null;
            }
        }
        else
        {
            // Fallback se não tiver FadeManager
            yield return new WaitForSeconds(1.5f);
        }

        // O fade começou a clarear, pode liberar o HUD
        canShowHUD = true;
    }

    void ForceCanvasScale()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) return;
        Vector2 target = new Vector2(ReferenceWidth, ReferenceHeight);
        bool changed = scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                       scaler.referenceResolution != target ||
                       scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight ||
                       !Mathf.Approximately(scaler.matchWidthOrHeight, ReferenceMatch);
        if (!changed) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = target;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = ReferenceMatch;
    }

    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ForceCanvasScale();
        UpdateSceneVisibility(scene);

        playerOxygen = null;
        playerWarmth = null;
        playerHunger = null;
        playerSanity = null;
        playerMovement = null;
        nextLookupTime = 0f;

        if (activeItemNameText != null)
        {
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
        }
    }

    void OnValidate() { RefreshSlots(); }

    void Update()
    {
        // O HUD SÓ FICA VISÍVEL SE O FADE PERMITIR
        bool visible = canShowHUD &&
                       !inHiddenScene &&
                       !(hideDuringGameOver && GameOverManager.IsGameOver) &&
                       !InventoryUI.IsOpen &&
                       !CraftingNpc.IsMenuOpen &&
                       !PauseManager.IsPaused &&
                       !StorageChest.IsChestOpen;


        if (canvasGroup != null) canvasGroup.alpha = visible ? 1f : 0f;

        UpdateItemNameFade();

        if (!visible) return;

        FindPlayerStats();

        if (playerOxygen != null) oxygen.SetPercent(Percent(playerOxygen.currentOxygen, playerOxygen.maxOxygen));
        if (playerWarmth != null) cold.SetPercent(Percent(playerWarmth.currentWarmth, playerWarmth.maxWarmth));
        if (playerHunger != null) hunger.SetPercent(Percent(playerHunger.currentHunger, playerHunger.maxHunger));
        if (playerSanity != null) sanity.SetPercent(Percent(playerSanity.currentSanity, playerSanity.maxSanity));

        if (playerMovement != null && staminaRing != null)
            staminaRing.fillAmount = playerMovement.currentStamina / playerMovement.maxStamina;
    }

    void UpdateItemNameFade()
    {
        if (activeItemNameText == null) return;
        if (nameTimer > 0f)
        {
            nameTimer -= Time.unscaledDeltaTime;
            if (nameTimer < nameFadeDuration)
            {
                Color c = activeItemNameText.color;
                c.a = nameTimer / nameFadeDuration;
                activeItemNameText.color = c;
            }
        }
    }

    public void ShowItemName(string itemName)
    {
        if (activeItemNameText == null) return;
        if (string.IsNullOrEmpty(itemName))
        {
            nameTimer = 0f;
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
            activeItemNameText.text = "";
            return;
        }
        activeItemNameText.text = itemName;
        nameTimer = nameDisplayDuration;
        Color col = activeItemNameText.color;
        col.a = 1f;
        activeItemNameText.color = col;
    }

    void FindPlayerStats()
    {
        if (playerOxygen != null && playerWarmth != null && playerHunger != null && playerSanity != null && playerMovement != null) return;
        if (Time.unscaledTime < nextLookupTime) return;
        nextLookupTime = Time.unscaledTime + 0.5f;

        if (playerOxygen == null) playerOxygen = FindFirstObjectByType<PlayerOxygen>();
        if (playerWarmth == null) playerWarmth = FindFirstObjectByType<PlayerWarmth>();
        if (playerHunger == null) playerHunger = FindFirstObjectByType<PlayerHunger>();
        if (playerSanity == null) playerSanity = FindFirstObjectByType<PlayerSanity>();
        if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovement>();
    }

    static float Percent(float current, float max) => max <= 0f ? 1f : Mathf.Clamp01(current / max);

    void UpdateSceneVisibility(Scene scene)
    {
        inHiddenScene = false;
        if (hiddenInScenes == null) return;
        for (int i = 0; i < hiddenInScenes.Length; i++)
            if (scene.name == hiddenInScenes[i]) { inHiddenScene = true; return; }
    }

    public void SelectSlot(int index) { selectedSlot = index; RefreshSlots(); }

    public void SetSlotIcon(int index, Sprite sprite)
    {
        if (slotIcons == null || index < 0 || index >= slotIcons.Length) return;
        Image icon = slotIcons[index];
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    public void SetPortrait(Sprite sprite)
    {
        if (portrait == null) return;
        portrait.sprite = sprite;
        portrait.enabled = sprite != null;
    }

    void RefreshSlots()
    {
        if (slotFrames == null) return;
        for (int i = 0; i < slotFrames.Length; i++)
        {
            if (slotFrames[i] == null) continue;
            bool dim = selectedSlot >= 0 && i != selectedSlot;
            Color color = slotFrames[i].color;
            color.a = dim ? unselectedAlpha : 1f;
            slotFrames[i].color = color;
        }
    }
}