using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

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
        public DangerMark dangerMark;
        [Tooltip("Avisos dos mapas sem gravidade: bola e linha.")]
        public SpaceMark spaceSphere, spaceLine;
        [Tooltip("Raio que salta entre inimigos.")]
        public LineRenderer arcBolt;
        [Tooltip("Risco de luz do golpe corpo a corpo.")]
        public Material slash;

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
        public AudioClip locksFull;
        public AudioClip combatOn;
        public AudioClip combatOff;
        public AudioClip heatWarning;
        public AudioClip overheat;
        public AudioClip weaponReady;
        public AudioClip hitConfirm;
        public AudioClip killConfirm;
        [Tooltip("Estouro curto do inimigo comum e da elite. Os chefes usam a explosão grande.")]
        public AudioClip[] killBlast;
        [SerializeField, Range(0f, 1f)] private float killConfirmVolume = 0.2f;
        [SerializeField, Range(0f, 1f)] private float killBlastVolume = 0.2f;
        public AudioClip aimIn;
        public AudioClip switchView;
        public AudioClip playerHurt;
        public AudioClip targetAcquired;
        public AudioClip denied;
        public AudioClip startJingle;
        public AudioClip gameOverJingle;


        [Header("Mixer (abra Audio/Mixer_Teste para ajustar volume e EQ)")]
        [Tooltip("Músicas. Abaixa sozinha nas explosões.")]
        public AudioMixerGroup musicGroup;
        [Tooltip("Tiro e míssil do jogador.")]
        public AudioMixerGroup weaponsGroup;
        [Tooltip("Carga e tiro dos inimigos, e a bala acertando neles.")]
        public AudioMixerGroup enemiesGroup;
        [Tooltip("Explosões e dano no jogador. É este grupo que abaixa a música e os tiros.")]
        public AudioMixerGroup explosionsGroup;
        [Tooltip("Bipes, avisos e vinhetas.")]
        public AudioMixerGroup interfaceGroup;
        [Tooltip("Dash, pulo e pouso.")]
        public AudioMixerGroup movementGroup;

        [Header("Música (CC0, créditos em Musica/CREDITOS.md)")]
        public AudioClip trainingMusic;
        public AudioClip combatMusic;
        [Range(0f, 1f)] public float trainingVolume = 0.28f;
        [Tooltip("A faixa de combate foi gravada mais alta, por isso o valor é menor.")]
        [Range(0f, 1f)] public float combatVolume = 0.13f;
        [Tooltip("Tempo para uma música virar a outra (s).")]
        public float musicFade = 1.2f;

        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly Dictionary<AudioClip, AudioMixerGroup> groups = new Dictionary<AudioClip, AudioMixerGroup>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private const int VoiceCount = 28; // com as 2 músicas e o propulsor dá 31; a Unity toca até 32 ao mesmo tempo
        private const int ImportantVoices = 8; // reservadas para explosão, dano e abate não serem cortados pelos tiros
        private int nextVoice;
        private int nextImportant;
        private AudioSource trainingSource, combatSource;
        private float musicBlend; // 0 = treino, 1 = combate
        public bool InCombat { get; set; }
        private float lastHitTime;
        private float lastKillBlastTime, lastKillConfirmTime;
        private float lastExplosionTime;

        private void Awake()
        {
            Instance = this;
            // O que não estiver aqui toca no grupo Interface.
            SetGroup(weaponsGroup, shot);
            SetGroup(weaponsGroup, missileLaunch);
            SetGroup(enemiesGroup, enemyCharge);
            SetGroup(enemiesGroup, enemyShot);
            SetGroup(enemiesGroup, hit);
            SetGroup(explosionsGroup, explosion);
            SetGroup(enemiesGroup, killBlast); // fora do grupo das explosões, que abaixa a música
            SetGroup(explosionsGroup, playerHurt);
            SetGroup(movementGroup, dash);
            SetGroup(movementGroup, landing);
            for (int i = 0; i < VoiceCount; i++)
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

        public void AddWeaponSounds(AudioClip[] clips) => SetGroup(weaponsGroup, clips);

        private void SetGroup(AudioMixerGroup group, params AudioClip[] clips)
        {
            foreach (AudioClip clip in clips) groups[clip] = group;
        }

        private void Start()
        {
            trainingSource = NewMusic(trainingMusic);
            combatSource = NewMusic(combatMusic);
            trainingSource.Play();
            Play2D(startJingle, 0.6f, 0f);
        }

        private void Update()
        {
            if (RunController.IsRunning) // num contrato quem cuida da música é o RunMusic
            {
                trainingSource.volume = 0f;
                return;
            }
            // A música de combate começa do início a cada luta. As duas se cruzam, sem corte seco.
            if (InCombat && !combatSource.isPlaying) combatSource.Play();
            musicBlend = Mathf.MoveTowards(musicBlend, InCombat ? 1f : 0f, Time.unscaledDeltaTime / musicFade);
            if (!InCombat && musicBlend <= 0f && combatSource.isPlaying) combatSource.Stop();
            trainingSource.volume = trainingVolume * Mathf.Sqrt(1f - musicBlend);
            combatSource.volume = combatVolume * Mathf.Sqrt(musicBlend);
        }

        public AudioSource NewMusic(AudioClip clip)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.outputAudioMixerGroup = musicGroup;
            source.priority = 0; // nunca é cortada quando há muitos sons
            return source;
        }

        public void PlayHit(Vector3 position)
        {
            if (Time.unscaledTime - lastHitTime < 0.05f) return;
            lastHitTime = Time.unscaledTime;
            Play3D(hit, position, 0.8f);
        }

        // Um abate comum: discreto, porque num contrato são vários por segundo. scale: 1 = comum, mais que isso = elite.
        public void PlayKillBlast(Vector3 position, float scale = 1f)
        {
            if (Time.unscaledTime - lastKillBlastTime < 0.08f) return;
            lastKillBlastTime = Time.unscaledTime;
            Play(Pick(killBlast), position, killBlastVolume * scale, 0.1f, 0.85f);
        }

        // Aviso de que o abate foi do jogador.
        public void PlayKillConfirm()
        {
            if (Time.unscaledTime - lastKillConfirmTime < 0.08f) return;
            lastKillConfirmTime = Time.unscaledTime;
            PlayImportant(killConfirm, killConfirmVolume, 0.04f);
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

        public void Play(Sound sound, Vector3 position, float pitch)
        {
            groups[sound.clip] = sound.group;
            Play(sound.clip, position, sound.volume, sound.pitchVariation, sound.in3D ? 0.85f : 0f, pitch, sound.important);
        }

        public void Play2D(AudioClip clip, float volume = 1f, float pitchVariation = 0.06f, float pitch = 1f) => Play(clip, Vector3.zero, volume, pitchVariation, 0f, pitch);
        public void Play2D(AudioClip[] clips, float volume = 1f, float pitchVariation = 0.08f, float pitch = 1f) => Play(Pick(clips), Vector3.zero, volume, pitchVariation, 0f, pitch);
        public void Play3D(AudioClip[] clips, Vector3 position, float volume = 1f) => Play(Pick(clips), position, volume, 0.1f, 0.85f);

        private static AudioClip Pick(AudioClip[] clips) => clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];

        private void Play(AudioClip clip, Vector3 position, float volume, float pitchVariation, float spatial, float pitch = 1f, bool important = false)
        {
            if (clip == null) return;
            int common = voices.Count - ImportantVoices;
            // Procura uma voz livre. Se todas estiverem tocando, corta a mais antiga.
            AudioSource source;
            if (important)
            {
                for (int i = 0; i < ImportantVoices && voices[common + nextImportant].isPlaying; i++) nextImportant = (nextImportant + 1) % ImportantVoices;
                source = voices[common + nextImportant];
                nextImportant = (nextImportant + 1) % ImportantVoices;
            }
            else
            {
                for (int i = 0; i < common && voices[nextVoice].isPlaying; i++) nextVoice = (nextVoice + 1) % common;
                source = voices[nextVoice];
                nextVoice = (nextVoice + 1) % common;
            }
            source.transform.position = position;
            source.spatialBlend = spatial;
            source.pitch = pitch + Random.Range(-pitchVariation, pitchVariation);
            source.volume = volume;
            source.clip = clip;
            source.outputAudioMixerGroup = groups.TryGetValue(clip, out AudioMixerGroup group) ? group : interfaceGroup;
            source.Play();
        }

        public T Get<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            return Get(prefab.gameObject, position, rotation).GetComponent<T>();
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!pools.TryGetValue(prefab, out Stack<GameObject> pool)) pools[prefab] = pool = new Stack<GameObject>();
            // Já nasce no lugar certo: movido depois, o CharacterController puxava o boneco de volta para a origem.
            GameObject instance = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, position, rotation, transform);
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
