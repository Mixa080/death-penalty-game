using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity.Data
{
    [CreateAssetMenu(menuName = "Rubezh/Soldier", fileName = "SoldierData")]
    public sealed class SoldierData : ScriptableObject
    {
        public string DisplayName = "Пехотинец";
        public float MaxHealth = 150f;
        public float MoveSpeed = 4.2f;
        public float ProneSpeed = 1.2f;
        public float Radius = 0.38f;
        public int Grenades = 2;

        public SoldierSpec ToSpec()
        {
            return new SoldierSpec(DisplayName, MaxHealth, MoveSpeed, ProneSpeed, Radius, Grenades);
        }
    }
}
