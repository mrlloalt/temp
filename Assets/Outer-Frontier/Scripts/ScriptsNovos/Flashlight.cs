using UnityEngine;

public class Flashlight : MonoBehaviour
{
    [Header("Bateria")]
    public float maxBattery = 100f;
    public float currentBattery;

    [Header("Status")]
    [Tooltip("Se true, gasta menos bateria (6.67/min em vez de 10/min)")]
    public bool hasUpgrade = false;

    [Header("Taxas (Por Minuto)")]
    public float drainRateNormal = 10f;
    public float drainRateUpgraded = 6.67f;

    [Header("Perda de Força (Visual)")]
    [Range(0f, 1f)] public float lowBatteryThreshold = 0.20f;
    public bool dimWhenLow = true;
    [Range(0f, 1f)] public float minFlickerIntensity = 0.15f;
    public float flickerSpeed = 8f;

    [Header("Luz")]
    public Light spotLight;

    [Header("Fallback (só se spotLight vazio)")]
    public float lightRange = 25f;
    public float spotAngle = 55f;
    public float intensity = 3f;
    public Color lightColor = new Color(1f, 0.96f, 0.83f);

    public bool IsOn { get; private set; }
    public float BatteryPercent => maxBattery > 0f ? Mathf.Clamp01(currentBattery / maxBattery) : 0f;

    PlayerInventory inventory;
    float baseIntensity;
    float flickerTimer;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        currentBattery = maxBattery;

        if (spotLight == null) CreateDefaultLight();

        baseIntensity = spotLight.intensity;
        spotLight.enabled = false;
        IsOn = false;
    }

    void CreateDefaultLight()
    {
        GameObject holder = new GameObject("FlashlightLight");
        holder.transform.SetParent(transform, false);

        GameObject lightGO = new GameObject("Light");
        lightGO.transform.SetParent(holder.transform, false);

        spotLight = lightGO.AddComponent<Light>();
        spotLight.type = LightType.Spot;
        spotLight.range = lightRange;
        spotLight.spotAngle = spotAngle;
        spotLight.intensity = intensity;
        spotLight.color = lightColor;
        spotLight.shadows = LightShadows.Soft;
    }

    void Update()
    {
        if (GameOverManager.IsGameOver || PauseManager.IsPaused) return;

        if (KeyBindings.GetDown(GameAction.Flashlight)) Toggle();

        if (!IsOn) return;

        // Drena a bateria baseada no upgrade
        float currentDrain = hasUpgrade ? drainRateUpgraded : drainRateNormal;
        currentBattery -= (currentDrain / 60f) * Time.deltaTime;

        if (currentBattery <= 0f)
        {
            currentBattery = 0f;
            ForceOff();
            return;
        }

        UpdateIntensity();
    }

    void UpdateIntensity()
    {
        float percent = BatteryPercent;

        if (percent > lowBatteryThreshold)
        {
            spotLight.intensity = baseIntensity;
            return;
        }

        float intensityScale = dimWhenLow ? Mathf.InverseLerp(0f, lowBatteryThreshold, percent) : 1f;
        flickerTimer += Time.deltaTime * flickerSpeed;
        float flicker = 0.5f + 0.5f * Mathf.Sin(flickerTimer);
        float flickerMultiplier = Mathf.Lerp(minFlickerIntensity, 1f, flicker);

        spotLight.intensity = baseIntensity * intensityScale * flickerMultiplier;
    }

    public void Toggle()
    {
        if (IsOn) ForceOff();
        else
        {
            if (currentBattery <= 0f) return; // Sem bateria
            IsOn = true;
            spotLight.enabled = true;
            spotLight.intensity = baseIntensity;
        }
    }

    void ForceOff()
    {
        IsOn = false;
        if (spotLight != null) spotLight.enabled = false;
    }

    // Usa a "Substância Luminosa" (recupera 100 pontos por padrão)
    public void Recharge(float amount)
    {
        currentBattery = Mathf.Clamp(currentBattery + amount, 0f, maxBattery);
    }
}