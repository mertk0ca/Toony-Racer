using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Hedef")]
    public Transform target;
    public Rigidbody targetRigidbody; // Boşsa otomatik bulur
    public PrometeoCarController carController; // Boşsa otomatik bulur

    [Header("GTA Yakın Takip Mesafe ve Açı")]
    public float distance = 4.6f;
    public float height = 1.65f;
    public float yawOffset = 0f; // Modelin +Z ekseni arkaya bakıyorsa 180 yap
    public Vector3 lookOffset = new Vector3(0f, 1.0f, 0f); // Arabanın ortası/gövde merkezi

    [Header("Drift ve Yön Harmanlama")]
    [Range(0f, 1f)]
    public float driftVelocityBlend = 0.45f;
    public float minSpeedForVelocity = 2.0f;
    public float yawSmoothTime = 0.22f;

    [Header("360 Orbit Fare Bakışı (Tıklamasız)")]
    public float mouseSensitivity = 2.2f;
    public float minLookPitch = -15f;
    public float maxLookPitch = 45f;

    [Header("Otomatik Geri Dönüş")]
    public float returnDelay = 2.0f; // Fare durduktan kaç saniye sonra dönsün
    public float returnSpeed = 5.0f;

    [Header("Yükseklik Yumuşatma")]
    public float heightSmoothTime = 0.12f;

    [Header("Hıza Göre FOV")]
    public Camera targetCamera;       // Boşsa GetComponent<Camera>() ile alır
    public float baseFov = 60f;
    public float maxFov = 78f;
    public float minFovSpeed = 5f;    // Bu hızın altında FOV artmaya başlamaz (m/s)
    public float maxFovSpeed = 35f;   // Bu hızda maxFov'a ulaşır (m/s)
    public float fovSmoothSpeed = 8f;

    [Header("Vites Geçiş Tepkisi")]
    public bool enableGearShiftFeel = true;
    public float upshiftKickBack = 0.24f;      // Vites büyürken kameranın hafif geri/dışa tepkisi (m)
    public float downshiftSurge = 0.18f;       // Vites küçülürken hafif ileri/yakın tepki (m)
    public float shiftPitchKick = 1.6f;        // Vites değişiminde anlık pitch/roll vurgu açısı (deg)
    public float shiftFovPulse = -2.4f;        // Vites büyürken kısa FOV düşüşü/toparlanması (deg)
    public float shiftPulseDuration = 0.24f;   // Vites tepkisinin sönüm süresi (sn)

    [Header("Egzoz Patlama Sallanması")]
    public bool enableExhaustShake = true;
    [Range(0f, 4f)]
    public float exhaustShakeIntensity = 1.15f;
    [Range(0.08f, 0.50f)]
    public float exhaustShakeDuration = 0.18f;
    [Range(15f, 65f)]
    public float exhaustShakeFrequency = 38f;

    private float currentYaw;
    private float yawVelocity;
    private float currentHeight;
    private float heightVelocity;

    // Serbest bakışta dünya eksenine sabitlenen yaw ve pitch açıları
    private float worldOrbitYaw;
    private float orbitPitchOffset;
    private bool isFreeLooking;

    private float idleTimer;
    private bool cursorLocked;
    private bool initialized;

    // Vites geçiş takibi
    private int lastObservedGear = int.MinValue;
    private float shiftPulseTimer;
    private float shiftPulseDirection; // +1 upshift, -1 downshift

    // Egzoz patlama sarsıntı durumu
    private float shakeTimer;
    private float shakeSeed;

    private void Start()
    {
        ResolveReferences();
        ResolveCamera();
        LockCursor(true);
        shakeSeed = Random.Range(0f, 100f);
    }

    private void OnDisable()
    {
        LockCursor(false);
    }

    public void TriggerExhaustShake(float strengthMultiplier = 1f)
    {
        if (!enableExhaustShake || exhaustShakeIntensity <= 0.001f)
            return;

        float clampedMult = Mathf.Clamp(strengthMultiplier, 0.35f, 2f);
        shakeTimer = Mathf.Max(shakeTimer, exhaustShakeDuration * clampedMult);
        shakeSeed = Random.Range(0f, 100f);
    }

    private void ResolveReferences()
    {
        if (targetRigidbody == null && target != null)
        {
            targetRigidbody = target.GetComponent<Rigidbody>();
            if (targetRigidbody == null)
            {
                targetRigidbody = target.GetComponentInParent<Rigidbody>();
            }
        }

        if (carController == null && target != null)
        {
            carController = target.GetComponent<PrometeoCarController>();
            if (carController == null)
            {
                carController = target.GetComponentInParent<PrometeoCarController>();
            }
            if (carController == null && targetRigidbody != null)
            {
                carController = targetRigidbody.GetComponent<PrometeoCarController>();
            }
        }

        if (targetRigidbody != null && targetRigidbody.interpolation == RigidbodyInterpolation.None)
        {
            targetRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void ResolveCamera()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (targetCamera != null)
        {
            targetCamera.fieldOfView = baseFov;
        }
    }

    private void LockCursor(bool lockState)
    {
        cursorLocked = lockState;
        Cursor.lockState = lockState ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockState;
    }

    private void UpdateGearShiftPulse()
    {
        if (!enableGearShiftFeel || carController == null)
        {
            shiftPulseTimer = 0f;
            return;
        }

        int gear = carController.currentGear;
        if (lastObservedGear == int.MinValue)
        {
            lastObservedGear = gear;
            return;
        }

        if (gear != lastObservedGear)
        {
            if (lastObservedGear > 0 && gear > 0)
            {
                shiftPulseDirection = gear > lastObservedGear ? 1f : -1f;
                shiftPulseTimer = Mathf.Max(0.05f, shiftPulseDuration);
            }
            lastObservedGear = gear;
        }

        if (shiftPulseTimer > 0f)
        {
            shiftPulseTimer = Mathf.Max(0f, shiftPulseTimer - Time.deltaTime);
        }
    }

    private float GetShiftPulseEnvelope()
    {
        if (!enableGearShiftFeel || shiftPulseTimer <= 0f || shiftPulseDuration <= 0.001f)
        {
            return 0f;
        }

        float normalizedRemaining = Mathf.Clamp01(shiftPulseTimer / shiftPulseDuration);
        return Mathf.Sin(normalizedRemaining * Mathf.PI) * normalizedRemaining;
    }

    private void HandleMouseLook()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            LockCursor(false);
            return;
        }

        if (!cursorLocked && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
        {
            LockCursor(true);
            return;
        }

        if (cursorLocked)
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            bool movedMouse = Mathf.Abs(mouseX) > 0.0001f || Mathf.Abs(mouseY) > 0.0001f;

            if (movedMouse)
            {
                if (!isFreeLooking)
                {
                    worldOrbitYaw = currentYaw;
                    isFreeLooking = true;
                }

                idleTimer = 0f;
                worldOrbitYaw = Mathf.Repeat(worldOrbitYaw + mouseX * mouseSensitivity, 360f);
                orbitPitchOffset = Mathf.Clamp(orbitPitchOffset - mouseY * mouseSensitivity, minLookPitch, maxLookPitch);
                return;
            }
        }

        if (isFreeLooking)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= returnDelay)
            {
                currentYaw = worldOrbitYaw;
                orbitPitchOffset = Mathf.LerpAngle(orbitPitchOffset, 0f, returnSpeed * Time.deltaTime);
                isFreeLooking = false;
            }
        }
        else
        {
            orbitPitchOffset = Mathf.LerpAngle(orbitPitchOffset, 0f, returnSpeed * Time.deltaTime);
        }
    }

    private void UpdateFov(float pulseEnvelope)
    {
        if (targetCamera == null) ResolveCamera();
        if (targetCamera == null || targetRigidbody == null) return;

#if UNITY_6000_0_OR_NEWER
        float speed = targetRigidbody.linearVelocity.magnitude;
#else
        float speed = targetRigidbody.velocity.magnitude;
#endif

        float speedRatio = Mathf.InverseLerp(minFovSpeed, maxFovSpeed, speed);
        float desiredFov = Mathf.Lerp(baseFov, maxFov, speedRatio);

        if (enableGearShiftFeel && pulseEnvelope > 0f)
        {
            desiredFov += shiftFovPulse * shiftPulseDirection * pulseEnvelope;
        }

        targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, desiredFov, fovSmoothSpeed * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (target == null) return;
        if (targetRigidbody == null || carController == null) ResolveReferences();

        UpdateGearShiftPulse();
        float pulseEnvelope = GetShiftPulseEnvelope();

        if (shakeTimer > 0f)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
        }

        Vector3 carForward = target.forward;
        carForward.y = 0f;
        if (carForward.sqrMagnitude < 0.0001f)
        {
            carForward = Vector3.forward;
        }
        carForward.Normalize();

        float desiredYaw = Mathf.Atan2(carForward.x, carForward.z) * Mathf.Rad2Deg + yawOffset;

        if (targetRigidbody != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector3 vel = targetRigidbody.linearVelocity;
#else
            Vector3 vel = targetRigidbody.velocity;
#endif
            Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
            float speed = flatVel.magnitude;

            if (speed > minSpeedForVelocity)
            {
                Vector3 moveDir = flatVel.normalized;
                float moveYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg + yawOffset;

                float angleDiff = Mathf.Abs(Mathf.DeltaAngle(desiredYaw, moveYaw));
                float driftFactor = Mathf.Clamp01(angleDiff / 75f) * driftVelocityBlend;

                desiredYaw = Mathf.LerpAngle(desiredYaw, moveYaw, driftFactor);
            }
        }

        Vector3 orbitCenter = target.position + lookOffset;

        if (!initialized)
        {
            currentYaw = desiredYaw;
            worldOrbitYaw = desiredYaw;
            currentHeight = height;
            if (carController != null) lastObservedGear = carController.currentGear;
            transform.position = CalculateOrbitPosition(orbitCenter, currentYaw, currentHeight, orbitPitchOffset, 0f);
            transform.LookAt(orbitCenter);
            initialized = true;
            return;
        }

        HandleMouseLook();

        float activeYaw;
        if (isFreeLooking)
        {
            activeYaw = worldOrbitYaw;
        }
        else
        {
            currentYaw = Mathf.SmoothDampAngle(currentYaw, desiredYaw, ref yawVelocity, yawSmoothTime);
            activeYaw = currentYaw;
        }

        currentHeight = Mathf.SmoothDamp(currentHeight, height, ref heightVelocity, heightSmoothTime);

        float distanceShiftDelta = 0f;
        if (enableGearShiftFeel && pulseEnvelope > 0f)
        {
            distanceShiftDelta = shiftPulseDirection > 0f
                ? upshiftKickBack * pulseEnvelope
                : -downshiftSurge * pulseEnvelope;
        }

        transform.position = CalculateOrbitPosition(orbitCenter, activeYaw, currentHeight, orbitPitchOffset, distanceShiftDelta);
        transform.LookAt(orbitCenter);

        if (enableGearShiftFeel && pulseEnvelope > 0f)
        {
            float pitchDelta = -shiftPulseDirection * shiftPitchKick * pulseEnvelope;
            float rollDelta = shiftPulseDirection * (shiftPitchKick * 0.45f) * pulseEnvelope;
            transform.Rotate(pitchDelta, 0f, rollDelta, Space.Self);
        }

        if (enableExhaustShake && shakeTimer > 0f && exhaustShakeDuration > 0.001f)
        {
            float shakeNorm = Mathf.Clamp01(shakeTimer / exhaustShakeDuration);
            float envelope = Mathf.Sin(shakeNorm * Mathf.PI);
            float t = Time.time * exhaustShakeFrequency;

            float nx = (Mathf.PerlinNoise(shakeSeed, t) * 2f - 1f);
            float ny = (Mathf.PerlinNoise(shakeSeed + 17.3f, t * 1.15f) * 2f - 1f);
            float nz = (Mathf.PerlinNoise(shakeSeed + 41.7f, t * 1.35f) * 2f - 1f);

            float shakePitch = ny * exhaustShakeIntensity * 1.6f * envelope;
            float shakeYaw = nx * exhaustShakeIntensity * 1.6f * envelope;
            float shakeRoll = nz * exhaustShakeIntensity * 1.2f * envelope;

            transform.Rotate(shakePitch, shakeYaw, shakeRoll, Space.Self);
            transform.position += transform.right * (nx * 0.045f * exhaustShakeIntensity * envelope)
                                + transform.up * (ny * 0.03f * exhaustShakeIntensity * envelope);
        }

        UpdateFov(pulseEnvelope);
    }

    private Vector3 CalculateOrbitPosition(Vector3 center, float yawDeg, float camHeight, float pitchOrbit, float extraBackDistance)
    {
        Quaternion yawRot = Quaternion.Euler(0f, yawDeg, 0f);
        Vector3 backDir = -(yawRot * Vector3.forward);

        float pitchRad = pitchOrbit * Mathf.Deg2Rad;
        float effectiveDistance = Mathf.Max(1.2f, distance + extraBackDistance);
        float horizontalDist = effectiveDistance * Mathf.Cos(pitchRad);
        float verticalOffset = camHeight + effectiveDistance * Mathf.Sin(pitchRad);

        return center + backDir * horizontalDist + Vector3.up * verticalOffset;
    }
}