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
    [Space(20), Space(10)]
    [Range(20, 220)] public int maxSpeed = 140;
    [Range(10, 120)] public int maxReverseSpeed = 45;
    [Range(1, 10)] public int accelerationMultiplier = 4;

    [Space(10)]
    [Range(10, 45)] public int maxSteeringAngle = 27;
    [Range(0.1f, 1f)] public float steeringSpeed = 0.5f;
    [Range(0.1f, 1.5f)]
    [Tooltip("Sadece on teker mesh'lerinin gorsel donus carpani (surus dinamigini etkilemez)")]
    public float visualFrontSteerMultiplier = 0.65f;

    [Space(10)]
    [Range(100, 600)] public int brakeForce = 350;
    [Range(0.5f, 10f)] public float brakeBuildSpeed = 2.5f;
    [Range(0.25f, 0.9f)] public float brakeMinFactor = 0.55f;
    [Range(1, 10)] public float decelerationMultiplier = 2f;
    [Range(1, 10)] public int handbrakeDriftMultiplier = 4;

    [Space(10)]
    public Vector3 bodyMassCenter = new Vector3(0f, -0.35f, 0f);

    //GEARBOX (FERRARI 458 ITALIA - GETRAG 7DCL750 DCT)
    [Space(15), Space(5)]
    [Range(1, 10)] public int numberOfGears = 7;
    [Range(6000, 11000)] public int maxRpm = 9000;
    [Range(2.5f, 7.0f)] public float finalDriveRatio = 5.14f;
    [Range(0.04f, 0.25f)] public float dctShiftTime = 0.065f;
    [Range(0.80f, 0.99f)] public float upshiftRpmThreshold = 0.96f;
    [Range(0.42f, 0.72f)] public float downshiftRpmThreshold = 0.56f;
    [Range(0.2f, 2.5f)] public float gearShiftTorqueBoost = 1.15f;
    [Range(0.0f, 3.0f)] public float highSpeedDragCurve = 0.85f;
    public bool logGearChanges = true;
    public bool showOnScreenHud = true;

    //GTA 5 FEEL (SIMPLE & CLEAN)
    [Space(15), Space(5)]
    [Range(0.8f, 3.0f)] public float roadGrip = 1.65f;
    public bool launchSpinEnabled = true;
    [Range(4f, 35f)] public float launchSpinSpeed = 22f;
    [Range(0.1f, 1.0f)] public float launchGrip = 0.26f;
    [Range(0f, 3.5f)] public float launchSteerKick = 1.35f;
    [Range(0f, 2500f)] public float launchSpinVisualSpeed = 1100f;
    [Range(0.5f, 12f)] public float launchBlendSpeed = 3.2f;
    [Range(0f, 1f)] public float counterSteerAssist = 0.35f;
    [Range(0.2f, 1.2f)] public float driftRearGripFloor = 0.42f;
    [Range(20f, 75f)] public float maxDriftSlipAngleDeg = 42f;
    [Range(0f, 15f)] public float slipAngleProtectionStrength = 8.5f;
    [Range(0.6f, 3.5f)] public float maxDriftYawSpeed = 1.25f;
    [Range(0f, 12f)] public float antiSpinYawDamping = 8.5f;
    [Range(0f, 25f)] public float driftSteerAngleBonus = 10f;
    [Range(0.2f, 1f)] public float highSpeedSteerScale = 0.42f;
    [Range(0.2f, 1.5f)] public float highSpeedDriftSteerScale = 1.2f;
    [Range(0.2f, 0.85f)] public float handbrakeGrip = 0.42f;
    [Range(0.05f, 1.5f)] public float handbrakeBrakeStrength = 0.22f;
    [Range(0.8f, 4.5f)] public float handbrakeSpinLimit = 1.85f;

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
    [Space(20), Space(10)]
    public bool useEffects = false;
    public ParticleSystem RLWParticleSystem;
    public ParticleSystem RRWParticleSystem;
    [Space(10)]
    public TrailRenderer RLWTireSkid;
    public TrailRenderer RRWTireSkid;

    //SPEED TEXT (UI)
    [Space(20), Space(10)]
    public bool useUI = false;
    public Text carSpeedText;

    //CONTROLS
    [Space(20), Space(10)]
    public bool useTouchControls = false;
    public GameObject throttleButton;
    public GameObject reverseButton;
    public GameObject turnRightButton;
    public GameObject turnLeftButton;
    public GameObject handbrakeButton;

    PrometeoTouchInput throttlePTI, reversePTI, turnRightPTI, turnLeftPTI, handbrakePTI;

    //CAR DATA
    [HideInInspector] public float carSpeed;
    [HideInInspector] public bool isDrifting;
    [HideInInspector] public bool isTractionLocked;
    [HideInInspector] public int currentGear = 1;
    [HideInInspector] public string currentGearLabel = "1";
    [HideInInspector] public float normalizedRpm = 0f;

    static readonly float[] Ferrari458GearRatios = { 3.08f, 2.19f, 1.63f, 1.29f, 1.03f, 0.84f, 0.69f };
    static readonly float[] GearPaceMultipliers = { 1.00f, 0.86f, 0.88f, 0.93f, 0.96f, 0.98f, 1.00f };

    Rigidbody carRigidbody;
    float steeringAxis, throttleAxis, brakeAxis, driftingAxis;
    float brakeEntrySpeedKmh = -1f;
    float localVelocityZ, localVelocityX, bodySpeedKmh;
    float driftCapForwardSpeed = -1f;
    bool deceleratingCar, touchControlsSetup, steeringInputHeld, wasSlidingOrDrifting, isLaunchSpinning;
    float launchSpinDirection = 1f;
    float launchBlend, postHandbrakeWheelspinTimer, extraRearSpinAngle, brakeVisualRollAngle;
    bool rearWheelsLocked;
    Quaternion lockedRearLeftLocalRot, lockedRearRightLocalRot;

    float wheelspinRpmBoostNorm, revLimiterPhase;
    int lastLoggedGear = int.MinValue;
    float timeSpentInCurrentGear, shiftCutTimer;
    float activeMotorPowerMultiplier = 1f;
    float[] gearRatios;
    float driveScaleToMaxSpeed = 1f;

    WheelFrictionCurve FLwheelFriction, FRwheelFriction, RLwheelFriction, RRwheelFriction;
    float FLWinitialStiffness, FRWinitialStiffness, RLWextremumSlip, RLWinitialStiffness, RRWextremumSlip, RRWinitialStiffness;

    int ClampedGears => Mathf.Clamp(numberOfGears, 1, 10);

    void OnValidate()
    {
        numberOfGears = ClampedGears;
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
        visualFrontSteerMultiplier = Mathf.Clamp(visualFrontSteerMultiplier, 0.1f, 1.5f);
        BuildGearTables();
    }

    void Start()
    {
        BuildGearTables();
        currentGear = 1;
        currentGearLabel = "1";
        activeMotorPowerMultiplier = ComputeTargetMotorPowerMultiplier();
        LogGearIfChanged(true);

        carRigidbody = GetComponent<Rigidbody>();
        if (carRigidbody != null)
        {
            carRigidbody.centerOfMass = bodyMassCenter;
            if (carRigidbody.interpolation == RigidbodyInterpolation.None)
                carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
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

        if (useUI) InvokeRepeating(nameof(CarSpeedUI), 0f, 0.1f);
        else if (carSpeedText != null) carSpeedText.text = "0";

        if (!useEffects) SetEffectsActive(false);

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

    void SetEffectsActive(bool active)
    {
        if (!active)
        {
            if (RLWParticleSystem != null) RLWParticleSystem.Stop();
            if (RRWParticleSystem != null) RRWParticleSystem.Stop();
            if (RLWTireSkid != null) RLWTireSkid.emitting = false;
            if (RRWTireSkid != null) RRWTireSkid.emitting = false;
            return;
        }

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

    void BuildGearTables()
    {
        int gears = ClampedGears;
        gearRatios = new float[gears];
        for (int i = 0; i < gears; i++)
        {
            gearRatios[i] = i < Ferrari458GearRatios.Length
                ? Ferrari458GearRatios[i]
                : Mathf.Max(0.45f, gearRatios[i - 1] * 0.84f);
        }
        RecalculateDriveScale();
    }

    void RecalculateDriveScale()
    {
        int gears = ClampedGears;
        if (gearRatios == null || gearRatios.Length != gears) BuildGearTables();
        float maxWheelRpm = GetMaxWheelRpmForMaxSpeed();
        float rawTopDrivetrainRpm = maxWheelRpm * gearRatios[gears - 1] * finalDriveRatio;
        driveScaleToMaxSpeed = rawTopDrivetrainRpm > 1f ? (maxRpm / rawTopDrivetrainRpm) : 1f;
    }

    float GetMaxWheelRpmForMaxSpeed()
    {
        float radius = rearLeftCollider != null && rearLeftCollider.radius > 0.05f ? rearLeftCollider.radius
            : (frontLeftCollider != null && frontLeftCollider.radius > 0.05f ? frontLeftCollider.radius : 0.35f);
        return ((Mathf.Max(5f, maxSpeed) / 3.6f) / (2f * Mathf.PI * radius)) * 60f;
    }

    float GetRearWheelRpm()
    {
        float leftRpm = rearLeftCollider != null ? Mathf.Abs(rearLeftCollider.rpm) : 0f;
        float rightRpm = rearRightCollider != null ? Mathf.Abs(rearRightCollider.rpm) : 0f;
        float avgWheelRpm = (leftRpm + rightRpm) * 0.5f;

        float radius = (rearLeftCollider != null && rearLeftCollider.radius > 0.05f) ? rearLeftCollider.radius : 0.35f;
        float groundWheelRpm = (Mathf.Abs(localVelocityZ) / (2f * Mathf.PI * radius)) * 60f;

        float spinBoostFactor = 1f;
        if (postHandbrakeWheelspinTimer > 0f) spinBoostFactor += Mathf.Clamp01(postHandbrakeWheelspinTimer / 1.15f) * 1.1f;
        if (isLaunchSpinning) spinBoostFactor += 0.85f;
        if (isDrifting || driftingAxis > 0.02f) spinBoostFactor += 0.75f;

        return Mathf.Max(avgWheelRpm * spinBoostFactor, groundWheelRpm * (spinBoostFactor > 1f ? spinBoostFactor : 1f));
    }

    float ComputeGearRpmNorm(int gearIndex, float rearWheelRpm)
    {
        int idx = Mathf.Clamp(gearIndex, 0, gearRatios.Length - 1);
        float paceMult = idx < GearPaceMultipliers.Length ? GearPaceMultipliers[idx] : 1.0f;
        float rawEngineRpm = rearWheelRpm * gearRatios[idx] * finalDriveRatio * driveScaleToMaxSpeed * paceMult;
        return Mathf.Clamp01(rawEngineRpm / Mathf.Max(1000f, maxRpm));
    }

    bool IsDriftingOrSpinningForGearLock()
    {
        float totalSpeedKmh = carRigidbody != null ? carRigidbody.linearVelocity.magnitude * 3.6f : bodySpeedKmh;
        bool sidewaysSlip = Mathf.Abs(localVelocityX) > 2.0f && totalSpeedKmh > 12f;
        bool wheelSpinningExcessively = GetRearWheelRpm() > GetMaxWheelRpmForMaxSpeed() * 1.12f && totalSpeedKmh < maxSpeed * 0.85f;
        return isDrifting || isTractionLocked || isLaunchSpinning || postHandbrakeWheelspinTimer > 0f ||
               driftingAxis > 0.02f || sidewaysSlip || wheelSpinningExcessively;
    }

    bool TryDownshiftGear(int idx, float currentGearRpmNorm, float rearWheelRpm)
    {
        if (currentGear <= 1 || currentGearRpmNorm > downshiftRpmThreshold || timeSpentInCurrentGear < 0.08f)
            return false;

        if (ComputeGearRpmNorm(idx - 1, rearWheelRpm) <= 0.90f)
        {
            currentGear--;
            shiftCutTimer = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
            return true;
        }
        return false;
    }

    void UpdateGearAndPowerSystem(bool fwdHeld, bool revHeld)
    {
        int maxGears = ClampedGears;
        RecalculateDriveScale();

        if (shiftCutTimer > 0f) shiftCutTimer = Mathf.Max(0f, shiftCutTimer - Time.deltaTime);
        timeSpentInCurrentGear += Time.deltaTime;

        bool gearLockedByDrift = IsDriftingOrSpinningForGearLock();
        float rearWheelRpm = GetRearWheelRpm();
        int previousGear = currentGear;

        if (revHeld && !fwdHeld && localVelocityZ <= 1.2f)
        {
            currentGear = -1;
            currentGearLabel = "R";
        }
        else if (fwdHeld)
        {
            if (currentGear <= 0) currentGear = 1;
            int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
            float rpmNorm = ComputeGearRpmNorm(idx, rearWheelRpm);

            if (!gearLockedByDrift && shiftCutTimer <= 0f)
            {
                if (currentGear < maxGears && rpmNorm >= upshiftRpmThreshold && bodySpeedKmh > 8f)
                {
                    currentGear++;
                    shiftCutTimer = Mathf.Clamp(dctShiftTime, 0.04f, 0.25f);
                }
                else
                {
                    TryDownshiftGear(idx, rpmNorm, rearWheelRpm);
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
            currentGear = -1;
            currentGearLabel = "R";
        }
        else if (currentGear > 0 || localVelocityZ > 1.2f || gearLockedByDrift)
        {
            if (currentGear <= 0) currentGear = 1;
            int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
            float rpmNorm = ComputeGearRpmNorm(idx, rearWheelRpm);

            if (!gearLockedByDrift && shiftCutTimer <= 0f)
                TryDownshiftGear(idx, rpmNorm, rearWheelRpm);

            currentGear = Mathf.Clamp(currentGear, 1, maxGears);
            currentGearLabel = currentGear.ToString();
        }

        if (currentGear != previousGear)
        {
            LogGearIfChanged(false);
            timeSpentInCurrentGear = 0f;
        }

        UpdateWheelAndGearRpm(rearWheelRpm, fwdHeld, revHeld, gearLockedByDrift);

        float powerBlendSpeed = shiftCutTimer > 0f ? 60f : 28f;
        activeMotorPowerMultiplier = Mathf.MoveTowards(
            activeMotorPowerMultiplier,
            ComputeTargetMotorPowerMultiplier(),
            Time.deltaTime * powerBlendSpeed
        );
    }

    void UpdateWheelAndGearRpm(float rearWheelRpm, bool fwdHeld, bool revHeld, bool gearLockedByDrift)
    {
        float idleNorm = 900f / Mathf.Max(6000f, maxRpm);
        float targetNormRpm;

        bool wheelSpinningNow = postHandbrakeWheelspinTimer > 0f || isLaunchSpinning || isDrifting || driftingAxis > 0.02f || gearLockedByDrift;
        bool gasPressed = fwdHeld || revHeld;

        if (wheelSpinningNow && gasPressed)
        {
            float desiredSpinBoost = postHandbrakeWheelspinTimer > 0f
                ? Mathf.Max(0.75f + Mathf.Clamp01(postHandbrakeWheelspinTimer / 1.15f) * 0.25f, 1f)
                : 1f;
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
            float rawRevRpm = rearWheelRpm * 3.25f * finalDriveRatio * driveScaleToMaxSpeed;
            targetNormRpm = Mathf.Clamp(rawRevRpm / Mathf.Max(6000f, maxRpm), idleNorm, 0.96f);
            if (wheelspinRpmBoostNorm > 0.05f && revHeld)
                targetNormRpm = Mathf.Max(targetNormRpm, Mathf.Lerp(targetNormRpm, 0.985f, wheelspinRpmBoostNorm));
        }
        else
        {
            int idx = Mathf.Clamp(currentGear - 1, 0, gearRatios.Length - 1);
            float gearRpmNorm = Mathf.Max(idleNorm, ComputeGearRpmNorm(idx, rearWheelRpm));

            if (wheelspinRpmBoostNorm > 0.01f && fwdHeld)
            {
                gearRpmNorm = Mathf.Max(gearRpmNorm, Mathf.Lerp(gearRpmNorm, 0.985f, wheelspinRpmBoostNorm));
            }
            else if (gearLockedByDrift && fwdHeld)
            {
                float driftWheelRpm = ComputeGearRpmNorm(Mathf.Max(0, idx - 1), rearWheelRpm);
                gearRpmNorm = Mathf.Clamp(Mathf.Max(gearRpmNorm, driftWheelRpm), 0.75f, 0.985f);
            }

            if (!fwdHeld && bodySpeedKmh < 4f && wheelspinRpmBoostNorm < 0.05f)
                gearRpmNorm = idleNorm;

            targetNormRpm = Mathf.Clamp(gearRpmNorm, 0f, 0.992f);
        }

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
        int maxGears = ClampedGears;
        RecalculateDriveScale();

        if (currentGear == 0) return 0f;
        if (currentGear == -1) return 1.25f;
        if (shiftCutTimer > 0f) return 0.10f;

        if (normalizedRpm >= 0.94f && revLimiterPhase > 0f)
            return Mathf.Sin(revLimiterPhase) > 0f ? 0.95f : 0.25f;

        int idx = Mathf.Clamp(currentGear - 1, 0, maxGears - 1);
        float mechanicalGearFactor = Mathf.Pow(gearRatios[idx] / Mathf.Max(0.1f, gearRatios[0]), 0.82f) * 1.28f;

        float atmosphericCurve = normalizedRpm < 0.35f
            ? Mathf.Lerp(0.76f, 0.92f, normalizedRpm / 0.35f)
            : (normalizedRpm < 0.94f
                ? Mathf.Lerp(0.92f, 1.15f, (normalizedRpm - 0.35f) / 0.59f)
                : Mathf.Lerp(1.15f, 0.85f, (normalizedRpm - 0.94f) / 0.06f));

        float lowGearBoost = Mathf.Lerp(gearShiftTorqueBoost, 0.92f, maxGears <= 1 ? 0f : (float)idx / (maxGears - 1));
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(30f, maxSpeed));
        float aeroDragCurve = 1f / (1f + highSpeedDragCurve * Mathf.Pow(speedRatio, 1.65f));

        return mechanicalGearFactor * atmosphericCurve * lowGearBoost * aeroDragCurve;
    }

    float GetCurrentMotorPowerMultiplier() => activeMotorPowerMultiplier;

    void SetAllBrakeTorque(float front, float rear)
    {
        frontLeftCollider.brakeTorque = front;
        frontRightCollider.brakeTorque = front;
        rearLeftCollider.brakeTorque = rear;
        rearRightCollider.brakeTorque = rear;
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
        SetAllBrakeTorque(0f, 0f);
        frontLeftCollider.motorTorque = torque;
        frontRightCollider.motorTorque = torque;
        rearLeftCollider.motorTorque = torque;
        rearRightCollider.motorTorque = torque;
    }

    void LogGearIfChanged(bool force)
    {
        if (!logGearChanges || (!force && currentGear == lastLoggedGear)) return;
        float elapsed = (lastLoggedGear == int.MinValue) ? 0f : timeSpentInCurrentGear;
        lastLoggedGear = currentGear;
        string gearText = currentGear == -1 ? "R (Geri Vites)"
            : currentGear == 0 ? "N (Bos Vites)"
            : $"Vites {currentGear} / {ClampedGears} (Ileri)";
        Debug.Log($"[Vites] {gearText} | Gecen Sure: {elapsed:0.00} sn | Hiz: {bodySpeedKmh:0.0} km/h");
    }

    void OnGUI()
    {
        if (!showOnScreenHud || !Application.isPlaying) return;

        int displaySpeed = Mathf.RoundToInt(Mathf.Max(0f, bodySpeedKmh));
        int rpmDisplay = Mathf.RoundToInt(normalizedRpm * maxRpm);
        bool isRevLimiting = normalizedRpm >= Mathf.Max(0.92f, upshiftRpmThreshold);

        GUI.Box(new Rect(20f, Screen.height - 96f, 235f, 76f), GUIContent.none);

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

        GUI.Label(new Rect(32f, Screen.height - 90f, 210f, 34f), $"{displaySpeed} km/h", speedStyle);
        GUI.Label(new Rect(32f, Screen.height - 54f, 210f, 24f), $"Vites: {currentGearLabel}   |   {rpmDisplay} RPM", subStyle);
    }

    void ReadInputs(out bool fwdHeld, out bool revHeld, out bool hbHeld, out bool turnLeftHeld, out bool turnRightHeld)
    {
        if (useTouchControls && touchControlsSetup)
        {
            turnLeftHeld = turnLeftPTI.buttonPressed;
            turnRightHeld = turnRightPTI.buttonPressed;
            fwdHeld = throttlePTI.buttonPressed;
            revHeld = reversePTI.buttonPressed;
            hbHeld = handbrakePTI.buttonPressed;
        }
        else
        {
            turnLeftHeld = Input.GetKey(KeyCode.A);
            turnRightHeld = Input.GetKey(KeyCode.D);
            fwdHeld = Input.GetKey(KeyCode.W);
            revHeld = Input.GetKey(KeyCode.S);
            hbHeld = Input.GetKey(KeyCode.Space);
        }
    }

    void Update()
    {
        float avgFrontRpm = (frontLeftCollider.rpm + frontRightCollider.rpm) * 0.5f;
        carSpeed = (2 * Mathf.PI * frontLeftCollider.radius * avgFrontRpm * 60) / 1000f;

        Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
        localVelocityX = localVel.x;
        localVelocityZ = localVel.z;
        bodySpeedKmh = Mathf.Max(0f, localVelocityZ * 3.6f);

        if (postHandbrakeWheelspinTimer > 0f)
            postHandbrakeWheelspinTimer = Mathf.Max(0f, postHandbrakeWheelspinTimer - Time.deltaTime);

        ReadInputs(out bool fwdHeld, out bool revHeld, out bool hbHeld, out bool turnLeftHeld, out bool turnRightHeld);
        steeringInputHeld = turnLeftHeld || turnRightHeld;

        if (turnLeftHeld) TurnLeft();
        if (turnRightHeld) TurnRight();

        UpdateGearAndPowerSystem(fwdHeld, revHeld);

        if (fwdHeld)
        {
            CancelInvoke(nameof(DecelerateCar));
            deceleratingCar = false;
            ReleaseBrakes();
            GoForward();
        }
        else if (revHeld)
        {
            CancelInvoke(nameof(DecelerateCar));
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

        if (hbHeld)
        {
            CancelInvoke(nameof(DecelerateCar));
            deceleratingCar = false;
            Handbrake();
        }
        else if (!useTouchControls || touchControlsSetup)
        {
            if (useTouchControls) RecoverTraction();
            else if (Input.GetKeyUp(KeyCode.Space)) RecoverTraction();
        }

        if (!fwdHeld && !revHeld && !hbHeld && !deceleratingCar)
        {
            InvokeRepeating(nameof(DecelerateCar), 0f, 0.1f);
            deceleratingCar = true;
        }
        if (!steeringInputHeld) ResetSteeringAngle();

        bool throttleActive = fwdHeld || revHeld;
        float absSpd = Mathf.Max(bodySpeedKmh, Mathf.Abs(carSpeed) * 0.65f);
        bool inActiveDriftContext = isDrifting || isTractionLocked || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f;
        float driftSlipThreshold = (inActiveDriftContext && throttleActive && steeringInputHeld) ? 1.2f : 4.2f;
        bool slidingAfterDrift = !isTractionLocked && absSpd > 5f &&
            (postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || Mathf.Abs(localVelocityX) > driftSlipThreshold);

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
            Vector3 v = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            if (driftCapForwardSpeed < 0f) driftCapForwardSpeed = v.z;
            else if (v.z > driftCapForwardSpeed)
            {
                v.z = Mathf.MoveTowards(v.z, driftCapForwardSpeed, Time.deltaTime * 18f);
                carRigidbody.linearVelocity = transform.TransformDirection(v);
            }
        }
        else
        {
            driftCapForwardSpeed = -1f;
        }

        if (!currentlySlidingOrDrifting && steeringInputHeld && carRigidbody != null && absSpd > 65f && localVelocityZ > 15f)
        {
            Vector3 v = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float highSpeedFactor = Mathf.Clamp01((absSpd - 65f) / Mathf.Max(20f, maxSpeed - 65f));
            v.z += highSpeedFactor * 2.2f * Mathf.Abs(steeringAxis) * Time.deltaTime;
            carRigidbody.linearVelocity = transform.TransformDirection(v);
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
            float maxAngle = GetEffectiveMaxSteerAngle();
            steeringAxis = Mathf.MoveTowards(steeringAxis, 0f, Time.deltaTime * (4.2f + steeringSpeed * 5.5f));

            float maxDegPerSec = maxAngle * (1.35f + steeringSpeed * 2.8f);
            float targetAngle = steeringAxis * maxAngle;
            float smoothRate = Mathf.Clamp01(Time.deltaTime * (4.5f + steeringSpeed * 6f));

            float nextLeft = Mathf.Lerp(frontLeftCollider.steerAngle,
                Mathf.MoveTowards(frontLeftCollider.steerAngle, targetAngle, maxDegPerSec * Time.deltaTime), smoothRate);
            float nextRight = Mathf.Lerp(frontRightCollider.steerAngle,
                Mathf.MoveTowards(frontRightCollider.steerAngle, targetAngle, maxDegPerSec * Time.deltaTime), smoothRate);

            frontLeftCollider.steerAngle = nextLeft;
            frontRightCollider.steerAngle = nextRight;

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
            brakeVisualRollAngle = (brakeVisualRollAngle + ((localVelocityZ / radius) * Mathf.Rad2Deg) * Time.deltaTime) % 360f;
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

        float totalSpeed = carRigidbody.linearVelocity.magnitude;
        if (totalSpeed < 3.5f) return;

        float slipAngleDeg = Mathf.Atan2(Mathf.Abs(localVelocityX), Mathf.Max(0.25f, Mathf.Abs(localVelocityZ))) * Mathf.Rad2Deg;
        float maxAllowedAngle = Mathf.Clamp(maxDriftSlipAngleDeg + (isTractionLocked ? 14f : 0f), 20f, 85f);
        if (slipAngleDeg <= maxAllowedAngle) return;

        float excessRatio = Mathf.Clamp01((slipAngleDeg - maxAllowedAngle) / 28f);
        float strengthMult = isTractionLocked ? 0.15f : 1f;
        float dampingFactor = Mathf.Clamp01(Time.deltaTime * slipAngleProtectionStrength * strengthMult * (0.45f + excessRatio * 1.15f));

        Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
        float speedBeforeClamp = localVel.magnitude;

        float allowedLateralSpeed = Mathf.Tan(maxAllowedAngle * Mathf.Deg2Rad) * Mathf.Max(1.2f, Mathf.Abs(localVel.z));
        localVel.x = Mathf.Lerp(localVel.x, Mathf.Clamp(localVel.x, -allowedLateralSpeed, allowedLateralSpeed), dampingFactor);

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
        if (!(isDrifting || isTractionLocked || Mathf.Abs(localVelocityX) > 4.2f) || totalSpeedKmh < 12f) return;

        float yawLimit = isTractionLocked ? handbrakeSpinLimit : Mathf.Max(0.6f, maxDriftYawSpeed);
        Vector3 angVel = carRigidbody.angularVelocity;
        if (Mathf.Abs(angVel.y) > yawLimit)
        {
            angVel.y = Mathf.Lerp(angVel.y, Mathf.Clamp(angVel.y, -yawLimit, yawLimit), Mathf.Clamp01(Time.deltaTime * antiSpinYawDamping));
            carRigidbody.angularVelocity = angVel;
        }
    }

    bool IsDriftSteerActive() => isDrifting || isTractionLocked;

    float GetEffectiveMaxSteerAngle()
    {
        float baseMax = maxSteeringAngle + (IsDriftSteerActive() ? Mathf.Clamp(driftSteerAngleBonus, 0f, 25f) : 0f);
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed));
        float scale = IsDriftSteerActive()
            ? Mathf.Clamp(highSpeedDriftSteerScale, 0.2f, 1.5f)
            : Mathf.Clamp(highSpeedSteerScale, 0.2f, 1f);
        return baseMax * Mathf.Lerp(1f, scale, speedRatio);
    }

    void SmoothBothFrontSteerAngles(float targetAngle, float blendFactor)
    {
        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, targetAngle, blendFactor);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, targetAngle, blendFactor);
    }

    void ApplySteerAngle()
    {
        bool driftActive = IsDriftSteerActive();
        float rate = Mathf.Clamp01(steeringSpeed * Mathf.Lerp(1.25f, driftActive ? 0.95f : 0.55f, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed))));
        SmoothBothFrontSteerAngles(steeringAxis * GetEffectiveMaxSteerAngle(), rate);
    }

    void ApplyCounterSteerAssist()
    {
        if (steeringInputHeld || counterSteerAssist <= 0f || frontLeftCollider == null || frontRightCollider == null) return;
        if (bodySpeedKmh <= 4f || !IsDriftSteerActive()) return;

        float effectiveMaxAngle = GetEffectiveMaxSteerAngle();
        float highSpeedFactor = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(40f, maxSpeed));
        float slipNorm = Mathf.Clamp(localVelocityX / 8.5f, -1f, 1f);
        float counterAngle = slipNorm * effectiveMaxAngle * (counterSteerAssist * 0.75f);
        float targetAngle = Mathf.Clamp(steeringAxis * effectiveMaxAngle + counterAngle, -effectiveMaxAngle, effectiveMaxAngle);
        float blendFactor = Mathf.Clamp01(steeringSpeed * Mathf.Lerp(1.6f, 0.9f, highSpeedFactor) * (0.35f + counterSteerAssist));

        SmoothBothFrontSteerAngles(targetAngle, blendFactor);
    }

    void ApplyRearSidewaysFriction(float stiffnessMult, float slipScale)
    {
        RLwheelFriction.stiffness = RLWinitialStiffness * stiffnessMult;
        RLwheelFriction.extremumSlip = RLWextremumSlip * slipScale;
        rearLeftCollider.sidewaysFriction = RLwheelFriction;

        RRwheelFriction.stiffness = RRWinitialStiffness * stiffnessMult;
        RRwheelFriction.extremumSlip = RRWextremumSlip * slipScale;
        rearRightCollider.sidewaysFriction = RRwheelFriction;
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
        ReadInputs(out bool fwdHeld, out bool revHeld, out _, out _, out _);
        bool throttleHeld = fwdHeld || revHeld;

        bool inPostHandbrakeWheelspin = launchSpinEnabled && postHandbrakeWheelspinTimer > 0f && absSpeed < Mathf.Max(launchSpinSpeed * 3.0f, 85f);
        bool inLaunch = launchSpinEnabled && ((throttleHeld && absSpeed > 0.25f && absSpeed < launchSpinSpeed) || inPostHandbrakeWheelspin);
        bool steeringDuringLaunch = inLaunch && Mathf.Abs(steeringAxis) > 0.15f;

        isLaunchSpinning = inLaunch;
        if (inLaunch) launchSpinDirection = (revHeld || localVelocityZ < -0.5f) ? -1f : 1f;

        float targetBlend = inLaunch ? 1f : 0f;
        launchBlend = Mathf.MoveTowards(launchBlend, targetBlend, throttleHeld ? launchBlendSpeed * Time.deltaTime : launchBlendSpeed * 4f * Time.deltaTime);

        float activeLaunchGrip = steeringDuringLaunch ? Mathf.Max(0.08f, launchGrip * 0.65f) : launchGrip;
        float targetGrip = Mathf.Lerp(roadGrip, activeLaunchGrip, launchBlend);

        if (throttleHeld && launchBlend > 0.02f && steeringDuringLaunch && launchSteerKick > 0f && carRigidbody != null)
        {
            float dirSign = localVelocityZ < -0.5f ? -1f : 1f;
            carRigidbody.AddTorque(transform.up * (steeringAxis * launchSteerKick * launchBlend * dirSign * 1.65f), ForceMode.Acceleration);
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

        float effectiveRearGrip = ((sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) && !inLaunch)
            ? Mathf.Max(targetGrip, Mathf.Clamp(driftRearGripFloor, 0.2f, 1.2f))
            : targetGrip;

        float slipBoost = Mathf.Max(launchBlend, (sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) ? 0.55f : 0f);
        ApplyRearSidewaysFriction(effectiveRearGrip, Mathf.Lerp(1f, 1.75f, slipBoost));
    }

    public void CarSpeedUI()
    {
        if (!useUI || carSpeedText == null) return;
        try { carSpeedText.text = Mathf.RoundToInt(Mathf.Abs(carSpeed)).ToString(); }
        catch (Exception ex) { Debug.LogWarning(ex); }
    }

    void StepTurn(float dir)
    {
        bool driftActive = IsDriftSteerActive();
        float speedRateMult = Mathf.Lerp(1.25f, driftActive ? 1.05f : 0.55f, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed)));
        float driftInputMult = driftActive ? 1.25f : 1f;
        steeringAxis = Mathf.Clamp(steeringAxis + dir * Time.deltaTime * 10f * steeringSpeed * speedRateMult * driftInputMult, -1f, 1f);
        ApplySteerAngle();
    }

    public void TurnLeft() => StepTurn(-1f);
    public void TurnRight() => StepTurn(1f);

    public void ResetSteeringAngle()
    {
        float speedRateMult = Mathf.Lerp(1.25f, 0.65f, Mathf.Clamp01(bodySpeedKmh / Mathf.Max(20f, maxSpeed)));
        steeringAxis = Mathf.MoveTowards(steeringAxis, 0f, Time.deltaTime * 10f * steeringSpeed * speedRateMult);
        if (Mathf.Abs(steeringAxis) < 0.01f) steeringAxis = 0f;
        ApplySteerAngle();
    }

    void ApplyVisualFrontWheelPose(WheelCollider collider, GameObject wheelMesh)
    {
        if (collider == null || wheelMesh == null) return;
        collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        float steerOffset = collider.steerAngle * (visualFrontSteerMultiplier - 1f);
        wheelMesh.transform.SetPositionAndRotation(pos, Quaternion.AngleAxis(steerOffset, transform.up) * rot);
    }

    void UpdateRearWheelMesh(WheelCollider collider, GameObject mesh, bool isRight)
    {
        collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        if (isTractionLocked)
        {
            if (!rearWheelsLocked)
            {
                Quaternion invCarRot = Quaternion.Inverse(transform.rotation);
                lockedRearLeftLocalRot = invCarRot * rearLeftMesh.transform.rotation;
                lockedRearRightLocalRot = invCarRot * rearRightMesh.transform.rotation;
                if (isRight) rearWheelsLocked = true;
            }
            mesh.transform.SetPositionAndRotation(pos, transform.rotation * (isRight ? lockedRearRightLocalRot : lockedRearLeftLocalRot));
        }
        else if (brakeAxis > 0.01f && Mathf.Abs(localVelocityZ) > 0.4f)
        {
            Quaternion steerOnly = Quaternion.Euler(0f, collider.steerAngle, 0f);
            Quaternion rollRot = Quaternion.Euler(brakeVisualRollAngle, 0f, 0f);
            mesh.transform.SetPositionAndRotation(pos, transform.rotation * steerOnly * rollRot);
        }
        else
        {
            mesh.transform.SetPositionAndRotation(pos, rot * Quaternion.Euler(extraRearSpinAngle, 0f, 0f));
        }
    }

    void AnimateWheelMeshes()
    {
        try
        {
            ApplyVisualFrontWheelPose(frontLeftCollider, frontLeftMesh);
            ApplyVisualFrontWheelPose(frontRightCollider, frontRightMesh);
            UpdateRearWheelMesh(rearLeftCollider, rearLeftMesh, false);
            UpdateRearWheelMesh(rearRightCollider, rearRightMesh, true);
        }
        catch (Exception ex) { Debug.LogWarning(ex); }
    }

    public void GoForward()
    {
        ApplyNormalAndLaunchGrip();
        throttleAxis = Mathf.Min(1f, throttleAxis + Time.deltaTime * 3f);

        if (Mathf.RoundToInt(bodySpeedKmh) < maxSpeed)
            ApplyMotorTorqueToWheels(accelerationMultiplier * 46f, 1f);
        else
            ThrottleOff();
    }

    public void GoReverse()
    {
        ApplyNormalAndLaunchGrip();
        if (throttleAxis > 0f) throttleAxis = 0f;
        throttleAxis = Mathf.Max(-1f, throttleAxis - Time.deltaTime * 6f);

        if (localVelocityZ > 1.2f) Brakes();
        else if (Mathf.Abs(Mathf.RoundToInt(localVelocityZ * 3.6f)) < maxReverseSpeed)
            ApplyMotorTorqueToWheels(accelerationMultiplier * 50f, -1f);
        else
            ThrottleOff();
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
            CancelInvoke(nameof(DecelerateCar));
        }
    }

    public void Brakes()
    {
        if (brakeEntrySpeedKmh < 0f) brakeEntrySpeedKmh = Mathf.Max(bodySpeedKmh, 1f);
        brakeAxis = 1f;

        float minFloor = Mathf.Clamp(brakeMinFactor, 0.25f, 0.9f);
        float speedRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(15f, maxSpeed));
        float dropRatio = Mathf.Clamp01(bodySpeedKmh / Mathf.Max(brakeEntrySpeedKmh, 25f));

        float trailScale = brakeEntrySpeedKmh > 25f
            ? Mathf.Lerp(minFloor, 1.05f, Mathf.Lerp(speedRatio, dropRatio, 0.65f))
            : Mathf.Max(minFloor, 0.85f);

        float totalBrake = brakeForce * brakeAxis * trailScale;
        SetAllBrakeTorque(totalBrake * 0.42f, totalBrake * 1.05f);
    }

    public void ReleaseBrakes()
    {
        brakeAxis = 0f;
        brakeEntrySpeedKmh = -1f;
        SetAllBrakeTorque(0f, 0f);
    }

    public void Handbrake()
    {
        isLaunchSpinning = false;
        launchBlend = 0f;
        postHandbrakeWheelspinTimer = 1.15f;
        CancelInvoke(nameof(RecoverTraction));

        driftingAxis = Mathf.Min(1f, driftingAxis + Time.deltaTime * 4.5f);
        isDrifting = bodySpeedKmh > 6f;

        float grip = Mathf.Lerp(roadGrip, handbrakeGrip, driftingAxis);
        ApplyRearSidewaysFriction(grip, 1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));

        rearLeftCollider.motorTorque = 0f;
        rearRightCollider.motorTorque = 0f;
        float rearBrakeTorque = brakeForce * Mathf.Clamp(handbrakeBrakeStrength, 0.05f, 1.5f) * 0.42f * Mathf.Max(0.35f, driftingAxis);
        rearLeftCollider.brakeTorque = rearBrakeTorque;
        rearRightCollider.brakeTorque = rearBrakeTorque;

        ReadInputs(out bool fwdHeld, out bool revHeld, out _, out bool turnLeftHeld, out bool turnRightHeld);
        if (!fwdHeld && !revHeld && !turnLeftHeld && !turnRightHeld && carRigidbody != null)
        {
            float slowFactor = Mathf.Clamp01(handbrakeBrakeStrength) * driftingAxis;
            float dragMultiplier = 1f / (1f + (Time.deltaTime * (0.35f + slowFactor * 0.65f)));

            Vector3 vel = carRigidbody.linearVelocity;
            vel.x *= dragMultiplier;
            vel.z *= dragMultiplier;
            carRigidbody.linearVelocity = vel;

            if (carRigidbody.linearVelocity.magnitude < 0.2f)
                carRigidbody.linearVelocity = Vector3.zero;
        }

        isTractionLocked = true;
    }

    public void DriftCarPS()
    {
        try { SetEffectsActive(useEffects); }
        catch (Exception ex) { Debug.LogWarning(ex); }
    }

    public void RecoverTraction()
    {
        if (isTractionLocked) postHandbrakeWheelspinTimer = 1.15f;
        isTractionLocked = false;
        rearWheelsLocked = false;
        driftingAxis = Mathf.Max(0f, driftingAxis - Time.deltaTime / 1.35f);

        rearLeftCollider.brakeTorque = 0f;
        rearRightCollider.brakeTorque = 0f;

        if (driftingAxis > 0.01f)
        {
            float grip = Mathf.Lerp(roadGrip, handbrakeGrip, driftingAxis);
            ApplyRearSidewaysFriction(grip, 1f + (handbrakeDriftMultiplier * 0.35f * driftingAxis));
            Invoke(nameof(RecoverTraction), Time.deltaTime);
        }
        else
        {
            ApplyNormalAndLaunchGrip();
        }
    }
}