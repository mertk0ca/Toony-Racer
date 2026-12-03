/*
MESSAGE FROM CREATOR: This script was coded by Mena. You can use it in your games either these are commercial or
personal projects. You can even add or remove functions as you wish. However, you cannot sell copies of this
script by itself, since it is originally distributed as a free product.
I wish you the best for your project. Good luck!

P.S: If you need more cars, you can check my other vehicle assets on the Unity Asset Store, perhaps you could find
something useful for your game. Best regards, Mena.
*/

using System;
using UnityEngine;
using UnityEngine.UI;

public class PrometeoCarController : MonoBehaviour
{
    public enum GearState
    {
        Reverse = -1,
        Neutral = 0,
        Forward = 1
    }

    //CAR SETUP

    [Space(20)]
    [Space(10)]
    [Range(20, 220)]
    public int maxSpeed = 140;
    [Range(10, 120)]
    public int maxReverseSpeed = 45;
    [Range(1, 10)]
    public int accelerationMultiplier = 4;
    [Space(10)]
    [Range(10, 45)]
    public int maxSteeringAngle = 27;
    [Range(0.1f, 1f)]
    public float steeringSpeed = 0.5f;
    [Space(10)]
    [Range(100, 600)]
    public int brakeForce = 350;
    [Range(0.5f, 10f)]
    public float brakeBuildSpeed = 2.5f;
    [Range(0.25f, 0.9f)]
    public float brakeMinFactor = 0.55f;           // Yavas hizda frene basilinca inilebilecek min fren carpanı
    [Range(1, 10)]
    public float decelerationMultiplier = 2f;
    [Range(1, 10)]
    public int handbrakeDriftMultiplier = 4;
    [Space(10)]
    public Vector3 bodyMassCenter = new Vector3(0f, -0.35f, 0f);

    //GEARBOX (VITES AYARLARI)

    [Space(15)]
    [Space(5)]
    [Range(1, 10)]
    public int numberOfGears = 7;                  // Inspector'dan degistirilebilir ileri vites sayisi (varsayilan: 7)
    [Range(0.5f, 15f)]
    public float gearShiftSpeed = 4.5f;            // Vites gecis hizi (dusuk = daha uzun debriyaj/kesinti, yuksek = seri gecis)
    [Range(0.15f, 2.5f)]
    public float minTimeInGear = 0.95f;            // Tum viteslerde bir sonraki vitese gecmeden once minimum bekleme suresi (sn)
    [Range(0.8f, 3.0f)]
    public float midGearShiftDelay = 1.65f;        // 2, 3 ve 4. vitesler arasinda gecis bekleme/hiz farki carpani
    [Range(0.2f, 2.5f)]
    public float gearShiftTorqueBoost = 1.12f;     // Alt viteslerde cekis/ivmelenme farki
    public bool logGearChanges = true;             // Vites degisimlerini Console'a yazdir

    //GTA 5 FEEL (SIMPLE & CLEAN)

    [Space(15)]
    [Space(5)]
    [Range(0.8f, 3.0f)]
    public float roadGrip = 1.65f;                 // Normal yolda yere tutunma (el frenini etkilemez)
    public bool launchSpinEnabled = true;          // Kalkista pati ve duman acik/kapali
    [Range(4f, 35f)]
    public float launchSpinSpeed = 22f;            // Kalkis patisinin uzadigi hiz siniri (km/h)
    [Range(0.1f, 1.0f)]
    public float launchGrip = 0.26f;               // Kalkis suresi boyunca dusuk arka tutus
    [Range(0f, 3.5f)]
    public float launchSteerKick = 1.35f;          // Kalkista sag/sol yapinca drifte sokan yanal savurma gucu
    [Range(0f, 2500f)]
    public float launchSpinVisualSpeed = 1100f;    // Launch spin sirasinda arka tekerleklerin gorsel donus hizi (deg/s)
    [Range(0.5f, 12f)]
    public float launchBlendSpeed = 3.2f;          // Launch spin ile road grip arasindaki yumusak gecis hizi
    [Range(0f, 1f)]
    public float counterSteerAssist = 0.35f;       // Direksiyon birakildiginda arabayi toparlamaya yardimci karsi direksiyon gucu
    [Range(0.2f, 1.2f)]
    public float driftRearGripFloor = 0.42f;       // Drift sirasinda arka teker min tutus carpani (dusuk = daha kolay yanlama)
    [Range(20f, 75f)]
    public float maxDriftSlipAngleDeg = 42f;       // Arabanin toparlanabilir kaldigi kritik yan kayma acisi siniri (derece)
    [Range(0f, 15f)]
    public float slipAngleProtectionStrength = 8.5f; // Kritik aci asildiginda yanal savrulmayi sinirlama gucu
    [Range(0.6f, 3.5f)]
    public float maxDriftYawSpeed = 1.25f;         // Drift sirasinda izin verilen max donus (yaw) hizi (rad/s)
    [Range(0f, 12f)]
    public float antiSpinYawDamping = 8.5f;        // Spin siniri asildiginda donus ivmesini frenleme gucu
    [Range(0f, 25f)]
    public float driftSteerAngleBonus = 10f;       // Drift sirasinda direksiyonun yapabilecegi ek aci (derece)
    [Range(0.2f, 1f)]
    public float highSpeedSteerScale = 0.42f;      // Yuksek hizda direksiyon hareket carpanı (dusuk hizda 1.0)
    [Range(0.2f, 1.5f)]
    public float highSpeedDriftSteerScale = 1.2f;  // Yuksek hizda DRIFT sirasinda direksiyon aci carpani
    [Range(0.2f, 0.85f)]
    public float handbrakeGrip = 0.42f;            // El freni (Space) cekince arka teker tutusu
    [Range(0.05f, 1.5f)]
    public float handbrakeBrakeStrength = 0.22f;   // El freninin arabayi yavaslatma gucu (normal frenden belirgin sekilde zayif)
    [Range(0.8f, 4.5f)]
    public float handbrakeSpinLimit = 1.85f;       // El freninde spin onleyici max donus hizi

    //WHEELS

    public GameObject frontLeftMesh;
    public WheelCollider frontLeftCollider;
    [Space(10)]
    public GameObject frontRightMesh;
    public WheelCollider frontRightCollider;
    [Space(10)]
    public GameObject rearLeftMesh;
    public WheelCollider rearLeftCollider;
    [Space(10)]
    public GameObject rearRightMesh;
    public WheelCollider rearRightCollider;

    //PARTICLE SYSTEMS

    [Space(20)]
    [Space(10)]
    public bool useEffects = false;
    public ParticleSystem RLWParticleSystem;
    public ParticleSystem RRWParticleSystem;
    [Space(10)]
    public TrailRenderer RLWTireSkid;
    public TrailRenderer RRWTireSkid;

    //SPEED TEXT (UI)

    [Space(20)]
    [Space(10)]
    public bool useUI = false;
    public Text carSpeedText;

    //SOUNDS

    [Space(20)]
    [Space(10)]
    public bool useSounds = false;
    public AudioSource carEngineSound;
    public AudioSource tireScreechSound;
    float initialCarEngineSoundPitch;
    float initialCarEngineSoundVolume;
    float initialTireScreechVolume;
    float currentEnginePitch;

    //CONTROLS

    [Space(20)]
    [Space(10)]
    public bool useTouchControls = false;
    public GameObject throttleButton;
    PrometeoTouchInput throttlePTI;
    public GameObject reverseButton;
    PrometeoTouchInput reversePTI;
    public GameObject turnRightButton;
    PrometeoTouchInput turnRightPTI;
    public GameObject turnLeftButton;
    PrometeoTouchInput turnLeftPTI;
    public GameObject handbrakeButton;
    PrometeoTouchInput handbrakePTI;

    //CAR DATA

    [HideInInspector]
    public float carSpeed;
    [HideInInspector]
    public bool isDrifting;
    [HideInInspector]
    public bool isTractionLocked;
    [HideInInspector]
    public int currentGear = 1; // 1..numberOfGears ileri vites, 0 = N (Bos), -1 = R (Geri)
    [HideInInspector]
    public string currentGearLabel = "1";
    [HideInInspector]
    public float normalizedRpm = 0f; // 0.0 (rolanti) - 1.0 (redline)

