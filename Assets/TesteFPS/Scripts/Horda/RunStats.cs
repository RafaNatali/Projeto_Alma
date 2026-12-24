using UnityEngine;

namespace TesteFPS
{
    // Bônus dos upgrades, só durante a partida. As armas usam "valor do Inspector x RunStats".
    // Fora da partida tudo vale 1 (ou 0, nos que somam), então o treino não muda.
    public static class RunStats
    {
        // Multiplicam
        public static float Damage, RifleDamage, MissileDamage, FireInterval, HeatPerShot, Cooling, LockInterval, BlastRadius, EnergyRegen, Speed, Fuel, SoulRange, MissileCost, MissileCooldown, DashCost, AimCircle;
        public static float ModuleReach, ModuleInterval; // alcance e intervalo dos módulos
        public static float DamageTaken; // dano que o jogador recebe
        // Somam
        public static float ExtraEnergy, ExtraHealth, CritChance, Luck;
        public static float HealOnKill, HealPerSecond; // vida que volta por abate e por segundo
        public static int Pierce, ExtraLocks, MissilesPerLock;
        public static int Bounces;                     // ricochetes a mais
        public static float DoubleShot, ExplosiveShot; // chance de cada tiro sair dobrado e de explodir
        // Evoluções das duas armas do mecha
        public static bool Furnace, Swarm;
        // Protocolo "Sem trava"
        public static bool NoOverheat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Damage = RifleDamage = MissileDamage = FireInterval = HeatPerShot = Cooling = LockInterval = BlastRadius = EnergyRegen = Speed = Fuel = SoulRange = MissileCost = MissileCooldown = DashCost = AimCircle = 1f;
            ModuleReach = ModuleInterval = DamageTaken = 1f;
            ExtraEnergy = ExtraHealth = CritChance = Luck = HealOnKill = HealPerSecond = 0f;
            Pierce = ExtraLocks = Bounces = 0;
            DoubleShot = ExplosiveShot = 0f;
            MissilesPerLock = 1;
            Furnace = Swarm = NoOverheat = false;
        }
    }
}
