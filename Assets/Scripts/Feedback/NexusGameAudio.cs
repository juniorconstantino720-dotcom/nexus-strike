using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Lightweight procedural audio layer. The project ships no audio clips, so the core
/// weapon/hit/footstep sounds are synthesised once at runtime and played through a small
/// pooled set of AudioSources. Swap in authored clips later without touching call sites.
/// </summary>
public static class NexusGameAudio
{
    private const int SampleRate = 44100;
    private const int VoiceCount = 24;

    private static bool ready;
    private static GameObject root;
    private static AudioSource[] voices;
    private static AudioSource uiVoice;
    private static int nextVoice;

    private static AudioClip shotClip;
    private static AudioClip impactClip;
    private static AudioClip fleshClip;
    private static AudioClip hitmarkerClip;
    private static AudioClip reloadStartClip;
    private static AudioClip reloadEndClip;
    private static AudioClip footstepClip;
    private static AudioClip explosionClip;
    private static AudioClip hurtClip;
    private static AudioClip deathClip;
    private static AudioClip emptyClip;

    public static void PlayShot(Vector3 position, float volume = 0.85f)
    {
        EnsureReady();
        PlayAt(shotClip, position, volume, Random.Range(0.94f, 1.06f));
    }

    public static void PlayBotShot(Vector3 position)
    {
        EnsureReady();
        PlayAt(shotClip, position, 0.62f, Random.Range(0.88f, 0.98f));
    }

    public static void PlayImpact(Vector3 position)
    {
        EnsureReady();
        PlayAt(impactClip, position, 0.55f, Random.Range(0.92f, 1.08f));
    }

    public static void PlayFlesh(Vector3 position)
    {
        EnsureReady();
        PlayAt(fleshClip, position, 0.7f, Random.Range(0.9f, 1.05f));
    }

    public static void PlayHitmarker(bool headshot = false)
    {
        EnsureReady();
        // A brighter tick for headshots lets players read shot quality
        // without looking away from the crosshair.
        Play2D(hitmarkerClip, headshot ? 0.55f : 0.45f, headshot ? 1.25f : 1f);
    }

    public static void PlayKill()
    {
        EnsureReady();
        Play2D(hitmarkerClip, 0.7f, 1.35f);
    }

    /// <summary>Round 7: multi-kill sting, pitch climbs with the streak.</summary>
    public static void PlayMultiKill(int streak)
    {
        EnsureReady();
        Play2D(hitmarkerClip, 0.8f, 1.2f + Mathf.Clamp(streak, 2, 6) * 0.12f);
    }

    public static void PlayReloadStart(Vector3 position)
    {
        EnsureReady();
        PlayAt(reloadStartClip, position, 0.6f, 1f);
    }

    public static void PlayReloadEnd(Vector3 position)
    {
        EnsureReady();
        PlayAt(reloadEndClip, position, 0.6f, 1f);
    }

    public static void PlayFootstep(Vector3 position, float volume = 0.45f)
    {
        EnsureReady();
        PlayAt(footstepClip, position, volume, Random.Range(0.88f, 1.1f));
    }

    public static void PlayExplosion(Vector3 position)
    {
        EnsureReady();
        PlayAt(explosionClip, position, 0.95f, Random.Range(0.92f, 1.02f));
    }

    public static void PlayHurt()
    {
        EnsureReady();
        Play2D(hurtClip, 0.55f);
    }

    public static void PlayDeath()
    {
        EnsureReady();
        Play2D(deathClip, 0.8f);
    }

    public static void PlayEmpty(Vector3 position)
    {
        EnsureReady();
        PlayAt(emptyClip, position, 0.5f, 1f);
    }

