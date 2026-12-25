using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    public enum WeightClass { Agil, Equilibrada, Pesada }

    // Soma do que está equipado. A tela do Hangar usa para comparar e a partida usa para aplicar.
    public class Loadout
    {
        private const int StandardWeight = 2; // peça padrão
        private const float MinDashCost = 15f;

        public readonly int[] points = new int[5];
        public readonly HashSet<Perk> perks = new HashSet<Perk>(); // o mesmo perk em duas peças vale uma vez
        public int weight;
        public ItemInstance weapon; // null = rifle padrão

        public WeaponData WeaponData => weapon == null ? ItemCatalog.Instance.starter : ItemCatalog.Instance.Weapon(weapon.id);
        // Raridade e aprimoramento da arma.
        private static readonly float[] PowerByRarity = { 1f, 1.12f, 1.28f, 1.5f }; // comum, incomum, rara e lendária
        public float WeaponPower => weapon == null ? 1f : PowerByRarity[(int)weapon.rarity] * (1f + 0.06f * weapon.level);
        public WeightClass Class => weight <= 6 ? WeightClass.Agil : weight <= 9 ? WeightClass.Equilibrada : WeightClass.Pesada;

        public float Health => points[(int)PartStat.Blindagem] * 2f + (Class == WeightClass.Agil ? -15f : Class == WeightClass.Pesada ? 10f : 0f);
        public float Energy => points[(int)PartStat.Energia] * 1.5f;
        public float Speed => Mathf.Min(0.2f, points[(int)PartStat.Mobilidade] * 0.004f) - (Class == WeightClass.Pesada ? 0.06f : 0f);
        public float Fuel => points[(int)PartStat.Propulsao] * 0.02f;
        public float LockSpeed => points[(int)PartStat.Mira] * 0.015f;
        public float DashCost => Mathf.Max(MinDashCost, (Class == WeightClass.Agil ? 22f : Class == WeightClass.Pesada ? 28f : 25f) - (perks.Contains(Perk.DashBarato) ? 5f : 0f));

        public static Loadout Equipped => From(SaveSystem.Current);

        // swap: como ficaria com este item no lugar do que está hoje.
        public static Loadout From(SaveData save, ItemInstance swap = null)
        {
            Loadout result = new Loadout { weapon = swap != null && swap.weapon ? swap : save.Weapon };
            if (result.weapon != null) result.perks.UnionWith(result.weapon.perks);
            foreach (PartSlot slot in System.Enum.GetValues(typeof(PartSlot)))
            {
                ItemInstance item = save.Part(slot);
                if (swap != null && !swap.weapon)
                {
                    if (ItemCatalog.Instance.Part(swap.id).slot == slot) item = swap;
                    else if (Economy.Displaced(save, swap) == (int)slot) item = null; // passou do limite de lendárias
                }
                if (item == null)
                {
                    result.weight += StandardWeight;
                    continue;
                }
                result.weight += ItemCatalog.Instance.Part(item.id).Weight;
                for (int i = 0; i < result.points.Length; i++) result.points[i] += item.points[i];
                result.perks.UnionWith(item.perks);
            }
            return result;
        }

        // Chamado pelo RunProgress depois dos upgrades. Multiplica: a peça ajuda a build, não a substitui.
        public void Apply()
        {
            RunStats.ExtraHealth += Health;
            RunStats.ExtraEnergy += Energy;
            RunStats.Speed *= 1f + Speed;
            RunStats.Fuel *= 1f + Fuel;
            RunStats.LockInterval /= 1f + LockSpeed;
            RunStats.DashCost *= DashCost / 25f;
            if (perks.Contains(Perk.AlcanceDeAlmas)) RunStats.SoulRange *= 1.2f;
            if (perks.Contains(Perk.Sorte)) RunStats.Luck += 0.1f;
            if (perks.Contains(Perk.RotinaParalela)) RunStats.ModuleInterval *= 0.88f;
            if (perks.Contains(Perk.CorteDeVento)) RunStats.HeatPerShot *= 0.8f;
            if (perks.Contains(Perk.Cicatrizacao)) RunStats.HealPerSecond += 1.5f;
            if (perks.Contains(Perk.LeituraTotal)) RunStats.CritChance += 0.15f;
            if (perks.Contains(Perk.ReatorSemLacre)) RunStats.Damage *= 1.25f;
            if (perks.Contains(Perk.ColheitaVital)) RunStats.HealOnKill += 0.4f;
            if (perks.Contains(Perk.CascoDeCerco)) RunStats.DamageTaken *= 0.8f;
            if (perks.Contains(Perk.OlhoNoturno))
            {
                RunStats.ExtraLocks += 2;
                RunStats.MissileCost = 8f / (8f + RunStats.ExtraLocks); // a salva cheia continua custando o mesmo
            }
            if (perks.Contains(Perk.CanoGemeo)) RunStats.DoubleShot += 0.3f;
            if (perks.Contains(Perk.Ricochete)) RunStats.Bounces++;
            if (perks.Contains(Perk.PontaExplosiva)) RunStats.ExplosiveShot += 0.15f;
            if (perks.Contains(Perk.GatilhoNervoso)) RunStats.FireInterval /= 1.2f;
            if (perks.Contains(Perk.NucleoFrio)) RunStats.HeatPerShot *= 0.65f;
            if (perks.Contains(Perk.Tungstenio)) RunStats.Pierce += 2;
            if (perks.Contains(Perk.VisaoLetal)) RunStats.CritChance += 0.2f;
            if (perks.Contains(Perk.Sanguessuga)) RunStats.HealOnKill += 0.3f;
            if (perks.Contains(Perk.CirculoMaior)) RunStats.AimCircle = 1.1f;
            if (perks.Contains(Perk.RecargaDeMisseis)) RunStats.MissileCooldown *= 0.8f;
            if (perks.Contains(Perk.CirculacaoFria)) RunStats.Cooling *= 1.4f;
            if (perks.Contains(Perk.BateriaQuente)) RunStats.EnergyRegen *= 1.35f;
            if (perks.Contains(Perk.NucleoGemeo))
            {
                RunStats.ModuleReach *= 1.2f;
                RunStats.ModuleInterval *= 0.9f;
            }
        }
    }
}