    //PRIVATE VARIABLES

    Rigidbody carRigidbody;
    float steeringAxis;
    float throttleAxis;
    float brakeAxis;
    float brakeEntrySpeedKmh = -1f;
    float driftingAxis;
    float localVelocityZ;
    float localVelocityX;
    float bodySpeedKmh;
    float driftCapForwardSpeed = -1f;
    bool deceleratingCar;
    bool touchControlsSetup = false;
    bool steeringInputHeld = false;
    bool wasSlidingOrDrifting = false;
    bool isLaunchSpinning = false;
    float launchSpinDirection = 1f;
    float launchBlend = 0f;
    float postHandbrakeWheelspinTimer = 0f;
    float extraRearSpinAngle = 0f;
    float brakeVisualRollAngle = 0f;
    bool rearWheelsLocked = false;
    Quaternion lockedRearLeftLocalRot;
    Quaternion lockedRearRightLocalRot;

    int lastLoggedGear = int.MinValue;
    float gearShiftCooldownTimer = 0f;
    float gearShiftBlendTimer = 0f;
    float timeSpentInCurrentGear = 0f;
    float gearEntrySpeedKmh = 0f;
    float currentShiftDuration = 0.2f;
    float activeGearTorqueMultiplier = 1f;
    float[] gearMaxSpeeds;
    float[] forwardGearRatios;

    WheelFrictionCurve FLwheelFriction;
    float FLWinitialStiffness;
    WheelFrictionCurve FRwheelFriction;
    float FRWinitialStiffness;

    WheelFrictionCurve RLwheelFriction;
    float RLWextremumSlip;
    float RLWinitialStiffness;
    WheelFrictionCurve RRwheelFriction;
    float RRWextremumSlip;
    float RRWinitialStiffness;

    void OnValidate()
    {
        numberOfGears = Mathf.Clamp(numberOfGears, 1, 10);
        gearShiftSpeed = Mathf.Clamp(gearShiftSpeed, 0.5f, 15f);
        minTimeInGear = Mathf.Clamp(minTimeInGear, 0.15f, 2.5f);
        midGearShiftDelay = Mathf.Clamp(midGearShiftDelay, 0.8f, 3.0f);
        brakeMinFactor = Mathf.Clamp(brakeMinFactor, 0.25f, 0.9f);
        driftRearGripFloor = Mathf.Clamp(driftRearGripFloor, 0.2f, 1.2f);
        maxDriftSlipAngleDeg = Mathf.Clamp(maxDriftSlipAngleDeg, 20f, 75f);
        slipAngleProtectionStrength = Mathf.Clamp(slipAngleProtectionStrength, 0f, 15f);
        maxDriftYawSpeed = Mathf.Clamp(maxDriftYawSpeed, 0.6f, 3.5f);
        antiSpinYawDamping = Mathf.Clamp(antiSpinYawDamping, 0f, 12f);
        driftSteerAngleBonus = Mathf.Clamp(driftSteerAngleBonus, 0f, 25f);
        highSpeedDriftSteerScale = Mathf.Clamp(highSpeedDriftSteerScale, 0.2f, 1.5f);
        handbrakeBrakeStrength = Mathf.Clamp(handbrakeBrakeStrength, 0.05f, 1.5f);
        BuildGearRatios();
    }

