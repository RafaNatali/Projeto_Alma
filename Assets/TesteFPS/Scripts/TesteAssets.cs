using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Guarda todas as referências de som e efeito do teste e toca com pool (sem Instantiate por tiro).
    public class TesteAssets : MonoBehaviour
    {
        public static TesteAssets Instance { get; private set; }

        [Header("Efeitos (Free Quick Effects Vol 1)")]
        public GameObject muzzleFlash;
        public GameObject impact;
        public GameObject explosionBig;
        public GameObject explosionSmall;
        public GameObject dashBurst;
        public GameObject landingSmoke;

        [Header("Prefabs")]
        public Projectile playerBullet;
        public Projectile enemyBullet;
        public HomingMissile missile;

        [Header("Sons (Kenney)")]
        public AudioClip[] shot;
        public AudioClip[] hit;
        public AudioClip[] explosion;
        public AudioClip[] dash;
        public AudioClip[] landing;
        public AudioClip[] missileLaunch;
        public AudioClip lockTick;
        public AudioClip[] enemyCharge;
        public AudioClip aimIn;
        public AudioClip switchView;
        public AudioClip playerHurt;
        public AudioClip targetAcquired;
        public AudioClip denied;
        public AudioClip startJingle;
        public AudioClip gameOverJingle;
        public AudioClip ambience;
        [Range(0f, 1f)] public float sfxVolume = 0.7f;
        [Range(0f, 1f)] public float ambienceVolume = 0.18f;

        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private int nextVoice;

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < 24; i++)
            {
                AudioSource source = new GameObject("Voz " + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform);
                source.playOnAwake = false;
                source.minDistance = 12f;
                source.maxDistance = 120f;
                source.dopplerLevel = 0f;
                voices.Add(source);
            }
        }

        private void Start()
        {
            AudioSource bed = gameObject.AddComponent<AudioSource>();
            bed.clip = ambience;
            bed.loop = true;
            bed.volume = ambienceVolume;
            bed.Play();
            Play2D(startJingle, 0.6f, 0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play2D(AudioClip clip, float volume = 1f, float pitchVariation = 0.06f) => Play(clip, Vector3.zero, volume, pitchVariation, 0f);
        public void Play2D(AudioClip[] clips, float volume = 1f, float pitchVariation = 0.08f) => Play(Pick(clips), Vector3.zero, volume, pitchVariation, 0f);
        public void Play3D(AudioClip[] clips, Vector3 position, float volume = 1f) => Play(Pick(clips), position, volume, 0.1f, 0.85f);

        private static AudioClip Pick(AudioClip[] clips) => clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];

        private void Play(AudioClip clip, Vector3 position, float volume, float pitchVariation, float spatial)
        {
            if (clip == null) return;
            AudioSource source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Count;
            source.transform.position = position;
            source.spatialBlend = spatial;
            source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            source.volume = volume * sfxVolume;
            source.clip = clip;
            source.Play();
        }

        public T Get<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            return Get(prefab.gameObject, position, rotation).GetComponent<T>();
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!pools.TryGetValue(prefab, out Stack<GameObject> pool)) pools[prefab] = pool = new Stack<GameObject>();
            GameObject instance = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, transform);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        public void Release(GameObject prefab, GameObject instance)
        {
            if (instance == null || !instance.activeSelf) return;
            instance.SetActive(false);
            pools[prefab].Push(instance);
        }

        public GameObject Vfx(GameObject prefab, Vector3 position, Quaternion rotation, float scale = 1f, float life = 1.5f, Transform follow = null)
        {
            if (prefab == null) return null;
            GameObject instance = Get(prefab, position, rotation);
            instance.transform.localScale = Vector3.one * scale;
            foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>())
            {
                system.Clear(false);
                system.Play(false);
            }
            StartCoroutine(ReleaseLater(prefab, instance, life, follow));
            return instance;
        }

        private IEnumerator ReleaseLater(GameObject prefab, GameObject instance, float life, Transform follow)
        {
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                if (follow != null) instance.transform.position = follow.position;
                yield return null;
            }
            Release(prefab, instance);
        }
    }
}
