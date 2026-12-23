using UnityEngine;

namespace TesteFPS
{
    // Bônus dos upgrades, só durante a partida. As armas usam "valor do Inspector x RunStats".
    // Fora da partida tudo vale 1 (ou 0, nos que somam), então o treino não muda.
    public static class RunStats
    {
        // Multiplicam
        public static float Damage, FireInterval, HeatPerShot, Cooling, LockInterval, BlastRadius, EnergyRegen, Speed, Fuel, SoulRange, MissileCost;
        // Somam
        public static float ExtraEnergy, ExtraHealth;
        public static int Pierce, ExtraLocks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Damage = FireInterval = HeatPerShot = Cooling = LockInterval = BlastRadius = EnergyRegen = Speed = Fuel = SoulRange = MissileCost = 1f;
            ExtraEnergy = ExtraHealth = 0f;
            Pierce = ExtraLocks = 0;
        }
    }
}
