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
    public float brakeMinFactor = 0.55f;
    [Range(1, 10)]
    public float decelerationMultiplier = 2f;
    [Range(1, 10)]
    public int handbrakeDriftMultiplier = 4;
    [Space(10)]
    public Vector3 bodyMassCenter = new Vector3(0f, -0.35f, 0f);

    //GEARBOX (FERRARI 458 ITALIA - GETRAG 7DCL750 DCT)

    [Space(15)]
    [Space(5)]
    [Range(1, 10)]
    public int numberOfGears = 7;
    [Range(6000, 11000)]
    public int maxRpm = 9000;
    [Range(2.5f, 7.0f)]
    public float finalDriveRatio = 5.14f;
    [Range(0.04f, 0.25f)]
    public float dctShiftTime = 0.065f;            // 50-80 ms cift kavramali gecis suresi
    [Range(0.80f, 0.99f)]
    public float upshiftRpmThreshold = 0.96f;      // ~8640 RPM civari vites yukseltir
    [Range(0.42f, 0.72f)]
    public float downshiftRpmThreshold = 0.56f;    // ~5040 RPM altina inince gecikmeden vites dusurur
    [Range(0.2f, 2.5f)]
    public float gearShiftTorqueBoost = 1.15f;
    [Range(0.0f, 3.0f)]
    public float highSpeedDragCurve = 0.85f;
    public bool logGearChanges = true;
    public bool showOnScreenHud = true;

    //GTA 5 FEEL (SIMPLE & CLEAN)

    [Space(15)]
    [Space(5)]
    [Range(0.8f, 3.0f)]
    public float roadGrip = 1.65f;
    public bool launchSpinEnabled = true;
    [Range(4f, 35f)]
    public float launchSpinSpeed = 22f;
    [Range(0.1f, 1.0f)]
    public float launchGrip = 0.26f;
    [Range(0f, 3.5f)]
    public float launchSteerKick = 1.35f;
    [Range(0f, 2500f)]
    public float launchSpinVisualSpeed = 1100f;
    [Range(0.5f, 12f)]
    public float launchBlendSpeed = 3.2f;
    [Range(0f, 1f)]
    public float counterSteerAssist = 0.35f;
    [Range(0.2f, 1.2f)]
    public float driftRearGripFloor = 0.42f;
    [Range(20f, 75f)]
    public float maxDriftSlipAngleDeg = 42f;
    [Range(0f, 15f)]
    public float slipAngleProtectionStrength = 8.5f;
    [Range(0.6f, 3.5f)]
    public float maxDriftYawSpeed = 1.25f;
    [Range(0f, 12f)]
    public float antiSpinYawDamping = 8.5f;
    [Range(0f, 25f)]
    public float driftSteerAngleBonus = 10f;
    [Range(0.2f, 1f)]
    public float highSpeedSteerScale = 0.42f;
    [Range(0.2f, 1.5f)]
    public float highSpeedDriftSteerScale = 1.2f;
    [Range(0.2f, 0.85f)]
    public float handbrakeGrip = 0.42f;
    [Range(0.05f, 1.5f)]
    public float handbrakeBrakeStrength = 0.22f;
    [Range(0.8f, 4.5f)]
    public float handbrakeSpinLimit = 1.85f;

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
    public int currentGear = 1;
    [HideInInspector]
    public string currentGearLabel = "1";
    [HideInInspector]
    public float normalizedRpm = 0f;

    //PRIVATE VARIABLES

    // Ferrari 458 Italia (Getrag 7DCL750) gercek 7 ileri disli oranlari
    static readonly float[] Ferrari458GearRatios = new float[]
    {
        3.08f, // 1. Vites: Kalkis ve dusuk hiz torku
        2.19f, // 2. Vites: Hizli hizlanma bandi
        1.63f, // 3. Vites: Viraj cikisi ve ara hizlanma
        1.29f, // 4. Vites: Pist duzlukleri
        1.03f, // 5. Vites: Yuksek hiz tirmanisi
        0.84f, // 6. Vites: Son hiza yaklasma
        0.69f  // 7. Vites: Uzun yol / Overdrive
    };

    // Monotonik vites uzatma carpanlari: ust vitesin efektif orani asla alt vitese yaklasmaz, vites atlamaz
    static readonly float[] GearPaceMultipliers = new float[]
    {
        1.00f, // 1. Vites (efektif: 3.08)
        0.86f, // 2. Vites (efektif: 1.88)
        0.88f, // 3. Vites (efektif: 1.43)
        0.93f, // 4. Vites (efektif: 1.20)
        0.96f, // 5. Vites (efektif: 0.99)
        0.98f, // 6. Vites (efektif: 0.82)
        1.00f  // 7. Vites (efektif: 0.69)
    };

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

    // Patinaj ve kesici (rev limiter) RPM degiskenleri
    float wheelspinRpmBoostNorm = 0f;
    float revLimiterPhase = 0f;

    int lastLoggedGear = int.MinValue;
    float timeSpentInCurrentGear = 0f;
    float shiftCutTimer = 0f;
    float activeMotorPowerMultiplier = 1f;
    float[] gearRatios;
    float driveScaleToMaxSpeed = 1f;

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
        maxRpm = Mathf.Clamp(maxRpm, 6000, 11000);
        finalDriveRatio = Mathf.Clamp(finalDriveRatio, 2.5f, 7.0f);
        dctShiftTime = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
        upshiftRpmThreshold = Mathf.Clamp(upshiftRpmThreshold, 0.80f, 0.99f);
        downshiftRpmThreshold = Mathf.Clamp(downshiftRpmThreshold, 0.42f, Mathf.Min(0.72f, upshiftRpmThreshold - 0.14f));
        highSpeedDragCurve = Mathf.Clamp(highSpeedDragCurve, 0.0f, 3.0f);
        brakeMinFactor = Mathf.Clamp(brakeMinFactor, 0.25f, 0.9f);
        driftRearGripFloor = Mathf.Clamp(driftRearGripFloor, 0.2f, 1.2f);
        maxDriftSlipAngleDeg = Mathf.Clamp(maxDriftSlipAngleDeg, 20f, 75f);
        slipAngleProtectionStrength = Mathf.Clamp(slipAngleProtectionStrength, 0f, 15f);
        maxDriftYawSpeed = Mathf.Clamp(maxDriftYawSpeed, 0.6f, 3.5f);
        antiSpinYawDamping = Mathf.Clamp(antiSpinYawDamping, 0f, 12f);
        driftSteerAngleBonus = Mathf.Clamp(driftSteerAngleBonus, 0f, 25f);
        highSpeedDriftSteerScale = Mathf.Clamp(highSpeedDriftSteerScale, 0.2f, 1.5f);
        handbrakeBrakeStrength = Mathf.Clamp(handbrakeBrakeStrength, 0.05f, 1.5f);
        BuildGearTables();
    }

    void Start()
    {
        BuildGearTables();
        currentGear = 1;
        currentGearLabel = "1";
        timeSpentInCurrentGear = 0f;
        shiftCutTimer = 0f;
        wheelspinRpmBoostNorm = 0f;
        revLimiterPhase = 0f;
        activeMotorPowerMultiplier = ComputeTargetMotorPowerMultiplier();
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

        if (useUI) InvokeRepeating("CarSpeedUI", 0f, 0.1f);
        else if (carSpeedText != null) carSpeedText.text = "0";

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

    void BuildGearTables()
    {
        int gears = Mathf.Clamp(numberOfGears, 1, 10);
        gearRatios = new float[gears];

        for (int i = 0; i < gears; i++)
        {
            if (i < Ferrari458GearRatios.Length)
            {
                gearRatios[i] = Ferrari458GearRatios[i];
            }
            else
            {
                float prev = gearRatios[i - 1];
                gearRatios[i] = Mathf.Max(0.45f, prev * 0.84f);
            }
        }

        // Tum viteslerin mevcut maxSpeed degerinde 1'den son vitese kadar tam hissedilmesi icin olcekleme
        float maxWheelRpm = GetMaxWheelRpmForMaxSpeed();
        float topGearRatio = gearRatios[gears - 1];
        float rawTopDrivetrainRpm = maxWheelRpm * topGearRatio * finalDriveRatio;
        driveScaleToMaxSpeed = rawTopDrivetrainRpm > 1f ? (maxRpm / rawTopDrivetrainRpm) : 1f;
    }

    float GetMaxWheelRpmForMaxSpeed()
    {
        float radius = 0.35f;
        if (rearLeftCollider != null && rearLeftCollider.radius > 0.05f)
            radius = rearLeftCollider.radius;
        else if (frontLeftCollider != null && frontLeftCollider.radius > 0.05f)
            radius = frontLeftCollider.radius;

        float maxSpeedMs = Mathf.Max(5f, maxSpeed) / 3.6f;
        float circumference = 2f * Mathf.PI * radius;
        return (maxSpeedMs / circumference) * 60f;
    }

    float GetRearWheelRpm()
    {
        float leftRpm = rearLeftCollider != null ? Mathf.Abs(rearLeftCollider.rpm) : 0f;
        float rightRpm = rearRightCollider != null ? Mathf.Abs(rearRightCollider.rpm) : 0f;
        float avgWheelRpm = (leftRpm + rightRpm) * 0.5f;

        float radius = (rearLeftCollider != null && rearLeftCollider.radius > 0.05f) ? rearLeftCollider.radius : 0.35f;
        float groundWheelRpm = (Mathf.Abs(localVelocityZ) / (2f * Mathf.PI * radius)) * 60f;

        float spinBoostFactor = 1f;
        if (postHandbrakeWheelspinTimer > 0f)
        {
            spinBoostFactor += Mathf.Clamp01(postHandbrakeWheelspinTimer / 1.15f) * 1.1f;
        }
        if (isLaunchSpinning)
        {
            spinBoostFactor += 0.85f;
        }
        if (isDrifting || driftingAxis > 0.02f)
        {
            spinBoostFactor += 0.75f;
        }

        return Mathf.Max(avgWheelRpm * spinBoostFactor, groundWheelRpm * (spinBoostFactor > 1f ? spinBoostFactor : 1f));
    }

    float GetGearPaceMultiplier(int gearIndex)
    {
        if (gearIndex >= 0 && gearIndex < GearPaceMultipliers.Length)
        {
            return GearPaceMultipliers[gearIndex];
        }
        return 1.0f;
    }

    float ComputeGearRpmNorm(int gearIndex, float rearWheelRpm)
    {
        int idx = Mathf.Clamp(gearIndex, 0, gearRatios.Length - 1);
        float paceMult = GetGearPaceMultiplier(idx);
        float rawEngineRpm = rearWheelRpm * gearRatios[idx] * finalDriveRatio * driveScaleToMaxSpeed * paceMult;
        return Mathf.Clamp01(rawEngineRpm / Mathf.Max(1000f, maxRpm));
    }

    bool IsDriftingOrSpinningForGearLock()
    {
        float totalSpeedKmh = carRigidbody != null ? carRigidbody.linearVelocity.magnitude * 3.6f : bodySpeedKmh;
        bool sidewaysSlip = Mathf.Abs(localVelocityX) > 2.0f && totalSpeedKmh > 12f;
        bool wheelSpinningExcessively = GetRearWheelRpm() > GetMaxWheelRpmForMaxSpeed() * 1.12f && totalSpeedKmh < maxSpeed * 0.85f;
        return isDrifting || isTractionLocked || isLaunchSpinning || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || sidewaysSlip || wheelSpinningExcessively;
    }

    void UpdateGearAndPowerSystem(bool fwdHeld, bool revHeld)
    {
        int maxGears = Mathf.Clamp(numberOfGears, 1, 10);
        if (gearRatios == null || gearRatios.Length != maxGears)
        {
            BuildGearTables();
        }
        else
        {
            float maxWheelRpm = GetMaxWheelRpmForMaxSpeed();
            float rawTopDrivetrainRpm = maxWheelRpm * gearRatios[maxGears - 1] * finalDriveRatio;
            driveScaleToMaxSpeed = rawTopDrivetrainRpm > 1f ? (maxRpm / rawTopDrivetrainRpm) : 1f;
        }

        if (shiftCutTimer > 0f)
        {
            shiftCutTimer = Mathf.Max(0f, shiftCutTimer - Time.deltaTime);
        }

        timeSpentInCurrentGear += Time.deltaTime;

        bool gearLockedByDrift = IsDriftingOrSpinningForGearLock();
        float rearWheelRpm = GetRearWheelRpm();
        int previousGear = currentGear;

        // Geri tusuna basiliysa ve arac ileri hizlanmiyorsa R vitesinde kal
        if (revHeld && !fwdHeld && localVelocityZ <= 1.2f)
        {
            currentGear = -1;
            currentGearLabel = "R";
        }
        else if (fwdHeld)
        {
            if (currentGear <= 0)
            {
                currentGear = 1;
            }

            int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
            float currentGearRpmNorm = ComputeGearRpmNorm(idx, rearWheelRpm);

            if (!gearLockedByDrift && shiftCutTimer <= 0f)
            {
                if (currentGear < maxGears && currentGearRpmNorm >= upshiftRpmThreshold && bodySpeedKmh > 8f)
                {
                    currentGear++;
                    shiftCutTimer = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
                }
                else if (currentGear > 1 && currentGearRpmNorm <= downshiftRpmThreshold && timeSpentInCurrentGear >= 0.08f)
                {
                    float lowerGearRpm = ComputeGearRpmNorm(idx - 1, rearWheelRpm);
                    if (lowerGearRpm <= 0.90f)
                    {
                        currentGear--;
                        shiftCutTimer = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
                    }
                }
            }

            currentGear = Mathf.Clamp(currentGear, 1, maxGears);
            currentGearLabel = currentGear.ToString();
        }
        else if (!fwdHeld && !revHeld && bodySpeedKmh < 0.8f && rearWheelRpm < 15f && Mathf.Abs(localVelocityZ) < 0.25f)
        {
            currentGear = 0;
            currentGearLabel = "N";
        }
        else if (currentGear == -1 && localVelocityZ < -0.15f)
        {
            // Geri tusundan cekilse bile arac geriye kayarken R vitesini koru
            currentGear = -1;
            currentGearLabel = "R";
        }
        else if (currentGear > 0 || localVelocityZ > 1.2f || gearLockedByDrift)
        {
            if (currentGear <= 0)
            {
                currentGear = 1;
            }

            int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
            float currentGearRpmNorm = ComputeGearRpmNorm(idx, rearWheelRpm);

            if (!gearLockedByDrift && shiftCutTimer <= 0f)
            {
                if (currentGear > 1 && currentGearRpmNorm <= downshiftRpmThreshold && timeSpentInCurrentGear >= 0.08f)
                {
                    float lowerGearRpm = ComputeGearRpmNorm(idx - 1, rearWheelRpm);
                    if (lowerGearRpm <= 0.90f)
                    {
                        currentGear--;
                        shiftCutTimer = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
                    }
                }
            }

            currentGear = Mathf.Clamp(currentGear, 1, maxGears);
            currentGearLabel = currentGear.ToString();
        }

        if (currentGear != previousGear)
        {
            LogGearIfChanged(false);
            timeSpentInCurrentGear = 0f;
        }

        UpdateWheelAndGearRpm(rearWheelRpm, fwdHeld, revHeld, gearLockedByDrift);

        float targetPowerMult = ComputeTargetMotorPowerMultiplier();
        float powerBlendSpeed = shiftCutTimer > 0f ? 60f : 28f;
        activeMotorPowerMultiplier = Mathf.MoveTowards(
            activeMotorPowerMultiplier,
            targetPowerMult,
            Time.deltaTime * powerBlendSpeed
        );
    }

    void UpdateWheelAndGearRpm(float rearWheelRpm, bool fwdHeld, bool revHeld, bool gearLockedByDrift)
    {
        float idleNorm = 900f / Mathf.Max(6000f, maxRpm);
        float targetNormRpm;

        // Tekerlekler sardiginda / patinaj cektiginde / el freni birakildiginda gaza basiliyorsa devir kesiciye firlar
        bool wheelSpinningNow = postHandbrakeWheelspinTimer > 0f || isLaunchSpinning || isDrifting || driftingAxis > 0.02f || gearLockedByDrift;
        bool gasPressed = fwdHeld || revHeld;

        if (wheelSpinningNow && gasPressed)
        {
            float desiredSpinBoost = 1f;
            if (postHandbrakeWheelspinTimer > 0f)
            {
                desiredSpinBoost = Mathf.Max(desiredSpinBoost, 0.75f + Mathf.Clamp01(postHandbrakeWheelspinTimer / 1.15f) * 0.25f);
            }
            wheelspinRpmBoostNorm = Mathf.MoveTowards(wheelspinRpmBoostNorm, desiredSpinBoost, Time.deltaTime * 9f);
        }
        else
        {
            wheelspinRpmBoostNorm = Mathf.MoveTowards(wheelspinRpmBoostNorm, 0f, Time.deltaTime * 4.5f);
        }

        if (currentGear == 0)
        {
            targetNormRpm = gasPressed ? 0.55f : idleNorm;
        }
        else if (currentGear == -1)
        {
            float revRatio = 3.25f;
            float rawRevRpm = rearWheelRpm * revRatio * finalDriveRatio * driveScaleToMaxSpeed;
            targetNormRpm = Mathf.Clamp(rawRevRpm / Mathf.Max(6000f, maxRpm), idleNorm, 0.96f);
            if (wheelspinRpmBoostNorm > 0.05f && revHeld)
            {
                targetNormRpm = Mathf.Max(targetNormRpm, Mathf.Lerp(targetNormRpm, 0.985f, wheelspinRpmBoostNorm));
            }
        }
        else
        {
            int idx = Mathf.Clamp(currentGear - 1, 0, gearRatios.Length - 1);
            float gearRpmNorm = ComputeGearRpmNorm(idx, rearWheelRpm);
            gearRpmNorm = Mathf.Max(idleNorm, gearRpmNorm);

            if (wheelspinRpmBoostNorm > 0.01f && fwdHeld)
            {
                // Sarma sirasinda devir kesici bandina (0.985) hizla cikar
                float spinTargetRpm = Mathf.Lerp(gearRpmNorm, 0.985f, wheelspinRpmBoostNorm);
                gearRpmNorm = Mathf.Max(gearRpmNorm, spinTargetRpm);
            }
            else if (gearLockedByDrift && fwdHeld)
            {
                float driftWheelRpm = ComputeGearRpmNorm(Mathf.Max(0, idx - 1), rearWheelRpm);
                gearRpmNorm = Mathf.Clamp(Mathf.Max(gearRpmNorm, driftWheelRpm), 0.75f, 0.985f);
            }

            if (!fwdHeld && bodySpeedKmh < 4f && wheelspinRpmBoostNorm < 0.05f)
            {
                gearRpmNorm = idleNorm;
            }

            targetNormRpm = Mathf.Clamp(gearRpmNorm, 0f, 0.992f);
        }

        // Kesici (Rev Limiter) etkisi: gaz basiliyken RPM kesici sinirina ulastiginda kesici gibi vurur
        float limiterThreshold = Mathf.Max(0.92f, upshiftRpmThreshold);
        if (gasPressed && targetNormRpm >= limiterThreshold && currentGear != 0)
        {
            revLimiterPhase += Time.deltaTime * 54f;
            float limiterCut = Mathf.Abs(Mathf.Sin(revLimiterPhase)) * 0.065f;
            targetNormRpm = Mathf.Clamp(0.992f - limiterCut, 0.87f, 0.995f);
        }
        else
        {
            revLimiterPhase = 0f;
        }

        float rpmLerpSpeed = shiftCutTimer > 0f ? 28f : (wheelspinRpmBoostNorm > 0.1f && gasPressed ? 32f : (fwdHeld ? 16f : 7f));
        normalizedRpm = Mathf.Lerp(normalizedRpm, targetNormRpm, Time.deltaTime * rpmLerpSpeed);
    }

    float ComputeTargetMotorPowerMultiplier()
    {
        int maxGears = Mathf.Clamp(numberOfGears, 1, 10);
        if (gearRatios == null || gearRatios.Length != maxGears) BuildGearTables();

        if (currentGear == 0) return 0f;
        if (currentGear == -1) return 1.25f;

        if (shiftCutTimer > 0f)
        {
            return 0.10f;
        }

        // Kesiciye girildiginde torkun kesici ritmiyle hafif dalgalanmasi
        if (normalizedRpm >= 0.94f && revLimiterPhase > 0f)
        {
            return Mathf.Sin(revLimiterPhase) > 0f ? 0.95f : 0.25f;
        }

        int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
        float baseRatio = gearRatios[idx];
        float firstGearRatio = Mathf.Max(0.1f, gearRatios[0]);

        float mechanicalGearFactor = Mathf.Pow(baseRatio / firstGearRatio, 0.82f) * 1.28f;

        float atmosphericCurve;
        if (normalizedRpm < 0.35f)
            atmosphericCurve = Mathf.Lerp(0.76f, 0.92f, normalizedRpm / 0.35f);
        else if (normalizedRpm < 0.94f)
            atmosphericCurve = Mathf.Lerp(0.92f, 1.15f, (normalizedRpm - 0.35f) / 0.59f);
        else
            atmosphericCurve = Mathf.Lerp(1.15f, 0.85f, (normalizedRpm - 0.94f) / 0.06f);

        float lowGearBoost = Mathf.Lerp(gearShiftTorqueBoost, 0.92f, maxGears <= 1 ? 0f : (float)idx / (maxGears - 1));
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(30f, maxSpeed));
        float aeroDragCurve = 1f / (1f + highSpeedDragCurve * Mathf.Pow(speedRatio, 1.65f));

        return mechanicalGearFactor * atmosphericCurve * lowGearBoost * aeroDragCurve;
    }

    float GetCurrentMotorPowerMultiplier()
    {
        return activeMotorPowerMultiplier;
    }

    void ApplyMotorTorqueToWheels(float baseForce, float directionSign)
    {
        float throttleMag = Mathf.Abs(throttleAxis);
        if (throttleMag <= 0.001f)
        {
            ThrottleOff();
            return;
        }

        float torque = baseForce * GetCurrentMotorPowerMultiplier() * throttleMag * directionSign;

        frontLeftCollider.brakeTorque = 0f;
        frontRightCollider.brakeTorque = 0f;
        rearLeftCollider.brakeTorque = 0f;
        rearRightCollider.brakeTorque = 0f;

        frontLeftCollider.motorTorque = torque;
        frontRightCollider.motorTorque = torque;
        rearLeftCollider.motorTorque = torque;
        rearRightCollider.motorTorque = torque;
    }

    void LogGearIfChanged(bool force)
    {
        if (!logGearChanges) return;
        if (force || currentGear != lastLoggedGear)
        {
            float elapsedSinceLastGearChange = (lastLoggedGear == int.MinValue) ? 0f : timeSpentInCurrentGear;
            lastLoggedGear = currentGear;
            string gearText = currentGear == -1 ? "R (Geri Vites)"
                : currentGear == 0 ? "N (Bos Vites)"
                : $"Vites {currentGear} / {Mathf.Clamp(numberOfGears, 1, 10)} (Ileri)";
            Debug.Log($"[Vites] {gearText} | Gecen Sure: {elapsedSinceLastGearChange:0.00} sn | Hiz: {bodySpeedKmh:0.0} km/h");
        }
    }

    void OnGUI()
    {
        if (!showOnScreenHud || !Application.isPlaying) return;

        float displaySpeed = Mathf.Max(0f, bodySpeedKmh);
        int rpmDisplay = Mathf.RoundToInt(normalizedRpm * maxRpm);
        bool isRevLimiting = normalizedRpm >= Mathf.Max(0.92f, upshiftRpmThreshold);

        Rect boxRect = new Rect(20f, Screen.height - 96f, 235f, 76f);
        GUI.Box(boxRect, GUIContent.none);

        GUIStyle speedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        speedStyle.normal.textColor = Color.white;

        GUIStyle subStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        subStyle.normal.textColor = isRevLimiting ? new Color(1f, 0.25f, 0.25f) : new Color(0.85f, 0.9f, 0.95f);

        GUI.Label(new Rect(32f, Screen.height - 90f, 210f, 34f), $"{Mathf.RoundToInt(displaySpeed)} km/h", speedStyle);
        GUI.Label(new Rect(32f, Screen.height - 54f, 210f, 24f), $"Vites: {currentGearLabel}   |   {rpmDisplay} RPM", subStyle);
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

            UpdateGearAndPowerSystem(fwdHeld, revHeld);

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
                if (localVelocityZ > 1.2f)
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

            UpdateGearAndPowerSystem(fwdHeld, revHeld);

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
                if (localVelocityZ > 1.2f)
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

        if (!currentlySlidingOrDrifting && steeringInputHeld && carRigidbody != null && absSpd > 65f && localVelocityZ > 15f)
        {
            Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float highSpeedFactor = Mathf.Clamp01((absSpd - 65f) / Mathf.Max(20f, maxSpeed - 65f));
            float forwardKeepBoost = highSpeedFactor * 2.2f * Mathf.Abs(steeringAxis);
            localVel.z += forwardKeepBoost * Time.deltaTime;
            carRigidbody.linearVelocity = transform.TransformDirection(localVel);
        }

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

        if (carRigidbody != null && isTractionLocked)
        {
            Vector3 angVel = carRigidbody.angularVelocity;
            angVel.y = Mathf.Clamp(angVel.y, -handbrakeSpinLimit, handbrakeSpinLimit);
            carRigidbody.angularVelocity = angVel;
        }

        if (!isTractionLocked && (isLaunchSpinning || postHandbrakeWheelspinTimer > 0f) && launchSpinVisualSpeed > 0f)
        {
            float spinMult = postHandbrakeWheelspinTimer > 0f ? Mathf.Clamp01(postHandbrakeWheelspinTimer / 1.15f) : 1f;
            extraRearSpinAngle = (extraRearSpinAngle + launchSpinDirection * launchSpinVisualSpeed * spinMult * Time.deltaTime) % 360f;
        }
        else
        {
            extraRearSpinAngle = 0f;
        }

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

        float slipAngleDeg = Mathf.Atan2(Mathf.Abs(localVelocityX), forwardMag) * Mathf.Rad2Deg;

        float angleBonusDuringHandbrake = isTractionLocked ? 14f : 0f;
        float strengthMult = isTractionLocked ? 0.15f : 1f;

        float maxAllowedAngle = Mathf.Clamp(maxDriftSlipAngleDeg + angleBonusDuringHandbrake, 20f, 85f);
        if (slipAngleDeg <= maxAllowedAngle) return;

        float excessRatio = Mathf.Clamp01((slipAngleDeg - maxAllowedAngle) / 28f);
        float dampingFactor = Mathf.Clamp01(Time.deltaTime * slipAngleProtectionStrength * strengthMult * (0.45f + excessRatio * 1.15f));

        Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
        float speedBeforeClamp = localVel.magnitude;

        float allowedLateralSpeed = Mathf.Tan(maxAllowedAngle * Mathf.Deg2Rad) * Mathf.Max(1.2f, Mathf.Abs(localVel.z));
        float targetLateralVel = Mathf.Clamp(localVel.x, -allowedLateralSpeed, allowedLateralSpeed);
        localVel.x = Mathf.Lerp(localVel.x, targetLateralVel, dampingFactor);

        // Yan hiz kirpilirken aracýn toplam hýzýnýn aniden çakýlmasýný engelle
        if (localVel.sqrMagnitude > 0.001f && speedBeforeClamp > 0.5f)
        {
            float preservedSpeed = Mathf.Lerp(speedBeforeClamp, localVel.magnitude, isTractionLocked ? 0.10f : 0.25f);
            localVel = localVel.normalized * preservedSpeed;
        }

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

        bool inPostHandbrakeWheelspin = launchSpinEnabled && postHandbrakeWheelspinTimer > 0f && absSpeed < Mathf.Max(launchSpinSpeed * 3.0f, 85f);
        bool inLaunch = launchSpinEnabled && ((throttleHeld && absSpeed > 0.25f && absSpeed < launchSpinSpeed) || inPostHandbrakeWheelspin);
        bool steeringDuringLaunch = inLaunch && Mathf.Abs(steeringAxis) > 0.15f;

        isLaunchSpinning = inLaunch;
        if (inLaunch)
        {
            launchSpinDirection = (reverseHeld || localVelocityZ < -0.5f) ? -1f : 1f;
        }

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
            float spinTorque = accelerationMultiplier * 52f * GetCurrentMotorPowerMultiplier() * Mathf.Sign(throttleAxis);
            rearLeftCollider.motorTorque = spinTorque;
            rearRightCollider.motorTorque = spinTorque;
        }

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
            ApplyMotorTorqueToWheels(accelerationMultiplier * 46f, 1f);
        }
        else ThrottleOff();
    }

    public void GoReverse()
    {
        ApplyNormalAndLaunchGrip();
        if (throttleAxis > 0f) throttleAxis = 0f;
        throttleAxis = Mathf.Max(-1f, throttleAxis - Time.deltaTime * 6f);

        if (localVelocityZ > 1.2f) Brakes();
        else if (Mathf.Abs(Mathf.RoundToInt(localVelocityZ * 3.6f)) < maxReverseSpeed)
        {
            ApplyMotorTorqueToWheels(accelerationMultiplier * 50f, -1f);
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

        brakeAxis = 1f;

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