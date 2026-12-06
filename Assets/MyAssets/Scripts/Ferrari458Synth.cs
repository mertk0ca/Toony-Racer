using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Ferrari458Synth : MonoBehaviour
{
    [HideInInspector] public float screamIntensity = 0.68f;
    [HideInInspector] public float crackleIntensity = 0.65f;
    [HideInInspector] public float bassDepth = 0.55f;
    [HideInInspector] public float masterGain = 1.0f;

    public float minRpm = 400f;
    public float maxRpm = 9000f;

    volatile float dspRpmNorm = 0f;
    volatile float dspThrottleLoad = 0.15f;
    volatile float dspCrackleEnergy = 0f;
    volatile float dspShiftBurst = 0f;
    volatile float dspScream = 0.68f;
    volatile float dspCrackle = 0.65f;
    volatile float dspBass = 0.55f;
    volatile float dspGain = 1.0f;
    volatile float dspMinRpm = 400f;
    volatile float dspMaxRpm = 9000f;
    volatile bool dspActive = true;

    double phaseFundamental = 0.0;
    double phaseHarmonic2 = 0.0;
    double phaseHarmonic3 = 0.0;

    // White noise yapmayan tok egzoz patlaması (pop) zarfı
    float popEnvelope = 0f;
    float popPhase = 0f;
    float popFreq = 95f;
    uint popSeed = 1357913579u;
    int sampleRate = 48000;

    void Awake()
    {
        sampleRate = Mathf.Max(22050, AudioSettings.outputSampleRate);
    }

    public void UpdateSynthState(
        bool active,
        float rpmNorm,
        float throttleLoad,
        float crackleEnergy,
        float shiftBurst,
        float minEngineRpm,
        float maxEngineRpm)
    {
        dspActive = active;
        dspRpmNorm = Mathf.Clamp01(rpmNorm);
        dspThrottleLoad = Mathf.Clamp01(throttleLoad);
        dspCrackleEnergy = Mathf.Clamp01(crackleEnergy);
        dspShiftBurst = Mathf.Clamp01(shiftBurst);
        dspMinRpm = Mathf.Max(100f, minEngineRpm);
        dspMaxRpm = Mathf.Max(dspMinRpm + 1000f, maxEngineRpm);

        dspScream = screamIntensity;
        dspCrackle = crackleIntensity;
        dspBass = bassDepth;
        dspGain = masterGain;
    }

    public void SetIntensityParams(float scream, float crackle, float bass, float gain)
    {
        screamIntensity = Mathf.Clamp01(scream);
        crackleIntensity = Mathf.Clamp01(crackle);
        bassDepth = Mathf.Clamp01(bass);
        masterGain = Mathf.Clamp(gain, 0f, 2f);
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (!dspActive) return;

        float rpmNorm = dspRpmNorm;
        float load = dspThrottleLoad;
        float crackle = dspCrackleEnergy * dspCrackle;
        float shiftBurst = dspShiftBurst * dspCrackle;
        float screamAmt = dspScream;
        float bassAmt = dspBass;
        float gain = dspGain;

        float rpm = Mathf.Lerp(dspMinRpm, dspMaxRpm, rpmNorm);
        float firingFreq = (rpm / 60f) * 2.0f;

        float highRpmFactor = Mathf.Clamp01((rpmNorm - 0.50f) / 0.50f);
        highRpmFactor = highRpmFactor * highRpmFactor;

        float totalPopDrive = Mathf.Clamp01(crackle * 0.9f + shiftBurst * 1.4f);
        double dt = 1.0 / sampleRate;

        for (int i = 0; i < data.Length; i += channels)
        {
            phaseFundamental += firingFreq * dt;
            if (phaseFundamental >= 1.0) phaseFundamental -= 1.0;

            phaseHarmonic2 += (firingFreq * 2.0) * dt;
            if (phaseHarmonic2 >= 1.0) phaseHarmonic2 -= 1.0;

            phaseHarmonic3 += (firingFreq * 3.0) * dt;
            if (phaseHarmonic3 >= 1.0) phaseHarmonic3 -= 1.0;

            float f1 = (float)Math.Sin(phaseFundamental * 2.0 * Math.PI);
            float f2 = (float)Math.Sin(phaseHarmonic2 * 2.0 * Math.PI);
            float f3 = (float)Math.Sin(phaseHarmonic3 * 2.0 * Math.PI);

            float bassBody = (f1 * 0.72f + f2 * 0.28f) * bassAmt * (0.35f + 0.65f * load);

            float rawMid = f1 * 0.35f + f2 * 0.45f + f3 * 0.20f;
            float satMid = (float)Math.Tanh(rawMid * (1.1f + highRpmFactor * 1.1f));
            float screamLayer = satMid * screamAmt * highRpmFactor * (0.25f + 0.55f * load);

            // Rastgele aralıklarla tok egzoz patlaması tetikle (arka plan hışırtısı yok)
            float crackleSample = 0f;
            if (totalPopDrive > 0.02f)
            {
                popSeed ^= popSeed << 13;
                popSeed ^= popSeed >> 17;
                popSeed ^= popSeed << 5;

                // Yeni patlama darbesi başlat
                if (popEnvelope < 0.05f && (popSeed & 0xFFF) < (uint)(14f * totalPopDrive + 2f))
                {
                    popEnvelope = totalPopDrive;
                    popFreq = 75f + (popSeed & 0x3F); // 75-138 Hz arası tok patlama
                    popPhase = 0f;
                }
            }

            if (popEnvelope > 0.001f)
            {
                popPhase += popFreq * (float)dt;
                if (popPhase >= 1f) popPhase -= 1f;

                float popWave = (float)Math.Tanh(Math.Sin(popPhase * 2.0 * Math.PI) * 2.5);
                crackleSample = popWave * popEnvelope * 0.85f;
                popEnvelope *= 0.9965f; // ~15-25 ms hızlı sönümlenen tok patlama
            }

            float synthSample = (bassBody * 0.42f + screamLayer * 0.32f + crackleSample) * gain * 0.65f;

            for (int ch = 0; ch < channels; ch++)
            {
                data[i + ch] = Mathf.Clamp(data[i + ch] + synthSample, -1f, 1f);
            }
        }
    }
}