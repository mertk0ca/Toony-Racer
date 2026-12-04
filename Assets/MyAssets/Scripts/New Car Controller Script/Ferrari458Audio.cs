using UnityEngine;

[RequireComponent(typeof(Ferrari458Controller))]
public class Ferrari458Audio : MonoBehaviour
{
    [Header("Motor Ses Katmanları (Loop AudioClips)")]
    public AudioSource idleSource;         // ~950 RPM rölanti
    public AudioSource midRpmSource;       // ~4500 RPM orta devir
    public AudioSource highRpmSource;      // ~8500+ RPM V8 yüksek devir
    public AudioSource offThrottleSource;  // Gaz bırakma (off-throttle) katmanı
    public AudioSource exhaustPopSource;   // DCT vites geçişi / gaz kesme patlaması (OneShot)

    [Header("Drift / Lastik Kayma Sesi")]
    public AudioSource tireScreechSource;  // Drift ve lastik kayma sesi (Loop)
    [Range(0f, 1f)] public float tireScreechVolume = 0.7f;
    public float tireScreechMinSpeed = 12f;

    [Header("Ses Geçiş Ayarları")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Range(0f, 1f)] public float offThrottleMix = 0.6f;
    public float smoothSpeed = 14f;
    public float popMinRpm = 5200f;
    public float popCooldown = 0.22f;

    private Ferrari458Controller car;
    private bool wasShifting;
    private float prevThrottle;
    private float popTimer;

    private void Awake()
    {
        car = GetComponent<Ferrari458Controller>();
    }

    private void Start()
    {
        ConfigureLoopSource(idleSource);
        ConfigureLoopSource(midRpmSource);
        ConfigureLoopSource(highRpmSource);
        ConfigureLoopSource(offThrottleSource);
        ConfigureLoopSource(tireScreechSource);
    }

    private void ConfigureLoopSource(AudioSource src)
    {
        if (src == null) return;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 1f;
        if (src.clip != null && !src.isPlaying)
        {
            src.Play();
        }
    }

    private void Update()
    {
        if (car == null) return;

        if (popTimer > 0f)
        {
            popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
        }

        float throttle = GetThrottleInput();
        float minRpm = Mathf.Max(500f, car.idleRpm);
        float redline = Mathf.Max(minRpm + 1000f, car.redlineMaxRpm);
        float rpmRatio = Mathf.InverseLerp(minRpm, redline, car.currentRPM);

        bool driftActive = car.isDrifting || car.isTractionLocked;
        float driftBoost = driftActive ? 1.08f : 1.0f;
        float loadFactor = Mathf.Lerp(0.45f, 1.0f, throttle) * driftBoost;

        float idleWeight = Mathf.Clamp01(1f - (rpmRatio * 2.6f));
        float midWeight = Mathf.Sin(Mathf.Clamp01(rpmRatio) * Mathf.PI);
        float highWeight = Mathf.Clamp01((rpmRatio - 0.42f) * 1.75f);
        float offThrottleWeight = (1f - throttle) * Mathf.Clamp01((rpmRatio - 0.22f) * 1.4f) * offThrottleMix;

        float dt = Time.deltaTime * smoothSpeed;

        UpdateLayer(
            idleSource,
            idleWeight * masterVolume * loadFactor,
            Mathf.Lerp(0.95f, 1.35f, Mathf.Clamp01(rpmRatio * 2.2f)),
            dt
        );

        UpdateLayer(
            midRpmSource,
            midWeight * masterVolume * loadFactor,
            Mathf.Lerp(0.75f, 1.38f, rpmRatio),
            dt
        );

        UpdateLayer(
            highRpmSource,
            highWeight * masterVolume * loadFactor,
            Mathf.Lerp(0.72f, 1.30f, rpmRatio),
            dt
        );

        UpdateLayer(
            offThrottleSource,
            offThrottleWeight * masterVolume,
            Mathf.Lerp(0.68f, 1.18f, rpmRatio),
            dt
        );

        UpdateTireScreech(driftActive, dt);
        HandleExhaustPops(throttle, rpmRatio);

        wasShifting = car.isShifting;
        prevThrottle = throttle;
    }

    private void UpdateTireScreech(bool driftActive, float dt)
    {
        if (tireScreechSource == null) return;

        bool shouldScreech = car.useEffects && driftActive && car.currentSpeedKmh >= tireScreechMinSpeed;
        float speedFactor = Mathf.Clamp01((car.currentSpeedKmh - tireScreechMinSpeed) / 90f);
        float targetVol = shouldScreech ? tireScreechVolume * Mathf.Lerp(0.45f, 1.0f, speedFactor) : 0f;
        float targetPitch = Mathf.Lerp(0.9f, 1.25f, speedFactor);

        UpdateLayer(tireScreechSource, targetVol, targetPitch, dt);
    }

    private float GetThrottleInput()
    {
        float v = Input.GetAxis("Vertical");
        if (Mathf.Approximately(v, 0f))
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v = 1f;
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v = -1f;
        }
        return Mathf.Clamp01(v);
    }

    private void UpdateLayer(AudioSource src, float targetVolume, float targetPitch, float dt)
    {
        if (src == null) return;
        if (src.clip != null && !src.isPlaying) src.Play();

        src.volume = Mathf.Lerp(src.volume, Mathf.Clamp01(targetVolume), dt);
        src.pitch = Mathf.Lerp(src.pitch, Mathf.Clamp(targetPitch, 0.25f, 3f), dt);
    }

    private void HandleExhaustPops(float throttle, float rpmRatio)
    {
        if (exhaustPopSource == null || exhaustPopSource.clip == null || popTimer > 0f) return;

        bool dctShiftTriggered = car.isShifting && !wasShifting && car.currentRPM >= popMinRpm;
        bool throttleDroppedHighRpm = (prevThrottle - throttle) > 0.55f && car.currentRPM >= (popMinRpm + 800f);

        if (dctShiftTriggered || throttleDroppedHighRpm)
        {
            float volScale = Mathf.Lerp(0.55f, 1.0f, rpmRatio);
            exhaustPopSource.pitch = Random.Range(0.92f, 1.12f);
            exhaustPopSource.PlayOneShot(exhaustPopSource.clip, masterVolume * volScale);
            popTimer = popCooldown;
        }
    }
}