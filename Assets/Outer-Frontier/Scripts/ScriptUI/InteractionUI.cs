using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    public static InteractionUI Instance;

    [Header("Referências da UI")]
    public GameObject promptObject;
    public TMP_Text promptText;
    public TMP_Text actionText;
    public UnityEngine.UI.Image cooldownFill;

    [Header("Configurações")]
    public Vector3 offset = new Vector3(0f, 2f, 0f);

    [Header("Flutuação (Bobbing)")]
    public float bobSpeed = 3f;
    public float bobAmount = 10f;

    private List<IInteractable> nearbyInteractables = new List<IInteractable>();
    private IInteractable currentInteractable;
    private Transform currentTarget;

    private UnityEngine.UI.Image mainRingImage;
    private CanvasGroup promptCanvasGroup;
    private bool isForcedHidden = false; 
    private Coroutine fadeCoroutine; 

    private Camera mainCamera;
    private RectTransform parentCanvasRect;
    private Transform playerTransform;
    private Canvas parentCanvas;           
    private Camera canvasCamera;

    void Awake()
    {
        Instance = this;
        mainCamera = Camera.main;

        if (promptObject != null)
        {
            parentCanvas = promptObject.GetComponentInParent<Canvas>();   // NOVO
            if (parentCanvas != null)
            {
                parentCanvasRect = parentCanvas.GetComponent<RectTransform>();
                canvasCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : parentCanvas.worldCamera;   // NOVO
            }

            mainRingImage = promptObject.GetComponent<UnityEngine.UI.Image>();
            promptCanvasGroup = promptObject.GetComponent<CanvasGroup>();
            if (promptCanvasGroup == null)
                promptCanvasGroup = promptObject.AddComponent<CanvasGroup>();
        }

        if (promptText == null && promptObject != null)
            promptText = promptObject.GetComponentInChildren<TMP_Text>(true);
    }

    void Start()
    {
        HidePrompt();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
    }

    void Update()
    {
        // Se estiver forçado a esconder (ex: minigame do boss), ignora todo o resto
        if (isForcedHidden) return;

        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen)
        {
            HidePrompt();
            return;
        }

        UpdateClosestTarget();

        if (currentTarget != null && currentInteractable != null)
        {
            if (KeyBindings.GetDown(GameAction.Interact))
            {
                currentInteractable.Interact();
            }
        }
    }

    void UpdateClosestTarget()
    {
        if (nearbyInteractables.Count == 0)
        {
            HidePrompt();
            return;
        }

        if (playerTransform == null) return;

        IInteractable closest = null;
        float closestDistance = Mathf.Infinity;

        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            if (nearbyInteractables[i] as MonoBehaviour == null)
                nearbyInteractables.RemoveAt(i);
        }

        foreach (var interactable in nearbyInteractables)
        {
            MonoBehaviour mb = interactable as MonoBehaviour;
            if (mb == null || !mb.gameObject.activeInHierarchy) continue;

            float dist = Vector3.Distance(playerTransform.position, mb.transform.position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                closest = interactable;
            }
        }

        if (closest != null)
        {
            if (currentInteractable != closest)
            {
                currentInteractable = closest;
                currentTarget = closest.GetInteractionTransform();

                if (promptText != null)
                    promptText.text = KeyBindings.Get(GameAction.Interact).DisplayName();
            }

            if (actionText != null)
            {
                string newActionName = currentInteractable.GetInteractionName();
                if (actionText.text != newActionName)
                    actionText.text = newActionName;
            }

            if (cooldownFill != null)
            {
                float progress = currentInteractable.GetCooldownProgress();
                cooldownFill.enabled = progress < 1f;
                cooldownFill.fillAmount = progress;

                if (mainRingImage != null)
                    mainRingImage.enabled = progress >= 1f;
            }
        }
        else
        {
            HidePrompt();
        }
    }

    void LateUpdate()
    {
        if (isForcedHidden) return;

        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen) return;

        if (currentTarget != null && promptObject != null && mainCamera != null && parentCanvasRect != null)
        {
            Vector3 worldPos = currentTarget.position + offset;
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                if (!promptObject.activeSelf) promptObject.SetActive(true);

                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentCanvasRect, screenPos, canvasCamera, out localPoint
                );

                float bobY = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
                promptObject.GetComponent<RectTransform>().localPosition = localPoint + new Vector2(0f, bobY);
            }
            else
            {
                if (promptObject.activeSelf) promptObject.SetActive(false);
            }
        }
    }

    // NOVO: Chamado pelo BossEncounterManager quando o minigame vai começar
    public void ForceHidePrompt(float fadeDuration)
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        isForcedHidden = true;
        fadeCoroutine = StartCoroutine(FadeOutPromptRoutine(fadeDuration));
    }

    // NOVO: Chamado quando o Boss vai embora
    public void ResetForceHide()
    {
        isForcedHidden = false;
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        if (promptCanvasGroup != null) promptCanvasGroup.alpha = 1f;
    }

    IEnumerator FadeOutPromptRoutine(float duration)
    {
        if (promptObject == null || promptCanvasGroup == null) yield break;

        float startAlpha = promptCanvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            promptCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t / duration);
            yield return null;
        }

        promptCanvasGroup.alpha = 0f;
        promptObject.SetActive(false);

        currentTarget = null;
        currentInteractable = null;
    }

    public void AddNearby(IInteractable target)
    {
        if (!nearbyInteractables.Contains(target))
            nearbyInteractables.Add(target);
    }

    public void RemoveNearby(IInteractable target)
    {
        if (nearbyInteractables.Contains(target))
            nearbyInteractables.Remove(target);
    }

    public bool IsRegistered(IInteractable target)
    {
        return nearbyInteractables.Contains(target);
    }

    public void HidePrompt()
    {
        if (isForcedHidden) return; // Se estiver forçado, não deixa sobrescrever o fade

        currentTarget = null;
        currentInteractable = null;
        if (promptObject != null) promptObject.SetActive(false);
        if (actionText != null) actionText.text = "";
        if (cooldownFill != null) cooldownFill.enabled = false;

        if (mainRingImage != null) mainRingImage.enabled = true;
    }
}