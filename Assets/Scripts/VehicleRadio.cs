using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(VehicleAI))]
public class VehicleRadio : MonoBehaviour
{
    [Header("Canciones de este Modelo de Auto")]
    [Tooltip("Arrastra aquí los AudioClips que puede tocar este auto")]
    public List<AudioClip> tracks = new List<AudioClip>();
    [Range(0f, 1f)] public float baseVolume = 0.65f;
    public AudioMixerGroup carRadiosGroup; // Arrastra 'CarRadios' de MainMixer

    [Header("Audio Espacial 3D")]
    public float minDistance = 3.5f;
    public float maxDistance = 22f;

    [Header("Filtro de Ventanilla Cerrada (Low-Pass)")]
    [Tooltip("Frecuencia cuando el auto está lejos o detenido (solo retumba el bajo)")]
    public float muffledCutoffFreq = 650f;
    [Tooltip("Frecuencia cuando pasa cerca a velocidad normal")]
    public float clearCutoffFreq = 18000f;
    public float filterTransitionSpeed = 6f;

    private VehicleAI ai;
    private AudioSource radioSource;
    private AudioLowPassFilter lowPassFilter;
    private bool crashMuted;

    private void Awake()
    {
        ai = GetComponent<VehicleAI>();

        radioSource = gameObject.AddComponent<AudioSource>();
        radioSource.loop = true;
        radioSource.playOnAwake = false;
        radioSource.spatialBlend = 1f; // 100% 3D
        radioSource.minDistance = minDistance;
        radioSource.maxDistance = maxDistance;
        radioSource.rolloffMode = AudioRolloffMode.Linear;
        radioSource.outputAudioMixerGroup = carRadiosGroup;

        lowPassFilter = gameObject.AddComponent<AudioLowPassFilter>();
        lowPassFilter.cutoffFrequency = muffledCutoffFreq;
    }

    private void Start()
    {
        if (tracks == null || tracks.Count == 0)
            return;

        AudioClip chosenTrack = tracks[Random.Range(0, tracks.Count)];
        if (chosenTrack == null) return;

        radioSource.clip = chosenTrack;
        radioSource.volume = baseVolume;

        if (chosenTrack.length > 1f)
            radioSource.time = Random.Range(0f, chosenTrack.length * 0.85f);

        radioSource.Play();
    }

    private void Update()
    {
        if (radioSource == null || !radioSource.isPlaying) return;

        if (ai != null && ai.IsCrashed)
        {
            if (!crashMuted)
            {
                crashMuted = true;
                radioSource.Stop();
            }
            return;
        }

        UpdateWindowFilter();
    }

    private void UpdateWindowFilter()
    {
        if (lowPassFilter == null || Camera.main == null) return;

        float distToCam = Vector3.Distance(transform.position, Camera.main.transform.position);
        float proximity = 1f - Mathf.Clamp01((distToCam - minDistance) / Mathf.Max(0.1f, maxDistance - minDistance));

        float speedFactor = ai != null ? Mathf.Clamp01(ai.CurrentSpeed / Mathf.Max(1f, ai.maxSpeed)) : 1f;
        float openness = proximity * Mathf.Lerp(0.45f, 1f, speedFactor);

        float targetFreq = Mathf.Lerp(muffledCutoffFreq, clearCutoffFreq, openness);
        lowPassFilter.cutoffFrequency = Mathf.Lerp(lowPassFilter.cutoffFrequency, targetFreq, Time.deltaTime * filterTransitionSpeed);
    }
}