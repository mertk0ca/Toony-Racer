using System.Collections;
using UnityEngine;

public class ExhaustFlameController : MonoBehaviour
{
    [Header("Alev Prefabi ve Egzoz Uclari")]
    [Tooltip("Project penceresindeki alev prefabini buraya surukle")]
    public GameObject flamePrefab;
    [Tooltip("488 egzoz borularinin ucuna koydugun bos objeleri (Transform) buraya ekle")]
    public Transform[] exhaustTips;

    [Header("Ayarlar")]
    [Tooltip("Olusturulan prefab kac saniye sonra silinsin")]
    [Range(0.05f, 1.0f)]
    public float destroyDelay = 0.22f;
    [Tooltip("Arka arkaya cok hizli tetiklenmeyi onlemek icin bekleme")]
    [Range(0.02f, 0.25f)]
    public float minCooldown = 0.06f;
    [Tooltip("Alev araba hareket ederken egzoz borusunu takip etsin mi")]
    public bool attachToExhaust = true;

    [Header("Egzoz Isigi Zamanlamasi")]
    [Tooltip("Alev gorunmeye baslayana kadar isigin bekleyecegi gecikme (sn)")]
    [Range(0f, 0.25f)]
    public float flameStartDelay = 0.04f;
    [Tooltip("Isigin tepe parlakliga cikma suresi (sn)")]
    [Range(0.01f, 0.2f)]
    public float lightFadeInTime = 0.03f;
    [Tooltip("Isigin sonme suresi (sn)")]
    [Range(0.02f, 0.35f)]
    public float lightFadeOutTime = 0.11f;

    float cooldownTimer = 0f;

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
    }

    public void TriggerFlame()
    {
        if (cooldownTimer > 0f || flamePrefab == null || exhaustTips == null || exhaustTips.Length == 0)
            return;

        cooldownTimer = minCooldown;

        for (int i = 0; i < exhaustTips.Length; i++)
        {
            Transform tip = exhaustTips[i];
            if (tip == null) continue;

            GameObject instance = attachToExhaust
                ? Instantiate(flamePrefab, tip.position, tip.rotation, tip)
                : Instantiate(flamePrefab, tip.position, tip.rotation);

            // Prefab icindeki Light bilesenlerini bul, baslangicta kapat ve alevle senkronize yonet
            Light[] lights = instance.GetComponentsInChildren<Light>(true);
            for (int l = 0; l < lights.Length; l++)
            {
                Light lightComp = lights[l];
                if (lightComp == null) continue;

                float peakIntensity = lightComp.intensity;
                lightComp.intensity = 0f;
                lightComp.enabled = false;

                if (peakIntensity > 0.001f)
                {
                    StartCoroutine(AnimateLightWithFlame(
                        lightComp,
                        peakIntensity,
                        flameStartDelay,
                        lightFadeInTime,
                        lightFadeOutTime
                    ));
                }
            }

            // Prefab icindeki tum ParticleSystem'leri zorla baslat (Play On Awake kapaliysa bile calissin)
            ParticleSystem[] particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int p = 0; p < particles.Length; p++)
            {
                var main = particles[p].main;
                main.loop = false;
                particles[p].Play(true);
            }

            Destroy(instance, destroyDelay);
        }
    }

    IEnumerator AnimateLightWithFlame(Light targetLight, float peakIntensity, float delay, float fadeIn, float fadeOut)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (targetLight == null) yield break;
        targetLight.enabled = true;

        float elapsed = 0f;
        float safeFadeIn = Mathf.Max(0.005f, fadeIn);
        while (elapsed < safeFadeIn)
        {
            if (targetLight == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeFadeIn);
            // Yumusak hizlanma (ease-out)
            targetLight.intensity = peakIntensity * (1f - Mathf.Pow(1f - t, 2f));
            yield return null;
        }

        if (targetLight == null) yield break;
        targetLight.intensity = peakIntensity;

        elapsed = 0f;
        float safeFadeOut = Mathf.Max(0.01f, fadeOut);
        while (elapsed < safeFadeOut)
        {
            if (targetLight == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeFadeOut);
            // Alev sonerken yumusakca sönümleme
            targetLight.intensity = Mathf.Lerp(peakIntensity, 0f, t * t);
            yield return null;
        }

        if (targetLight != null)
        {
            targetLight.intensity = 0f;
            targetLight.enabled = false;
        }
    }
}