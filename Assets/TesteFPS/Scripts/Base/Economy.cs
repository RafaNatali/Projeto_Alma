using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Dívida, engramas e Oficina: todos os números e sorteios da base num lugar só.
    public static class Economy
    {
        public const int TotalDebt = 282000, StartingDebt = 249800;
        public const int BodyCost = 2750, FrameCost = 6270, MemoryCost = 480;
        public const int DeathCost = BodyCost + FrameCost + MemoryCost;
        public const int VaultSize = 40, BackpackSize = 8, MaxLevel = 3;
        public const int ExtraEngramValue = 50; // o que sobra da mochila cheia vira isto

        private static readonly int[] DecodeCosts = { 600, 1000, 1600, 4000 };
        private static readonly int[] PointsByRarity = { 10, 12, 14, 16 };

        // Chances de comum, incomum, raro e lendário.
        private static readonly float[] CommonDrop = { 60f, 30f, 9.5f, 0.5f };
        private static readonly float[] EliteDrop = { 40f, 42f, 16f, 2f };
        private static readonly float[] MinibossDrop = { 20f, 48f, 30f, 2f };
        private static readonly float[] BossDrop = { 0f, 50f, 44f, 6f };
        private static readonly float[] ShadowDrop = { 0f, 0f, 88f, 12f };

        public enum Source { Comum, Elite, Miniboss, Chefe, Sombra }

        private static readonly Perk[] GeneralPerks = { Perk.AlcanceDeAlmas, Perk.DanoDepoisDoDash, Perk.DanoEmChefes, Perk.Execucao, Perk.EnergiaPorMissil, Perk.Sorte };
        private static readonly Perk[] SlotPerks = { Perk.CirculoMaior, Perk.DashBarato, Perk.TerceiroPulo, Perk.PousoDeImpacto };
        private static readonly Perk[] UniquePerks = { Perk.OlhoDeAuditoria, Perk.ClausulaDeRetorno, Perk.PlaneioDeAssalto, Perk.PassoDeRuptura };

        public static int DecodeCost(Rarity rarity) => DecodeCosts[(int)rarity];
        public static int ScrapValue(ItemInstance item) => DecodeCosts[(int)item.rarity] / 4;
        // Dívida acima do total original bloqueia só as lendárias.
        public static bool LegendaryBlocked => SaveSystem.Current.debt > TotalDebt;
        public static float PaidFraction => Mathf.Clamp01(1f - SaveSystem.Current.debt / (float)TotalDebt);

        public static Rarity RollEngram(Source source)
        {
            float[] weights = source == Source.Sombra ? ShadowDrop : source == Source.Chefe ? BossDrop : source == Source.Miniboss ? MinibossDrop : source == Source.Elite ? EliteDrop : CommonDrop;
            float total = 0f;
            foreach (float weight in weights) total += weight;
            float roll = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0f) return (Rarity)i;
            }
            return Rarity.Lendario;
        }

        // Os dois resultados que a Oficina mostra. O jogador fica com um.
        public static List<ItemInstance> Decode(Engram engram, bool weapon)
        {
            List<ItemInstance> results = new List<ItemInstance>();
            for (int guard = 0; results.Count < 2 && guard < 50; guard++)
            {
                ItemInstance item = weapon ? NewWeapon(engram.rarity) : NewPart(engram.rarity);
                if (results.Count == 0 || results[0].id != item.id || guard > 40) results.Add(item);
            }
            return results;
        }

        private static ItemInstance NewWeapon(Rarity rarity)
        {
            ItemCatalog catalog = ItemCatalog.Instance;
            List<WeaponData> options = new List<WeaponData>();
            foreach (WeaponData weapon in catalog.weapons) if (rarity >= weapon.minimum) options.Add(weapon);
            // Engrama lendário sem nada lendário dentro seria um anticlímax: a arma da raridade certa vale por três.
            List<WeaponData> best = options.FindAll(weapon => weapon.minimum == rarity && rarity == Rarity.Lendario);
            WeaponData data = best.Count > 0 && Random.value < 0.5f ? best[Random.Range(0, best.Count)] : options[Random.Range(0, options.Count)];
            ItemInstance item = new ItemInstance { id = data.id, weapon = true, rarity = rarity };
            // O Fuzil NFS já tem o efeito único dele no lugar de um dos perks.
            int count = (rarity == Rarity.Comum ? 0 : rarity == Rarity.Incomum ? 1 : 2) - (data.pullsSouls ? 1 : 0);
            AddGeneralPerks(item, count);
            return item;
        }

        private static ItemInstance NewPart(Rarity rarity)
        {
            PartData[] parts = ItemCatalog.Instance.parts;
            PartData data = parts[Random.Range(0, parts.Length)];
            ItemInstance item = new ItemInstance { id = data.id, rarity = rarity };
            int total = PointsByRarity[(int)rarity];
            int main = Mathf.RoundToInt(total * 0.6f), second = Mathf.RoundToInt(total * 0.25f);
            item.points[(int)data.MainStat] += main;
            item.points[(int)data.SecondStat] += second;
            item.points[Random.Range(0, item.points.Length)] += total - main - second;
            if (rarity >= Rarity.Incomum) AddGeneralPerks(item, 1);
            if (rarity == Rarity.Raro) item.perks.Add(SlotPerks[(int)data.slot]);
            if (rarity == Rarity.Lendario) item.perks.Add(UniquePerks[(int)data.slot]);
            return item;
        }

        private static void AddGeneralPerks(ItemInstance item, int count)
        {
            while (count > 0)
            {
                Perk perk = GeneralPerks[Random.Range(0, GeneralPerks.Length)];
                if (item.perks.Contains(perk)) continue;
                item.perks.Add(perk);
                count--;
            }
        }

        public static ItemInstance AddToVault(ItemInstance item)
        {
            SaveData save = SaveSystem.Current;
            item.uid = save.nextUid++;
            save.items.Add(item);
            return item;
        }

        // Uma lendária de cada vez no corpo. A que sai volta para o cofre.
        public static void Equip(ItemInstance item)
        {
            SaveData save = SaveSystem.Current;
            item.isNew = false;
            if (item.weapon)
            {
                save.equippedWeapon = item.uid;
                return;
            }
            int slot = (int)ItemCatalog.Instance.Part(item.id).slot;
            if (item.rarity == Rarity.Lendario)
                for (int i = 0; i < save.equippedParts.Length; i++)
                    {
                    ItemInstance other = save.Find(save.equippedParts[i]);
                    if (i != slot && other != null && other.rarity == Rarity.Lendario) save.equippedParts[i] = 0;
                }
            save.equippedParts[slot] = item.uid;
        }

        public static bool CanScrap(ItemInstance item) => !item.favorite && !SaveSystem.Current.IsEquipped(item);

        public static void Scrap(ItemInstance item)
        {
            SaveSystem.Current.wallet += ScrapValue(item);
            SaveSystem.Current.items.Remove(item);
        }

        // Outro item do mesmo espaço que pode ser consumido: o de menor raridade e nível.
        public static ItemInstance CalibrationFodder(ItemInstance item)
        {
            if (item.level >= MaxLevel) return null;
            ItemInstance best = null;
            foreach (ItemInstance other in SaveSystem.Current.items)
            {
                if (other == item || !CanScrap(other) || !SameSlot(item, other)) continue;
                if (best == null || other.rarity < best.rarity || (other.rarity == best.rarity && other.level < best.level)) best = other;
            }
            return best;
        }

        private static bool SameSlot(ItemInstance a, ItemInstance b)
        {
            if (a.weapon || b.weapon) return a.weapon == b.weapon;
            return ItemCatalog.Instance.Part(a.id).slot == ItemCatalog.Instance.Part(b.id).slot;
        }

        public static void Calibrate(ItemInstance item, ItemInstance fodder)
        {
            item.level++;
            if (!item.weapon) item.points[(int)ItemCatalog.Instance.Part(item.id).MainStat]++;
            SaveSystem.Current.items.Remove(fodder);
        }

        public static void PayDebt(int amount)
        {
            SaveData save = SaveSystem.Current;
            amount = Mathf.Clamp(amount, 0, Mathf.Min(save.wallet, save.debt));
            save.wallet -= amount;
            save.debt -= amount;
            save.paid += amount;
        }
    }
}
