using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(VehicleAI))]
public class VehicleAudio : MonoBehaviour
{
    [Header("Grupos del AudioMixer")]
    public AudioMixerGroup carSfxGroup;    // Arrastra 'CarSFX' de MainMixer
    public AudioMixerGroup crashChaosGroup; // Arrastra 'Crash_Chaos' de MainMixer

    [Header("Motor (Loop 3D)")]
    public AudioClip engineLoopClip;
    public float minEnginePitch = 0.85f;
    public float maxEnginePitch = 1.65f;
    [Range(0f, 1f)] public float engineVolume = 0.35f;

    [Header("Frenos y Cláxon")]
    public AudioClip brakeScreechClip;
    public List<AudioClip> hornClips = new List<AudioClip>();

    [Header("Choque y Discusión Acelerada")]
    public List<AudioClip> crashImpactClips = new List<AudioClip>();
    public List<AudioClip> fastArgumentClips = new List<AudioClip>();
    [Tooltip("Velocidad de reproducción de la pelea (1.4 - 1.8 suena a caricatura acelerada)")]
    public float argumentPitch = 1.55f;

    [Header("Onomatopeyas Visuales (Sprites)")]
    [Tooltip("Arrastra tus sprites de ¡CRASH!, ¡PUM!, ¡BIP!")]
    public List<Sprite> onomatopoeiaSprites = new List<Sprite>();
    public Vector3 onomatopoeiaOffset = new Vector3(0f, 4.2f, 0f);
    public float onomatopoeiaDuration = 2.5f;

    private VehicleAI ai;
    private AudioSource engineSource;
    private AudioSource sfxSource;

    private float previousSpeed;
    private float brakeSoundCooldown;
    private bool crashTriggered;
    private GameObject activeOnomatopoeia;

    private void Awake()
    {
        ai = GetComponent<VehicleAI>();

        // 1. Configurar AudioSource continuo para el motor
        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.clip = engineLoopClip;
        engineSource.loop = true;
        engineSource.playOnAwake = false;
        engineSource.spatialBlend = 1f; // 100% 3D
        engineSource.minDistance = 4f;
        engineSource.maxDistance = 35f;
        engineSource.rolloffMode = AudioRolloffMode.Linear;
        engineSource.volume = engineVolume;
        engineSource.outputAudioMixerGroup = carSfxGroup;

        // 2. Configurar AudioSource para efectos puntuales (frenos, cláxon, choques)
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 1f;
        sfxSource.minDistance = 6f;
        sfxSource.maxDistance = 45f;
        sfxSource.rolloffMode = AudioRolloffMode.Linear;
        sfxSource.outputAudioMixerGroup = carSfxGroup;
    }

    private void Start()
    {
        if (engineLoopClip != null)
        {
            // Desfase aleatorio para que 10 autos iguales no hagan efecto robot
            engineSource.time = Random.Range(0f, engineLoopClip.length);
            engineSource.Play();
        }
    }

    private void Update()
    {
        if (ai == null) return;

        // Mantener la onomatopeya mirando hacia la cámara activa
        if (activeOnomatopoeia != null && Camera.main != null)
        {
            activeOnomatopoeia.transform.rotation = Camera.main.transform.rotation;
        }

        // Detectar transición a estado Chocado una sola vez
        if (ai.IsCrashed)
        {
            if (!crashTriggered)
            {
                crashTriggered = true;
                HandleCrashAudioAndVisuals();
            }
            return;
        }

        UpdateEnginePitch();
        DetectHardBraking();
        previousSpeed = ai.CurrentSpeed;
    }

    private void UpdateEnginePitch()
    {
        if (!engineSource.isPlaying) return;

        float speedRatio = Mathf.Clamp01(ai.CurrentSpeed / Mathf.Max(1f, ai.maxSpeed));
        engineSource.pitch = Mathf.Lerp(minEnginePitch, maxEnginePitch, speedRatio);
    }

    private void DetectHardBraking()
    {
        if (Time.time < brakeSoundCooldown) return;

        float deceleration = (previousSpeed - ai.CurrentSpeed) / Mathf.Max(0.001f, Time.deltaTime);
        if (previousSpeed > 3.5f && deceleration > 14f && brakeScreechClip != null)
        {
            sfxSource.outputAudioMixerGroup = carSfxGroup;
            sfxSource.pitch = Random.Range(0.95f, 1.1f);
            sfxSource.PlayOneShot(brakeScreechClip, 0.65f);
            brakeSoundCooldown = Time.time + 2.5f;
        }
    }

