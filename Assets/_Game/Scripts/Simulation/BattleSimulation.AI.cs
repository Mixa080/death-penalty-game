using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    public sealed partial class BattleSimulation
    {
        private void UpdateCommander()
        {
            if (Time < PreparationTime || Time < _nextCommanderThink || IsOver)
            {
                return;
            }

            _nextCommanderThink = Time + AiThinkInterval;
            Team aiTeam = AiTeam;
            var aiSquads = new List<Squad>();
            for (int i = 0; i < Squads.Count; i++)
            {
                if (Squads[i].Team == aiTeam)
                {
                    aiSquads.Add(Squads[i]);
                }
            }

            if (aiSquads.Count == 0)
            {
                return;
            }

            Vec2 center = Capture.Position;
            Vec2[] attackPoints =
            {
                center + new Vec2(-16f, 10f),
                center + new Vec2(16f, 10f),
                center + new Vec2(0f, 5f),
                center + new Vec2(0f, -14f),
                center + new Vec2(-26f, -4f),
                center + new Vec2(26f, -4f)
            };

            int enemyPresence = aiTeam == Team.Blue ? Capture.RedPresence : Capture.BluePresence;
            int activeSquads = Math.Max(1, (int)Math.Ceiling(aiSquads.Count * AiAggression));
            for (int i = 0; i < aiSquads.Count; i++)
            {
                Squad squad = aiSquads[i];
                if (GetSquadSoldiers(squad, true).Count == 0)
                {
                    continue;
                }

                if (i >= activeSquads)
                {
                    // Резерв по сложности: держит текущую позицию, не лезет в бой.
                    if (squad.OrderType != SquadOrderType.Hold)
                    {
                        ApplySquadOrder(squad, SquadCommand.Hold(squad.Id, GetSquadCentroid(squad)));
                    }

                    continue;
                }

                Vec2 target = attackPoints[i % attackPoints.Length];
                bool shouldHold = Capture.Owner == aiTeam && enemyPresence == 0 &&
                                  Time - Capture.LastCaptureTime > 8f;

                if (shouldHold)
                {
                    target = center + new Vec2(i % 2 == 0 ? -10f : 10f, -8f);
                    if (squad.OrderType != SquadOrderType.Hold ||
                        Vec2.Distance(squad.OrderPosition, target) > 5f)
                    {
                        ApplySquadOrder(squad, SquadCommand.Hold(squad.Id, target));
                    }

                    continue;
                }

                if (squad.OrderType != SquadOrderType.AttackMove ||
                    Vec2.Distance(squad.OrderPosition, target) > 6f)
                {
                    // Наступление фронтом: отряд идёт вперёд не точкой, а линией.
                    Vec2 direction = (target - GetSquadCentroid(squad)).Normalized;
                    if (direction.SqrMagnitude < 0.01f)
                    {
                        direction = Vec2.Up;
                    }

                    Vec2 right = Vec2.Perpendicular(direction);
                    ApplySquadOrder(squad, SquadCommand.Front(squad.Id, target, right, 9f, true));
                }
            }
        }

        private void UpdateSoldierBrains()
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (soldier.IsDead)
                {
                    continue;
                }

                if (soldier.IsWounded)
                {
                    soldier.State = SoldierState.Wounded;
                    continue;
                }

                if (Time < soldier.NextBrainTime)
                {
                    continue;
                }

                soldier.NextBrainTime = Time + 0.18f + (soldier.Id % 4) * 0.01f;
                Squad squad = GetSquad(soldier.SquadId);

                if (soldier.Suppression >= 75f)
                {
                    soldier.State = SoldierState.Suppressed;
                    soldier.BurstRemaining = 0;
                    if (soldier.CoverPointId < 0 && Time >= soldier.CoverRetryTime)
                    {
                        Soldier threat = FindNearestEnemy(soldier, 35f, false);
                        if (threat != null)
                        {
                            TrySeekCover(soldier, threat);
                        }
                    }

                    continue;
                }

                if (squad != null && squad.OrderType == SquadOrderType.Retreat)
                {
                    ExecuteSquadOrder(soldier, squad);
                    continue;
                }

                if (soldier.ReloadTimer > 0f)
                {
                    soldier.State = SoldierState.Reload;
                    continue;
                }

                if (soldier.Ammo <= 0)
                {
                    StartReload(soldier);
                    continue;
                }

                // В перекате идущая группа не останавливается на перестрелку:
                // её прикрывает вторая группа, а она должна добежать до следующего рубежа.
                if (squad != null && squad.IsBounding && soldier.BoundingMove)
                {
                    ExecuteSquadOrder(soldier, squad);
                    continue;
                }

                Soldier visible = FindFocusTarget(soldier, squad);
                if (visible == null)
                {
                    visible = FindNearestEnemy(soldier, soldier.Weapon.Range * 1.05f, true);
                }

                // Обычный «идти» не превращается в бой из-за дальней цели:
                // отряд выполняет манёвр, пока по нему не начали стрелять.
                if (visible != null && squad != null && squad.OrderType == SquadOrderType.Move &&
                    Time - squad.LastUnderFireTime > 6f &&
                    Vec2.Distance(soldier.Position, visible.Position) > 20f)
                {
                    visible = null;
                }

                if (visible != null)
                {
                    Engage(soldier, squad, visible);
                    continue;
                }

                Contact contact = GetBestContact(squad);
                if (contact != null)
                {
                    MoveToLastKnown(soldier, squad, contact);
                    continue;
                }

                if (soldier.Suppression < 60f)
                {
                    Soldier woundedAlly = FindWoundedAlly(soldier);
                    if (woundedAlly != null)
                    {
                        TryRescue(soldier, woundedAlly);
                        continue;
                    }
                }

                ExecuteSquadOrder(soldier, squad);
            }
        }

        /// <summary>Цель отряда, если солдат её видит и достаёт. Иначе обычный поиск.</summary>
        private Soldier FindFocusTarget(Soldier soldier, Squad squad)
        {
            if (squad == null || squad.FocusTargetId < 0)
            {
                return null;
            }

            Soldier target = GetSoldier(squad.FocusTargetId);
            if (target == null || !target.IsAlive)
            {
                return null;
            }

            if (Vec2.Distance(soldier.Position, target.Position) > soldier.Weapon.Range * 1.05f)
            {
                return null;
            }

            return IsVisibleTo(soldier, target) ? target : null;
        }

        private void Engage(Soldier soldier, Squad squad, Soldier target)
        {
            AbandonRescue(soldier);
            soldier.TargetSoldierId = target.Id;
            soldier.LastKnownTarget = target.Position;
            soldier.TargetLastSeen = Time;

            float distance = Vec2.Distance(soldier.Position, target.Position);
            if (distance > soldier.Weapon.Range * 0.95f)
            {
                Cover.Release(soldier);
                soldier.State = SoldierState.Move;
                Vec2 away = (soldier.Position - target.Position).Normalized;
                Vec2 approach = target.Position + away * MathF.Max(6f, soldier.Weapon.Range * 0.7f);
                if (!soldier.HasMoveTarget || Vec2.Distance(soldier.MoveTarget, approach) > 2f)
                {
                    RequestPath(soldier, approach);
                }

                return;
            }

            if (soldier.CoverPointId >= 0)
            {
                CoverPoint cover = Map.GetCoverPoint(soldier.CoverPointId);
                if (cover != null && !IsAtPosition(soldier, cover.Position, CoverSystem.CoverArriveTolerance))
                {
                    soldier.State = SoldierState.Move;
                    if (!soldier.HasMoveTarget)
                    {
                        RequestPath(soldier, cover.Position);
                    }

                    return;
                }

                StopMoving(soldier);
                soldier.State = SoldierState.InCover;
                soldier.Facing = (target.Position - soldier.Position).Normalized;
                if (target.CoverPointId >= 0)
                {
                    TryThrowGrenade(soldier, target);
                }

                return;
            }

            if (ShouldSeekCover(soldier, target))
            {
                if (TrySeekCover(soldier, target))
                {
                    return;
                }
            }

            StopMoving(soldier);
            soldier.State = SoldierState.Fire;
            soldier.Facing = (target.Position - soldier.Position).Normalized;
            if (target.CoverPointId >= 0)
            {
                TryThrowGrenade(soldier, target);
            }
        }

        private bool ShouldSeekCover(Soldier soldier, Soldier target)
        {
            if (soldier.CoverPointId >= 0)
            {
                return false;
            }

            if (soldier.Suppression > 4f)
            {
                return true;
            }

            return Vec2.Distance(soldier.Position, target.Position) < soldier.Weapon.Range * 0.9f;
        }

        private bool TrySeekCover(Soldier soldier, Soldier threat)
        {
            int coverId = Cover.FindBestCover(this, soldier, threat.Position, 22f);
            if (coverId < 0)
            {
                soldier.CoverRetryTime = Time + 2f;
                return false;
            }

            if (coverId == soldier.CoverPointId)
            {
                CoverPoint current = Map.GetCoverPoint(coverId);
                if (current != null && !IsAtPosition(soldier, current.Position, CoverSystem.CoverArriveTolerance))
                {
                    soldier.State = SoldierState.Move;
                    RequestPath(soldier, current.Position);
                    return true;
                }

                return current != null;
            }

            Cover.Release(soldier);
            CoverPoint point = Map.GetCoverPoint(coverId);
            if (point == null)
            {
                return false;
            }

            soldier.CoverPointId = coverId;
            Cover.Reserve(point, soldier.Id, Time);
            soldier.State = SoldierState.Move;
            RequestPath(soldier, point.Position);
            return true;
        }

        private void MoveToLastKnown(Soldier soldier, Squad squad, Contact contact)
        {
            // «Держать»: не уходить далеко от приказа, даже если враг мелькнул вдалеке.
            if (squad.Stance == StanceMode.Hold &&
                squad.OrderType != SquadOrderType.AttackMove &&
                Vec2.Distance(soldier.Position, squad.OrderPosition) > 30f)
            {
                ExecuteSquadOrder(soldier, squad);
                return;
            }

            AbandonRescue(soldier);
            soldier.TargetSoldierId = contact.SoldierId;
            soldier.LastKnownTarget = contact.LastKnownPosition;
            soldier.TargetLastSeen = contact.LastSeenTime;

            if (Time - contact.LastSeenTime > 7f)
            {
                ExecuteSquadOrder(soldier, squad);
                return;
            }

            if (soldier.CoverPointId >= 0)
            {
                Cover.Release(soldier);
            }

            soldier.State = SoldierState.Move;
            if (!soldier.HasMoveTarget ||
                Vec2.Distance(soldier.MoveTarget, contact.LastKnownPosition) > 2f)
            {
                RequestPath(soldier, contact.LastKnownPosition);
            }
        }

        private void ExecuteSquadOrder(Soldier soldier, Squad squad)
        {
            if (squad == null)
            {
                return;
            }

            if (squad.OrderType == SquadOrderType.AttackTarget)
            {
                Soldier target = GetSoldier(squad.OrderTargetSoldierId);
                if (target == null || !target.IsAlive)
                {
                    StopMoving(soldier);
                    soldier.State = soldier.CoverPointId >= 0 ? SoldierState.InCover : SoldierState.Idle;
                    return;
                }

                float distance = Vec2.Distance(soldier.Position, target.Position);
                if (distance > soldier.Weapon.Range * 0.8f)
                {
                    Cover.Release(soldier);
                    soldier.State = SoldierState.Move;
                    if (!soldier.HasMoveTarget ||
                        Vec2.Distance(soldier.MoveTarget, target.Position) > 2f)
                    {
                        RequestPath(soldier, target.Position);
                    }

                    return;
                }

                soldier.State = soldier.CoverPointId >= 0 ? SoldierState.InCover : SoldierState.Fire;
                soldier.Facing = (target.Position - soldier.Position).Normalized;
                StopMoving(soldier);
                return;
            }

            if (squad.OrderType == SquadOrderType.Move ||
                squad.OrderType == SquadOrderType.AttackMove ||
                squad.OrderType == SquadOrderType.Retreat)
            {
                if (!soldier.HasOrderPosition)
                {
                    if (soldier.CoverPointId >= 0)
                    {
                        soldier.State = SoldierState.InCover;
                    }
                    else
                    {
                        soldier.State = SoldierState.Idle;
                    }

                    return;
                }

                if (Vec2.Distance(soldier.Position, soldier.OrderPosition) > 0.7f)
                {
                    soldier.State = SoldierState.Move;
                    if (!soldier.HasMoveTarget ||
                        Vec2.Distance(soldier.MoveTarget, soldier.OrderPosition) > 1.5f)
                    {
                        RequestPath(soldier, soldier.OrderPosition);
                    }
                }
                else
                {
                    StopMoving(soldier);
                    soldier.HasOrderPosition = false;
                    soldier.State = soldier.CoverPointId >= 0 ? SoldierState.InCover : SoldierState.Idle;
                }

                return;
            }

            // Hold и None: не двигаться без причины.
            StopMoving(soldier);
            soldier.State = soldier.CoverPointId >= 0 ? SoldierState.InCover : SoldierState.Idle;
        }

        private void AbandonRescue(Soldier rescuer)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier other = Soldiers[i];
                if (other.IsWounded && other.RescuerId == rescuer.Id)
                {
                    other.RescuerId = -1;
                    other.RescueProgress = 0f;
                }
            }
        }

        private Soldier FindWoundedAlly(Soldier rescuer)
        {
            Soldier best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier other = Soldiers[i];
                if (other.Team != rescuer.Team || !other.IsWounded || other.IsDead)
                {
                    continue;
                }

                if (other.RescuerId >= 0 && other.RescuerId != rescuer.Id)
                {
                    continue;
                }

                float distance = Vec2.Distance(rescuer.Position, other.Position);
                if (distance > 32f || distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                best = other;
            }

            return best;
        }

        private void TryRescue(Soldier rescuer, Soldier wounded)
        {
            if (wounded.RescuerId >= 0 && wounded.RescuerId != rescuer.Id)
            {
                return;
            }

            wounded.RescuerId = rescuer.Id;
            float distance = Vec2.Distance(rescuer.Position, wounded.Position);
            if (distance > 1.6f)
            {
                rescuer.State = SoldierState.Move;
                if (!rescuer.HasMoveTarget ||
                    Vec2.Distance(rescuer.MoveTarget, wounded.Position) > 1f)
                {
                    RequestPath(rescuer, wounded.Position);
                }

                return;
            }

            rescuer.State = SoldierState.Rescue;
            StopMoving(rescuer);
        }
    }
}