    void Start()
    {
        BuildGearRatios();
        currentGear = 1;
        currentGearLabel = "1";
        timeSpentInCurrentGear = 0f;
        gearEntrySpeedKmh = 0f;
        activeGearTorqueMultiplier = CalculateTargetGearMultiplier();
        LogGearIfChanged(true);

        carRigidbody = GetComponent<Rigidbody>();
        if (carRigidbody != null)
        {
            carRigidbody.centerOfMass = bodyMassCenter;
            if (carRigidbody.interpolation == RigidbodyInterpolation.None)
            {
                carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        if (frontLeftCollider != null)
        {
            FLwheelFriction = frontLeftCollider.sidewaysFriction;
            FLWinitialStiffness = Mathf.Max(0.1f, FLwheelFriction.stiffness);
        }

        if (frontRightCollider != null)
        {
            FRwheelFriction = frontRightCollider.sidewaysFriction;
            FRWinitialStiffness = Mathf.Max(0.1f, FRwheelFriction.stiffness);
        }

        RLwheelFriction = rearLeftCollider.sidewaysFriction;
        RLWextremumSlip = RLwheelFriction.extremumSlip;
        RLWinitialStiffness = Mathf.Max(0.1f, RLwheelFriction.stiffness);

        RRwheelFriction = rearRightCollider.sidewaysFriction;
        RRWextremumSlip = RRwheelFriction.extremumSlip;
        RRWinitialStiffness = Mathf.Max(0.1f, RRwheelFriction.stiffness);

        if (carEngineSound != null)
        {
            initialCarEngineSoundPitch = Mathf.Max(0.5f, carEngineSound.pitch);
            initialCarEngineSoundVolume = Mathf.Max(0.1f, carEngineSound.volume);
            currentEnginePitch = initialCarEngineSoundPitch;
            carEngineSound.loop = true;
        }

        if (tireScreechSound != null)
        {
            initialTireScreechVolume = Mathf.Max(0.1f, tireScreechSound.volume);
            tireScreechSound.loop = true;
        }

        if (useUI) InvokeRepeating("CarSpeedUI", 0f, 0.1f);
        else if (carSpeedText != null) carSpeedText.text = "0";

        if (useSounds)
        {
            if (carEngineSound != null && !carEngineSound.isPlaying)
                carEngineSound.Play();
            InvokeRepeating("CarSounds", 0f, 0.05f);
        }
        else
        {
            if (carEngineSound != null) carEngineSound.Stop();
            if (tireScreechSound != null) tireScreechSound.Stop();
        }

        if (!useEffects)
        {
            if (RLWParticleSystem != null) RLWParticleSystem.Stop();
            if (RRWParticleSystem != null) RRWParticleSystem.Stop();
            if (RLWTireSkid != null) RLWTireSkid.emitting = false;
            if (RRWTireSkid != null) RRWTireSkid.emitting = false;
        }

        if (useTouchControls && throttleButton != null && reverseButton != null &&
            turnRightButton != null && turnLeftButton != null && handbrakeButton != null)
        {
            throttlePTI = throttleButton.GetComponent<PrometeoTouchInput>();
            reversePTI = reverseButton.GetComponent<PrometeoTouchInput>();
            turnLeftPTI = turnLeftButton.GetComponent<PrometeoTouchInput>();
            turnRightPTI = turnRightButton.GetComponent<PrometeoTouchInput>();
            handbrakePTI = handbrakeButton.GetComponent<PrometeoTouchInput>();
            touchControlsSetup = true;
        }
    }

    void BuildGearRatios()
    {
        int gears = Mathf.Clamp(numberOfGears, 1, 10);
        forwardGearRatios = new float[gears];
        gearMaxSpeeds = new float[gears];

        // 5 ve 6. viteslere daha genis hiz araligi ve yuksek oran ver; 7. vitesi gec ulasilan son hiz vitesi yap
        float[] weightCurve = new float[gears];
        float totalWeight = 0f;
        for (int i = 0; i < gears; i++)
        {
            int gearNum = i + 1;
            if (gearNum == 1)
            {
                weightCurve[i] = 0.72f;
            }
            else if (gearNum == 2 || gearNum == 3 || gearNum == 4)
            {
                weightCurve[i] = 1.18f;
            }
            else if (gearNum == 5)
            {
                weightCurve[i] = 1.45f;
            }
            else if (gearNum == 6)
            {
                weightCurve[i] = 1.50f;
            }
            else if (gearNum == gears)
            {
                // Son vites (7. vites) gec ulasilir ve yuksek hiz icindir
                weightCurve[i] = 0.68f;
            }
            else
            {
                weightCurve[i] = 1.05f;
            }
            totalWeight += weightCurve[i];
        }

        float accumulatedSpeed = 0f;
        for (int i = 0; i < gears; i++)
        {
            float t = gears == 1 ? 0f : (float)i / (gears - 1);
            float slice = (weightCurve[i] / Mathf.Max(0.01f, totalWeight)) * maxSpeed;
            accumulatedSpeed += slice;
            gearMaxSpeeds[i] = (i == gears - 1) ? maxSpeed : Mathf.Min(maxSpeed, accumulatedSpeed);

            int gearNum = i + 1;
            float baseRatio = Mathf.Lerp(1.16f, 0.78f, Mathf.Pow(t, 0.85f));
            if (gearNum == 2 || gearNum == 3 || gearNum == 4)
            {
                baseRatio *= 0.88f;
            }
            else if (gearNum == 5)
            {
                baseRatio *= 1.18f;
            }
            else if (gearNum == 6)
            {
                baseRatio *= 1.22f;
            }
            else if (gearNum == gears)
            {
                baseRatio *= 0.78f;
            }
            forwardGearRatios[i] = baseRatio;
        }

        for (int i = 1; i < gears; i++)
        {
            if (gearMaxSpeeds[i] <= gearMaxSpeeds[i - 1] + 7f)
            {
                gearMaxSpeeds[i] = Mathf.Min(maxSpeed, gearMaxSpeeds[i - 1] + 7f);
            }
        }
        gearMaxSpeeds[gears - 1] = maxSpeed;
    }

    float GetGearMinSpeed(int gearIndex)
    {
        if (gearIndex <= 0 || gearMaxSpeeds == null) return 0f;
        return gearMaxSpeeds[Mathf.Clamp(gearIndex - 1, 0, gearMaxSpeeds.Length - 1)];
    }

    float GetGearMaxSpeed(int gearIndex)
    {
        if (gearMaxSpeeds == null || gearMaxSpeeds.Length == 0) return maxSpeed;
        return gearMaxSpeeds[Mathf.Clamp(gearIndex, 0, gearMaxSpeeds.Length - 1)];
    }

    void UpdateGearState(bool fwdHeld, bool revHeld)
    {
        int maxGears = Mathf.Clamp(numberOfGears, 1, 10);
        if (forwardGearRatios == null || forwardGearRatios.Length != maxGears ||
            gearMaxSpeeds == null || gearMaxSpeeds.Length != maxGears ||
            Mathf.Abs(gearMaxSpeeds[maxGears - 1] - maxSpeed) > 0.5f)
        {
            BuildGearRatios();
        }

        float shiftRate = Mathf.Clamp(gearShiftSpeed, 0.5f, 15f);
        currentShiftDuration = Mathf.Clamp(1.35f / shiftRate, 0.1f, 0.85f);

        if (gearShiftCooldownTimer > 0f)
        {
            gearShiftCooldownTimer = Mathf.Max(0f, gearShiftCooldownTimer - Time.deltaTime);
        }

        if (gearShiftBlendTimer > 0f)
        {
            gearShiftBlendTimer = Mathf.Max(0f, gearShiftBlendTimer - Time.deltaTime);
        }

        timeSpentInCurrentGear += Time.deltaTime;

        // Drift / yan kayma sirasinda aracin burnu yana dondugu icin localVelocityZ dusse bile
        // arac toplam yer hizini korur ve 1. vitese atmamalidir.
        float totalSpeedKmh = carRigidbody != null ? carRigidbody.linearVelocity.magnitude * 3.6f : bodySpeedKmh;
        bool isSidewaysSlipping = Mathf.Abs(localVelocityX) > 2.2f && totalSpeedKmh > 18f;
        bool activelyDriftingOrSliding = isDrifting || isTractionLocked || isSidewaysSlipping || driftingAxis > 0.05f;

        float speedForGear = activelyDriftingOrSliding
            ? Mathf.Max(bodySpeedKmh, totalSpeedKmh)
            : Mathf.Max(0f, bodySpeedKmh);

        int previousGear = currentGear;

        if (revHeld && localVelocityZ <= 0.6f && !activelyDriftingOrSliding)
        {
            currentGear = -1;
            currentGearLabel = "R";
        }
        else if (!fwdHeld && !revHeld && speedForGear < 0.8f && Mathf.Abs(localVelocityZ) < 0.25f)
        {
            currentGear = 0;
            currentGearLabel = "N";
        }
        else if (fwdHeld || currentGear > 0 || localVelocityZ > 0.6f || activelyDriftingOrSliding)
        {
            if (isLaunchSpinning && speedForGear < Mathf.Max(launchSpinSpeed, GetGearMaxSpeed(0) * 0.85f))
            {
                currentGear = 1;
            }
            else if (currentGear <= 0)
            {
                currentGear = 1;
            }
            else if (!activelyDriftingOrSliding && gearShiftCooldownTimer <= 0f)
            {
                int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
                float gearMaxSpd = GetGearMaxSpeed(idx);
                float upshiftThreshold = gearMaxSpd * 0.97f;
                float downshiftThreshold = idx > 0 ? GetGearMinSpeed(idx) * 0.72f : -1f;

                // Tum viteslerde ayni bekleme suresi (yuksek viteslerde de dusuk vitesler kadar bekler)
                bool isMidGearTransition = (currentGear == 2 || currentGear == 3 || currentGear == 4);
                float midDelayMult = isMidGearTransition ? midGearShiftDelay : 1f;
                float dynamicHoldTime = Mathf.Max(minTimeInGear, currentShiftDuration * 1.4f) * midDelayMult;

                float speedGainedInGear = speedForGear - gearEntrySpeedKmh;
                float minSpeedGain = ((float)maxSpeed / maxGears) * (isMidGearTransition ? 0.62f : 0.45f);

                bool canUpshift = timeSpentInCurrentGear >= dynamicHoldTime &&
                                  speedGainedInGear >= minSpeedGain &&
                                  speedForGear >= upshiftThreshold;

                if (currentGear < maxGears && canUpshift)
                {
                    currentGear++;
                    gearShiftCooldownTimer = Mathf.Max(currentShiftDuration * 1.35f, dynamicHoldTime * 0.9f);
                }
                else if (currentGear > 1 && speedForGear <= downshiftThreshold && timeSpentInCurrentGear >= 0.2f)
                {
                    currentGear--;
                    gearShiftCooldownTimer = currentShiftDuration * 0.9f;
                }
            }

            currentGear = Mathf.Clamp(currentGear, 1, maxGears);
            currentGearLabel = currentGear.ToString();
        }

        if (currentGear != previousGear)
        {
            timeSpentInCurrentGear = 0f;
            gearEntrySpeedKmh = speedForGear;
            gearShiftBlendTimer = currentShiftDuration;
            LogGearIfChanged(false);
        }

        UpdateNormalizedRpm(speedForGear, fwdHeld, revHeld);

        float targetMultiplier = CalculateTargetGearMultiplier();
        activeGearTorqueMultiplier = Mathf.MoveTowards(
            activeGearTorqueMultiplier,
            targetMultiplier,
            Time.deltaTime * shiftRate * 3.0f
        );
    }

    void UpdateNormalizedRpm(float speedForGear, bool fwdHeld, bool revHeld)
    {
        float targetRpm = 0f;

        if (currentGear == 0)
        {
            targetRpm = (fwdHeld || revHeld) ? 0.45f : 0.08f;
        }
        else if (currentGear == -1)
        {
            targetRpm = Mathf.Clamp01(Mathf.Abs(localVelocityZ * 3.6f) / Mathf.Max(10f, maxReverseSpeed));
        }
        else
        {
            int idx = Mathf.Clamp(currentGear - 1, 0, Mathf.Clamp(numberOfGears, 1, 10) - 1);
            float prevMax = idx == 0 ? 0f : GetGearMaxSpeed(idx - 1);
            float curMax = Mathf.Max(prevMax + 4f, GetGearMaxSpeed(idx));
            float minSpd = Mathf.Min(prevMax * 0.65f, gearEntrySpeedKmh * 0.85f);
            float speedBasedRpm = Mathf.Clamp01((speedForGear - minSpd) / Mathf.Max(4f, curMax - minSpd));

            float gearHoldTarget = (currentGear == 2 || currentGear == 3 || currentGear == 4)
                ? minTimeInGear * midGearShiftDelay * 1.25f
                : minTimeInGear * 1.35f;
            float timeBasedRpm = Mathf.Clamp01(timeSpentInCurrentGear / Mathf.Max(0.3f, gearHoldTarget));
            float rawGearRpm = Mathf.Lerp(speedBasedRpm, Mathf.Max(speedBasedRpm, timeBasedRpm * 0.92f), 0.35f);

            if (isLaunchSpinning && fwdHeld)
            {
                rawGearRpm = Mathf.Max(rawGearRpm, 0.78f);
            }

            if (gearShiftBlendTimer > 0f)
            {
                rawGearRpm *= 0.58f;
            }

            targetRpm = rawGearRpm;
        }

        float rpmResponse = gearShiftBlendTimer > 0f ? 15f : 9f;
        normalizedRpm = Mathf.Lerp(normalizedRpm, targetRpm, Time.deltaTime * rpmResponse);
    }

    float CalculateTargetGearMultiplier()
    {
        int maxGears = Mathf.Clamp(numberOfGears, 1, 10);
        if (forwardGearRatios == null || forwardGearRatios.Length != maxGears)
        {
            BuildGearRatios();
        }

        if (currentGear == -1)
        {
            return 1.3f;
        }

        if (currentGear == 0)
        {
            return 0f;
        }

        if (gearShiftBlendTimer > 0f)
        {
            float shiftProgress = 1f - (gearShiftBlendTimer / Mathf.Max(0.01f, currentShiftDuration));
            if (shiftProgress < 0.65f)
            {
                return 0.05f;
            }
            return 0.45f;
        }

        int index = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
        float ratio = forwardGearRatios[index];

        float torqueBand;
        if (normalizedRpm < 0.25f)
        {
            torqueBand = Mathf.Lerp(0.85f, 1.05f, normalizedRpm / 0.25f);
        }
        else if (normalizedRpm < 0.80f)
        {
            torqueBand = Mathf.Lerp(1.05f, 1.14f, (normalizedRpm - 0.25f) / 0.55f);
        }
        else
        {
            torqueBand = Mathf.Lerp(1.14f, 0.50f, (normalizedRpm - 0.80f) / 0.20f);
        }

        float lowGearWeight = 1f - ((float)index / Mathf.Max(1, maxGears - 1));
        float boostScale = Mathf.Lerp(0.88f, gearShiftTorqueBoost, lowGearWeight);

        return ratio * torqueBand * boostScale;
    }

    void LogGearIfChanged(bool force)
    {
        if (!logGearChanges) return;
        if (force || currentGear != lastLoggedGear)
        {
            lastLoggedGear = currentGear;
            string gearText = currentGear == -1 ? "R (Geri Vites)"
                : currentGear == 0 ? "N (Bos Vites)"
                : $"Vites {currentGear} / {Mathf.Clamp(numberOfGears, 1, 10)} (Ileri)";
            Debug.Log($"[Vites] {gearText} | Hiz: {bodySpeedKmh:0.0} km/h");
        }
    }

    float GetCurrentGearTorqueMultiplier()
    {
        return activeGearTorqueMultiplier;
    }

    void Update()
    {
        float avgFrontRpm = (frontLeftCollider.rpm + frontRightCollider.rpm) * 0.5f;
        carSpeed = (2 * Mathf.PI * frontLeftCollider.radius * avgFrontRpm * 60) / 1000f;
        localVelocityX = transform.InverseTransformDirection(carRigidbody.linearVelocity).x;
        localVelocityZ = transform.InverseTransformDirection(carRigidbody.linearVelocity).z;
        bodySpeedKmh = Mathf.Max(0f, localVelocityZ * 3.6f);

        if (postHandbrakeWheelspinTimer > 0f)
        {
            postHandbrakeWheelspinTimer = Mathf.Max(0f, postHandbrakeWheelspinTimer - Time.deltaTime);
        }

        bool fwdHeld = false;
        bool revHeld = false;
        bool hbHeld = false;

        if (useTouchControls && touchControlsSetup)
        {
            steeringInputHeld = turnLeftPTI.buttonPressed || turnRightPTI.buttonPressed;
            if (turnLeftPTI.buttonPressed) TurnLeft();
            if (turnRightPTI.buttonPressed) TurnRight();

            fwdHeld = throttlePTI.buttonPressed;
            revHeld = reversePTI.buttonPressed;
            hbHeld = handbrakePTI.buttonPressed;

            UpdateGearState(fwdHeld, revHeld);

            if (fwdHeld)
            {
                CancelInvoke("DecelerateCar");
                deceleratingCar = false;
                ReleaseBrakes();
                GoForward();
            }
            else if (revHeld)
            {
                CancelInvoke("DecelerateCar");
                deceleratingCar = false;
                if (localVelocityZ > 0.6f)
                {
                    if (throttleAxis > 0f) throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, Time.deltaTime * 12f);
                    ThrottleOff();
                    Brakes();
                }
                else
                {
                    ReleaseBrakes();
                    GoReverse();
                }
            }
            else
            {
                ReleaseBrakes();
                ThrottleOff();
            }

            if (hbHeld) { CancelInvoke("DecelerateCar"); deceleratingCar = false; Handbrake(); }
            else RecoverTraction();

            if (!fwdHeld && !revHeld && !hbHeld && !deceleratingCar)
            {
                InvokeRepeating("DecelerateCar", 0f, 0.1f);
                deceleratingCar = true;
            }
            if (!steeringInputHeld) ResetSteeringAngle();
        }
        else
        {
            steeringInputHeld = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D);
            if (Input.GetKey(KeyCode.A)) TurnLeft();
            if (Input.GetKey(KeyCode.D)) TurnRight();

            fwdHeld = Input.GetKey(KeyCode.W);
            revHeld = Input.GetKey(KeyCode.S);
            hbHeld = Input.GetKey(KeyCode.Space);

            UpdateGearState(fwdHeld, revHeld);

            if (fwdHeld)
            {
                CancelInvoke("DecelerateCar");
                deceleratingCar = false;
                ReleaseBrakes();
                GoForward();
            }
            else if (revHeld)
            {
                CancelInvoke("DecelerateCar");
                deceleratingCar = false;
                if (localVelocityZ > 0.6f)
                {
                    if (throttleAxis > 0f) throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, Time.deltaTime * 12f);
                    ThrottleOff();
                    Brakes();
                }
                else
                {
                    ReleaseBrakes();
                    GoReverse();
                }
            }
            else
            {
                ReleaseBrakes();
                ThrottleOff();
            }

            if (hbHeld) { CancelInvoke("DecelerateCar"); deceleratingCar = false; Handbrake(); }
            if (Input.GetKeyUp(KeyCode.Space)) RecoverTraction();

            if (!fwdHeld && !revHeld && !hbHeld && !deceleratingCar)
            {
                InvokeRepeating("DecelerateCar", 0f, 0.1f);
                deceleratingCar = true;
            }
            if (!steeringInputHeld) ResetSteeringAngle();
        }

