using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(VehicleAI))]
public class VehicleRadio : MonoBehaviour
{
    [System.Serializable]
    public class RadioGenrePool
    {
        public string genreName = "Cumbias";
        [Tooltip("Marca esta casilla si este modelo de auto puede reproducir este género")]
        public bool esApto = true;
        public List<AudioClip> tracks = new List<AudioClip>();
    }

    [Header("Géneros Disponibles para este Auto")]
    [Tooltip("Crea tus géneros (Cumbias, Rock, Corridos, Pop...) y marca cuáles son aptos para este vehículo")]
    public List<RadioGenrePool> genres = new List<RadioGenrePool>()
    {
        new RadioGenrePool { genreName = "Cumbias / Sonidero", esApto = true },
        new RadioGenrePool { genreName = "Pop / Rock", esApto = true },
        new RadioGenrePool { genreName = "Corridos / Banda", esApto = false },
        new RadioGenrePool { genreName = "Baladas / Clásicos", esApto = false }
    };

    [Header("Mezcla y Volumen")]
    [Range(0f, 1f)] public float baseVolume = 0.65f;
    public AudioMixerGroup carRadiosGroup; // Arrastra 'CarRadios' de MainMixer

    [Header("Audio Espacial 3D")]
    public float minDistance = 2.5f;
    public float maxDistance = 22f;

    [Header("Filtro de Ventanilla Cerrada (Low-Pass)")]
    public float muffledCutoffFreq = 5500f;
    public float clearCutoffFreq = 22000f;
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
        if (genres == null || genres.Count == 0)
            return;

        // 1. Filtrar solo los géneros marcados como aptos (esApto == true) que tengan canciones
        List<RadioGenrePool> allowedGenres = new List<RadioGenrePool>();
        foreach (var g in genres)
        {
            if (g != null && g.esApto && g.tracks != null && g.tracks.Count > 0)
                allowedGenres.Add(g);
        }

        if (allowedGenres.Count == 0)
            return;

        // 2. Elegir un género apto al azar y luego una canción al azar de ese género
        RadioGenrePool chosenGenre = allowedGenres[Random.Range(0, allowedGenres.Count)];
        AudioClip chosenTrack = chosenGenre.tracks[Random.Range(0, chosenGenre.tracks.Count)];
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