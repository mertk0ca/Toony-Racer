using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
public class Ferrari458Controller : MonoBehaviour
{
    [Header("Tekerlek Bileşenleri (WheelColliders)")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    [Header("Tekerlek Görselleri (Meshes)")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Drift Efektleri (Duman & Lastik İzi)")]
    public bool useEffects = true;
    public ParticleSystem RLWParticleSystem;
    public ParticleSystem RRWParticleSystem;
    public TrailRenderer RLWTireSkid;
    public TrailRenderer RRWTireSkid;

    [Header("CAR SETUP")]
    [Range(60, 340)] public int maxSpeed = 325;
    [Range(15, 100)] public int maxReverseSpeed = 50;
    [Range(1, 10)] public int accelerationMultiplier = 9;
    [Range(10, 45)] public int maxSteeringAngle = 30;
    [Range(0.1f, 1f)] public float steeringSpeed = 1f;
    [Range(100, 800)] public int brakeForce = 600;
    [Range(0.5f, 10f)] public float brakeBuildSpeed = 10f;
    [Range(0.25f, 0.9f)] public float trailBrakeMinFactor = 0.55f;
    [Range(0.1f, 5f)] public float decelerationMultiplier = 1f;
    [Range(1, 10)] public int driftMultiplier = 10;
    public Vector3 massCenterOfCar = new Vector3(0f, -0.35f, 0f);
    public Transform centerOfMassObject;
    public float curbWeight1485or300 = 1485f;

    [Header("GEARBOX (458 DCT & NA V8)")]
    [Range(1, 7)] public int forwardGears = 7;
    [Range(6000, 10000)] public int redlineMaxRpm = 9000;
    [Range(950, 1500)] public int idleRpm = 950;
    [Range(2.5f, 7.0f)] public float finalDriveRatio = 5.14f;
    [Range(0.05f, 0.08f)] public float dctShiftTime = 0.065f;
    [Range(0.85f, 0.99f)] public float upshiftRpmRatio = 0.96f;
    [Range(0.45f, 0.72f)] public float downshiftRpmRatio = 0.56f;
    [Range(0.0f, 2.5f)] public float aeroDragFactor = 0.75f;
    public bool logGearToConsole = true;
    public bool showOnScreenHud = true;

    [Header("GTA 5 FEEL")]
    [Range(0.8f, 3.0f)] public float roadGrip = 1.4f;
    public bool launchSpin = true;
    [Range(4f, 35f)] public float launchSpinSpeed = 35f;
    [Range(0.1f, 1.0f)] public float launchGrip = 0.6f;
    [Range(0f, 3.5f)] public float launchSteerKick = 0.1f;
    [Range(0f, 2500f)] public float launchSpinVisualSpeed = 1100f;
    [Range(0.5f, 12f)] public float launchBlendSpeed = 1f;
    [Range(0f, 1f)] public float counterSteerAssist = 1f;
    [Range(0.2f, 1.2f)] public float driftRearGripFloor = 0.62f;
    [Range(20f, 75f)] public float maxDriftSlipAngleDeg = 42f;
    [Range(0f, 15f)] public float slipAngleProtectionStrength = 8.5f;
    [Range(0.6f, 3.5f)] public float maxDriftYawSpeed = 1.55f;
    [Range(0f, 12f)] public float antiSpinYawDamping = 5.5f;
    [Range(0f, 25f)] public float driftSteerAngleBonus = 10f;
    [Range(0.2f, 1f)] public float highSpeedSteerScale = 0.6f;
    [Range(0.2f, 1.5f)] public float highSpeedDriftSteerScale = 0.92f;
    [Range(0.2f, 0.85f)] public float handbrakeGrip = 0.42f;
    [Range(0.05f, 1.5f)] public float handbrakeBrakeStrength = 0.1f;
    [Range(0.8f, 4.5f)] public float handbrakeSpinLimit = 2.5f;

    [Header("Motor ve Şasi Ek Parametreler")]
    public AnimationCurve torqueCurve;
    public float revLimiterCutRPM = 9200f;
    public float engineInertia = 0.18f;
    [Range(0f, 1f)] public float engineBraking = 0.12f;
    [Range(0.1f, 4f)] public float torqueMultiplier = 1.35f;
    [Range(0f, 1f)] public float differentialLockRatio = 0.45f;
    public bool f1TracEnabled = true;
    [Range(0f, 1f)] public float tractionControlSlipLimit = 0.22f;
    public float dragCoefficient = 0.33f;
    public float frontalArea = 2.02f;
    public bool enableDownforce = true;
    public float maxDownforceNewton = 1800f;
    public float handbrakeTorque = 5500f;

    [Header("Canlı Telemetri")]
    public float currentRPM;
    public int currentGear = 1;
    public float currentSpeedKmh;
    public bool isShifting;
    public bool isDrifting;
    public bool isTractionLocked;

    static readonly float[] Ferrari458GearRatios = new float[]
    {
        3.08f, // 1. Vites
        2.19f, // 2. Vites
        1.63f, // 3. Vites
        1.29f, // 4. Vites
        1.03f, // 5. Vites
        0.84f, // 6. Vites
        0.69f  // 7. Vites
    };

    private Rigidbody rb;
    private float[] activeGearRatios;
    private float throttleInput;
    private float brakeInput;
    private float steerInput;
    private bool handbrakeInput;
    private float revLimiterTimer;

    private float steeringAxis;
    private float driftingAxis;
    private float localVelocityX;
    private float localVelocityZ;
    private float driftCapForwardSpeed = -1f;
    private bool steeringInputHeld;
    private bool wasSlidingOrDrifting;
    private bool isLaunchSpinning;
    private float launchSpinDirection = 1f;
    private float launchBlend;
    private float postHandbrakeWheelspinTimer;
    private float extraRearSpinAngle;

    private int lastLoggedGear = int.MinValue;
    private float timeSpentInCurrentGear;

    private WheelFrictionCurve FLwheelFriction;
    private float FLWinitialStiffness;
    private WheelFrictionCurve FRwheelFriction;
    private float FRWinitialStiffness;
    private WheelFrictionCurve RLwheelFriction;
    private float RLWextremumSlip;
    private float RLWinitialStiffness;
    private WheelFrictionCurve RRwheelFriction;
    private float RRWextremumSlip;
    private float RRWinitialStiffness;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = curbWeight1485or300;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.centerOfMass = centerOfMassObject != null
            ? transform.InverseTransformPoint(centerOfMassObject.position)
            : massCenterOfCar;

        if (torqueCurve == null || torqueCurve.length == 0)
        {
            SetupDefaultTorqueCurve();
        }

        RebuildGearbox();
        CacheWheelFrictions();
        currentRPM = idleRpm;
        LogGearIfChanged(true);
    }

    private void Start()
    {
        if (!useEffects)
        {
            StopDriftEffects();
        }
        else
        {
            if (RLWTireSkid != null) RLWTireSkid.emitting = false;
            if (RRWTireSkid != null) RRWTireSkid.emitting = false;
        }
    }

    private void RebuildGearbox()
    {
        int gears = Mathf.Clamp(forwardGears, 1, 7);
        activeGearRatios = new float[gears];
        for (int i = 0; i < gears; i++)
        {
            activeGearRatios[i] = Ferrari458GearRatios[i];
        }
    }

    private void CacheWheelFrictions()
    {
        if (frontLeftWheel != null)
        {
            FLwheelFriction = frontLeftWheel.sidewaysFriction;
            FLWinitialStiffness = Mathf.Max(0.1f, FLwheelFriction.stiffness);
        }
        if (frontRightWheel != null)
        {
            FRwheelFriction = frontRightWheel.sidewaysFriction;
            FRWinitialStiffness = Mathf.Max(0.1f, FRwheelFriction.stiffness);
        }
        if (rearLeftWheel != null)
        {
            RLwheelFriction = rearLeftWheel.sidewaysFriction;
            RLWextremumSlip = RLwheelFriction.extremumSlip;
            RLWinitialStiffness = Mathf.Max(0.1f, RLwheelFriction.stiffness);
        }
        if (rearRightWheel != null)
        {
            RRwheelFriction = rearRightWheel.sidewaysFriction;
            RRWextremumSlip = RRwheelFriction.extremumSlip;
            RRWinitialStiffness = Mathf.Max(0.1f, RRwheelFriction.stiffness);
        }
    }

    private void Update()
    {
        GetInputs();
        HandleManualShifting();
        UpdateDriftAssistAndGrip();
        UpdateWheelVisuals();
        UpdateDriftEffects();
    }

    private void FixedUpdate()
    {
        currentSpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
        localVelocityX = localVel.x;
        localVelocityZ = localVel.z;

        timeSpentInCurrentGear += Time.fixedDeltaTime;

        CalculateEngineRPM();
        HandleAutomaticShifting();
        ApplyDriveAndEDiff();
        ApplyBrakingAndSteering();
        ApplyDriftStabilityAndSpeedCap();
        ApplyAerodynamics();
    }

    private void GetInputs()
    {
        float v = Input.GetAxis("Vertical");
        if (Mathf.Approximately(v, 0f))
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v = 1f;
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v = -1f;
        }

        float h = Input.GetAxis("Horizontal");
        if (Mathf.Approximately(h, 0f))
        {
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h = 1f;
            else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h = -1f;
        }

        throttleInput = Mathf.Clamp01(v);
        brakeInput = Mathf.Clamp01(-v);
        steerInput = Mathf.Clamp(h, -1f, 1f);
        steeringInputHeld = Mathf.Abs(steerInput) > 0.05f;
        handbrakeInput = Input.GetKey(KeyCode.Space);

        if (currentGear == 0)
        {
            float temp = throttleInput;
            throttleInput = brakeInput;
            brakeInput = temp;
        }
    }