        // Duman ve lastik izi durumunu guncelle
        bool throttleActive = fwdHeld || revHeld;

        float absSpd = Mathf.Max(bodySpeedKmh, Mathf.Abs(carSpeed) * 0.65f);
        bool inActiveDriftContext = isDrifting || isTractionLocked || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f;
        float driftSlipThreshold = (inActiveDriftContext && throttleActive && steeringInputHeld) ? 1.2f : 4.2f;
        bool slidingAfterDrift = !isTractionLocked && absSpd > 5f && (postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || Mathf.Abs(localVelocityX) > driftSlipThreshold);

        if (!throttleActive && !isTractionLocked && !slidingAfterDrift)
        {
            isLaunchSpinning = false;
            isDrifting = false;
        }
        else if (slidingAfterDrift)
        {
            isDrifting = true;
        }

        bool currentlySlidingOrDrifting = isDrifting || isTractionLocked;

        // Sadece launch spin bittikten sonraki driftlerde ileri hizin daha da artmasini sinirla
        if (currentlySlidingOrDrifting && !isLaunchSpinning && carRigidbody != null && localVelocityZ > 2f)
        {
            Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            if (driftCapForwardSpeed < 0f)
            {
                driftCapForwardSpeed = localVel.z;
            }
            else if (localVel.z > driftCapForwardSpeed)
            {
                localVel.z = Mathf.MoveTowards(localVel.z, driftCapForwardSpeed, Time.deltaTime * 18f);
                carRigidbody.linearVelocity = transform.TransformDirection(localVel);
            }
        }
        else
        {
            driftCapForwardSpeed = -1f;
        }

