using System;
using UnityEngine;

public class CarSoundController : MonoBehaviour
{
    [Header("Baglantilar")]
    public PrometeoCarController carController;
    public Rigidbody carRigidbody;
    public ExhaustFlameController flameController;
    public CameraFollow cameraFollow;

    [Header("Ses Kaynaklari")]
    public bool useSounds = true;
    public AudioSource carEngineSound;
    public AudioSource tireScreechSound;

    [Header("Egzoz Patlama Klipleri (Pop / Bang / Crackle)")]
    public AudioClip[] exhaustCrackleClips;
    [Tooltip("Patlama seslerinin genel siddeti")]
    [Range(0f, 1f)]
    public float exhaustCrackleIntensity = 0.85f;
    [Tooltip("Gaz keserken patlama baslamasi icin minimum devir orani (0.50 = %50 devir)")]
    [Range(0.2f, 0.9f)]
    public float overrunMinRpmNorm = 0.50f;
    [Tooltip("Patlamalar arasi minimum bekleme suresi (saniye)")]
    [Range(0.08f, 1.5f)]
    public float minPopInterval = 0.25f;
    [Tooltip("Patlamalar arasi maksimum bekleme suresi (saniye)")]
    [Range(0.15f, 2.0f)]
    public float maxPopInterval = 0.55f;
    [Tooltip("Patlamalarda dogal pitch varyasyonu (0 = sabit pitch)")]
    [Range(0f, 0.25f)]
    public float popPitchJitter = 0.06f;

    [Header("Drift Egzoz Patlamalari")]
    public bool crackleWhileDrifting = true;
    [Tooltip("Drift patlamalarinin tetiklenmesi icin minimum hiz (km/h)")]
    [Range(5f, 80f)]
    public float driftCrackleMinSpeedKmh = 22f;
    [Tooltip("Driftte gaza basarken tek tuk patlama olmasi icin gereken minimum devir (0.86 = %86 devir)")]
    [Range(0.50f, 0.99f)]
    public float driftThrottlePopMinRpmNorm = 0.86f;
    [Tooltip("Drift sirasinda iki patlama dalgasi arasi minimum rastgele bekleme (saniye)")]
    [Range(0.15f, 2.0f)]
    public float minDriftCrackleCooldown = 0.30f;
    [Tooltip("Drift sirasinda iki patlama dalgasi arasi maksimum rastgele bekleme (saniye)")]
    [Range(0.20f, 3.0f)]
    public float maxDriftCrackleCooldown = 0.60f;
    [Tooltip("Drift sirasinda patlama araligi carpani (1.0 = normal, buyudukce seyrelesir)")]
    [Range(0.6f, 2.5f)]
    public float driftPopIntervalScale = 1.25f;

    [Header("0 - 9000 RPM Devir Ayarlari (458 F136 Flat-Plane V8)")]
    public float maxEngineRpm = 9000f;
    public float idleEngineRpm = 900f;
    [Range(0.1f, 1.5f)]
    public float idlePitch = 0.78f;
    [Range(1.2f, 5.0f)]
    public float redlinePitch = 2.55f;
    [Range(0.2f, 1.5f)]
    public float engineMaxVolume = 1.0f;
    [Range(0.1f, 1.5f)]
    public float screechMaxVolume = 0.85f;

    [Header("Akicilik ve Vites Gecis Yumusatma")]
    [Range(0.03f, 0.25f)]
    public float rpmSmoothTime = 0.08f;
    [Range(0.02f, 0.20f)]
    public float pitchSmoothTime = 0.05f;
    [Range(0.0f, 0.25f)]
    public float upshiftPitchDip = 0.06f;
    [Range(0.0f, 0.35f)]
    public float downshiftBoostAmount = 0.18f;
    [Range(0.15f, 0.80f)]
    public float downshiftDecayTime = 0.42f;
    public float coastRpmDropSpeed = 1.8f;
    public float coastPitchDropSpeed = 2.2f;

    AudioSource crackleSource;

    float currentRpm;
    float rpmVelocity;
    float currentPitch;
    float pitchVelocity;

    float initialEngineVolume;
    float initialScreechVolume;
    int lastGear = int.MinValue;

    float upshiftEffectTimer = 0f;
    float upshiftEffectDuration = 0.08f;
    float downshiftEffectTimer = 0f;

