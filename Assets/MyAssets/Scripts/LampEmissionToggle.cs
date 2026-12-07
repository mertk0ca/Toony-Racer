using UnityEngine;

public class LampEmissionToggle : MonoBehaviour
{
    [Header("Hedef Obje ve Materyal")]
    [Tooltip("Far objesinin MeshRenderer bileseni (bos birakilirsa bu objeden alinir)")]
    public MeshRenderer targetRenderer;
    [Tooltip("Materyaldeki element indeksi (genelde 0)")]
    public int materialIndex = 0;

    [Header("Emission Intensity Ayarlari (EV100)")]
    [Tooltip("L tusuna basilinca (acik/yuksek mod) Emission Intensity")]
    public float highEmissionIntensity = 24f;
    [Tooltip("Toggle kapali moddaki Emission Intensity")]
    public float normalEmissionIntensity = 19f;
    [Tooltip("L / toggle gecis hizi (0 yaparsaniz aninda degisir)")]
    [Range(0f, 30f)]
    public float transitionSpeed = 16f;

    [Header("Bagli Isiklar (Light)")]
    [Tooltip("L tusuna basilinca acilip kapanacak Light bilesenlerini buraya surukle")]
    public Light[] lightsToToggle;
    [Tooltip("Isiklar kapali moddayken intensity kac olsun (0 = tamamen kapali)")]
    public float offLightIntensity = 0f;
    [Tooltip("Kapali modda Light bileseni tamamen disabled olsun mu")]
    public bool disableLightWhenOff = true;

    [Header("Fren Lambasi Ayarlari (S Tusu - Arka Farlar)")]
    [Tooltip("Sadece arka far objesinde ac (on farlarda kapali birak)")]
    public bool enableBrakeLight = false;
    public KeyCode brakeKey = KeyCode.S;
    [Tooltip("Fren yaparken (S basiliyken) Emission Intensity")]
    public float brakeEmissionIntensity = 30f;
    [Tooltip("Fren lambasinin yanma/sonme hizi (yuksek deger = neredeyse aninda)")]
    [Range(10f, 300f)]
    public float brakeSnapSpeed = 180f;
    [Tooltip("S basili tutuldugu surece aktif olacak fren Light bilesenleri")]
    public Light[] brakeLightsToToggle;

    [Header("Tus Ayari")]
    public KeyCode toggleKey = KeyCode.L;
    public bool startToggledOn = false;

    static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");

    Material runtimeMaterial;
    Color baseEmissiveDirection = Color.white;
    float[] lightPeakIntensities;
    float[] brakeLightPeakIntensities;
    float currentIntensity;
    float targetIntensity;
    float currentLightFactor;
    float currentBrakeFactor;
    bool isToggledOn;
    bool isBrakingHeld;
    bool wasBrakingHeld;