        // Yuksek hizda (drift disi) direksiyon kirarken ileri hizdaki kaybi kismen dengeler
        if (!currentlySlidingOrDrifting && steeringInputHeld && carRigidbody != null && absSpd > 65f && localVelocityZ > 15f)
        {
            Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float highSpeedFactor = Mathf.Clamp01((absSpd - 65f) / Mathf.Max(20f, maxSpeed - 65f));
            float forwardKeepBoost = highSpeedFactor * 2.2f * Mathf.Abs(steeringAxis);
            localVel.z += forwardKeepBoost * Time.deltaTime;
            carRigidbody.linearVelocity = transform.TransformDirection(localVel);
        }

        // Driftten cikis aninda direksiyon acisini ani koparmadan mevcut teker acisiyla esitle
        if (wasSlidingOrDrifting && !currentlySlidingOrDrifting && frontLeftCollider != null)
        {
            float activeMaxAngle = Mathf.Max(1f, GetEffectiveMaxSteerAngle());
            steeringAxis = Mathf.Clamp(frontLeftCollider.steerAngle / activeMaxAngle, -1f, 1f);
        }
        wasSlidingOrDrifting = currentlySlidingOrDrifting;

        ApplyCounterSteerAssist();
        ResetFrontDriftGrip();
        ApplySlipAngleProtection();
        ApplyAntiSpinYawControl();

