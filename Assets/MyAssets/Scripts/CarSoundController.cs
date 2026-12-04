using System;
using UnityEngine;

public class CarSoundController : MonoBehaviour
{
    [Header("Baglantilar")]
    public PrometeoCarController carController;
    public Rigidbody carRigidbody;

    [Header("Ses Kaynaklari")]
    public bool useSounds = true;
    public AudioSource carEngineSound;
    public AudioSource tireScreechSound;

    [Header("0 - 9000 RPM Devir Ayarlari (458 V8)")]
    public float maxEngineRpm = 9000f;
    public float idleEngineRpm = 1100f;
    [Range(0.3f, 1.5f)]
    public float idlePitch = 0.72f;
    [Range(1.2f, 3.4f)]
    public float redlinePitch = 2.55f;
    [Range(0.2f, 1.5f)]
    public float engineMaxVolume = 1.0f;
    [Range(0.1f, 1.5f)]
    public float screechMaxVolume = 0.85f;

    [Header("DCT Vites Gecisi ve Gaz Birakma Davranisi")]
    [Range(0.40f, 0.85f)]
    public float upshiftDropFactor = 0.72f;
    public float rpmClimbSpeed = 14f;
    public float rpmDropSpeed = 18f;
    public float coastRpmDropSpeed = 2.4f;
    public float coastPitchDropSpeed = 1.8f;

    static readonly float[] ReferenceGearRatios = new float[]
    {
        3.08f,
        2.19f,
        1.63f,
        1.29f,
        1.03f,
        0.84f,
        0.69f
    };

    float currentRpm;
    float currentPitch;
    float initialEngineVolume;
    float initialScreechVolume;
    int lastGear = int.MinValue;
    float shiftCutTimer = 0f;
    float shiftRpmFloor = 0f;

    void OnValidate()
    {
        maxEngineRpm = Mathf.Clamp(maxEngineRpm, 3000f, 12000f);
        idleEngineRpm = Mathf.Clamp(idleEngineRpm, 400f, maxEngineRpm * 0.35f);
        idlePitch = Mathf.Clamp(idlePitch, 0.3f, 1.5f);
        redlinePitch = Mathf.Clamp(redlinePitch, 1.2f, 3.4f);
        upshiftDropFactor = Mathf.Clamp(upshiftDropFactor, 0.40f, 0.85f);
        coastRpmDropSpeed = Mathf.Clamp(coastRpmDropSpeed, 0.3f, 8f);
        coastPitchDropSpeed = Mathf.Clamp(coastPitchDropSpeed, 0.3f, 6f);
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

        if (useSounds)
        {
            if (carEngineSound != null)
            {
                carEngineSound.loop = true;
                if (!carEngineSound.isPlaying && carEngineSound.clip != null)
                    carEngineSound.Play();
            }

            if (tireScreechSound != null)
            {
                tireScreechSound.loop = true;
            }
        }
        else
        {
            StopAllSounds();
        }
    }

    float GetEffectiveMaxRpm()
    {
        if (carController != null && carController.maxRpm > 0)
            return carController.maxRpm;
        return Mathf.Max(3000f, maxEngineRpm);
    }

    float GetGearRatioSafe(int gearNumber, int maxGears)
    {
        int idx = Mathf.Clamp(gearNumber - 1, 0, Mathf.Max(0, maxGears - 1));
        if (idx < ReferenceGearRatios.Length)
            return ReferenceGearRatios[idx];
        return Mathf.Max(0.45f, ReferenceGearRatios[ReferenceGearRatios.Length - 1] * Mathf.Pow(0.84f, idx - (ReferenceGearRatios.Length - 1)));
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

        UpdateRpmAndGearShift();
        UpdateEngineAudio();
        UpdateScreechAudio();
    }