    float crackleWindowTimer = 0f;
    float nextPopTimer = 0f;
    int queuedShiftPops = 0;
    bool wasThrottleHeld = false;
    bool overrunUsedThisLift = false;
    bool wasDrifting = false;
    float driftCrackleCooldown = 0f;
    int lastClipIndex = -1;

    void OnValidate()
    {
        maxEngineRpm = Mathf.Clamp(maxEngineRpm, 3000f, 11000f);
        idleEngineRpm = Mathf.Clamp(idleEngineRpm, 400f, maxEngineRpm * 0.35f);
        idlePitch = Mathf.Clamp(idlePitch, 0.1f, 1.5f);
        redlinePitch = Mathf.Clamp(redlinePitch, 1.2f, 5.0f);
        rpmSmoothTime = Mathf.Clamp(rpmSmoothTime, 0.03f, 0.25f);
        pitchSmoothTime = Mathf.Clamp(pitchSmoothTime, 0.02f, 0.20f);
        upshiftPitchDip = Mathf.Clamp(upshiftPitchDip, 0.0f, 0.25f);
        downshiftBoostAmount = Mathf.Clamp(downshiftBoostAmount, 0.0f, 0.35f);
        downshiftDecayTime = Mathf.Clamp(downshiftDecayTime, 0.15f, 0.80f);
        if (maxPopInterval < minPopInterval) maxPopInterval = minPopInterval + 0.05f;
        if (maxDriftCrackleCooldown < minDriftCrackleCooldown) maxDriftCrackleCooldown = minDriftCrackleCooldown + 0.05f;
    }

    void Start()
    {
        ResolveReferences();

        float effectiveMaxRpm = GetEffectiveMaxRpm();
        currentRpm = Mathf.Clamp(idleEngineRpm, 400f, effectiveMaxRpm * 0.35f);
        currentPitch = idlePitch;

        initialEngineVolume = carEngineSound != null ? Mathf.Max(0.05f, carEngineSound.volume) : 1f;
        initialScreechVolume = tireScreechSound != null ? Mathf.Max(0.05f, tireScreechSound.volume) : 1f;

        if (carController != null)
        {
            lastGear = carController.currentGear;
        }

        SetupAudioSources();

        if (!useSounds)
        {
            StopAllSounds();
        }
    }

    void SetupAudioSources()
    {
        if (carEngineSound != null)
        {
            carEngineSound.loop = true;
            if (!carEngineSound.isPlaying && carEngineSound.clip != null)
                carEngineSound.Play();
        }

        Transform parentForCrackle = carEngineSound != null ? carEngineSound.transform : transform;
        GameObject child = new GameObject("ExhaustCrackleSource");
        child.transform.SetParent(parentForCrackle, false);
        crackleSource = child.AddComponent<AudioSource>();
        crackleSource.playOnAwake = false;
        crackleSource.loop = false;
        crackleSource.volume = 1f;
        crackleSource.spatialBlend = carEngineSound != null ? carEngineSound.spatialBlend : 0f;
        crackleSource.minDistance = carEngineSound != null ? carEngineSound.minDistance : 1f;
        crackleSource.maxDistance = carEngineSound != null ? carEngineSound.maxDistance : 500f;
        crackleSource.dopplerLevel = 0f;

        if (tireScreechSound != null)
        {
            tireScreechSound.loop = true;
        }
    }

    float GetEffectiveMaxRpm()
    {
        if (carController != null && carController.maxRpm > 0)
            return carController.maxRpm;
        return Mathf.Max(3000f, maxEngineRpm);
    }

    void ResolveReferences()
    {
        if (carController == null)
        {
            carController = GetComponent<PrometeoCarController>();
            if (carController == null)
                carController = GetComponentInParent<PrometeoCarController>();
        }

        if (carRigidbody == null)
        {
            carRigidbody = GetComponent<Rigidbody>();
            if (carRigidbody == null)
                carRigidbody = GetComponentInParent<Rigidbody>();
            if (carRigidbody == null && carController != null)
                carRigidbody = carController.GetComponent<Rigidbody>();
        }

        if (flameController == null)
        {
            flameController = GetComponent<ExhaustFlameController>();
            if (flameController == null)
                flameController = GetComponentInChildren<ExhaustFlameController>();
        }

        if (cameraFollow == null)
        {
            cameraFollow = FindFirstObjectByType<CameraFollow>();
        }
    }

    void Update()
    {
        if (carController == null) ResolveReferences();
        if (carController == null) return;

        if (!useSounds)
        {
            StopAllSounds();
            return;
        }

        bool throttleHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S);