        // Drift aktif degilse ve direksiyon inputu gelmiyorsa tekerlekleri yumusakca 0'a (duz konuma) cek
        if (!steeringInputHeld && !currentlySlidingOrDrifting)
        {
            float axisReturnSpeed = Time.deltaTime * (4.2f + steeringSpeed * 5.5f);
            steeringAxis = Mathf.MoveTowards(steeringAxis, 0f, axisReturnSpeed);

            float maxDegPerSec = GetEffectiveMaxSteerAngle() * (1.35f + steeringSpeed * 2.8f);
            float targetAngle = steeringAxis * GetEffectiveMaxSteerAngle();
            float nextLeftAngle = Mathf.MoveTowards(frontLeftCollider.steerAngle, targetAngle, maxDegPerSec * Time.deltaTime);
            float nextRightAngle = Mathf.MoveTowards(frontRightCollider.steerAngle, targetAngle, maxDegPerSec * Time.deltaTime);

            float smoothRate = Mathf.Clamp01(Time.deltaTime * (4.5f + steeringSpeed * 6f));
            frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, nextLeftAngle, smoothRate);
            frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, nextRightAngle, smoothRate);

            if (Mathf.Abs(frontLeftCollider.steerAngle) < 0.03f && Mathf.Abs(steeringAxis) < 0.01f)
            {
                frontLeftCollider.steerAngle = 0f;
                frontRightCollider.steerAngle = 0f;
                steeringAxis = 0f;
            }
        }

        // El frenindeyken spin onleyici donus hizi siniri
        if (carRigidbody != null && isTractionLocked)
        {
            Vector3 angVel = carRigidbody.angularVelocity;
            angVel.y = Mathf.Clamp(angVel.y, -handbrakeSpinLimit, handbrakeSpinLimit);
            carRigidbody.angularVelocity = angVel;
        }

        // Gorsel arka teker donusu sadece launch spin veya bosluktan cikis wheelspin durumuna bagli kalsin
        if (!isTractionLocked && isLaunchSpinning && launchSpinVisualSpeed > 0f)
        {
            extraRearSpinAngle = (extraRearSpinAngle + launchSpinDirection * launchSpinVisualSpeed * Time.deltaTime) % 360f;
        }
        else
        {
            extraRearSpinAngle = 0f;
        }

        // Fren sirasinda arka tekerlerin kilitlenmis/surunen goruntusu yerine hizla uyumlu akici donmesini sagla
        if (!isTractionLocked && brakeAxis > 0.01f && Mathf.Abs(localVelocityZ) > 0.4f && rearLeftCollider != null)
        {
            float radius = Mathf.Max(0.05f, rearLeftCollider.radius);
            float angularVelRadPerSec = localVelocityZ / radius;
            float degPerSec = angularVelRadPerSec * Mathf.Rad2Deg;
            brakeVisualRollAngle = (brakeVisualRollAngle + degPerSec * Time.deltaTime) % 360f;
        }
        else
        {
            brakeVisualRollAngle = 0f;
        }

        AnimateWheelMeshes();
        DriftCarPS();
    }

    void ResetFrontDriftGrip()
    {
        if (frontLeftCollider != null)
        {
            FLwheelFriction.stiffness = FLWinitialStiffness;
            frontLeftCollider.sidewaysFriction = FLwheelFriction;
        }

        if (frontRightCollider != null)
        {
            FRwheelFriction.stiffness = FRWinitialStiffness;
            frontRightCollider.sidewaysFriction = FRwheelFriction;
        }
    }

    void ApplySlipAngleProtection()
    {
        if (carRigidbody == null || slipAngleProtectionStrength <= 0f) return;

        float forwardMag = Mathf.Max(0.25f, Mathf.Abs(localVelocityZ));
        float totalSpeed = carRigidbody.linearVelocity.magnitude;
        if (totalSpeed < 3.5f) return;

        // Aracin burnu ile hareket vektoru arasindaki kayma acisi (derece)
        float slipAngleDeg = Mathf.Atan2(Mathf.Abs(localVelocityX), forwardMag) * Mathf.Rad2Deg;

        // El freni (Space) cekiliyken drifte girisi bogmamak icin esigi esnet ve koruma gucunu azalt
        float angleBonusDuringHandbrake = isTractionLocked ? 14f : 0f;
        float strengthMult = isTractionLocked ? 0.25f : 1f;

        float maxAllowedAngle = Mathf.Clamp(maxDriftSlipAngleDeg + angleBonusDuringHandbrake, 20f, 85f);
        if (slipAngleDeg <= maxAllowedAngle) return;

        float excessRatio = Mathf.Clamp01((slipAngleDeg - maxAllowedAngle) / 28f);
        float dampingFactor = Mathf.Clamp01(Time.deltaTime * slipAngleProtectionStrength * strengthMult * (0.45f + excessRatio * 1.15f));

        // Kritik aciyi asan yanal savrulma hizini (localVelocityX) ve savrulma donusunu frenle
        Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
        float allowedLateralSpeed = Mathf.Tan(maxAllowedAngle * Mathf.Deg2Rad) * Mathf.Max(0.5f, localVel.z);
        float targetLateralVel = Mathf.Clamp(localVel.x, -allowedLateralSpeed, allowedLateralSpeed);
        localVel.x = Mathf.Lerp(localVel.x, targetLateralVel, dampingFactor);
        carRigidbody.linearVelocity = transform.TransformDirection(localVel);

        Vector3 angVel = carRigidbody.angularVelocity;
        angVel.y = Mathf.Lerp(angVel.y, 0f, dampingFactor * 0.75f);
        carRigidbody.angularVelocity = angVel;
    }

    void ApplyAntiSpinYawControl()
    {
        if (carRigidbody == null || antiSpinYawDamping <= 0f) return;

        float totalSpeedKmh = carRigidbody.linearVelocity.magnitude * 3.6f;
        bool driftingOrSliding = isDrifting || isTractionLocked || Mathf.Abs(localVelocityX) > 4.2f;
        if (!driftingOrSliding || totalSpeedKmh < 12f) return;

        float yawLimit = isTractionLocked ? handbrakeSpinLimit : Mathf.Max(0.6f, maxDriftYawSpeed);
        Vector3 angVel = carRigidbody.angularVelocity;
        if (Mathf.Abs(angVel.y) > yawLimit)
        {
            float targetYaw = Mathf.Clamp(angVel.y, -yawLimit, yawLimit);
            angVel.y = Mathf.Lerp(angVel.y, targetYaw, Mathf.Clamp01(Time.deltaTime * antiSpinYawDamping));
            carRigidbody.angularVelocity = angVel;
        }
    }

    bool IsDriftSteerActive()
    {
        return isDrifting || isTractionLocked;
    }

    float GetEffectiveMaxSteerAngle()
    {
        float baseMax = maxSteeringAngle;
        if (IsDriftSteerActive())
        {
            baseMax += Mathf.Clamp(driftSteerAngleBonus, 0f, 25f);
        }
        return baseMax * GetSpeedSteerMultiplier();
    }

    float GetSpeedSteerMultiplier()
    {
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed));
        if (IsDriftSteerActive())
        {
            float driftScale = Mathf.Clamp(highSpeedDriftSteerScale, 0.2f, 1.5f);
            return Mathf.Lerp(1f, driftScale, speedRatio);
        }

        float normalScale = Mathf.Clamp(highSpeedSteerScale, 0.2f, 1f);
        return Mathf.Lerp(1f, normalScale, speedRatio);
    }

    void ApplySteerAngle()
    {
        bool driftActive = IsDriftSteerActive();
        float minRate = driftActive ? 0.95f : 0.55f;
        float effectiveRate = Mathf.Clamp01(steeringSpeed * Mathf.Lerp(1.25f, minRate, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed))));
        float angle = steeringAxis * GetEffectiveMaxSteerAngle();

        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, angle, effectiveRate);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, angle, effectiveRate);
    }

    void ApplyCounterSteerAssist()
    {
        // Oyuncu viraja donus girdisi veriyorsa tekerlek acisina mudahale etme;
        // sadece direksiyon birakildiginda hafif toparlama destegi ver.
        if (steeringInputHeld || counterSteerAssist <= 0f || frontLeftCollider == null || frontRightCollider == null) return;

        float absSpd = bodySpeedKmh;
        bool activelyDrifting = absSpd > 4f && (isDrifting || isTractionLocked);
        if (!activelyDrifting) return;

        float effectiveMaxAngle = GetEffectiveMaxSteerAngle();
        float highSpeedFactor = Mathf.Clamp01(absSpd / Mathf.Max(40f, maxSpeed));
        float slipNorm = Mathf.Clamp(localVelocityX / 8.5f, -1f, 1f);
        float counterAngle = slipNorm * effectiveMaxAngle * (counterSteerAssist * 0.75f);

        float playerAngle = steeringAxis * effectiveMaxAngle;
        float targetAngle = Mathf.Clamp(playerAngle + counterAngle, -effectiveMaxAngle, effectiveMaxAngle);
        float blendFactor = Mathf.Clamp01(steeringSpeed * Mathf.Lerp(1.6f, 0.9f, highSpeedFactor) * (0.35f + counterSteerAssist));

        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, targetAngle, blendFactor);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, targetAngle, blendFactor);
    }

    void ApplyNormalAndLaunchGrip()
    {
        if (isTractionLocked)
        {
            isLaunchSpinning = false;
            launchBlend = Mathf.MoveTowards(launchBlend, 0f, launchBlendSpeed * 2f * Time.deltaTime);
            return;
        }

        float absSpeed = bodySpeedKmh;
        bool throttleHeld = useTouchControls && touchControlsSetup
          ? (throttlePTI.buttonPressed || reversePTI.buttonPressed)
          : (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S));

        bool reverseHeld = useTouchControls && touchControlsSetup
          ? reversePTI.buttonPressed
          : Input.GetKey(KeyCode.S);

        bool inPostHandbrakeWheelspin = launchSpinEnabled && postHandbrakeWheelspinTimer > 0f && absSpeed < Mathf.Max(launchSpinSpeed * 2.5f, 65f);
        bool inLaunch = launchSpinEnabled && ((throttleHeld && absSpeed > 0.25f && absSpeed < launchSpinSpeed) || inPostHandbrakeWheelspin);
        bool steeringDuringLaunch = inLaunch && Mathf.Abs(steeringAxis) > 0.15f;

        isLaunchSpinning = inLaunch;
        if (inLaunch)
        {
            launchSpinDirection = (reverseHeld || localVelocityZ < -0.5f) ? -1f : 1f;
        }

        // W veya S basilmadiginda blend degerini hizla sifirla
        float targetBlend = inLaunch ? 1f : 0f;
        float blendRate = throttleHeld ? launchBlendSpeed : launchBlendSpeed * 4f;
        launchBlend = Mathf.MoveTowards(launchBlend, targetBlend, blendRate * Time.deltaTime);

        float activeLaunchGrip = steeringDuringLaunch ? Mathf.Max(0.08f, launchGrip * 0.65f) : launchGrip;
        float targetGrip = Mathf.Lerp(roadGrip, activeLaunchGrip, launchBlend);

        if (throttleHeld && launchBlend > 0.02f && steeringDuringLaunch && launchSteerKick > 0f && carRigidbody != null)
        {
            float dirSign = localVelocityZ < -0.5f ? -1f : 1f;
            float blendedKick = launchSteerKick * launchBlend;

            carRigidbody.AddTorque(transform.up * (steeringAxis * blendedKick * dirSign * 1.65f), ForceMode.Acceleration);
        }

        if (inLaunch && Mathf.Abs(throttleAxis) > 0.1f)
        {
            float spinTorque = accelerationMultiplier * 52f * GetCurrentGearTorqueMultiplier() * Mathf.Sign(throttleAxis);
            rearLeftCollider.motorTorque = spinTorque;
            rearRightCollider.motorTorque = spinTorque;
        }

        // Araba duz giderken aktif olmaz; el freni cekilmisken veya drift halindeyken
        // gaz + direksiyon ile dusuk acili kaymayi korur
        bool alreadyDriftingOrPostHandbrake = isDrifting || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f;
        bool sustainingDriftSlip = alreadyDriftingOrPostHandbrake && throttleHeld && steeringInputHeld && absSpeed > 8f && Mathf.Abs(localVelocityX) > 1.2f;
        bool slidingAfterHandbrakeOrSevereSlip = absSpeed > 5f && (postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || Mathf.Abs(localVelocityX) > 4.2f);
        isDrifting = sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip || (throttleHeld && inLaunch);

        float effectiveRearGrip = targetGrip;
        if ((sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) && !inLaunch)
        {
            effectiveRearGrip = Mathf.Max(targetGrip, Mathf.Clamp(driftRearGripFloor, 0.2f, 1.2f));
        }

        RLwheelFriction.stiffness = RLWinitialStiffness * effectiveRearGrip;
        RLwheelFriction.extremumSlip = RLWextremumSlip * Mathf.Lerp(1f, 1.75f, Mathf.Max(launchBlend, (sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) ? 0.55f : 0f));
        rearLeftCollider.sidewaysFriction = RLwheelFriction;

        RRwheelFriction.stiffness = RRWinitialStiffness * effectiveRearGrip;
        RRwheelFriction.extremumSlip = RRWextremumSlip * Mathf.Lerp(1f, 1.75f, Mathf.Max(launchBlend, (sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) ? 0.55f : 0f));
        rearRightCollider.sidewaysFriction = RRwheelFriction;
    }

    public void CarSpeedUI()
    {
        if (useUI && carSpeedText != null)
        {
            try { carSpeedText.text = Mathf.RoundToInt(Mathf.Abs(carSpeed)).ToString(); }
            catch (Exception ex) { Debug.LogWarning(ex); }
        }
    }

    public void CarSounds()
    {
        if (useSounds)
        {
            try
            {
                float throttleLoad = Mathf.Abs(throttleAxis);
                float slipFactor = Mathf.Clamp01(Mathf.Abs(localVelocityX) / 9f);
                float driftRevBoost = (isDrifting || isTractionLocked) ? (0.18f + (slipFactor * 0.25f)) : 0f;
                float spinBoost = isLaunchSpinning ? 0.22f : 0f;
                bool isShifting = gearShiftBlendTimer > 0f;

                if (carEngineSound != null)
                {
                    carEngineSound.loop = true;
                    if (!carEngineSound.isPlaying && carEngineSound.clip != null)
                        carEngineSound.Play();

                    float minPitch = initialCarEngineSoundPitch * 0.85f;
                    float maxPitch = initialCarEngineSoundPitch + 1.15f;
                    float rpmPitch = Mathf.Lerp(minPitch, maxPitch, Mathf.Pow(normalizedRpm, 0.92f));
                    float loadPitch = (throttleLoad * 0.16f) + driftRevBoost + spinBoost;
                    float targetPitch = isShifting ? Mathf.Lerp(rpmPitch, minPitch + 0.15f, 0.45f) : (rpmPitch + loadPitch);

                    float pitchLerpSpeed = isShifting ? 0.45f : 0.32f;
                    currentEnginePitch = Mathf.Lerp(currentEnginePitch, targetPitch, pitchLerpSpeed);
                    carEngineSound.pitch = Mathf.Clamp(currentEnginePitch, 0.65f, 2.55f);

                    float rpmVolume = Mathf.Lerp(0.52f, 1.08f, normalizedRpm);
                    float shiftVolumeDip = isShifting ? 0.78f : 1f;
                    float targetVolume = initialCarEngineSoundVolume * Mathf.Clamp((rpmVolume + throttleLoad * 0.18f + driftRevBoost * 0.25f) * shiftVolumeDip, 0.4f, 1.25f);
                    carEngineSound.volume = Mathf.Lerp(carEngineSound.volume, targetVolume, 0.28f);
                }

                if (tireScreechSound != null)
                {
                    tireScreechSound.loop = true;
                    bool shouldScreech = (isDrifting && bodySpeedKmh > 3f) || (isTractionLocked && bodySpeedKmh > 10f);
                    if (shouldScreech)
                    {
                        if (!tireScreechSound.isPlaying && tireScreechSound.clip != null)
                            tireScreechSound.Play();

                        float spinFactor = isLaunchSpinning ? 0.55f : 0.35f;
                        float intensity = Mathf.Clamp01(Mathf.Max(slipFactor, spinFactor));

                        tireScreechSound.volume = Mathf.Lerp(tireScreechSound.volume, initialTireScreechVolume * intensity, 0.3f);
                        tireScreechSound.pitch = Mathf.Lerp(tireScreechSound.pitch, Mathf.Clamp(0.85f + (intensity * 0.35f), 0.8f, 1.35f), 0.3f);
                    }
                    else if (tireScreechSound.isPlaying)
                    {
                        tireScreechSound.volume = Mathf.Lerp(tireScreechSound.volume, 0f, 0.4f);
                        if (tireScreechSound.volume < 0.02f) tireScreechSound.Stop();
                    }
                }
            }
            catch (Exception ex) { Debug.LogWarning(ex); }
        }
        else
        {
            if (carEngineSound != null && carEngineSound.isPlaying) carEngineSound.Stop();
            if (tireScreechSound != null && tireScreechSound.isPlaying) tireScreechSound.Stop();
        }
    }

    public void TurnLeft()
    {
        bool driftActive = isDrifting || isTractionLocked;
        float minRate = driftActive ? 1.05f : 0.55f;
        float speedRateMult = Mathf.Lerp(1.25f, minRate, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed)));
        float driftInputMult = driftActive ? 1.25f : 1f;
        steeringAxis = Mathf.Max(-1f, steeringAxis - Time.deltaTime * 10f * steeringSpeed * speedRateMult * driftInputMult);
        ApplySteerAngle();
    }

    public void TurnRight()
    {
        bool driftActive = isDrifting || isTractionLocked;
        float minRate = driftActive ? 1.05f : 0.55f;
        float speedRateMult = Mathf.Lerp(1.25f, minRate, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed)));
        float driftInputMult = driftActive ? 1.25f : 1f;
        steeringAxis = Mathf.Min(1f, steeringAxis + Time.deltaTime * 10f * steeringSpeed * speedRateMult * driftInputMult);
        ApplySteerAngle();
    }

    public void ResetSteeringAngle()
    {
        float speedRateMult = Mathf.Lerp(1.25f, 0.65f, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed)));
        if (steeringAxis < 0f) steeringAxis = Mathf.Min(0f, steeringAxis + Time.deltaTime * 10f * steeringSpeed * speedRateMult);
        else if (steeringAxis > 0f) steeringAxis = Mathf.Max(0f, steeringAxis - Time.deltaTime * 10f * steeringSpeed * speedRateMult);
        if (Mathf.Abs(steeringAxis) < 0.01f) steeringAxis = 0f;

        ApplySteerAngle();
    }

    void AnimateWheelMeshes()
    {
        try
        {
            Quaternion rot;
            Vector3 pos;

            frontLeftCollider.GetWorldPose(out pos, out rot);
            frontLeftMesh.transform.SetPositionAndRotation(pos, rot);

            frontRightCollider.GetWorldPose(out pos, out rot);
            frontRightMesh.transform.SetPositionAndRotation(pos, rot);

            Quaternion extraSpinRot = Quaternion.Euler(extraRearSpinAngle, 0f, 0f);
            Quaternion invCarRot = Quaternion.Inverse(transform.rotation);

            rearLeftCollider.GetWorldPose(out pos, out rot);
            if (isTractionLocked)
            {
                if (!rearWheelsLocked)
                {
                    lockedRearLeftLocalRot = invCarRot * rearLeftMesh.transform.rotation;
                }
                rearLeftMesh.transform.SetPositionAndRotation(pos, transform.rotation * lockedRearLeftLocalRot);
            }
            else if (!isTractionLocked && brakeAxis > 0.01f && Mathf.Abs(localVelocityZ) > 0.4f)
            {
                Quaternion steerOnly = Quaternion.Euler(0f, rearLeftCollider.steerAngle, 0f);
                Quaternion rollRot = Quaternion.Euler(brakeVisualRollAngle, 0f, 0f);
                rearLeftMesh.transform.SetPositionAndRotation(pos, transform.rotation * steerOnly * rollRot);
            }
            else
            {
                rearLeftMesh.transform.SetPositionAndRotation(pos, rot * extraSpinRot);
            }

            rearRightCollider.GetWorldPose(out pos, out rot);
            if (isTractionLocked)
            {
                if (!rearWheelsLocked)
                {
                    lockedRearRightLocalRot = invCarRot * rearRightMesh.transform.rotation;
                    rearWheelsLocked = true;
                }
                rearRightMesh.transform.SetPositionAndRotation(pos, transform.rotation * lockedRearRightLocalRot);
            }
            else if (!isTractionLocked && brakeAxis > 0.01f && Mathf.Abs(localVelocityZ) > 0.4f)
            {
                Quaternion steerOnly = Quaternion.Euler(0f, rearRightCollider.steerAngle, 0f);
                Quaternion rollRot = Quaternion.Euler(brakeVisualRollAngle, 0f, 0f);
                rearRightMesh.transform.SetPositionAndRotation(pos, transform.rotation * steerOnly * rollRot);
            }
            else
            {
                rearRightMesh.transform.SetPositionAndRotation(pos, rot * extraSpinRot);
            }
        }
        catch (Exception ex) { Debug.LogWarning(ex); }
    }

    public void GoForward()
    {
        ApplyNormalAndLaunchGrip();
        throttleAxis = Mathf.Min(1f, throttleAxis + Time.deltaTime * 3f);

        if (Mathf.RoundToInt(bodySpeedKmh) < maxSpeed)
        {
            float torque = (accelerationMultiplier * 46f) * GetCurrentGearTorqueMultiplier() * throttleAxis;
            frontLeftCollider.brakeTorque = 0f;
            frontRightCollider.brakeTorque = 0f;
            rearLeftCollider.brakeTorque = 0f;
            rearRightCollider.brakeTorque = 0f;

            frontLeftCollider.motorTorque = torque;
            frontRightCollider.motorTorque = torque;
            rearLeftCollider.motorTorque = torque;
            rearRightCollider.motorTorque = torque;
        }
        else ThrottleOff();
    }

    public void GoReverse()
    {
        ApplyNormalAndLaunchGrip();
        if (throttleAxis > 0f) throttleAxis = 0f;
        throttleAxis = Mathf.Max(-1f, throttleAxis - Time.deltaTime * 4f);

        if (localVelocityZ > 0.6f) Brakes();
        else if (Mathf.Abs(Mathf.RoundToInt(localVelocityZ * 3.6f)) < maxReverseSpeed)
        {
            float torque = (accelerationMultiplier * 50f) * GetCurrentGearTorqueMultiplier() * throttleAxis;
            frontLeftCollider.brakeTorque = 0f;
            frontRightCollider.brakeTorque = 0f;
            rearLeftCollider.brakeTorque = 0f;
            rearRightCollider.brakeTorque = 0f;

            frontLeftCollider.motorTorque = torque;
            frontRightCollider.motorTorque = torque;
            rearLeftCollider.motorTorque = torque;
            rearRightCollider.motorTorque = torque;
        }
        else ThrottleOff();
    }

    public void ThrottleOff()
    {
        frontLeftCollider.motorTorque = 0f;
        frontRightCollider.motorTorque = 0f;
        rearLeftCollider.motorTorque = 0f;
        rearRightCollider.motorTorque = 0f;
    }

    public void DecelerateCar()
    {
        ApplyNormalAndLaunchGrip();

        if (throttleAxis != 0f)
        {
            throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, Time.deltaTime * 10f);
            if (Mathf.Abs(throttleAxis) < 0.15f) throttleAxis = 0f;
        }

        carRigidbody.linearVelocity *= (1f / (1f + (0.025f * decelerationMultiplier)));
        ThrottleOff();

        if (carRigidbody.linearVelocity.magnitude < 0.25f)
        {
            carRigidbody.linearVelocity = Vector3.zero;
            CancelInvoke("DecelerateCar");
        }
    }

    public void Brakes()
    {
        if (brakeEntrySpeedKmh < 0f)
        {
            brakeEntrySpeedKmh = Mathf.Max(bodySpeedKmh, 1f);
        }

        // Bastigin anda maksimum fren basinci uygula (kademeli gecikme yok)
        brakeAxis = 1f;

        // Hiz azaldikca tekerlekleri kilitlememek icin freni yumusat (trail braking),
        // ancak zaten dusuk hizda basildiysa zayif kalmamasi icin brakeMinFactor alt sinirini koru
        float minFloor = Mathf.Clamp(brakeMinFactor, 0.25f, 0.9f);
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(15f, maxSpeed));
        float referenceHighSpeed = Mathf.Max(brakeEntrySpeedKmh, 25f);
        float dropRatio = Mathf.Clamp01(bodySpeedKmh / referenceHighSpeed);

        float trailScale = (brakeEntrySpeedKmh > 25f)
            ? Mathf.Lerp(minFloor, 1.05f, Mathf.Lerp(speedRatio, dropRatio, 0.65f))
            : Mathf.Max(minFloor, 0.85f);

        float totalBrake = brakeForce * brakeAxis * trailScale;

        float frontBrake = totalBrake * 0.42f;
        float rearBrake = totalBrake * 1.05f;

        frontLeftCollider.brakeTorque = frontBrake;
        frontRightCollider.brakeTorque = frontBrake;
        rearLeftCollider.brakeTorque = rearBrake;
        rearRightCollider.brakeTorque = rearBrake;
    }

    public void ReleaseBrakes()
    {
        brakeAxis = 0f;
        brakeEntrySpeedKmh = -1f;
        frontLeftCollider.brakeTorque = 0f;
        frontRightCollider.brakeTorque = 0f;
        rearLeftCollider.brakeTorque = 0f;
        rearRightCollider.brakeTorque = 0f;
    }

    public void Handbrake()
    {
        isLaunchSpinning = false;
        launchBlend = 0f;
        postHandbrakeWheelspinTimer = 1.15f;
        CancelInvoke("RecoverTraction");
        driftingAxis = Mathf.Min(1f, driftingAxis + Time.deltaTime * 4.5f);
        isDrifting = bodySpeedKmh > 6f;

        float grip = Mathf.Lerp(roadGrip, handbrakeGrip, driftingAxis);

        RLwheelFriction.extremumSlip = RLWextremumSlip * (1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));
        RLwheelFriction.stiffness = RLWinitialStiffness * grip;
        rearLeftCollider.sidewaysFriction = RLwheelFriction;

        RRwheelFriction.extremumSlip = RRWextremumSlip * (1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));
        RRwheelFriction.stiffness = RRWinitialStiffness * grip;
        rearRightCollider.sidewaysFriction = RRwheelFriction;

        rearLeftCollider.motorTorque = 0f;
        rearRightCollider.motorTorque = 0f;
        float rearBrakeTorque = brakeForce * Mathf.Clamp(handbrakeBrakeStrength, 0.05f, 1.5f) * 0.42f * Mathf.Max(0.35f, driftingAxis);
        rearLeftCollider.brakeTorque = rearBrakeTorque;
        rearRightCollider.brakeTorque = rearBrakeTorque;

        bool noDrivingOrSteerInput = useTouchControls && touchControlsSetup
            ? (!throttlePTI.buttonPressed && !reversePTI.buttonPressed && !turnLeftPTI.buttonPressed && !turnRightPTI.buttonPressed)
            : (!Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.S) && !Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D));

        if (noDrivingOrSteerInput && carRigidbody != null)
        {
            float slowFactor = Mathf.Clamp01(handbrakeBrakeStrength) * driftingAxis;
            float dragMultiplier = 1f / (1f + (Time.deltaTime * (0.35f + slowFactor * 0.65f)));

            Vector3 vel = carRigidbody.linearVelocity;
            vel.x *= dragMultiplier;
            vel.z *= dragMultiplier;
            carRigidbody.linearVelocity = vel;

            if (carRigidbody.linearVelocity.magnitude < 0.2f)
            {
                carRigidbody.linearVelocity = Vector3.zero;
            }
        }

        isTractionLocked = true;
    }

    public void DriftCarPS()
    {
        if (useEffects)
        {
            try
            {
                if (isDrifting)
                {
                    if (RLWParticleSystem != null && !RLWParticleSystem.isPlaying) RLWParticleSystem.Play();
                    if (RRWParticleSystem != null && !RRWParticleSystem.isPlaying) RRWParticleSystem.Play();
                }
                else
                {
                    if (RLWParticleSystem != null && RLWParticleSystem.isPlaying) RLWParticleSystem.Stop();
                    if (RRWParticleSystem != null && RRWParticleSystem.isPlaying) RRWParticleSystem.Stop();
                }

                bool launchSkid = launchSpinEnabled && bodySpeedKmh > 0.6f && bodySpeedKmh < Mathf.Max(launchSpinSpeed * 2.5f, 65f) && isDrifting;
                bool emitSkid = (isTractionLocked && bodySpeedKmh > 10f) || launchSkid;
                if (RLWTireSkid != null) RLWTireSkid.emitting = emitSkid;
                if (RRWTireSkid != null) RRWTireSkid.emitting = emitSkid;
            }
            catch (Exception ex) { Debug.LogWarning(ex); }
        }
        else
        {
            if (RLWParticleSystem != null) RLWParticleSystem.Stop();
            if (RRWParticleSystem != null) RRWParticleSystem.Stop();
            if (RLWTireSkid != null) RLWTireSkid.emitting = false;
            if (RRWTireSkid != null) RRWTireSkid.emitting = false;
        }
    }

    public void RecoverTraction()
    {
        bool justReleasedHandbrake = isTractionLocked;
        isTractionLocked = false;
        rearWheelsLocked = false;
        if (justReleasedHandbrake)
        {
            postHandbrakeWheelspinTimer = 1.15f;
        }
        driftingAxis = Mathf.Max(0f, driftingAxis - Time.deltaTime / 1.35f);

        rearLeftCollider.brakeTorque = 0f;
        rearRightCollider.brakeTorque = 0f;

        if (driftingAxis > 0.01f)
        {
            float grip = Mathf.Lerp(roadGrip, handbrakeGrip, driftingAxis);

            RLwheelFriction.extremumSlip = RLWextremumSlip * (1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));
            RLwheelFriction.stiffness = RLWinitialStiffness * grip;
            rearLeftCollider.sidewaysFriction = RLwheelFriction;

            RRwheelFriction.extremumSlip = RRWextremumSlip * (1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));
            RRwheelFriction.stiffness = RRWinitialStiffness * grip;
            rearRightCollider.sidewaysFriction = RRwheelFriction;

            Invoke("RecoverTraction", Time.deltaTime);
        }
        else
        {
            ApplyNormalAndLaunchGrip();
        }
    }
}