    private void UpdateDriftAssistAndGrip()
    {
        if (postHandbrakeWheelspinTimer > 0f)
        {
            postHandbrakeWheelspinTimer = Mathf.Max(0f, postHandbrakeWheelspinTimer - Time.deltaTime);
        }

        if (handbrakeInput)
        {
            isLaunchSpinning = false;
            launchBlend = 0f;
            postHandbrakeWheelspinTimer = 1.15f;
            CancelInvoke(nameof(RecoverTraction));
            driftingAxis = Mathf.Min(1f, driftingAxis + Time.deltaTime * 4.5f);
            isDrifting = currentSpeedKmh > 6f;
            isTractionLocked = true;
            ApplyHandbrakeGrip();
        }
        else if (isTractionLocked)
        {
            RecoverTraction();
        }
        else
        {
            ApplyNormalAndLaunchGrip();
        }

        bool throttleActive = throttleInput > 0.05f || brakeInput > 0.05f;
        bool inActiveDriftContext = isDrifting || isTractionLocked || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f;
        float driftSlipThreshold = (inActiveDriftContext && throttleActive && steeringInputHeld) ? 1.2f : 4.2f;
        bool slidingAfterDrift = !isTractionLocked && currentSpeedKmh > 5f && (postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || Mathf.Abs(localVelocityX) > driftSlipThreshold);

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
        if (wasSlidingOrDrifting && !currentlySlidingOrDrifting && frontLeftWheel != null)
        {
            float activeMaxAngle = Mathf.Max(1f, GetEffectiveMaxSteerAngle());
            steeringAxis = Mathf.Clamp(frontLeftWheel.steerAngle / activeMaxAngle, -1f, 1f);
        }
        wasSlidingOrDrifting = currentlySlidingOrDrifting;

        if (!isTractionLocked && isLaunchSpinning && launchSpinVisualSpeed > 0f)
        {
            extraRearSpinAngle = (extraRearSpinAngle + launchSpinDirection * launchSpinVisualSpeed * Time.deltaTime) % 360f;
        }
        else
        {
            extraRearSpinAngle = 0f;
        }

        ResetFrontDriftGrip();
    }

