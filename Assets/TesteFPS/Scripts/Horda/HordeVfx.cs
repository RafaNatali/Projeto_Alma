using UnityEngine;

namespace TesteFPS
{
    // Todos os efeitos visuais do modo de hordas. A receita de cada um está em Docs_TesteFPS/VFX.md.
    // Os que dependem de um raio foram feitos com 1 m: a escala é o próprio raio do ataque.
    public class HordeVfx : MonoBehaviour
    {
        public static HordeVfx Instance { get; private set; }

        [Header("Progresso")]
        public GameObject levelUp;
        public GameObject evolution, vortex;
        [Header("Inimigos")]
        public GameObject death;
        public GameObject deathElite, deathBoss, bossArrives, shadowBorn, shadowTrail;
        [Header("Ataques (raio de 1 m)")]
        public GameObject blast;
        public GameObject pulse, arcHit, critical;
        [Header("Powerups e lugares")]
        public GameObject repair;
        public GameObject cell, plate, containerBreak, orbitalBeam, freeze, phaseShield, zone, column;
        [Tooltip("Brilho e feixe de item no chão, do comum ao lendário.")]
        public GameObject[] rarityGlow;

        private float lastCritical;

        private void Awake() => Instance = this;
        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Play(GameObject prefab, Vector3 position, float scale = 1f, float life = 1.5f, Transform follow = null)
        {
            // Opção "Efeitos reduzidos": corta o que mais se repete. Avisos e ataques inimigos nunca somem.
            if (GameSettings.Current.fewerEffects && (prefab == Instance.critical || prefab == Instance.arcHit || prefab == Instance.death)) return;
            TesteAssets.Instance.Vfx(prefab, position, Quaternion.identity, scale, life, follow);
        }

        // Crítico dos módulos: no máximo 10 por segundo, para não cobrir a tela.
        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!hit.critical || Time.time - lastCritical < 0.1f) return;
            lastCritical = Time.time;
            Play(critical, hit.point, 1f, 0.3f);
        }
    }
}
