using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    /// <summary>
    /// Авторитетная симуляция боя. Не знает о Unity, камере, анимациях и звуке.
    /// Обновляется фиксированными тиками, представление только читает состояние.
    /// </summary>
    public sealed partial class BattleSimulation
    {
        public const float TickRate = 15f;
        public const float FixedDeltaTime = 1f / TickRate;

        public readonly MapData Map;
        public readonly List<Soldier> Soldiers = new List<Soldier>(64);
        public readonly List<Squad> Squads = new List<Squad>(8);
        public readonly CaptureState Capture;
        public readonly CoverSystem Cover;
        public readonly Random Rng;

        public float Time { get; private set; }
        public int TickCount { get; private set; }
        public float PreparationTime = 12f;
        public IReadOnlyList<SimEvent> Events => _events;

        // --- настройки сессии (задаёт меню перед боем) ---
        public Team PlayerTeam = Team.Blue;
        public AiDifficulty Difficulty = AiDifficulty.Veteran;
        public Team AiTeam => PlayerTeam == Team.Blue ? Team.Red : Team.Blue;
        public bool BattleEndEnabled;
        public bool IsOver { get; private set; }
        public Team Winner { get; private set; } = Team.None;
        internal float OwnerSince = -999f;

        public float AiThinkInterval => Difficulty == AiDifficulty.Recruit ? 6.5f
            : Difficulty == AiDifficulty.Elite ? 2.5f : 4f;
        public float AiAccuracyMultiplier => Difficulty == AiDifficulty.Recruit ? 0.7f
            : Difficulty == AiDifficulty.Elite ? 1.3f : 1f;
        public float AiAggression => Difficulty == AiDifficulty.Recruit ? 0.6f
            : Difficulty == AiDifficulty.Elite ? 1f : 0.85f;

        private readonly List<SimEvent> _events = new List<SimEvent>(64);
        private readonly Queue<SquadCommand> _commands = new Queue<SquadCommand>();
        private readonly List<GrenadeProjectile> _grenades = new List<GrenadeProjectile>(8);
        private readonly Queue<PathRequest> _pathQueue = new Queue<PathRequest>();
        private readonly HashSet<int> _queuedPathSoldiers = new HashSet<int>();
        private float _nextCommanderThink;
        private int _nextSoldierId;
        private int _nextSquadId;

        public BattleSimulation(MapData map, int seed = 12345)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            if (Map.NavGrid == null)
            {
                Map.Build();
            }

            Rng = new Random(seed);
            Capture = new CaptureState(Map.CapturePoint, Map.CaptureRadius);
            Cover = new CoverSystem(Map);
        }

        public Squad CreateSquad(Team team, Vec2 position, string name, bool playerControlled = false)
        {
            var squad = new Squad(_nextSquadId++, team, name, playerControlled);
            Vec2 forward = (Map.CapturePoint - position).Normalized;
            if (forward.SqrMagnitude < 0.01f)
            {
                forward = Vec2.Up;
            }

            Vec2 right = Vec2.Perpendicular(forward);
            Vec2[] formation =
            {
                right * -2.2f + forward * 1.4f,
                right * 0f + forward * 1.4f,
                right * 2.2f + forward * 1.4f,
                right * -2.2f - forward * 1.4f,
                right * 0f - forward * 1.4f,
                right * 2.2f - forward * 1.4f
            };

            for (int i = 0; i < 6; i++)
            {
                Vec2 spawn = position + formation[i];
                if (Map.NavGrid != null)
                {
                    spawn = Map.NavGrid.NearestWalkable(spawn);
                }

                var soldier = new Soldier
                {
                    Id = _nextSoldierId++,
                    SquadId = squad.Id,
                    Team = team,
                    Name = $"{name}-{i + 1}",
                    Spec = SoldierSpec.Infantry,
                    Position = spawn,
                    Facing = forward,
                    MaxHealth = SoldierSpec.Infantry.MaxHealth,
                    Health = SoldierSpec.Infantry.MaxHealth,
                    Weapon = i == 1 ? WeaponSpec.MachineGun : WeaponSpec.Rifle,
                    Grenades = SoldierSpec.Infantry.Grenades,
                    State = SoldierState.Idle,
                    FireTeam = i % 2,
                    LastProgressPosition = spawn
                };

                soldier.Ammo = soldier.Weapon.Magazine;
                soldier.FireCooldown = 0.35f + i * 0.08f;
                soldier.ResetTimers(Time, soldier.Id);
                Soldiers.Add(soldier);
                squad.SoldierIds.Add(soldier.Id);
            }

            Squads.Add(squad);
            return squad;
        }

        public void EnqueueCommand(SquadCommand command)
        {
            _commands.Enqueue(command);
        }

        public Squad GetSquad(int id)
        {
            for (int i = 0; i < Squads.Count; i++)
            {
                if (Squads[i].Id == id)
                {
                    return Squads[i];
                }
            }

            return null;
        }

        public Soldier GetSoldier(int id)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                if (Soldiers[i].Id == id)
                {
                    return Soldiers[i];
                }
            }

            return null;
        }

        public List<Soldier> GetSquadSoldiers(Squad squad, bool aliveOnly = false)
        {
            var result = new List<Soldier>(squad.SoldierIds.Count);
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null)
                {
                    continue;
                }

                if (!aliveOnly || soldier.IsAlive)
                {
                    result.Add(soldier);
                }
            }

            return result;
        }

        public Vec2 GetSquadCentroid(Squad squad, bool aliveOnly = true)
        {
            Vec2 sum = Vec2.Zero;
            int count = 0;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null || (aliveOnly && !soldier.IsAlive))
                {
                    continue;
                }

                sum += soldier.Position;
                count++;
            }

            return count > 0 ? sum / count : Vec2.Zero;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || IsOver)
            {
                return;
            }

            _events.Clear();
            Time += dt;
            TickCount++;

            ProcessCommands();
            UpdateCommander();
            UpdateSquads();
            UpdatePerception();
            UpdateSoldierBrains();
            UpdateMovement(dt);
            UpdateCombat(dt);
            UpdateGrenades(dt);
            UpdateWounded(dt);
            UpdateCapture(dt);
            UpdateSuppression(dt);
            UpdateBattleEnd();
        }

        public void EndBattle(Team winner)
        {
            if (IsOver)
            {
                return;
            }

            IsOver = true;
            Winner = winner;
        }

        private void UpdateBattleEnd()
        {
            if (!BattleEndEnabled || IsOver)
            {
                return;
            }

            int blueAlive = 0;
            int redAlive = 0;
            for (int i = 0; i < Soldiers.Count; i++)
            {
                if (!Soldiers[i].IsAlive)
                {
                    continue;
                }

                if (Soldiers[i].Team == Team.Blue) blueAlive++;
                else if (Soldiers[i].Team == Team.Red) redAlive++;
            }

            if (blueAlive == 0 && redAlive == 0)
            {
                EndBattle(Team.None);
            }
            else if (blueAlive == 0)
            {
                EndBattle(Team.Red);
            }
            else if (redAlive == 0)
            {
                EndBattle(Team.Blue);
            }
            else if (Capture.Owner != Team.None && Time - OwnerSince > 45f)
            {
                // Удержание точки 45 секунд подряд — победа владельца.
                EndBattle(Capture.Owner);
            }
        }

        private void AbandonSquadRescues(Squad squad)
        {
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier != null)
                {
                    AbandonRescue(soldier);
                }
            }
        }

        private void ProcessCommands()
        {
            while (_commands.Count > 0)
            {
                SquadCommand command = _commands.Dequeue();
                Squad squad = GetSquad(command.SquadId);
                if (squad == null)
                {
                    continue;
                }

                ApplySquadOrder(squad, command);
            }
        }

        private void ApplySquadOrder(Squad squad, SquadCommand command)
        {
            squad.OrderType = command.Type;
            squad.OrderPosition = command.Position;
            squad.OrderTargetSoldierId = command.TargetSoldierId;
            squad.FocusTargetId = -1;
            squad.IsBounding = false;
            squad.NextBoundTime = 0f;

            switch (command.Type)
            {
                case SquadOrderType.Move:
                case SquadOrderType.AttackMove:
                    ReleaseSquadCover(squad);
                    AbandonSquadRescues(squad);
                    if (command.FrontHalfWidth > 0f)
                    {
                        SetSquadFront(squad, command.Position, command.FrontRight, command.FrontHalfWidth);
                    }
                    else
                    {
                        SetSquadDestination(squad, command.Position);
                    }
                    break;

                case SquadOrderType.Hold:
                    squad.HasFront = false;
                    StopSquad(squad);
                    break;

                case SquadOrderType.Retreat:
                    ReleaseSquadCover(squad);
                    AbandonSquadRescues(squad);
                    squad.HasFront = false;
                    Vec2 rear = squad.Team == Team.Blue ? Map.BlueSpawn : Map.RedSpawn;
                    SetSquadDestination(squad, rear);
                    break;

                case SquadOrderType.AttackTarget:
                    Soldier target = GetSoldier(command.TargetSoldierId);
                    if (target != null && target.IsAlive)
                    {
                        squad.OrderPosition = target.Position;
                    }

                    break;
            }

            Emit(SimEventType.Order, GetSquadCentroid(squad), -1, -1, (float)command.Type, squad.Team);
        }

        public void Emit(SimEventType type, Vec2 position, int soldierId, int targetId, float value, Team team)
        {
            _events.Add(new SimEvent(type, position, soldierId, targetId, value, team));
        }

        public Soldier FindNearestEnemy(Soldier soldier, float maxDistance, bool requireVisible)
        {
            Soldier best = null;
            float bestDistance = maxDistance * maxDistance;
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier other = Soldiers[i];
                if (other.Team == soldier.Team || !other.IsAlive)
                {
                    continue;
                }

                float sqrDistance = Vec2.SqrDistance(soldier.Position, other.Position);
                if (sqrDistance >= bestDistance)
                {
                    continue;
                }

                if (requireVisible && !IsVisibleTo(soldier, other))
                {
                    continue;
                }

                bestDistance = sqrDistance;
                best = other;
            }

            return best;
        }
    }

    public readonly struct PathRequest
    {
        public readonly int SoldierId;
        public readonly Vec2 Target;

        public PathRequest(int soldierId, Vec2 target)
        {
            SoldierId = soldierId;
            Target = target;
        }
    }
}
