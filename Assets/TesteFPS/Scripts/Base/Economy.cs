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
        public const int VaultSize = 40, BackpackSize = 8, MaxLevel = 5;
        public const int ExtraEngramValue = 50; // o que sobra da mochila cheia vira isto

        private const float PrototypeChance = 0.35f, PrototypePoints = 1.4f; // 40% mais pontos que uma peça comum da mesma raridade

        private static readonly int[] DecodeCosts = { 600, 1000, 1600, 4000 };
        private static readonly int[] PointsByRarity = { 12, 17, 23, 30 };
        // Engramas: preço de venda e quanto custa subir para a próxima raridade.
        private static readonly int[] EngramPrices = { 300, 600, 1200, 3000 };
        private static readonly int[] ReinforceCosts = { 800, 1800, 5000 };
        // Itens: preço de venda e custo de cada nível de aprimoramento, multiplicado pela raridade.
        private static readonly int[] ItemPrices = { 300, 600, 1100, 2800 };
        private static readonly int[] LevelCosts = { 400, 600, 900, 1300, 1900 };
        private static readonly float[] LevelScale = { 1f, 1.3f, 1.7f, 2.2f };

        // Chances de comum, incomum, raro e lendário.
        private static readonly float[] CommonDrop = { 30f, 45f, 21f, 4f };
        private static readonly float[] EliteDrop = { 15f, 45f, 32f, 8f };
        private static readonly float[] MinibossDrop = { 15f, 45f, 33f, 7f };
        private static readonly float[] BossDrop = { 0f, 35f, 50f, 15f };
        private static readonly float[] ShadowDrop = { 0f, 0f, 70f, 30f };

        public enum Source { Comum, Elite, Miniboss, Chefe, Sombra }

        private static readonly Perk[] GeneralPerks = { Perk.AlcanceDeAlmas, Perk.DanoDepoisDoDash, Perk.DanoEmChefes, Perk.Execucao, Perk.EnergiaPorMissil, Perk.Sorte };
        private static readonly Perk[] WeaponPerks = { Perk.CanoGemeo, Perk.Ricochete, Perk.PontaExplosiva, Perk.GatilhoNervoso, Perk.NucleoFrio, Perk.Tungstenio, Perk.VisaoLetal, Perk.Sanguessuga };
        // Corpo a corpo não tem bala: os poderes são outros.
        private static readonly Perk[] MeleePerks = { Perk.GatilhoNervoso, Perk.VisaoLetal, Perk.Sanguessuga, Perk.PontaExplosiva, Perk.FioLongo, Perk.EcoDoGolpe, Perk.ImpetoConstante, Perk.BalaDevolvida };
        // Poderes dos modelos de peça: as raras e lendárias também podem herdar um.
        private static readonly Perk[] SignaturePerks = { Perk.RotinaParalela, Perk.OlhoNoturno, Perk.CorteDeVento, Perk.Cicatrizacao, Perk.LeituraTotal, Perk.ReatorSemLacre, Perk.ColheitaVital, Perk.CascoDeCerco,
            Perk.RecargaDeMisseis, Perk.TiroLongo, Perk.LeituraDeCaos, Perk.CirculacaoFria, Perk.BateriaQuente, Perk.NucleoGemeo, Perk.VooBlindado, Perk.RecargaAerea, Perk.Vendaval, Perk.Ancora, Perk.Amortecedor, Perk.UltimoFolego };
        private static readonly Perk[] SlotPerks = { Perk.CirculoMaior, Perk.DashBarato, Perk.TerceiroPulo, Perk.PousoDeImpacto };
        private static readonly Perk[] UniquePerks = { Perk.OlhoDeAuditoria, Perk.ClausulaDeRetorno, Perk.PlaneioDeAssalto, Perk.PassoDeRuptura };

        public static int DecodeCost(Rarity rarity) => DecodeCosts[(int)rarity];
        public static int EngramPrice(Engram engram) => EngramPrices[(int)engram.rarity];
        public static int ReinforceCost(Engram engram) => ReinforceCosts[(int)engram.rarity];

        // Vender devolve metade do que foi gasto aprimorando.
        public static int SellPrice(ItemInstance item)
        {
            int spent = 0;
            for (int level = 0; level < item.level; level++) spent += LevelCost(item.rarity, level);
            return ItemPrices[(int)item.rarity] + spent / 2;
        }

        private static int LevelCost(Rarity rarity, int level) => Mathf.RoundToInt(LevelCosts[level] * LevelScale[(int)rarity] / 10f) * 10;
        public static int UpgradeCost(ItemInstance item) => LevelCost(item.rarity, item.level);

        // Nos níveis 3 e 5 o item desperta mais um poder.
        public static bool WakesPerk(int level) => level == 3 || level == MaxLevel;
        // Dívida acima do total original bloqueia só as lendárias.
        public static bool LegendaryBlocked => SaveSystem.Current.debt > TotalDebt;
        // Vantagens da dívida, por marco pago. O marco não volta atrás quando uma morte aumenta a dívida.
        public static bool StartsWithCrate => SaveSystem.Current.milestone >= 1;                 // 25%
        public static float DeathDiscount => SaveSystem.Current.milestone >= 2 ? 0.5f : 1f;       // 50%
        public static int LegendaryLimit => SaveSystem.Current.milestone >= 3 ? 2 : 1;            // 75%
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
            // Metade das vezes sai um modelo próprio desta raridade. A outra metade é um modelo mais simples, na versão mais forte.
            List<WeaponData> best = options.FindAll(weapon => weapon.minimum == rarity);
            WeaponData data = best.Count > 0 && Random.value < 0.5f ? best[Random.Range(0, best.Count)] : options[Random.Range(0, options.Count)];
            ItemInstance item = new ItemInstance { id = data.id, weapon = true, rarity = rarity };
            // Incomum: 1 poder de arma. Rara: 1 e um geral. Lendária: 2 e um geral. O Fuzil NFS já tem o dele no lugar de um.
            int powers = rarity == Rarity.Comum ? 0 : rarity == Rarity.Lendario ? 2 : 1;
            AddPerks(item, WeaponPool(item), powers - (data.pullsSouls ? 1 : 0));
            if (rarity >= Rarity.Raro) AddPerks(item, GeneralPerks, 1);
            return item;
        }

        private static Perk[] WeaponPool(ItemInstance item) => ItemCatalog.Instance.Weapon(item.id).IsMelee ? MeleePerks : WeaponPerks;

        private static ItemInstance NewPart(Rarity rarity)
        {
            // Engrama raro ou lendário: uma em cada três peças é um protótipo.
            bool prototype = rarity >= Rarity.Raro && Random.value < PrototypeChance;
            PartData[] parts = System.Array.FindAll(ItemCatalog.Instance.parts, part => part.IsPrototype == prototype && rarity >= part.minimum);
            PartData data = parts[Random.Range(0, parts.Length)];
            ItemInstance item = new ItemInstance { id = data.id, rarity = rarity };
            int total = PointsByRarity[(int)rarity];
            if (prototype) total = Mathf.RoundToInt(total * PrototypePoints);
            int main = Mathf.RoundToInt(total * 0.6f), second = Mathf.RoundToInt(total * 0.25f);
            item.points[(int)data.MainStat] += main;
            item.points[(int)data.SecondStat] += second;
            item.points[Random.Range(0, item.points.Length)] += total - main - second;
            if (data.signature != Perk.Nenhum) item.perks.Add(data.signature);
            if (rarity >= Rarity.Incomum) AddPerks(item, GeneralPerks, 1);
            if (rarity >= Rarity.Raro)
            {
                item.perks.Add(SlotPerks[(int)data.slot]);
                AddPerks(item, SignaturePerks, 1);
            }
            if (rarity == Rarity.Lendario) item.perks.Add(UniquePerks[(int)data.slot]);
            return item;
        }

        // Sorteia da lista, sem repetir o que o item já tem.
        private static void AddPerks(ItemInstance item, Perk[] pool, int count)
        {
            List<Perk> options = new List<Perk>(pool);
            options.RemoveAll(item.perks.Contains);
            for (; count > 0 && options.Count > 0; count--)
            {
                int index = Random.Range(0, options.Count);
                item.perks.Add(options[index]);
                options.RemoveAt(index);
            }
        }

        public static ItemInstance AddToVault(ItemInstance item)
        {
            SaveData save = SaveSystem.Current;
            item.uid = save.nextUid++;
            save.items.Add(item);
            return item;
        }

        // Espaço cuja peça lendária precisa sair para esta entrar. -1 = nenhuma.
        public static int Displaced(SaveData save, ItemInstance item)
        {
            if (item.weapon || item.rarity != Rarity.Lendario) return -1;
            int slot = (int)ItemCatalog.Instance.Part(item.id).slot, count = 0, first = -1;
            for (int i = 0; i < save.equippedParts.Length; i++)
            {
                ItemInstance other = save.Find(save.equippedParts[i]);
                if (i == slot || other == null || other.rarity != Rarity.Lendario) continue;
                if (first < 0) first = i;
                count++;
            }
            return count >= LegendaryLimit ? first : -1;
        }

        // As lendárias têm limite no corpo. A que sai volta para o cofre.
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
            int removed = Displaced(save, item);
            if (removed >= 0) save.equippedParts[removed] = 0;
            save.equippedParts[slot] = item.uid;
        }

        public static bool CanSell(ItemInstance item) => !item.favorite && !SaveSystem.Current.IsEquipped(item);

        public static void Sell(ItemInstance item)
        {
            SaveSystem.Current.wallet += SellPrice(item);
            SaveSystem.Current.items.Remove(item);
        }

        // Cópias do mesmo modelo. Fica a melhor de cada um; favoritos, itens em uso e aprimorados nunca entram.
        public static List<ItemInstance> Repeated()
        {
            List<ItemInstance> items = SaveSystem.Current.items;
            return items.FindAll(item => CanSell(item) && item.level == 0 && items.Exists(other => other != item && other.id == item.id && IsBetter(other, item)));
        }

        private static bool IsBetter(ItemInstance a, ItemInstance b) =>
            a.rarity != b.rarity ? a.rarity > b.rarity : a.level != b.level ? a.level > b.level : a.uid < b.uid;

        public static void Upgrade(ItemInstance item)
        {
            SaveSystem.Current.wallet -= UpgradeCost(item);
            item.level++;
            if (!item.weapon)
            {
                PartData part = ItemCatalog.Instance.Part(item.id);
                item.points[(int)part.MainStat] += 2;
                item.points[(int)part.SecondStat]++;
            }
            if (WakesPerk(item.level)) AddPerks(item, item.weapon ? WeaponPool(item) : item.level == MaxLevel ? SignaturePerks : GeneralPerks, 1);
        }

        public static void SellEngram(Engram engram)
        {
            SaveSystem.Current.wallet += EngramPrice(engram);
            SaveSystem.Current.engrams.Remove(engram);
        }

        // Sobe o engrama fechado para a raridade seguinte.
        public static void Reinforce(Engram engram)
        {
            SaveSystem.Current.wallet -= ReinforceCost(engram);
            engram.rarity++;
        }

        public static void PayDebt(int amount)
        {
            SaveData save = SaveSystem.Current;
            amount = Mathf.Clamp(amount, 0, Mathf.Min(save.wallet, save.debt));
            save.wallet -= amount;
            save.debt -= amount;
            save.paid += amount;
            if (save.debt > 0 || save.debtCleared) return;
            save.debtCleared = true; // vantagem de 100%: uma vez só
            save.engrams.Add(new Engram { rarity = Rarity.Lendario });
        }
    }
}