    private static void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch)
    {
        if (clip == null || voices == null || voices.Length == 0)
            return;

        AudioSource source = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        source.transform.position = position;
        source.pitch = pitch;
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static void Play2D(AudioClip clip, float volume, float pitch = 1f)
    {
        if (clip == null || uiVoice == null)
            return;

        uiVoice.pitch = pitch;
        uiVoice.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static void EnsureReady()
    {
        if (ready)
            return;

        ready = true;

        root = new GameObject("NexusGameAudio");
        UnityEngine.Object.DontDestroyOnLoad(root);

        uiVoice = CreateVoice(root.transform, false);
        voices = new AudioSource[VoiceCount];
        for (int i = 0; i < voices.Length; i++)
            voices[i] = CreateVoice(root.transform, true);

        shotClip = BuildShot();
        impactClip = BuildImpact();
        fleshClip = BuildFlesh();
        hitmarkerClip = BuildHitmarker();
        reloadStartClip = BuildReloadStart();
        reloadEndClip = BuildReloadEnd();
        footstepClip = BuildFootstep();
        explosionClip = BuildExplosion();
        hurtClip = BuildHurt();
        deathClip = BuildDeath();
        emptyClip = BuildEmpty();
    }

    private static AudioSource CreateVoice(Transform parent, bool spatial)
    {
        GameObject go = new GameObject(spatial ? "Voice3D" : "Voice2D");
        go.transform.SetParent(parent, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatial ? 1f : 0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 3f;
        source.maxDistance = 70f;
        source.dopplerLevel = 0f;
        source.spread = 20f;
        return source;
    }

    private static AudioClip Build(string name, float seconds, Func<float, float> sample)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate));
        float[] data = new float[count];
        float peak = 0.0001f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float value = sample(t);
            data[i] = value;
            peak = Mathf.Max(peak, Mathf.Abs(value));
        }

        float gain = 0.9f / peak;
        for (int i = 0; i < count; i++)
            data[i] = Mathf.Clamp(data[i] * gain, -1f, 1f);

        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildShot()
    {
        System.Random rng = new System.Random(1101);
        float low = 0f;
        return Build("NexusShot", 0.2f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.35f;
            float crack = noise * Mathf.Exp(-t * 150f);
            float body = low * Mathf.Exp(-t * 34f) * 1.1f;
            float thump = Mathf.Sin(2f * Mathf.PI * 92f * t) * Mathf.Exp(-t * 18f) * 0.75f;
            return crack * 0.7f + body + thump;
        });
    }

    private static AudioClip BuildImpact()
    {
        System.Random rng = new System.Random(2202);
        return Build("NexusImpact", 0.09f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            return noise * Mathf.Exp(-t * 70f) * 0.6f
                 + Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 110f) * 0.45f;
        });
    }

    private static AudioClip BuildFlesh()
    {
        System.Random rng = new System.Random(3303);
        float low = 0f;
        return Build("NexusFlesh", 0.12f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.12f;
            return low * Mathf.Exp(-t * 38f) * 1.4f
                 + Mathf.Sin(2f * Mathf.PI * 96f * t) * Mathf.Exp(-t * 26f) * 0.5f;
        });
    }

    private static AudioClip BuildHitmarker()
    {
        return Build("NexusHitmarker", 0.07f, t =>
            Mathf.Sin(2f * Mathf.PI * 1850f * t) * Mathf.Exp(-t * 120f) * 0.75f
          + Mathf.Sin(2f * Mathf.PI * 2500f * t) * Mathf.Exp(-t * 150f) * 0.35f);
    }

    private static AudioClip BuildReloadStart()
    {
        System.Random rng = new System.Random(4404);
        return Build("NexusReloadStart", 0.2f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float first = t < 0.05f ? noise * Mathf.Exp(-t * 160f) : 0f;
            float second = t > 0.11f ? noise * Mathf.Exp(-(t - 0.11f) * 160f) * 0.8f : 0f;
            return first + second;
        });
    }

    private static AudioClip BuildReloadEnd()
    {
        System.Random rng = new System.Random(5505);
        return Build("NexusReloadEnd", 0.16f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float click = noise * Mathf.Exp(-t * 190f);
            float ping = Mathf.Sin(2f * Mathf.PI * 780f * t) * Mathf.Exp(-t * 48f) * 0.35f;
            return click + ping;
        });
    }

    private static AudioClip BuildFootstep()
    {
        System.Random rng = new System.Random(6606);
        float low = 0f;
        return Build("NexusFootstep", 0.12f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.09f;
            return low * Mathf.Exp(-t * 46f) * 2.2f
                 + Mathf.Sin(2f * Mathf.PI * 72f * t) * Mathf.Exp(-t * 32f) * 0.4f;
        });
    }

    private static AudioClip BuildExplosion()
    {
        System.Random rng = new System.Random(7707);
        float low = 0f;
        return Build("NexusExplosion", 0.85f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.06f;
            return low * Mathf.Exp(-t * 6.5f) * 1.6f
                 + Mathf.Sin(2f * Mathf.PI * 54f * t) * Mathf.Exp(-t * 5f) * 0.85f;
        });
    }

    private static AudioClip BuildHurt()
    {
        System.Random rng = new System.Random(8808);
        return Build("NexusHurt", 0.3f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float tone = Mathf.Sin(2f * Mathf.PI * (190f - 90f * t) * t);
            return tone * Mathf.Exp(-t * 9f) * 0.55f + noise * Mathf.Exp(-t * 20f) * 0.4f;
        });
    }

    private static AudioClip BuildDeath()
    {
        return Build("NexusDeath", 0.6f, t =>
        {
            float freq = Mathf.Lerp(320f, 70f, Mathf.Clamp01(t / 0.6f));
            return Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 3.2f) * 0.8f;
        });
    }

    private static AudioClip BuildEmpty()
    {
        System.Random rng = new System.Random(9909);
        return Build("NexusEmpty", 0.06f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            return noise * Mathf.Exp(-t * 220f);
        });
    }
}
