using UnityEngine;

namespace TesteFPS
{
    // Bônus dos upgrades, só durante a partida. As armas usam "valor do Inspector x RunStats".
    // Fora da partida tudo vale 1 (ou 0, nos que somam), então o treino não muda.
    public static class RunStats
    {
        // Multiplicam
        public static float Damage, RifleDamage, MissileDamage, FireInterval, HeatPerShot, Cooling, LockInterval, BlastRadius, EnergyRegen, Speed, Fuel, SoulRange, MissileCost, DashCost, AimCircle;
        public static float ModuleReach, ModuleInterval; // alcance e intervalo dos módulos
        // Somam
        public static float ExtraEnergy, ExtraHealth, CritChance, Luck;
        public static int Pierce, ExtraLocks, MissilesPerLock;
        // Evoluções das duas armas do mecha
        public static bool Furnace, Swarm;
        // Protocolo "Sem trava"
        public static bool NoOverheat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Damage = RifleDamage = MissileDamage = FireInterval = HeatPerShot = Cooling = LockInterval = BlastRadius = EnergyRegen = Speed = Fuel = SoulRange = MissileCost = DashCost = AimCircle = 1f;
            ModuleReach = ModuleInterval = 1f;
            ExtraEnergy = ExtraHealth = CritChance = Luck = 0f;
            Pierce = ExtraLocks = 0;
            MissilesPerLock = 1;
            Furnace = Swarm = NoOverheat = false;
        }
    }
}
