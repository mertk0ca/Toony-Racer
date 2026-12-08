using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class FastHdrpDayNight : MonoBehaviour
{
    public Light sun;
    public float daySeconds = 720f;
    [Range(0f, 1f)] public float timeOfDay = 0.25f;
    public float minAngle = 1f;

    private HDAdditionalLightData _hdLight;
    private float _lastAngle;

    void Awake()
    {
        if (!sun) sun = GetComponent<Light>();
        if (sun) _hdLight = sun.GetComponent<HDAdditionalLightData>();
    }

    void Update()
    {
        if (!sun || daySeconds <= 0f) return;

        timeOfDay = (timeOfDay + Time.deltaTime / daySeconds) % 1f;
        float angle = (timeOfDay - 0.25f) * 360f;

        if (Mathf.Abs(Mathf.DeltaAngle(_lastAngle, angle)) < minAngle) return;
        _lastAngle = angle;

        sun.transform.localRotation = Quaternion.Euler(angle, 0f, 0f);
        bool aboveHorizon = Mathf.Sin(angle * Mathf.Deg2Rad) > -0.05f;
        sun.enabled = aboveHorizon;

        if (aboveHorizon && _hdLight != null)
        {
            _hdLight.RequestShadowMapRendering();
        }
    }
}