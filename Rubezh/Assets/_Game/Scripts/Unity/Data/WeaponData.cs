using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity.Data
{
    /// <summary>
    /// Unity-адаптер данных оружия. Симуляция остаётся независимой от UnityEngine,
    /// а контент можно хранить в ScriptableObject.
    /// </summary>
    [CreateAssetMenu(menuName = "Rubezh/Weapon", fileName = "WeaponData")]
    public sealed class WeaponData : ScriptableObject
    {
        public string Id = "rifle";
        public string DisplayName = "Винтовка";
        public WeaponKind Kind = WeaponKind.Rifle;
        public float Range = 60f;
        public float Damage = 16f;
        [Range(0f, 1f)] public float Accuracy = 0.64f;
        public int RoundsPerBurst = 3;
        public float BurstInterval = 0.12f;
        public float BurstCooldown = 1.1f;
        public float ReloadTime = 2.2f;
        public int Magazine = 30;
        public float SuppressionPerShot = 2.5f;
        public float SuppressionOnBurst = 4f;
        public float ExplosionRadius;

        public WeaponSpec ToSpec()
        {
            return new WeaponSpec(
                Id,
                DisplayName,
                Kind,
                Range,
                Damage,
                Accuracy,
                RoundsPerBurst,
                BurstInterval,
                BurstCooldown,
                ReloadTime,
                Magazine,
                SuppressionPerShot,
                SuppressionOnBurst,
                ExplosionRadius);
        }
    }
}
