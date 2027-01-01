namespace Rubezh.Sim
{
    public enum Team
    {
        None = 0,
        Blue = 1,
        Red = 2
    }

    /// <summary>Сложность ИИ-командира противника.</summary>
    public enum AiDifficulty
    {
        Recruit,
        Veteran,
        Elite
    }

    /// <summary>Отображаемые имена сторон: синие — Украина, красные — Россия.</summary>
    public static class Teams
    {
        public static string Name(Team team)
        {
            switch (team)
            {
                case Team.Blue: return "Украина";
                case Team.Red: return "Россия";
                default: return "Нейтрально";
            }
        }

        public static Team Other(Team team)
        {
            return team == Team.Blue ? Team.Red : Team.Blue;
        }
    }

    public enum SoldierState
    {
        Idle,
        Move,
        InCover,
        Peek,
        Fire,
        Reload,
        Suppressed,
        Retreat,
        Wounded,
        Rescue,
        Dead
    }

    public enum CoverHeight
    {
        Low,
        High
    }

    public enum WeaponKind
    {
        Rifle,
        MachineGun,
        Sniper,
        Grenade,
        Rpg
    }

    public enum SquadOrderType
    {
        None,
        Move,
        AttackMove,
        Hold,
        Retreat,
        AttackTarget
    }

    public enum FireMode
    {
        Free,
        ReturnFire,
        HoldFire
    }

    public enum StanceMode
    {
        Hold,
        Pursue
    }

    public enum SimEventType
    {
        Shot,
        Hit,
        Suppressed,
        Wounded,
        Rescued,
        Died,
        Grenade,
        Explosion,
        Capture,
        Order
    }

    public enum CoverUse
    {
        None,
        Low,
        High
    }
}