    void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<MeshRenderer>();
        }

        isToggledOn = startToggledOn;
        isBrakingHeld = false;
        wasBrakingHeld = false;

        float initialIntensity = isToggledOn ? highEmissionIntensity : normalEmissionIntensity;
        currentIntensity = initialIntensity;
        targetIntensity = initialIntensity;
        currentLightFactor = isToggledOn ? 1f : 0f;
        currentBrakeFactor = 0f;

        CacheMaterialAndColor();
        CacheLightIntensities();
        ApplyEmissionImmediate(currentIntensity);
        ApplyLightFactorImmediate(lightsToToggle, lightPeakIntensities, currentLightFactor);
        ApplyLightFactorImmediate(brakeLightsToToggle, brakeLightPeakIntensities, currentBrakeFactor);
    }

    void CacheMaterialAndColor()
    {
        if (targetRenderer == null) return;

        Material[] mats = targetRenderer.materials;
        if (mats == null || mats.Length == 0) return;

        int idx = Mathf.Clamp(materialIndex, 0, mats.Length - 1);
        runtimeMaterial = mats[idx];

        if (runtimeMaterial != null && runtimeMaterial.HasColor(EmissiveColorId))
        {
            runtimeMaterial.EnableKeyword("_EMISSIVE_COLOR_MAP");
            Color rawEmissive = runtimeMaterial.GetColor(EmissiveColorId);

            float maxChannel = Mathf.Max(rawEmissive.r, Mathf.Max(rawEmissive.g, rawEmissive.b));
            if (maxChannel > 0.0001f)
            {
                baseEmissiveDirection = new Color(
                    rawEmissive.r / maxChannel,
                    rawEmissive.g / maxChannel,
                    rawEmissive.b / maxChannel,
                    1f
                );
            }
            else
            {
                baseEmissiveDirection = Color.white;
            }
        }
    }

    void CacheLightIntensities()
    {
        lightPeakIntensities = ExtractPeakIntensities(lightsToToggle);
        brakeLightPeakIntensities = ExtractPeakIntensities(brakeLightsToToggle);
    }

    float[] ExtractPeakIntensities(Light[] lights)
    {
        if (lights == null || lights.Length == 0)
        {
            return new float[0];
        }

        float[] peaks = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l != null)
            {
                peaks[i] = l.intensity > 0.001f ? l.intensity : 5f;
            }
        }
        return peaks;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            isToggledOn = !isToggledOn;
        }

        isBrakingHeld = enableBrakeLight && Input.GetKey(brakeKey);

        float baseEmissionTarget = isToggledOn ? highEmissionIntensity : normalEmissionIntensity;
        targetIntensity = isBrakingHeld
            ? Mathf.Max(baseEmissionTarget, brakeEmissionIntensity)
            : baseEmissionTarget;

        float targetLightFactor = isToggledOn ? 1f : 0f;
        float targetBrakeFactor = isBrakingHeld ? 1f : 0f;

        if (transitionSpeed <= 0f)
        {
            currentIntensity = targetIntensity;
            currentLightFactor = targetLightFactor;
            currentBrakeFactor = targetBrakeFactor;
        }
        else
        {
            float normalStep = transitionSpeed * Time.deltaTime;
            float brakeStep = brakeSnapSpeed * Time.deltaTime;

            float activeEmissionStep = (isBrakingHeld || wasBrakingHeld) ? brakeStep : normalStep;
            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, activeEmissionStep);

            // L tusu bagli isiklar (yumusak gecis korunur)
            currentLightFactor = Mathf.MoveTowards(currentLightFactor, targetLightFactor, normalStep * 0.25f);

            // Fren isiklari neredeyse aninda yanip soner
            currentBrakeFactor = Mathf.MoveTowards(currentBrakeFactor, targetBrakeFactor, brakeStep);
        }

        ApplyEmissionImmediate(currentIntensity);
        ApplyLightFactorImmediate(lightsToToggle, lightPeakIntensities, currentLightFactor);
        ApplyLightFactorImmediate(brakeLightsToToggle, brakeLightPeakIntensities, currentBrakeFactor);

        wasBrakingHeld = isBrakingHeld;
    }

    void ApplyEmissionImmediate(float ev100Intensity)
    {
        if (runtimeMaterial == null || !runtimeMaterial.HasColor(EmissiveColorId)) return;

        float linearMultiplier = Mathf.Pow(2f, ev100Intensity - 3f);
        runtimeMaterial.SetColor(EmissiveColorId, baseEmissiveDirection * linearMultiplier);
    }

    void ApplyLightFactorImmediate(Light[] lights, float[] peaks, float factor)
    {
        if (lights == null || lights.Length == 0) return;

        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null) continue;

            float peak = (peaks != null && i < peaks.Length) ? peaks[i] : 5f;
            float targetVal = Mathf.Lerp(offLightIntensity, peak, factor);
            l.intensity = targetVal;

            if (disableLightWhenOff)
            {
                bool shouldEnable = factor > 0.001f || targetVal > 0.001f;
                if (l.enabled != shouldEnable)
                {
                    l.enabled = shouldEnable;
                }
            }
            else if (!l.enabled && factor > 0.001f)
            {
                l.enabled = true;
            }
        }
    }

    void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
}