        UpdateGearTransitions(throttleHeld);
        UpdateRpm(throttleHeld);
        UpdateEngineAudio(throttleHeld);
        UpdateExhaustCrackle();
        UpdateScreechAudio();

        wasThrottleHeld = throttleHeld;
    }

    void UpdateGearTransitions(bool throttleHeld)
    {
        int gear = carController.currentGear;

        if (lastGear == int.MinValue)
        {
            lastGear = gear;
            return;
        }

        if (gear != lastGear)
        {
            float rpmNorm = Mathf.Clamp01(currentRpm / Mathf.Max(1000f, GetEffectiveMaxRpm()));

            if (lastGear > 0 && gear > 0)
            {
                if (gear > lastGear)
                {
                    downshiftEffectTimer = 0f;
                    upshiftEffectDuration = Mathf.Clamp(carController.dctShiftTime * 1.2f, 0.055f, 0.18f);
                    upshiftEffectTimer = upshiftEffectDuration;
                    queuedShiftPops = 1;
                    nextPopTimer = 0.04f;
                }
                else
                {
                    upshiftEffectTimer = 0f;
                    downshiftEffectTimer = downshiftDecayTime;
                    if (rpmNorm >= 0.35f)
                    {
                        queuedShiftPops = Mathf.Max(queuedShiftPops, 1);
                        nextPopTimer = 0.05f;
                    }
                }
            }

            lastGear = gear;
        }

        if (upshiftEffectTimer > 0f)
            upshiftEffectTimer = Mathf.Max(0f, upshiftEffectTimer - Time.deltaTime);

        if (downshiftEffectTimer > 0f)
            downshiftEffectTimer = Mathf.Max(0f, downshiftEffectTimer - Time.deltaTime);
    }

    float GetNextDriftCooldown()
    {
        float minCd = Mathf.Min(minDriftCrackleCooldown, maxDriftCrackleCooldown);
        float maxCd = Mathf.Max(minDriftCrackleCooldown, maxDriftCrackleCooldown);
        return UnityEngine.Random.Range(minCd, maxCd);
    }

    void UpdateRpm(bool throttleHeld)
    {
        float maxRpm = GetEffectiveMaxRpm();
        float idleRpm = Mathf.Clamp(idleEngineRpm, 400f, maxRpm * 0.35f);

        float controllerNorm = Mathf.Clamp01(carController.normalizedRpm);
        float baseTargetRpm = Mathf.Lerp(idleRpm, maxRpm * 0.98f, controllerNorm);

        if (downshiftEffectTimer > 0f)
        {
            float t = downshiftEffectTimer / Mathf.Max(0.01f, downshiftDecayTime);
            float curve = Mathf.Sin(t * Mathf.PI * 0.5f);
            float boostRpm = maxRpm * downshiftBoostAmount * curve;
            baseTargetRpm = Mathf.Clamp(baseTargetRpm + boostRpm, idleRpm, maxRpm * 0.98f);
        }

        float activeSmoothTime = rpmSmoothTime;
        if (!throttleHeld && baseTargetRpm < currentRpm)
        {
            activeSmoothTime = Mathf.Clamp(rpmSmoothTime / Mathf.Max(0.3f, coastRpmDropSpeed * 0.55f), 0.06f, 0.45f);
        }
        else if (downshiftEffectTimer > 0f)
        {
            activeSmoothTime = Mathf.Clamp(rpmSmoothTime * 0.65f, 0.025f, 0.14f);
        }

        baseTargetRpm = Mathf.Clamp(baseTargetRpm, idleRpm, maxRpm);
        currentRpm = Mathf.SmoothDamp(currentRpm, baseTargetRpm, ref rpmVelocity, activeSmoothTime);

        float rpmNorm = Mathf.Clamp01(currentRpm / Mathf.Max(1000f, maxRpm));

        float speedKmh = carRigidbody != null
            ? carRigidbody.linearVelocity.magnitude * 3.6f
            : Mathf.Abs(carController.carSpeed);

        bool isActivelyDrifting = crackleWhileDrifting &&
            (carController.isDrifting || carController.isTractionLocked) &&
            speedKmh >= driftCrackleMinSpeedKmh;

        if (driftCrackleCooldown > 0f)
            driftCrackleCooldown = Mathf.Max(0f, driftCrackleCooldown - Time.deltaTime);

        if (throttleHeld)
        {
            overrunUsedThisLift = false;

            if (isActivelyDrifting && rpmNorm >= driftThrottlePopMinRpmNorm && driftCrackleCooldown <= 0f)
            {
                queuedShiftPops = Mathf.Max(queuedShiftPops, 1);
                nextPopTimer = Mathf.Min(nextPopTimer, 0.06f);
                driftCrackleCooldown = GetNextDriftCooldown();
            }
            else if (!isActivelyDrifting)
            {
                crackleWindowTimer = 0f;
            }
        }
        else
        {
            bool liftedDuringDrift = (wasDrifting || isActivelyDrifting) && rpmNorm >= overrunMinRpmNorm;

            if (wasThrottleHeld && !overrunUsedThisLift && rpmNorm >= overrunMinRpmNorm)
            {
                overrunUsedThisLift = true;
                float rpmFactor = Mathf.Clamp01((rpmNorm - overrunMinRpmNorm) / Mathf.Max(0.05f, 1f - overrunMinRpmNorm));
                float baseWindow = liftedDuringDrift
                    ? Mathf.Lerp(0.45f, 0.75f, rpmFactor)
                    : Mathf.Lerp(0.55f, 0.95f, rpmFactor);

                crackleWindowTimer = Mathf.Max(crackleWindowTimer, baseWindow);
                nextPopTimer = Mathf.Min(nextPopTimer, 0.06f);
                if (liftedDuringDrift)
                    driftCrackleCooldown = GetNextDriftCooldown();
            }
            else if (crackleWindowTimer > 0f)
            {
                crackleWindowTimer = Mathf.Max(0f, crackleWindowTimer - Time.deltaTime);
            }
        }

        wasDrifting = isActivelyDrifting;
    }

    AudioClip PickNextCrackleClip()
    {
        if (exhaustCrackleClips == null || exhaustCrackleClips.Length == 0)
            return null;

        if (exhaustCrackleClips.Length == 1)
            return exhaustCrackleClips[0];

        int idx = UnityEngine.Random.Range(0, exhaustCrackleClips.Length);
        if (idx == lastClipIndex)
        {
            idx = (idx + 1) % exhaustCrackleClips.Length;
        }
        lastClipIndex = idx;
        return exhaustCrackleClips[idx];
    }

    void UpdateExhaustCrackle()
    {
        if (crackleSource == null || exhaustCrackleClips == null || exhaustCrackleClips.Length == 0)
            return;

        if (exhaustCrackleIntensity <= 0.01f)
            return;

        bool canPop = crackleWindowTimer > 0f || queuedShiftPops > 0;
        if (!canPop) return;

        nextPopTimer -= Time.deltaTime;
        if (nextPopTimer <= 0f)
        {
            AudioClip clip = PickNextCrackleClip();
            if (clip != null)
            {
                float jitter = UnityEngine.Random.Range(-popPitchJitter, popPitchJitter);
                float volScale = UnityEngine.Random.Range(0.80f, 1.0f) * Mathf.Clamp01(exhaustCrackleIntensity);
                crackleSource.pitch = Mathf.Clamp(1f + jitter, 0.5f, 2.0f);
                crackleSource.PlayOneShot(clip, volScale);

                if (flameController != null)
                    flameController.TriggerFlame();

                if (cameraFollow != null)
                    cameraFollow.TriggerExhaustShake(volScale);
            }

            if (queuedShiftPops > 0)
                queuedShiftPops--;

            bool driftActiveNow = crackleWhileDrifting &&
                (carController.isDrifting || carController.isTractionLocked);

            float windowFade = crackleWindowTimer > 0f ? Mathf.Clamp01(crackleWindowTimer / 0.6f) : 0.7f;
            float intervalScale = Mathf.Lerp(1.35f, 0.85f, windowFade);
            if (driftActiveNow)
            {
                intervalScale *= driftPopIntervalScale;
            }
            nextPopTimer = UnityEngine.Random.Range(minPopInterval, maxPopInterval) * intervalScale;
        }
    }

    void UpdateEngineAudio(bool throttleHeld)
    {
        try
        {
            float maxRpm = Mathf.Max(1000f, GetEffectiveMaxRpm());
            float rpmNorm = Mathf.Clamp01(currentRpm / maxRpm);

            float upshiftDip = 0f;
            if (upshiftEffectTimer > 0f)
            {
                float dipCurve = Mathf.Sin((upshiftEffectTimer / Mathf.Max(0.01f, upshiftEffectDuration)) * Mathf.PI);
                upshiftDip = -upshiftPitchDip * dipCurve;
            }

            float downshiftPitch = 0f;
            if (downshiftEffectTimer > 0f)
            {
                float downCurve = Mathf.Sin((downshiftEffectTimer / Mathf.Max(0.01f, downshiftDecayTime)) * Mathf.PI * 0.5f);
                downshiftPitch = downshiftBoostAmount * 0.85f * downCurve;
            }

            float loadOffset = throttleHeld ? 0.04f : -0.02f;
            float volBase = initialEngineVolume * engineMaxVolume;

            float shiftVolFactor = 1f;
            if (upshiftEffectTimer > 0f)
            {
                float dipCurve = Mathf.Sin((upshiftEffectTimer / Mathf.Max(0.01f, upshiftEffectDuration)) * Mathf.PI);
                shiftVolFactor = Mathf.Lerp(1f, 0.80f, dipCurve);
            }
            else if (downshiftEffectTimer > 0f)
            {
                float downCurve = Mathf.Sin((downshiftEffectTimer / Mathf.Max(0.01f, downshiftDecayTime)) * Mathf.PI * 0.5f);
                shiftVolFactor = Mathf.Lerp(1f, 1.15f, downCurve);
            }

            if (carEngineSound != null)
            {
                carEngineSound.loop = true;
                if (!carEngineSound.isPlaying && carEngineSound.clip != null)
                    carEngineSound.Play();

                float shapedNorm = Mathf.Pow(rpmNorm, 0.90f);
                float targetPitch = Mathf.Clamp(
                    Mathf.Lerp(idlePitch, redlinePitch, shapedNorm) + loadOffset + upshiftDip + downshiftPitch,
                    0.35f,
                    5.0f
                );

                float activePitchSmooth = pitchSmoothTime;
                if (!throttleHeld && targetPitch < currentPitch)
                    activePitchSmooth = Mathf.Clamp(pitchSmoothTime / Mathf.Max(0.3f, coastPitchDropSpeed * 0.5f), 0.04f, 0.35f);

                currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, activePitchSmooth);
                carEngineSound.pitch = Mathf.Clamp(currentPitch, 0.35f, 5.0f);

                float clipVol = Mathf.Lerp(0.48f, 0.92f, rpmNorm) * volBase * shiftVolFactor;
                float volLerpSpeed = throttleHeld ? 10f : 5f;
                carEngineSound.volume = Mathf.Lerp(carEngineSound.volume, clipVol, Time.deltaTime * volLerpSpeed);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning(ex);
        }
    }

    void UpdateScreechAudio()
    {
        if (tireScreechSound == null) return;

        try
        {
            tireScreechSound.loop = true;
            float speedKmh = carRigidbody != null ? carRigidbody.linearVelocity.magnitude * 3.6f : Mathf.Abs(carController.carSpeed);
            float lateralSlip = carRigidbody != null
                ? Mathf.Abs(carController.transform.InverseTransformDirection(carRigidbody.linearVelocity).x)
                : 0f;

            bool shouldScreech = (carController.isDrifting && speedKmh > 4f) || (carController.isTractionLocked && speedKmh > 10f);

            if (shouldScreech)
            {
                if (!tireScreechSound.isPlaying && tireScreechSound.clip != null)
                    tireScreechSound.Play();

                float intensity = Mathf.Clamp01(Mathf.Max(lateralSlip / 8f, carController.isTractionLocked ? 0.65f : 0.35f));
                float targetVol = initialScreechVolume * screechMaxVolume * intensity;
                tireScreechSound.volume = Mathf.Lerp(tireScreechSound.volume, targetVol, Time.deltaTime * 10f);
                tireScreechSound.pitch = Mathf.Lerp(tireScreechSound.pitch, Mathf.Lerp(0.85f, 1.25f, intensity), Time.deltaTime * 8f);
            }
            else if (tireScreechSound.isPlaying)
            {
                tireScreechSound.volume = Mathf.Lerp(tireScreechSound.volume, 0f, Time.deltaTime * 12f);
                if (tireScreechSound.volume < 0.02f)
                {
                    tireScreechSound.Stop();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning(ex);
        }
    }

    void StopAllSounds()
    {
        if (carEngineSound != null && carEngineSound.isPlaying)
            carEngineSound.Stop();
        if (tireScreechSound != null && tireScreechSound.isPlaying)
            tireScreechSound.Stop();
    }
}