    private void UpdateDriftEffects()
    {
        if (!useEffects)
        {
            StopDriftEffects();
            return;
        }

        bool throttleHeld = throttleInput > 0.05f || brakeInput > 0.05f;
        bool activeSmoke = isDrifting && (throttleHeld || isTractionLocked || Mathf.Abs(localVelocityX) > 4.5f) && currentSpeedKmh > 4f;

        if (activeSmoke)
        {
            if (RLWParticleSystem != null && !RLWParticleSystem.isPlaying) RLWParticleSystem.Play();
            if (RRWParticleSystem != null && !RRWParticleSystem.isPlaying) RRWParticleSystem.Play();
        }
        else
        {
            if (RLWParticleSystem != null && RLWParticleSystem.isPlaying) RLWParticleSystem.Stop();
            if (RRWParticleSystem != null && RRWParticleSystem.isPlaying) RRWParticleSystem.Stop();
        }

        bool launchSkid = launchSpin && currentSpeedKmh > 0.6f && currentSpeedKmh < Mathf.Max(launchSpinSpeed * 2.5f, 65f) && isDrifting && throttleHeld;
        bool emitSkid = ((isDrifting || isTractionLocked) && currentSpeedKmh > 6f) || launchSkid;

        if (RLWTireSkid != null) RLWTireSkid.emitting = emitSkid;
        if (RRWTireSkid != null) RRWTireSkid.emitting = emitSkid;
    }