    private void HandleCrashAudioAndVisuals()
    {
        // Apagar motor al chocar
        if (engineSource.isPlaying)
            engineSource.Stop();

        sfxSource.outputAudioMixerGroup = crashChaosGroup != null ? crashChaosGroup : carSfxGroup;

        // 1. Sonido de impacto metálico
        if (crashImpactClips.Count > 0)
        {
            AudioClip impact = crashImpactClips[Random.Range(0, crashImpactClips.Count)];
            if (impact != null)
            {
                sfxSource.pitch = Random.Range(0.9f, 1.1f);
                sfxSource.PlayOneShot(impact, 1f);
            }
        }

        // 2. Discusión acelerada entre conductores (con pequeño retraso tras el golpe)
        if (fastArgumentClips.Count > 0)
        {
            StartCoroutine(PlayFastArgumentRoutine());
        }

        // 3. Onomatopeya visual saltando encima del auto
        if (onomatopoeiaSprites.Count > 0)
        {
            StartCoroutine(ShowOnomatopoeiaRoutine());
        }
    }

    private IEnumerator PlayFastArgumentRoutine()
    {
        yield return new WaitForSeconds(0.35f);

        AudioClip arg = fastArgumentClips[Random.Range(0, fastArgumentClips.Count)];
        if (arg != null && sfxSource != null)
        {
            sfxSource.pitch = argumentPitch; // Velocidad rápida tipo caricatura
            sfxSource.PlayOneShot(arg, 0.9f);
        }
    }

    private IEnumerator ShowOnomatopoeiaRoutine()
    {
        Sprite chosenSprite = onomatopoeiaSprites[Random.Range(0, onomatopoeiaSprites.Count)];
        if (chosenSprite == null) yield break;

        activeOnomatopoeia = new GameObject("OnomatopeyaChoque");
        activeOnomatopoeia.transform.SetParent(transform);
        activeOnomatopoeia.transform.localPosition = onomatopoeiaOffset;
        activeOnomatopoeia.transform.localScale = Vector3.zero;

        SpriteRenderer sr = activeOnomatopoeia.AddComponent<SpriteRenderer>();
        sr.sprite = chosenSprite;
        sr.sortingOrder = 10; // Se dibuja por encima del ícono rojo de choque

        // Animación rápida de rebote (Pop-in)
        float elapsed = 0f;
        float popTime = 0.25f;
        while (elapsed < popTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popTime;
            float scale = Mathf.Sin(t * Mathf.PI * 0.75f) * 1.1f;
            if (activeOnomatopoeia != null)
                activeOnomatopoeia.transform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        if (activeOnomatopoeia != null)
            activeOnomatopoeia.transform.localScale = Vector3.one;

        yield return new WaitForSeconds(onomatopoeiaDuration);

        if (activeOnomatopoeia != null)
            Destroy(activeOnomatopoeia);
    }

    public void TryPlayHorn()
    {
        if (crashTriggered || hornClips == null || hornClips.Count == 0 || sfxSource == null)
            return;

        AudioClip horn = hornClips[Random.Range(0, hornClips.Count)];
        if (horn != null)
        {
            sfxSource.outputAudioMixerGroup = carSfxGroup;
            sfxSource.pitch = Random.Range(0.92f, 1.08f);
            sfxSource.PlayOneShot(horn, 0.85f);
        }
    }

    public void TriggerWaitTantrum()
    {
        if (crashTriggered) return;

        if (fastArgumentClips != null && fastArgumentClips.Count > 0 && sfxSource != null)
        {
            AudioClip arg = fastArgumentClips[Random.Range(0, fastArgumentClips.Count)];
            if (arg != null)
            {
                sfxSource.outputAudioMixerGroup = carSfxGroup;
                sfxSource.pitch = argumentPitch;
                sfxSource.PlayOneShot(arg, 0.9f);
            }
        }

        if (activeOnomatopoeia == null && onomatopoeiaSprites != null && onomatopoeiaSprites.Count > 0)
        {
            StartCoroutine(ShowOnomatopoeiaRoutine());
        }
    }
}