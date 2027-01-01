using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    public sealed class Soldier
    {
        public int Id;
        public int SquadId;
        public Team Team;
        public string Name;
        public SoldierSpec Spec;

        public Vec2 Position;
        public Vec2 Facing = Vec2.Up;
        public float Health;
        public float MaxHealth;
        public float Suppression;
        public float LastSuppressedTime = -999f;
        public SoldierState State = SoldierState.Idle;

        public WeaponSpec Weapon;
        public int Ammo;
        public int Grenades;
        public float FireCooldown;
        public float BurstTimer;
        public int BurstRemaining;
        public float ReloadTimer;
        public float GrenadeCooldown;

        public int CoverPointId = -1;
        public int TargetSoldierId = -1;
        /// <summary>Когда по солдату последний раз стреляли: режим «только в ответ».</summary>
        public float LastUnderFireTime = -999f;
        /// <summary>Огневая группа внутри отряда: 0 или 1, для перекатов.</summary>
        public int FireTeam;
        /// <summary>Сейчас этот солдат идёт в перекате, а не стреляет.</summary>
        public bool BoundingMove;
        public Vec2 LastKnownTarget;
        public float TargetLastSeen = -999f;

        public bool IsWounded;
        public float BleedoutTimer;
        public int RescuerId = -1;
        public float RescueProgress;
        public bool IsDead;

        public List<Vec2> Path = new List<Vec2>(32);
        public int PathIndex;
        public bool HasPath;
        public Vec2 MoveTarget;
        public bool HasMoveTarget;
        public Vec2 OrderPosition;
        public bool HasOrderPosition;

        public float NextBrainTime;
        public float NextPerceptionTime;
        public float StuckTimer;
        public Vec2 LastProgressPosition;
        public float CoverRetryTime;

        public bool IsAlive => !IsDead && !IsWounded;
        public bool IsCombatReady => IsAlive && ReloadTimer <= 0f && Suppression < 75f;

        public bool IsProne => Suppression >= 75f || State == SoldierState.Suppressed;
        public bool IsCrouched =>
            State == SoldierState.InCover ||
            State == SoldierState.Peek ||
            State == SoldierState.Reload ||
            (Suppression >= 40f && Suppression < 75f);

        public float EyeHeight => IsProne ? 0.55f : IsCrouched ? 1.1f : 1.55f;

        public void ResetTimers(float time, int index)
        {
            NextBrainTime = time + (index % 5) * 0.02f;
            NextPerceptionTime = time + (index % 3) * 0.02f;
            LastProgressPosition = Position;
        }
    }

    public sealed class Squad
    {
        public int Id;
        public Team Team;
        public string Name;
        public readonly List<int> SoldierIds = new List<int>(8);
        public SquadOrderType OrderType = SquadOrderType.Hold;
        public Vec2 OrderPosition;
        public int OrderTargetSoldierId = -1;
        public FireMode FireMode = FireMode.Free;
        public StanceMode Stance = StanceMode.Hold;
        /// <summary>Общая цель отряда: все стреляют по ней, если видят.</summary>
        public int FocusTargetId = -1;
        /// <summary>Когда по отряду последний раз стреляли.</summary>
        public float LastUnderFireTime = -999f;
        /// <summary>Перекат: какая огневая группа сейчас идёт, а какая прикрывает.</summary>
        public int BoundTeam;
        public float NextBoundTime;
        public bool IsBounding;
        /// <summary>Фронт строя: центр, направление линии и половина ширины.</summary>
        public bool HasFront;
        public Vec2 FrontRight = Vec2.Right;
        public float FrontHalfWidth;
        public readonly Dictionary<int, Contact> Contacts = new Dictionary<int, Contact>();
        public float NextThinkTime;
        public bool IsPlayerControlled;

        public Squad(int id, Team team, string name, bool isPlayerControlled)
        {
            Id = id;
            Team = team;
            Name = name;
            IsPlayerControlled = isPlayerControlled;
        }
    }

    public sealed class Contact
    {
        public int SoldierId;
        public Vec2 LastKnownPosition;
        public float LastSeenTime;
        public bool Visible;

        public Contact(int soldierId, Vec2 position, float time, bool visible)
        {
            SoldierId = soldierId;
            LastKnownPosition = position;
            LastSeenTime = time;
            Visible = visible;
        }
    }

    public readonly struct SquadCommand
    {
        public readonly int SquadId;
        public readonly SquadOrderType Type;
        public readonly Vec2 Position;
        public readonly int TargetSoldierId;
        /// <summary>Для приказа фронтом: направление линии строя и её половина ширины.</summary>
        public readonly Vec2 FrontRight;
        public readonly float FrontHalfWidth;

        public SquadCommand(int squadId, SquadOrderType type, Vec2 position, int targetSoldierId = -1,
            Vec2 frontRight = default, float frontHalfWidth = 0f)
        {
            SquadId = squadId;
            Type = type;
            Position = position;
            TargetSoldierId = targetSoldierId;
            FrontRight = frontRight;
            FrontHalfWidth = frontHalfWidth;
        }

        public static SquadCommand Move(int squadId, Vec2 position) =>
            new SquadCommand(squadId, SquadOrderType.Move, position);

        public static SquadCommand AttackMove(int squadId, Vec2 position) =>
            new SquadCommand(squadId, SquadOrderType.AttackMove, position);

        public static SquadCommand Attack(int squadId, int targetSoldierId, Vec2 position) =>
            new SquadCommand(squadId, SquadOrderType.AttackTarget, position, targetSoldierId);

        public static SquadCommand Hold(int squadId, Vec2 position) =>
            new SquadCommand(squadId, SquadOrderType.Hold, position);

        public static SquadCommand Retreat(int squadId, Vec2 position) =>
            new SquadCommand(squadId, SquadOrderType.Retreat, position);

        /// <summary>Приказ на линию: солдаты растягиваются вдоль указанного фронта.</summary>
        public static SquadCommand Front(int squadId, Vec2 position, Vec2 right, float halfWidth, bool attackMove) =>
            new SquadCommand(squadId,
                attackMove ? SquadOrderType.AttackMove : SquadOrderType.Move,
                position, -1, right.Normalized, Math2.Clamp(halfWidth, 2f, 40f));
    }

    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly Vec2 Position;
        public readonly int SoldierId;
        public readonly int TargetId;
        public readonly float Value;
        public readonly Team Team;

        public SimEvent(SimEventType type, Vec2 position, int soldierId, int targetId, float value, Team team)
        {
            Type = type;
            Position = position;
            SoldierId = soldierId;
            TargetId = targetId;
            Value = value;
            Team = team;
        }
    }

    public sealed class GrenadeProjectile
    {
        public int ThrowerId;
        public Team Team;
        public Vec2 Start;
        public Vec2 Target;
        public float Duration;
        public float Timer;
        public bool Exploded;

        public Vec2 Position
        {
            get
            {
                float t = Duration <= 0f ? 1f : Math2.Clamp01(1f - Timer / Duration);
                return Vec2.Lerp(Start, Target, t);
            }
        }
    }
}