    private void StopDriftEffects()
    {
        if (RLWParticleSystem != null && RLWParticleSystem.isPlaying) RLWParticleSystem.Stop();
        if (RRWParticleSystem != null && RRWParticleSystem.isPlaying) RRWParticleSystem.Stop();
        if (RLWTireSkid != null) RLWTireSkid.emitting = false;
        if (RRWTireSkid != null) RRWTireSkid.emitting = false;
    }

    private void ApplyHandbrakeGrip()
    {
        float grip = Mathf.Lerp(roadGrip, handbrakeGrip, driftingAxis);
        if (rearLeftWheel != null)
        {
            RLwheelFriction.extremumSlip = RLWextremumSlip * (1f + (driftMultiplier * 0.35f * driftingAxis));
            RLwheelFriction.stiffness = RLWinitialStiffness * grip;
            rearLeftWheel.sidewaysFriction = RLwheelFriction;
        }
        if (rearRightWheel != null)
        {
            RRwheelFriction.extremumSlip = RRWextremumSlip * (1f + (driftMultiplier * 0.35f * driftingAxis));
            RRwheelFriction.stiffness = RRWinitialStiffness * grip;
            rearRightWheel.sidewaysFriction = RRwheelFriction;
        }
    }

    private void RecoverTraction()
    {
        bool justReleasedHandbrake = isTractionLocked;
        isTractionLocked = false;
        if (justReleasedHandbrake)
        {
            postHandbrakeWheelspinTimer = 1.15f;
        }

        driftingAxis = Mathf.Max(0f, driftingAxis - Time.deltaTime / 1.35f);
        if (driftingAxis > 0.01f)
        {
            ApplyHandbrakeGrip();
            Invoke(nameof(RecoverTraction), Time.deltaTime);
        }
        else
        {
            ApplyNormalAndLaunchGrip();
        }
    }

    private void ApplyNormalAndLaunchGrip()
    {
        if (isTractionLocked)
        {
            isLaunchSpinning = false;
            launchBlend = Mathf.MoveTowards(launchBlend, 0f, launchBlendSpeed * 2f * Time.deltaTime);
            return;
        }

        bool throttleHeld = throttleInput > 0.05f || brakeInput > 0.05f;
        bool inPostHandbrakeWheelspin = launchSpin && postHandbrakeWheelspinTimer > 0f && currentSpeedKmh < Mathf.Max(launchSpinSpeed * 2.5f, 65f);
        bool inLaunch = launchSpin && ((throttleHeld && currentSpeedKmh > 0.25f && currentSpeedKmh < launchSpinSpeed) || inPostHandbrakeWheelspin);
        bool steeringDuringLaunch = inLaunch && Mathf.Abs(steeringAxis) > 0.15f;

        isLaunchSpinning = inLaunch;
        if (inLaunch)
        {
            launchSpinDirection = localVelocityZ < -0.5f ? -1f : 1f;
        }

        float targetBlend = inLaunch ? 1f : 0f;
        float blendRate = throttleHeld ? launchBlendSpeed : launchBlendSpeed * 4f;
        launchBlend = Mathf.MoveTowards(launchBlend, targetBlend, blendRate * Time.deltaTime);

        float activeLaunchGrip = steeringDuringLaunch ? Mathf.Max(0.08f, launchGrip * 0.65f) : launchGrip;
        float targetGrip = Mathf.Lerp(roadGrip, activeLaunchGrip, launchBlend);

        bool alreadyDriftingOrPostHandbrake = isDrifting || postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f;
        bool sustainingDriftSlip = alreadyDriftingOrPostHandbrake && throttleHeld && steeringInputHeld && currentSpeedKmh > 8f && Mathf.Abs(localVelocityX) > 1.2f;
        bool slidingAfterHandbrakeOrSevereSlip = currentSpeedKmh > 5f && (postHandbrakeWheelspinTimer > 0f || driftingAxis > 0.02f || Mathf.Abs(localVelocityX) > 4.2f);
        isDrifting = sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip || (throttleHeld && inLaunch);

        float effectiveRearGrip = targetGrip;
        if ((sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) && !inLaunch)
        {
            effectiveRearGrip = Mathf.Max(targetGrip, Mathf.Clamp(driftRearGripFloor, 0.2f, 1.2f));
        }

        float slipScale = Mathf.Lerp(1f, 1.75f, Mathf.Max(launchBlend, (sustainingDriftSlip || slidingAfterHandbrakeOrSevereSlip) ? 0.55f : 0f));

        if (rearLeftWheel != null)
        {
            RLwheelFriction.stiffness = RLWinitialStiffness * effectiveRearGrip;
            RLwheelFriction.extremumSlip = RLWextremumSlip * slipScale;
            rearLeftWheel.sidewaysFriction = RLwheelFriction;
        }
        if (rearRightWheel != null)
        {
            RRwheelFriction.stiffness = RRWinitialStiffness * effectiveRearGrip;
            RRwheelFriction.extremumSlip = RRWextremumSlip * slipScale;
            rearRightWheel.sidewaysFriction = RRwheelFriction;
        }
    }

