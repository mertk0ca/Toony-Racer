
using UnityEngine;

[DisallowMultipleComponent]
public class FastDayNight : MonoBehaviour
{
    [Header("TIME")]
    [Range(0f, 24f)]
    public float currentTime = 12f;

    [Min(0.1f)]
    public float fullDayDurationMinutes = 20f;

    public bool timeRunning = true;

    [Header("SUN")]
    public Light sun;

    [Range(0f, 90f)]
    public float maxSunElevation = 65f;

    [Range(0f, 360f)]
    public float sunriseAzimuth = 90f;

    [Range(0f, 360f)]
    public float sunsetAzimuth = 270f;

    [Range(0f, 12f)]
    public float sunriseTime = 6f;

    [Range(12f, 24f)]
    public float sunsetTime = 18f;

    [Header("SUN INTENSITY")]
    [Min(0f)]
    public float maximumSunIntensity = 130000f;

    [Range(0f, 20f)]
    public float minimumSunElevation = 6f;

    [Range(1f, 30f)]
    public float fullSunElevation = 15f;

    [Header("SUN COLORS")]
    public Color daylightColor =
        new Color(1f, 0.96f, 0.88f);

    public Color sunriseColor =
        new Color(1f, 0.48f, 0.25f);

    public Color sunsetColor =
        new Color(1f, 0.38f, 0.2f);

    [Header("SHADOWS")]
    public bool manageSunShadows = true;

    [Range(-5f, 15f)]
    public float shadowEnableElevation = 2f;

    public LightShadows shadowQuality = LightShadows.Soft;

    [Range(0f, 1f)]
    public float shadowStrength = 0.9f;

    [Header("MOON")]
    public Light moon;

    [Min(0f)]
    public float maximumMoonIntensity = 0.2f;

    public Color moonColor =
        new Color(0.35f, 0.45f, 0.8f);

    [Header("DEBUG")]
    public bool showDebugTime = true;

    private float sunElevation;
    private float daylightFactor;
    private float sunAzimuth;

    private bool previousShadowState;

    public float CurrentTime => currentTime;
    public float SunElevation => sunElevation;
    public float DaylightFactor => daylightFactor;

    private void Awake()
    {
        if (sun == null)
        {
            Debug.LogError("Sun Light is missing!", this);
            enabled = false;
            return;
        }

        previousShadowState =
            sun.shadows != LightShadows.None;

        UpdateSun();
        UpdateMoon();
    }

    private void Update()
    {
        if (timeRunning)
            UpdateTime();

        UpdateSun();
        UpdateMoon();
    }

    private void UpdateTime()
    {
        float dayDurationSeconds =
            fullDayDurationMinutes * 60f;

        currentTime +=
            (24f / dayDurationSeconds) * Time.deltaTime;

        currentTime = Mathf.Repeat(currentTime, 24f);
    }

    private void UpdateSun()
    {
        float dayProgress =
            (currentTime - sunriseTime) /
            (sunsetTime - sunriseTime);

        // Sun elevation
        float elevationAngle =
            Mathf.Sin(dayProgress * Mathf.PI);

        sunElevation =
            elevationAngle * maxSunElevation;

        // East to West movement
        sunAzimuth = Mathf.LerpUnclamped(
            sunriseAzimuth,
            sunsetAzimuth,
            dayProgress
        );

        sun.transform.rotation = Quaternion.Euler(
            90f - sunElevation,
            sunAzimuth,
            0f
        );

        // Daylight intensity
        float intensityFactor = Mathf.InverseLerp(
            -minimumSunElevation,
            fullSunElevation,
            sunElevation
        );

        daylightFactor = Mathf.Pow(
            Mathf.Clamp01(intensityFactor),
            2.2f
        );

        sun.intensity =
            maximumSunIntensity * daylightFactor;

        // Sunrise / Sunset colors
        bool morning = dayProgress < 0.5f;

        Color twilightColor = morning
            ? sunriseColor
            : sunsetColor;

        float twilightFactor = 1f - Mathf.SmoothStep(
            0f,
            20f,
            Mathf.Abs(sunElevation)
        );

        sun.color = Color.Lerp(
            daylightColor,
            twilightColor,
            twilightFactor
        );

        // Shadows
        if (manageSunShadows)
        {
            bool shouldCastShadows =
                sunElevation > shadowEnableElevation;

            if (shouldCastShadows != previousShadowState)
            {
                sun.shadows = shouldCastShadows
                    ? shadowQuality
                    : LightShadows.None;

                previousShadowState = shouldCastShadows;
            }

            sun.shadowStrength = shadowStrength;
        }
    }

    private void UpdateMoon()
    {
        if (moon == null)
            return;

        float nightFactor = 1f - daylightFactor;

        // Moon moves opposite to the sun.
        moon.transform.rotation = Quaternion.Euler(
            90f + sunElevation,
            sunAzimuth + 180f,
            0f
        );

        moon.intensity =
            maximumMoonIntensity * nightFactor;

        moon.color = moonColor;

        moon.shadows = LightShadows.None;

        moon.enabled = nightFactor > 0.01f;
    }

    public void SetTime(float hour)
    {
        currentTime = Mathf.Repeat(hour, 24f);

        UpdateSun();
        UpdateMoon();
    }

    public void PauseTime()
    {
        timeRunning = false;
    }

    public void ResumeTime()
    {
        timeRunning = true;
    }

    public void SetTimeRunning(bool value)
    {
        timeRunning = value;
    }

    private void OnValidate()
    {
        fullDayDurationMinutes = Mathf.Max(
            0.1f,
            fullDayDurationMinutes
        );

        if (sunriseTime >= sunsetTime)
            sunsetTime = sunriseTime + 1f;
    }

    private void OnGUI()
    {
        if (!showDebugTime)
            return;

        int hours = Mathf.FloorToInt(currentTime);
        int minutes = Mathf.FloorToInt(
            (currentTime % 1f) * 60f
        );

        GUI.Label(
            new Rect(15, 15, 250, 25),
            $"Time: {hours:00}:{minutes:00}"
        );

        GUI.Label(
            new Rect(15, 40, 250, 25),
            $"Sun Elevation: {sunElevation:F1}"
        );

        GUI.Label(
            new Rect(15, 65, 250, 25),
            $"Daylight: {daylightFactor:F2}"
        );
    }
}
