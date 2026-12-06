using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class WindSoundController : MonoBehaviour
{
    [Header("Araba Referansi")]
    [Tooltip("Hiz verisi alinacak Rigidbody (bos birakilirsa parent veya bu objeden alinir)")]
    public Rigidbody carRigidbody;
    [Tooltip("Aracin maksimum hizi (km/h)")]
    public float maxSpeedKmh = 140f;

    [Header("Ruzgar Sesi Ayarlari")]
    [Tooltip("Indirdigin ruzgar (wind) ses klibi")]
    public AudioClip windClip;
    [Tooltip("Ruzgar sesinin duyulmaya baslayacagi alt hiz esigi (km/h)")]
    [Range(0f, 80f)]
    public float minSpeedKmh = 25f;
    [Tooltip("Maksimum ruzgar seviyesine ulasilacak hiz (km/h, 0 ise maxSpeedKmh kullanilir)")]
    [Range(0f, 300f)]
    public float fullWindSpeedKmh = 0f;
    [Tooltip("En yuksek hizda ruzgar sesi volume degeri")]
    [Range(0f, 1f)]
    public float maxVolume = 0.55f;
    [Tooltip("Hizlanma egrisi (1 = dogrusal, >1 = yuksek hizda daha belirgin)")]
    [Range(0.5f, 3f)]
    public float speedCurveExponent = 1.45f;

    [Header("Gercekcilik (Pitch, Filtre ve Drift Etkisi)")]
    [Tooltip("Dusuk hizdaki pitch degeri")]
    [Range(0.5f, 1.5f)]
    public float minPitch = 0.82f;
    [Tooltip("Yuksek hizdaki pitch degeri")]
    [Range(0.8f, 2.2f)]
    public float maxPitch = 1.48f;
    [Tooltip("Sesin hiza tepki yumusatma hizi")]
    [Range(1f, 25f)]
    public float smoothSpeed = 9f;
    [Tooltip("Yan kayma / drift sirasinda ruzgar sesine eklenecek ekstra ivme")]
    [Range(0f, 0.35f)]
    public float lateralSlipBoost = 0.12f;
    [Tooltip("Dusuk hizda tiz/boguk sesleri kesmek icin LowPass filtre kullan")]
    public bool useLowPassFilter = true;
    [Tooltip("Dusuk hizda LowPass kesim frekansi (Hz)")]
    [Range(200f, 4000f)]
    public float minCutoffHz = 550f;
    [Tooltip("Yuksek hizda LowPass kesim frekansi (Hz)")]
    [Range(1000f, 22000f)]
    public float maxCutoffHz = 7500f;

    AudioSource windSource;
    AudioLowPassFilter lowPassFilter;
    float currentVolume;
    float currentPitch;
    float currentCutoff;

    void Awake()
    {
        if (carRigidbody == null)
        {
            carRigidbody = GetComponentInParent<Rigidbody>();
            if (carRigidbody == null)
            {
                carRigidbody = GetComponent<Rigidbody>();
            }
        }

        windSource = GetComponent<AudioSource>();
        windSource.clip = windClip;
        windSource.loop = true;
        windSource.playOnAwake = false;
        windSource.spatialBlend = 0f; // 2D kokpit/kamera ruzgar sesi (3D istersen 1 yapabilirsin)

        if (useLowPassFilter)
        {
            lowPassFilter = GetComponent<AudioLowPassFilter>();
            if (lowPassFilter == null)
            {
                lowPassFilter = gameObject.AddComponent<AudioLowPassFilter>();
            }
        }

        currentVolume = 0f;
        currentPitch = minPitch;
        currentCutoff = minCutoffHz;
        windSource.volume = 0f;
        windSource.pitch = minPitch;

        if (lowPassFilter != null)
        {
            lowPassFilter.cutoffFrequency = minCutoffHz;
        }
    }

    void Start()
    {
        if (windClip != null && !windSource.isPlaying)
        {
            windSource.Play();
        }
    }

    void Update()
    {
        if (windSource == null || windClip == null) return;

        if (windSource.clip != windClip)
        {
            windSource.clip = windClip;
        }

        if (!windSource.isPlaying)
        {
            windSource.Play();
        }

        float speedKmh = 0f;
        float lateralSpeedKmh = 0f;

        if (carRigidbody != null)
        {
            speedKmh = carRigidbody.linearVelocity.magnitude * 3.6f;
            Vector3 localVel = carRigidbody.transform.InverseTransformDirection(carRigidbody.linearVelocity);
            lateralSpeedKmh = Mathf.Abs(localVel.x) * 3.6f;
        }

        float topSpeed = fullWindSpeedKmh > 1f ? fullWindSpeedKmh : Mathf.Max(40f, maxSpeedKmh);
        float denom = Mathf.Max(5f, topSpeed - minSpeedKmh);
        float rawFactor = Mathf.Clamp01((speedKmh - minSpeedKmh) / denom);
        float shapedFactor = Mathf.Pow(rawFactor, speedCurveExponent);

        float slipFactor = Mathf.Clamp01(lateralSpeedKmh / 60f) * lateralSlipBoost;
        float effectiveFactor = Mathf.Clamp01(shapedFactor + slipFactor);

        float targetVolume = speedKmh < minSpeedKmh * 0.5f && slipFactor <= 0.01f
            ? 0f
            : effectiveFactor * maxVolume;

        float targetPitch = Mathf.Lerp(minPitch, maxPitch, effectiveFactor);
        float targetCutoff = Mathf.Lerp(minCutoffHz, maxCutoffHz, effectiveFactor);

        float blend = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        currentVolume = Mathf.Lerp(currentVolume, targetVolume, blend);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, blend);
        currentCutoff = Mathf.Lerp(currentCutoff, targetCutoff, blend);

        windSource.volume = currentVolume;
        windSource.pitch = currentPitch;

        if (lowPassFilter != null && useLowPassFilter)
        {
            lowPassFilter.cutoffFrequency = currentCutoff;
        }
    }
}