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
        [Tooltip("Um sistema só para todos os destroços e um para as marcas no chão.")]
        public ParticleSystem debris;
        public ParticleSystem scorch;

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
        public AudioClip[] enemyShot;
        public AudioClip shotLow;
        public AudioClip locksFull;
        public AudioClip combatOn;
        public AudioClip combatOff;
        public AudioClip heatWarning;
        public AudioClip overheat;
        public AudioClip weaponReady;
        public AudioClip hitConfirm;
        public AudioClip killConfirm;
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
        private const int ImportantVoices = 6; // reservadas para explosão, dano e abate não serem cortados pelos tiros
        private int nextVoice;
        private int nextImportant;
        private AudioSource bed;
        private float duck;
        private float lastHitTime;
        private float lastExplosionTime;
        public float DuckLevel => 1f - 0.3f * Mathf.Clamp01(duck / 0.08f);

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
            bed = gameObject.AddComponent<AudioSource>();
            bed.clip = ambience;
            bed.loop = true;
            bed.volume = ambienceVolume;
            bed.Play();
            Play2D(startJingle, 0.6f, 0f);
        }

        private void Update()
        {
            duck -= Time.unscaledDeltaTime;
            bed.volume = ambienceVolume * DuckLevel;
        }

        // Abaixa tiro e ambiente por um instante, para o evento importante aparecer.
        public void Duck() => duck = 0.2f;

        public void PlayHit(Vector3 position)
        {
            if (Time.unscaledTime - lastHitTime < 0.05f) return;
            lastHitTime = Time.unscaledTime;
            Play3D(hit, position, 0.32f);
        }

        public void PlayExplosion(Vector3 position, float volume)
        {
            if (Time.unscaledTime - lastExplosionTime < 0.06f) return;
            lastExplosionTime = Time.unscaledTime;
            Play(Pick(explosion), position, volume, 0.1f, 0.85f, 1f, true);
        }

        public void PlayImportant(AudioClip clip, float volume, float pitchVariation = 0.05f) => Play(clip, Vector3.zero, volume, pitchVariation, 0f, 1f, true);

        public void Debris(Vector3 position, Vector3 velocity, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position = position + dir * 0.4f,
                    velocity = velocity * 0.7f + dir * Random.Range(4f, 10f) + Vector3.up * 4f,
                    startSize3D = new Vector3(Random.Range(0.3f, 0.9f), Random.Range(0.1f, 0.3f), Random.Range(0.3f, 0.7f)) * size,
                    rotation3D = Random.insideUnitSphere * 180f,
                    angularVelocity3D = Random.insideUnitSphere * 500f
                }, 1);
            }
        }

        // Mancha escura no chão embaixo da explosão, se houver chão perto.
        public void Scorch(Vector3 position, LayerMask ground)
        {
            if (!Physics.Raycast(position + Vector3.up, Vector3.down, out RaycastHit hit, 3.5f, ground, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) return;
            scorch.Emit(new ParticleSystem.EmitParams { position = hit.point + Vector3.up * 0.04f, rotation = Random.Range(0f, 360f) }, 1);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play2D(AudioClip clip, float volume = 1f, float pitchVariation = 0.06f, float pitch = 1f) => Play(clip, Vector3.zero, volume, pitchVariation, 0f, pitch);
        public void Play2D(AudioClip[] clips, float volume = 1f, float pitchVariation = 0.08f, float pitch = 1f) => Play(Pick(clips), Vector3.zero, volume, pitchVariation, 0f, pitch);
        public void Play3D(AudioClip[] clips, Vector3 position, float volume = 1f) => Play(Pick(clips), position, volume, 0.1f, 0.85f);

        private static AudioClip Pick(AudioClip[] clips) => clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];

        private void Play(AudioClip clip, Vector3 position, float volume, float pitchVariation, float spatial, float pitch = 1f, bool important = false)
        {
            if (clip == null) return;
            int common = voices.Count - ImportantVoices;
            AudioSource source = important ? voices[common + nextImportant] : voices[nextVoice];
            if (important) nextImportant = (nextImportant + 1) % ImportantVoices;
            else nextVoice = (nextVoice + 1) % common;
            source.transform.position = position;
            source.spatialBlend = spatial;
            source.pitch = pitch + Random.Range(-pitchVariation, pitchVariation);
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