    private void ResetFrontDriftGrip()
    {
        if (frontLeftWheel != null)
        {
            FLwheelFriction.stiffness = FLWinitialStiffness;
            frontLeftWheel.sidewaysFriction = FLwheelFriction;
        }
        if (frontRightWheel != null)
        {
            FRwheelFriction.stiffness = FRWinitialStiffness;
            frontRightWheel.sidewaysFriction = FRwheelFriction;
        }
    }

    private float GetEffectiveMaxSteerAngle()
    {
        float speedRatio = Mathf.Clamp01(currentSpeedKmh / Mathf.Max(20f, maxSpeed));
        bool driftActive = isDrifting || isTractionLocked;
        float baseMax = driftActive ? (maxSteeringAngle + driftSteerAngleBonus) : maxSteeringAngle;
        float scale = driftActive
            ? Mathf.Lerp(1f, highSpeedDriftSteerScale, speedRatio)
            : Mathf.Lerp(1f, highSpeedSteerScale, speedRatio);
        return baseMax * scale;
    }

    private float GetActiveGearRatio()
    {
        if (currentGear == 0) return -3.15f;
        if (activeGearRatios == null || activeGearRatios.Length == 0) RebuildGearbox();
        int idx = Mathf.Clamp(currentGear - 1, 0, activeGearRatios.Length - 1);
        return activeGearRatios[idx];
    }

    private void CalculateEngineRPM()
    {
        float wheelRPM = (rearLeftWheel.rpm + rearRightWheel.rpm) * 0.5f;
        float activeGearRatio = Mathf.Abs(GetActiveGearRatio()) * finalDriveRatio;

        if (isShifting)
        {
            float targetShiftRPM = Mathf.Max(idleRpm, Mathf.Abs(wheelRPM * activeGearRatio));
            currentRPM = Mathf.Lerp(currentRPM, targetShiftRPM, Time.fixedDeltaTime * 12f);
            return;
        }

        float transmissionRPM = Mathf.Abs(wheelRPM * activeGearRatio);
        float targetEngineRPM = Mathf.Max(idleRpm + (throttleInput * 1100f), transmissionRPM);

        if (currentRPM >= redlineMaxRpm && throttleInput > 0.1f)
        {
            revLimiterTimer = 0.04f;
        }

        if (revLimiterTimer > 0f)
        {
            revLimiterTimer -= Time.fixedDeltaTime;
            targetEngineRPM -= 300f;
        }

        currentRPM = Mathf.Lerp(currentRPM, targetEngineRPM, Time.fixedDeltaTime / Mathf.Max(0.05f, engineInertia));
        currentRPM = Mathf.Clamp(currentRPM, idleRpm, revLimiterCutRPM);
    }

