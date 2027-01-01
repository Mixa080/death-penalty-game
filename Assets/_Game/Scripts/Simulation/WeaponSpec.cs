using System;

namespace Rubezh.Sim
{
    /// <summary>Статические данные оружия. В Unity позже заменяются ScriptableObject.</summary>
    public sealed class WeaponSpec
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly WeaponKind Kind;
        public readonly float Range;
        public readonly float Damage;
        public readonly float Accuracy;
        public readonly int RoundsPerBurst;
        public readonly float BurstInterval;
        public readonly float BurstCooldown;
        public readonly float ReloadTime;
        public readonly int Magazine;
        public readonly float SuppressionPerShot;
        public readonly float SuppressionOnBurst;
        public readonly float ExplosionRadius;

        public WeaponSpec(
            string id,
            string displayName,
            WeaponKind kind,
            float range,
            float damage,
            float accuracy,
            int roundsPerBurst,
            float burstInterval,
            float burstCooldown,
            float reloadTime,
            int magazine,
            float suppressionPerShot,
            float suppressionOnBurst,
            float explosionRadius = 0f)
        {
            Id = id;
            DisplayName = displayName;
            Kind = kind;
            Range = range;
            Damage = damage;
            Accuracy = accuracy;
            RoundsPerBurst = roundsPerBurst;
            BurstInterval = burstInterval;
            BurstCooldown = burstCooldown;
            ReloadTime = reloadTime;
            Magazine = magazine;
            SuppressionPerShot = suppressionPerShot;
            SuppressionOnBurst = suppressionOnBurst;
            ExplosionRadius = explosionRadius;
        }

        public float DistanceMultiplier(float distance)
        {
            if (distance <= 0f)
            {
                return 1f;
            }

            float normalized = Math2.Clamp01(distance / MathF.Max(1f, Range));
            return Math2.Lerp(1f, 0.45f, normalized);
        }

        public static readonly WeaponSpec Rifle = new WeaponSpec(
            "rifle", "Винтовка", WeaponKind.Rifle,
            range: 60f, damage: 16f, accuracy: 0.64f,
            roundsPerBurst: 3, burstInterval: 0.12f, burstCooldown: 1.1f,
            reloadTime: 2.2f, magazine: 30,
            suppressionPerShot: 2.5f, suppressionOnBurst: 4f);

        public static readonly WeaponSpec MachineGun = new WeaponSpec(
            "mg", "Пулемёт", WeaponKind.MachineGun,
            range: 80f, damage: 10f, accuracy: 0.48f,
            roundsPerBurst: 8, burstInterval: 0.09f, burstCooldown: 3.2f,
            reloadTime: 4.2f, magazine: 100,
            suppressionPerShot: 5f, suppressionOnBurst: 25f);

        public static readonly WeaponSpec Sniper = new WeaponSpec(
            "sniper", "Снайперка", WeaponKind.Sniper,
            range: 120f, damage: 85f, accuracy: 0.80f,
            roundsPerBurst: 1, burstInterval: 0.1f, burstCooldown: 2.8f,
            reloadTime: 3.0f, magazine: 5,
            suppressionPerShot: 8f, suppressionOnBurst: 10f);

        public static readonly WeaponSpec Grenade = new WeaponSpec(
            "grenade", "Граната", WeaponKind.Grenade,
            range: 25f, damage: 70f, accuracy: 1f,
            roundsPerBurst: 1, burstInterval: 0.1f, burstCooldown: 20f,
            reloadTime: 0f, magazine: 1,
            suppressionPerShot: 0f, suppressionOnBurst: 50f,
            explosionRadius: 4.5f);

        public static readonly WeaponSpec Rpg = new WeaponSpec(
            "rpg", "РПГ", WeaponKind.Rpg,
            range: 70f, damage: 150f, accuracy: 0.75f,
            roundsPerBurst: 1, burstInterval: 0.1f, burstCooldown: 8f,
            reloadTime: 5f, magazine: 1,
            suppressionPerShot: 0f, suppressionOnBurst: 50f,
            explosionRadius: 3f);
    }

    public sealed class SoldierSpec
    {
        public readonly string Name;
        public readonly float MaxHealth;
        public readonly float MoveSpeed;
        public readonly float ProneSpeed;
        public readonly float Radius;
        public readonly int Grenades;

        public SoldierSpec(string name, float maxHealth, float moveSpeed, float proneSpeed, float radius, int grenades)
        {
            Name = name;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            ProneSpeed = proneSpeed;
            Radius = radius;
            Grenades = grenades;
        }

        public static readonly SoldierSpec Infantry = new SoldierSpec(
            "Пехотинец", maxHealth: 150f, moveSpeed: 4.2f,
            proneSpeed: 1.2f, radius: 0.38f, grenades: 2);
    }
}