    void UpdateRpmAndGearShift()
    {
        float maxRpm = GetEffectiveMaxRpm();
        float idleRpm = Mathf.Clamp(idleEngineRpm, 400f, maxRpm * 0.35f);
        int maxGears = Mathf.Max(1, carController.numberOfGears);
        int gear = carController.currentGear;

        float speedKmh = 0f;
        float lateralSlip = 0f;

        if (carRigidbody != null)
        {
            Vector3 localVel = carController.transform.InverseTransformDirection(carRigidbody.linearVelocity);
            speedKmh = Mathf.Max(0f, Mathf.Abs(localVel.z) * 3.6f);
            lateralSlip = Mathf.Abs(localVel.x);
        }
        else
        {
            speedKmh = Mathf.Abs(carController.carSpeed);
        }

        if (lastGear == int.MinValue)
        {
            lastGear = gear;
        }

        if (gear != lastGear)
        {
            if (lastGear > 0 && gear > 0)
            {
                shiftCutTimer = Mathf.Clamp(carController.dctShiftTime, 0.04f, 0.25f);

                if (gear > lastGear)
                {
                    float ratioStep = GetGearRatioSafe(gear, maxGears) / Mathf.Max(0.1f, GetGearRatioSafe(lastGear, maxGears));
                    float ratioDrop = Mathf.Clamp(ratioStep * 1.02f, 0.58f, upshiftDropFactor);
                    float droppedRpm = currentRpm * ratioDrop;
                    shiftRpmFloor = Mathf.Clamp(droppedRpm, maxRpm * 0.45f, maxRpm * 0.76f);
                    currentRpm = Mathf.Min(currentRpm, Mathf.Max(shiftRpmFloor, currentRpm * ratioDrop));
                }
                else
                {
                    shiftRpmFloor = 0f;
                    float ratioUp = GetGearRatioSafe(gear, maxGears) / Mathf.Max(0.1f, GetGearRatioSafe(lastGear, maxGears));
                    currentRpm = Mathf.Clamp(Mathf.Max(currentRpm * ratioUp, maxRpm * 0.45f), idleRpm, maxRpm * 0.94f);
                }
            }

            lastGear = gear;
        }

        if (shiftCutTimer > 0f)
        {
            shiftCutTimer = Mathf.Max(0f, shiftCutTimer - Time.deltaTime);
            if (shiftCutTimer <= 0f)
            {
                shiftRpmFloor = 0f;
            }
        }

        bool fwdHeld = Input.GetKey(KeyCode.W);
        bool revHeld = Input.GetKey(KeyCode.S);
        bool throttleHeld = fwdHeld || revHeld;

        float gearRpmFromController = Mathf.Lerp(idleRpm, maxRpm * 0.98f, Mathf.Clamp01(carController.normalizedRpm));
        float targetRpm;

        if (gear == 0)
        {
            targetRpm = throttleHeld ? Mathf.Lerp(idleRpm, maxRpm * 0.62f, 0.75f) : idleRpm;
        }
        else if (gear == -1)
        {
            float revNorm = Mathf.Clamp01(speedKmh / Mathf.Max(10f, carController.maxReverseSpeed));
            targetRpm = Mathf.Lerp(idleRpm, maxRpm * 0.78f, revNorm);
        }
        else
        {
            if (!throttleHeld)
            {
                if (speedKmh <= 10f)
                {
                    targetRpm = idleRpm;
                }
                else
                {
                    float speedNorm = Mathf.Clamp01(speedKmh / Mathf.Max(30f, carController.maxSpeed));
                    float gearFactor = Mathf.Lerp(1.18f, 0.78f, (float)(gear - 1) / Mathf.Max(1, maxGears - 1));
                    float coastFloorRpm = Mathf.Lerp(idleRpm + 500f, maxRpm * 0.56f, speedNorm * gearFactor);
                    targetRpm = Mathf.Min(currentRpm, Mathf.Max(coastFloorRpm, gearRpmFromController * 0.75f));
                }
            }
            else
            {
                targetRpm = gearRpmFromController;

                if (shiftRpmFloor > 0f)
                {
                    targetRpm = Mathf.Max(targetRpm, shiftRpmFloor);
                }

                if (carController.isDrifting || carController.isTractionLocked)
                {
                    float driftBoost = Mathf.Clamp01(lateralSlip / 8f) * (maxRpm * 0.18f);
                    targetRpm = Mathf.Max(targetRpm, maxRpm * 0.52f + driftBoost);
                }
            }
        }

        targetRpm = Mathf.Clamp(targetRpm, idleRpm, maxRpm);

        float rate;
        if (shiftCutTimer > 0f)
        {
            rate = rpmDropSpeed * 1.4f;
        }
        else if (targetRpm > currentRpm)
        {
            rate = rpmClimbSpeed;
        }
        else if (!throttleHeld && gear > 0 && speedKmh > 10f)
        {
            rate = coastRpmDropSpeed;
        }
        else
        {
            rate = rpmDropSpeed;
        }

        currentRpm = Mathf.MoveTowards(currentRpm, targetRpm, rate * 1800f * Time.deltaTime);
    }

    void UpdateEngineAudio()
    {
        if (carEngineSound == null) return;

        try
        {
            carEngineSound.loop = true;
            if (!carEngineSound.isPlaying && carEngineSound.clip != null)
                carEngineSound.Play();

            float rpmNorm = Mathf.Clamp01(currentRpm / Mathf.Max(1000f, GetEffectiveMaxRpm()));
            bool throttleHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S);
            float shiftDip = shiftCutTimer > 0f ? -0.14f : 0f;
            float loadOffset = (throttleHeld ? 0.05f : 0f) + shiftDip;

            float targetPitch = Mathf.Clamp(Mathf.Lerp(idlePitch, redlinePitch, rpmNorm) + loadOffset, 0.3f, 3.4f);
            float pitchStepSpeed = shiftCutTimer > 0f ? 22f : (throttleHeld ? 8f : coastPitchDropSpeed);
            currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, Time.deltaTime * pitchStepSpeed);
            carEngineSound.pitch = Mathf.Clamp(currentPitch, 0.3f, 3.4f);

            float targetVolume = Mathf.Lerp(0.5f, 1.0f, rpmNorm) * initialEngineVolume * engineMaxVolume;
            if (shiftCutTimer > 0f) targetVolume *= 0.72f;
            float volSpeed = throttleHeld ? 12f : 4f;
            carEngineSound.volume = Mathf.Lerp(carEngineSound.volume, targetVolume, Time.deltaTime * volSpeed);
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