    private void ApplyDriveAndEDiff()
    {
        if (isShifting || revLimiterTimer > 0f)
        {
            rearLeftWheel.motorTorque = 0f;
            rearRightWheel.motorTorque = 0f;
            return;
        }

        if (throttleInput <= 0.02f && currentSpeedKmh < 0.5f)
        {
            rb.linearVelocity *= (1f / (1f + (0.025f * decelerationMultiplier)));
        }

        float engineTorque = torqueCurve.Evaluate(currentRPM);
        float netEngineTorque = (throttleInput > 0.02f)
            ? engineTorque * throttleInput
            : -engineTorque * engineBraking * Mathf.Clamp01(currentRPM / Mathf.Max(1000f, redlineMaxRpm));

        if (f1TracEnabled && throttleInput > 0.1f && !isDrifting && !isTractionLocked)
        {
            if (rearLeftWheel.GetGroundHit(out WheelHit hitL) && rearRightWheel.GetGroundHit(out WheelHit hitR))
            {
                float maxSlip = Mathf.Max(Mathf.Abs(hitL.forwardSlip), Mathf.Abs(hitR.forwardSlip));
                if (maxSlip > tractionControlSlipLimit)
                {
                    float cutFactor = Mathf.Clamp01(1f - ((maxSlip - tractionControlSlipLimit) * 2.2f));
                    netEngineTorque *= cutFactor;
                }
            }
        }

        float accelScale = accelerationMultiplier / 5f;
        float gearFactor = Mathf.Lerp(1.65f, 1.0f, Mathf.Clamp01((currentGear - 1) / 5f));
        float totalWheelTorque = netEngineTorque * GetActiveGearRatio() * finalDriveRatio * torqueMultiplier * accelScale * gearFactor;

        float dynamicLock = Mathf.Lerp(0.15f, differentialLockRatio, throttleInput);
        float rpmDiff = rearLeftWheel.rpm - rearRightWheel.rpm;
        float torqueTransfer = Mathf.Clamp(rpmDiff * dynamicLock * 2f, -Mathf.Abs(totalWheelTorque) * 0.25f, Mathf.Abs(totalWheelTorque) * 0.25f);

        rearLeftWheel.motorTorque = (totalWheelTorque * 0.5f) - torqueTransfer;
        rearRightWheel.motorTorque = (totalWheelTorque * 0.5f) + torqueTransfer;
    }

    private void ApplyBrakingAndSteering()
    {
        bool driftActive = isDrifting || isTractionLocked;
        float rateMult = driftActive ? 1.25f : 0.75f;
        if (steeringInputHeld)
        {
            steeringAxis = Mathf.MoveTowards(steeringAxis, steerInput, Time.fixedDeltaTime * 10f * steeringSpeed * rateMult);
        }
        else
        {
            steeringAxis = Mathf.MoveTowards(steeringAxis, 0f, Time.fixedDeltaTime * (4.2f + steeringSpeed * 5.5f));
        }

        float effectiveMaxSteer = GetEffectiveMaxSteerAngle();
        float targetAngle = steeringAxis * effectiveMaxSteer;

        if (!steeringInputHeld && counterSteerAssist > 0f && currentSpeedKmh > 4f && driftActive)
        {
            float slipNorm = Mathf.Clamp(localVelocityX / 8.5f, -1f, 1f);
            float counterAngle = slipNorm * effectiveMaxSteer * (counterSteerAssist * 0.75f);
            targetAngle = Mathf.Clamp(targetAngle + counterAngle, -effectiveMaxSteer, effectiveMaxSteer);
        }

        float steerLerp = Mathf.Clamp01(steeringSpeed * (driftActive ? 1.4f : 0.85f));
        float finalAngle = Mathf.Lerp(frontLeftWheel.steerAngle, targetAngle, steerLerp);
        frontLeftWheel.steerAngle = finalAngle;
        frontRightWheel.steerAngle = finalAngle;

        float speedRatio = Mathf.Clamp01(currentSpeedKmh / Mathf.Max(20f, maxSpeed));
        float brakeScale = Mathf.Lerp(trailBrakeMinFactor, 1f, speedRatio);
        float targetBrake = brakeInput * brakeForce * 6.5f * brakeScale;

        float currentFrontBrake = Mathf.MoveTowards(frontLeftWheel.brakeTorque, targetBrake * 0.62f, brakeBuildSpeed * 1200f * Time.fixedDeltaTime);
        float currentRearBrake = Mathf.MoveTowards(rearLeftWheel.brakeTorque, targetBrake * 0.38f, brakeBuildSpeed * 1200f * Time.fixedDeltaTime);

        frontLeftWheel.brakeTorque = currentFrontBrake;
        frontRightWheel.brakeTorque = currentFrontBrake;

        if (handbrakeInput)
        {
            rearLeftWheel.motorTorque = 0f;
            rearRightWheel.motorTorque = 0f;
            float hbTorque = handbrakeTorque * Mathf.Lerp(0.35f, 1.2f, handbrakeBrakeStrength);
            rearLeftWheel.brakeTorque = hbTorque;
            rearRightWheel.brakeTorque = hbTorque;
        }
        else
        {
            rearLeftWheel.brakeTorque = currentRearBrake;
            rearRightWheel.brakeTorque = currentRearBrake;
        }
    }

