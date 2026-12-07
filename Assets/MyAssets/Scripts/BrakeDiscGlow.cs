using UnityEngine;

public class BrakeDiscGlow : MonoBehaviour
{
    [System.Serializable]
    public struct DiscEntry
    {
        public MeshRenderer renderer;
        public bool isFrontWheel;
    }

    public DiscEntry[] discs;
    public Rigidbody carRigidbody;
    public int materialIndex = 0;
    public float intensity = 17f;
    public float heatRate = 0.04f;
    public float coolRate = 0.5f;
    public float frontMultiplier = 1.45f;

    Material[] mats;
    float[] heats;
    float prevSpeedKmh;
    bool slowingNow;
    bool handbrake;
    float currentSpeedKmh;

    static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
    static readonly int EmissiveIntensityId = Shader.PropertyToID("_EmissiveIntensity");

    void Awake()
    {
        if (!carRigidbody) carRigidbody = GetComponentInParent<Rigidbody>();
        if (carRigidbody) prevSpeedKmh = carRigidbody.linearVelocity.magnitude * 3.6f;

        int count = discs != null ? discs.Length : 0;
        mats = new Material[count];
        heats = new float[count];

        for (int i = 0; i < count; i++)
        {
            if (!discs[i].renderer) continue;
            var m = discs[i].renderer.materials;
            mats[i] = m[Mathf.Clamp(materialIndex, 0, m.Length - 1)];
            mats[i].EnableKeyword("_EMISSIVE_COLOR_MAP");
        }
    }

    void FixedUpdate()
    {
        if (!carRigidbody)
        {
            slowingNow = handbrake = false;
            currentSpeedKmh = 0f;
            return;
        }

        currentSpeedKmh = carRigidbody.linearVelocity.magnitude * 3.6f;
        float forwardSpeed = Vector3.Dot(carRigidbody.linearVelocity, carRigidbody.transform.forward) * 3.6f;
        handbrake = Input.GetKey(KeyCode.Space);
        bool braking = Input.GetKey(KeyCode.S) || handbrake;

        slowingNow = braking && forwardSpeed > 3f && currentSpeedKmh < prevSpeedKmh;
        prevSpeedKmh = currentSpeedKmh;
    }

    void Update()
    {
        if (mats == null) return;

        for (int i = 0; i < mats.Length; i++)
        {
            if (!mats[i]) continue;

            bool isFront = discs[i].isFrontWheel;
            bool active = slowingNow && (!handbrake || !isFront);
            float mult = isFront ? frontMultiplier : 1f;

            heats[i] = active
                ? Mathf.Clamp01(heats[i] + currentSpeedKmh * heatRate * mult * Time.deltaTime)
                : Mathf.MoveTowards(heats[i], 0f, coolRate * Time.deltaTime);

            float v = intensity * heats[i];
            Color col = v > 0.001f ? new Color(1f, 0.3f, 0.03f) * Mathf.Pow(2f, v - 3f) : Color.black;

            if (mats[i].HasFloat(EmissiveIntensityId)) mats[i].SetFloat(EmissiveIntensityId, v);
            if (mats[i].HasColor(EmissiveColorId)) mats[i].SetColor(EmissiveColorId, col);
        }
    }
}