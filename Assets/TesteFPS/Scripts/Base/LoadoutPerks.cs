using System;
using System.Collections;
using UnityEngine;

namespace TesteFPS
{
    // Perks das peças que reagem ao que acontece na partida. Os que só mudam um número estão no Loadout.
    public class LoadoutPerks : MonoBehaviour
    {
        [SerializeField] private float afterDashTime = 3f;
        [SerializeField] private float landingDamage = 40f;
        [SerializeField] private float landingRadius = 5f;
        [Tooltip("Cláusula de Retorno: tempo sem levar dano depois do golpe fatal (s).")]
        [SerializeField] private float returnTime = 2f;
        [SerializeField] private float ruptureDamage = 30f;
        [SerializeField] private float ruptureRadius = 3.5f;
        [Tooltip("Tempo do dash em que o mecha atravessa inimigos (s).")]
        [SerializeField] private float ruptureTime = 0.35f;

        private static LoadoutPerks instance;
        private Loadout loadout;
        private CharacterController body;
        private LayerMask enemyMask;
        private float lastDash = float.NegativeInfinity;
        private bool returned; // a cláusula só vale uma vez por partida

        public static bool Has(Perk perk) => instance != null && instance.loadout.perks.Contains(perk);

        private void Awake()
        {
            instance = this;
            loadout = Loadout.Equipped;
            enemyMask = LayerMask.GetMask("Enemy");
        }

        private void Start()
        {
            body = Player.Instance.GetComponent<CharacterController>();
            Player.Instance.ExtraAirJumps = Has(Perk.TerceiroPulo) ? 1 : 0;
            Player.Instance.OnDashExecuted += Player_Dash;
            Player.Instance.OnLanded += Player_Landed;
            Enemy.OnAnyDamaged += Enemy_Damaged;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            Enemy.OnAnyDamaged -= Enemy_Damaged;
            if (Player.Instance == null) return;
            Player.Instance.OnDashExecuted -= Player_Dash;
            Player.Instance.OnLanded -= Player_Landed;
        }

        // Todo golpe do jogador passa por aqui.
        public static float ModifyDamage(Enemy enemy, float amount)
        {
            if (instance == null) return amount;
            if (Has(Perk.DanoDepoisDoDash) && Time.time - instance.lastDash < instance.afterDashTime) amount *= 1.1f;
            if (Has(Perk.DanoEmChefes) && (enemy.IsElite || enemy.IsBoss)) amount *= 1.15f;
            if (Has(Perk.OlhoDeAuditoria) && enemy.IsElite) amount *= 1.2f;
            if (Has(Perk.Execucao) && enemy.HealthNormalized < 0.3f) amount *= 1.2f;
            return amount;
        }

        // Golpe fatal: devolve por quanto tempo o jogador fica protegido. 0 = morre mesmo.
        public static float TryReturn()
        {
            if (!Has(Perk.ClausulaDeRetorno) || instance.returned) return 0f;
            instance.returned = true;
            RunController.Instance.Notify("CLÁUSULA DE RETORNO ACIONADA", true);
            HordeVfx.Play(HordeVfx.Instance.pulse, Player.Instance.transform.position + Vector3.up * 0.3f, 8f, 0.8f);
            HordeSounds.Instance.evolution.Play();
            return instance.returnTime;
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (hit.died && hit.fromMissile && Has(Perk.EnergiaPorMissil)) PlayerEnergy.Instance.Add(2f);
        }

        private void Player_Landed(object sender, float fallSpeed)
        {
            if (fallSpeed > 6f && Has(Perk.PousoDeImpacto)) Protocols.Burst(landingRadius, landingDamage, 1f);
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            lastDash = Time.time;
            if (Has(Perk.PassoDeRuptura)) StartCoroutine(Rupture());
        }

        // Durante o dash os inimigos não seguram o mecha, e quem fica no caminho leva dano.
        private IEnumerator Rupture()
        {
            body.excludeLayers = enemyMask;
            for (int i = 0; i < 3; i++)
            {
                WeaponModule.Blast(Player.Instance.transform.position + Vector3.up * 1.6f, ruptureRadius, ruptureDamage / 3f * RunStats.Damage, DamageSource.Protocolo);
                yield return new WaitForSeconds(ruptureTime / 3f);
            }
            body.excludeLayers = 0;
        }
    }
}