    private void ApplyDriftStabilityAndSpeedCap()
    {
        if (rb == null) return;

        bool currentlySlidingOrDrifting = isDrifting || isTractionLocked;

        if (launchSpin && throttleInput > 0.05f && launchBlend > 0.02f && Mathf.Abs(steeringAxis) > 0.15f && currentSpeedKmh < launchSpinSpeed && launchSteerKick > 0f)
        {
            float dirSign = localVelocityZ < -0.5f ? -1f : 1f;
            rb.AddTorque(transform.up * (steeringAxis * launchSteerKick * launchBlend * dirSign * 1.65f), ForceMode.Acceleration);
        }

        if (currentlySlidingOrDrifting && !isLaunchSpinning && localVelocityZ > 2f)
        {
            Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
            if (driftCapForwardSpeed < 0f)
            {
                driftCapForwardSpeed = localVel.z;
            }
            else if (localVel.z > driftCapForwardSpeed)
            {
                localVel.z = Mathf.MoveTowards(localVel.z, driftCapForwardSpeed, Time.fixedDeltaTime * 18f);
                rb.linearVelocity = transform.TransformDirection(localVel);
            }
        }
        else
        {
            driftCapForwardSpeed = -1f;
        }

        if (slipAngleProtectionStrength > 0f && rb.linearVelocity.magnitude > 3.5f)
        {
            float forwardMag = Mathf.Max(0.25f, Mathf.Abs(localVelocityZ));
            float slipAngleDeg = Mathf.Atan2(Mathf.Abs(localVelocityX), forwardMag) * Mathf.Rad2Deg;
            float maxAllowedAngle = Mathf.Clamp(maxDriftSlipAngleDeg + (isTractionLocked ? 14f : 0f), 20f, 85f);

            if (slipAngleDeg > maxAllowedAngle)
            {
                float strengthMult = isTractionLocked ? 0.25f : 1f;
                float excessRatio = Mathf.Clamp01((slipAngleDeg - maxAllowedAngle) / 28f);
                float dampingFactor = Mathf.Clamp01(Time.fixedDeltaTime * slipAngleProtectionStrength * strengthMult * (0.45f + excessRatio * 1.15f));

                Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
                float allowedLateralSpeed = Mathf.Tan(maxAllowedAngle * Mathf.Deg2Rad) * Mathf.Max(0.5f, localVel.z);
                localVel.x = Mathf.Lerp(localVel.x, Mathf.Clamp(localVel.x, -allowedLateralSpeed, allowedLateralSpeed), dampingFactor);
                rb.linearVelocity = transform.TransformDirection(localVel);
            }
        }

        if (antiSpinYawDamping > 0f && currentlySlidingOrDrifting && currentSpeedKmh > 12f)
        {
            float yawLimit = isTractionLocked ? handbrakeSpinLimit : Mathf.Max(0.6f, maxDriftYawSpeed);
            Vector3 angVel = rb.angularVelocity;
            if (Mathf.Abs(angVel.y) > yawLimit)
            {
                angVel.y = Mathf.Lerp(angVel.y, Mathf.Clamp(angVel.y, -yawLimit, yawLimit), Mathf.Clamp01(Time.fixedDeltaTime * antiSpinYawDamping));
                rb.angularVelocity = angVel;
            }
        }
    }

    private void ApplyAerodynamics()
    {
        float speedMs = rb.linearVelocity.magnitude;
        if (speedMs < 2f) return;

        float speedSq = speedMs * speedMs;
        float airDensity = 1.225f;
        float speedNorm = Mathf.Clamp01(currentSpeedKmh / Mathf.Max(40f, maxSpeed));
        float dragScale = Mathf.Lerp(0.25f, 1.0f, speedNorm * speedNorm) * Mathf.Max(0.1f, aeroDragFactor / 0.75f);
        float dragForce = 0.5f * airDensity * dragCoefficient * frontalArea * speedSq * dragScale;
        rb.AddForce(-rb.linearVelocity.normalized * dragForce);

        if (enableDownforce)
        {
            float maxSpeedMs = Mathf.Max(30f, maxSpeed) / 3.6f;
            float downforceFactor = Mathf.Clamp01(speedSq / (maxSpeedMs * maxSpeedMs));
            rb.AddForce(-transform.up * (maxDownforceNewton * downforceFactor));
        }
    }

