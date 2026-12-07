using UnityEngine;

public class MoonLightController : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Gunes olan Directional Light")]
    public Light sunLight;
    [Tooltip("Ay isigi olarak kullanilacak Directional Light (bos birakilirsa bu objeden alinir)")]
    public Light moonLight;

    [Header("Gecis Ayarlari")]
    [Tooltip("Gunes yuksekligi bu derecenin altina inince ay isigi acilir (orn: 0 veya -2)")]
    public float activateBelowElevation = 0f;
    [Tooltip("Gece tam oturunca ay isiginin hedef siddeti")]
    public float maxMoonIntensity = 1.5f;
    [Tooltip("Siddet gecis hizi")]
    public float fadeSpeed = 2f;

    void Awake()
    {
        if (moonLight == null)
        {
            moonLight = GetComponent<Light>();
        }

        if (sunLight == null)
        {
            sunLight = FindFirstObjectByType<Light>();
        }
    }

    float GetSunElevationDegrees()
    {
        if (sunLight == null) return 20f;
        return Mathf.Asin(Mathf.Clamp(-sunLight.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
    }

    void Update()
    {
        if (moonLight == null) return;

        bool shouldBeActive = GetSunElevationDegrees() < activateBelowElevation;
        float targetIntensity = shouldBeActive ? maxMoonIntensity : 0f;

        moonLight.intensity = Mathf.MoveTowards(moonLight.intensity, targetIntensity, fadeSpeed * Time.deltaTime);

        bool shouldEnable = moonLight.intensity > 0.005f;
        if (moonLight.enabled != shouldEnable)
        {
            moonLight.enabled = shouldEnable;
        }
    }
}