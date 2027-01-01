using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    public sealed partial class BattleSimulation
    {
        private const int MaxPathsPerTick = 8;

        public void DeploySquadToCover(Squad squad, Vec2 threat, float maxDistance = 18f)
        {
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                int coverId = Cover.FindBestCover(this, soldier, threat, maxDistance);
                if (coverId < 0)
                {
                    soldier.State = SoldierState.Idle;
                    continue;
                }

                Cover.Release(soldier);
                CoverPoint point = Map.GetCoverPoint(coverId);
                if (point == null)
                {
                    continue;
                }

                soldier.CoverPointId = coverId;
                Cover.Reserve(point, soldier.Id, Time);
                soldier.HasOrderPosition = false;
                soldier.OrderPosition = soldier.Position;
                if (Vec2.Distance(soldier.Position, point.Position) > 0.55f)
                {
                    soldier.State = SoldierState.Move;
                    RequestPath(soldier, point.Position);
                }
                else
                {
                    StopMoving(soldier);
                    soldier.State = SoldierState.InCover;
                }
            }
        }

        public void ReleaseSquadCover(Squad squad)
        {
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier != null)
                {
                    Cover.Release(soldier);
                }
            }
        }

        public void SetSquadDestination(Squad squad, Vec2 destination)
        {
            squad.HasFront = false;
            squad.IsBounding = false;
            squad.NextBoundTime = 0f;
            Vec2 centroid = GetSquadCentroid(squad);
            Vec2 direction = (destination - centroid).Normalized;
            if (direction.SqrMagnitude < 0.01f)
            {
                direction = Vec2.Up;
            }

            Vec2 right = Vec2.Perpendicular(direction);
            Vec2[] offsets =
            {
                right * -2.4f + direction * 1.3f,
                direction * 1.3f,
                right * 2.4f + direction * 1.3f,
                right * -2.4f - direction * 1.3f,
                direction * -1.3f,
                right * 2.4f - direction * 1.3f
            };

            int slot = 0;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                Vec2 target = destination + offsets[slot % offsets.Length];
                if (Map.NavGrid != null)
                {
                    target = Map.NavGrid.NearestWalkable(target);
                }

                soldier.OrderPosition = target;
                soldier.HasOrderPosition = true;
                soldier.State = SoldierState.Move;
                RequestPath(soldier, target);
                slot++;
            }
        }

        /// <summary>
        /// Приказ на линию: солдаты встают вдоль фронта в две шеренги.
        /// Так игрок задаёт не точку, а именно фронт — протяжкой правой кнопкой.
        /// </summary>
        public void SetSquadFront(Squad squad, Vec2 center, Vec2 right, float halfWidth)
        {
            if (right.SqrMagnitude < 0.01f)
            {
                right = Vec2.Right;
            }

            right = right.Normalized;
            Vec2 forward = Vec2.Perpendicular(right);
            squad.HasFront = true;
            squad.FrontRight = right;
            squad.FrontHalfWidth = Math2.Clamp(halfWidth, 2f, 40f);
            squad.IsBounding = false;
            squad.NextBoundTime = 0f;

            int alive = 0;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier != null && soldier.IsAlive)
                {
                    alive++;
                }
            }

            int slot = 0;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                float t = alive <= 1 ? 0f : (slot / (float)(alive - 1)) * 2f - 1f;
                int rank = slot % 2;
                Vec2 target = center + right * (t * squad.FrontHalfWidth) - forward * (rank * 2.2f);
                if (Map.NavGrid != null)
                {
                    target = Map.NavGrid.NearestWalkable(target);
                }

                soldier.OrderPosition = target;
                soldier.HasOrderPosition = true;
                soldier.State = SoldierState.Move;
                soldier.FireTeam = slot % 2;
                RequestPath(soldier, target);
                slot++;
            }
        }

        public void StopSquad(Squad squad)
        {
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null)
                {
                    continue;
                }

                StopMoving(soldier);
                soldier.HasOrderPosition = false;
                soldier.OrderPosition = soldier.Position;
                if (soldier.IsAlive)
                {
                    soldier.State = soldier.CoverPointId >= 0 ? SoldierState.InCover : SoldierState.Idle;
                }
            }
        }

        public void RequestPath(Soldier soldier, Vec2 target)
        {
            if (soldier == null || !soldier.IsAlive)
            {
                return;
            }

            soldier.MoveTarget = target;
            soldier.HasMoveTarget = true;
            if (Vec2.Distance(soldier.Position, target) < 0.35f)
            {
                ClearPath(soldier);
                return;
            }

            if (_queuedPathSoldiers.Add(soldier.Id))
            {
                _pathQueue.Enqueue(new PathRequest(soldier.Id, target));
            }
        }

        public void StopMoving(Soldier soldier)
        {
            soldier.HasMoveTarget = false;
            ClearPath(soldier);
        }

        private void ClearPath(Soldier soldier)
        {
            soldier.Path.Clear();
            soldier.PathIndex = 0;
            soldier.HasPath = false;
        }

        private void UpdateMovement(float dt)
        {
            int processed = 0;
            while (_pathQueue.Count > 0 && processed < MaxPathsPerTick)
            {
                PathRequest request = _pathQueue.Dequeue();
                _queuedPathSoldiers.Remove(request.SoldierId);
                Soldier soldier = GetSoldier(request.SoldierId);
                if (soldier == null || !soldier.IsAlive || !soldier.HasMoveTarget)
                {
                    continue;
                }

                List<Vec2> path = Map.NavGrid.FindPath(soldier.Position, soldier.MoveTarget);
                soldier.Path.Clear();
                soldier.Path.AddRange(path);
                soldier.PathIndex = 0;
                soldier.HasPath = soldier.Path.Count > 0;
                processed++;
            }

            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (!soldier.IsAlive || !soldier.HasMoveTarget)
                {
                    continue;
                }

                if (soldier.HasPath && soldier.PathIndex >= soldier.Path.Count)
                {
                    ClearPath(soldier);
                }

                Vec2 target = soldier.HasPath && soldier.PathIndex < soldier.Path.Count
                    ? soldier.Path[soldier.PathIndex]
                    : soldier.MoveTarget;

                if (Vec2.Distance(soldier.Position, target) < 0.38f && soldier.HasPath)
                {
                    soldier.PathIndex++;
                    if (soldier.PathIndex >= soldier.Path.Count)
                    {
                        ClearPath(soldier);
                    }

                    continue;
                }

                if (Vec2.Distance(soldier.Position, soldier.MoveTarget) < 0.45f)
                {
                    StopMoving(soldier);
                    soldier.HasOrderPosition = false;
                    if (soldier.CoverPointId >= 0)
                    {
                        soldier.State = SoldierState.InCover;
                    }
                    else if (soldier.State == SoldierState.Move)
                    {
                        soldier.State = SoldierState.Idle;
                    }

                    continue;
                }

                Vec2 desired = target - soldier.Position;
                if (desired.SqrMagnitude < 0.0001f)
                {
                    continue;
                }

                desired = desired.Normalized;
                desired = ApplyLocalAvoidance(soldier, desired);
                float speed = soldier.Spec.MoveSpeed;
                if (soldier.IsProne)
                {
                    speed = soldier.Spec.ProneSpeed;
                }
                else if (soldier.Suppression >= 40f)
                {
                    speed *= 0.65f;
                }

                Vec2 next = soldier.Position + desired * speed * dt;
                next = FindWalkableStep(soldier, next, desired);
                if (Vec2.Distance(next, soldier.Position) < 0.0005f)
                {
                    soldier.StuckTimer += dt;
                }
                else
                {
                    soldier.Position = next;
                    if (desired.SqrMagnitude > 0.01f)
                    {
                        soldier.Facing = desired.Normalized;
                    }

                    if (Vec2.Distance(soldier.Position, soldier.LastProgressPosition) > 1.5f)
                    {
                        soldier.LastProgressPosition = soldier.Position;
                        soldier.StuckTimer = 0f;
                    }
                    else
                    {
                        soldier.StuckTimer += dt;
                    }
                }

                if (soldier.StuckTimer > 1.6f && soldier.HasMoveTarget)
                {
                    soldier.StuckTimer = 0f;
                    soldier.LastProgressPosition = soldier.Position;
                    RequestPath(soldier, soldier.MoveTarget);
                }
            }
        }

        private Vec2 ApplyLocalAvoidance(Soldier soldier, Vec2 desired)
        {
            Vec2 avoidance = Vec2.Zero;
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier other = Soldiers[i];
                if (other.Id == soldier.Id || other.Team != soldier.Team || !other.IsAlive)
                {
                    continue;
                }

                Vec2 delta = soldier.Position - other.Position;
                float distance = delta.Magnitude;
                if (distance > 0.01f && distance < 1.05f)
                {
                    avoidance += delta.Normalized * ((1.05f - distance) / 1.05f);
                }
            }

            if (avoidance.SqrMagnitude < 0.0001f)
            {
                return desired;
            }

            Vec2 result = (desired + avoidance * 0.85f).Normalized;
            return result.SqrMagnitude > 0.01f ? result : desired;
        }

        private Vec2 FindWalkableStep(Soldier soldier, Vec2 preferred, Vec2 direction)
        {
            if (Map.NavGrid == null || Map.NavGrid.IsWalkable(preferred))
            {
                return preferred;
            }

            float[] angles = { 30f, -30f, 60f, -60f, 90f, -90f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vec2 alternativeDirection = Vec2.Rotate(direction, angles[i] * MathF.PI / 180f);
                Vec2 alternative = soldier.Position + alternativeDirection * 0.6f;
                if (Map.NavGrid.IsWalkable(alternative))
                {
                    return alternative;
                }
            }

            return soldier.Position;
        }

        public bool IsAtPosition(Soldier soldier, Vec2 position, float tolerance = 0.65f)
        {
            return Vec2.Distance(soldier.Position, position) <= tolerance;
        }
    }
}