    private void HandleManualShifting()
    {
        if (isShifting) return;
        int maxGearIdx = Mathf.Clamp(forwardGears, 1, 7);

        if (Input.GetKeyDown(KeyCode.E) && currentGear < maxGearIdx)
        {
            StartCoroutine(ShiftGear(currentGear + 1));
        }
        else if (Input.GetKeyDown(KeyCode.Q) && currentGear > 0)
        {
            StartCoroutine(ShiftGear(currentGear - 1));
        }
    }

    private void HandleAutomaticShifting()
    {
        if (isShifting) return;
        int maxGearIdx = Mathf.Clamp(forwardGears, 1, 7);

        float upshiftRPM = redlineMaxRpm * upshiftRpmRatio;
        float downshiftRPM = redlineMaxRpm * downshiftRpmRatio;

        if (currentGear >= 1 && currentGear < maxGearIdx && currentRPM >= upshiftRPM && throttleInput > 0.2f && timeSpentInCurrentGear >= 0.14f)
        {
            StartCoroutine(ShiftGear(currentGear + 1));
        }
        else if (currentGear > 1 && currentRPM <= downshiftRPM && timeSpentInCurrentGear >= 0.14f)
        {
            StartCoroutine(ShiftGear(currentGear - 1));
        }
    }

    private IEnumerator ShiftGear(int targetGear)
    {
        isShifting = true;
        yield return new WaitForSeconds(Mathf.Clamp(dctShiftTime, 0.05f, 0.08f));
        currentGear = targetGear;
        timeSpentInCurrentGear = 0f;
        isShifting = false;
        LogGearIfChanged(false);
    }

    private void LogGearIfChanged(bool force)
    {
        if (!logGearToConsole) return;
        if (force || currentGear != lastLoggedGear)
        {
            float elapsed = (lastLoggedGear == int.MinValue) ? 0f : timeSpentInCurrentGear;
            lastLoggedGear = currentGear;
            string gearText = currentGear == 0 ? "R (Geri Vites)" : $"Vites {currentGear} / {Mathf.Clamp(forwardGears, 1, 7)}";
            Debug.Log($"[Vites] {gearText} | Geçen Süre: {elapsed:0.00} sn | Hız: {currentSpeedKmh:0.0} km/h");
        }
    }

    private void OnGUI()
    {
        if (!showOnScreenHud || !Application.isPlaying) return;

        Rect boxRect = new Rect(20f, Screen.height - 96f, 245f, 76f);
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
        subStyle.normal.textColor = new Color(0.85f, 0.9f, 0.95f);

        string gearStr = currentGear == 0 ? "R" : currentGear.ToString();
        GUI.Label(new Rect(32f, Screen.height - 90f, 220f, 34f), $"{Mathf.RoundToInt(Mathf.Max(0f, currentSpeedKmh))} km/h", speedStyle);
        GUI.Label(new Rect(32f, Screen.height - 54f, 220f, 24f), $"Vites: {gearStr}   |   {Mathf.RoundToInt(currentRPM)} RPM", subStyle);
    }

    private void UpdateWheelVisuals()
    {
        UpdateSingleWheel(frontLeftWheel, frontLeftMesh, false);
        UpdateSingleWheel(frontRightWheel, frontRightMesh, false);
        UpdateSingleWheel(rearLeftWheel, rearLeftMesh, true);
        UpdateSingleWheel(rearRightWheel, rearRightMesh, true);
    }

    private void UpdateSingleWheel(WheelCollider col, Transform mesh, bool isRear)
    {
        if (col == null || mesh == null) return;
        col.GetWorldPose(out Vector3 pos, out Quaternion rot);
        if (isRear && !isTractionLocked && isLaunchSpinning && extraRearSpinAngle != 0f)
        {
            rot *= Quaternion.Euler(extraRearSpinAngle, 0f, 0f);
        }
        mesh.SetPositionAndRotation(pos, rot);
    }

    private void SetupDefaultTorqueCurve()
    {
        torqueCurve = new AnimationCurve(
            new Keyframe(1000f, 310f),
            new Keyframe(2000f, 385f),
            new Keyframe(3250f, 435f),
            new Keyframe(4500f, 485f),
            new Keyframe(6000f, 540f),
            new Keyframe(7500f, 505f),
            new Keyframe(8500f, 465f),
            new Keyframe(9000f, 445f),
            new Keyframe(9200f, 0f)
        );
    }
}