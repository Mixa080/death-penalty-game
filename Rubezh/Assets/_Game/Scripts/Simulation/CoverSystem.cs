using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    /// <summary>
    /// Оценка и резервирование укрытий. Алгоритм повторяет диздок:
    /// дешёвый отбор кандидатов по сетке, затем проверка линии огня.
    /// </summary>
    public sealed class CoverSystem
    {
        public const float CoverArriveTolerance = 0.85f;
        private readonly MapData _map;
        private readonly List<int> _candidates = new List<int>(32);

        public CoverSystem(MapData map)
        {
            _map = map;
        }

        public int FindBestCover(BattleSimulation sim, Soldier soldier, Vec2 threat, float maxDistance = 22f)
        {
            if (_map.CoverGrid == null)
            {
                return -1;
            }

            _map.CoverGrid.Query(soldier.Position, maxDistance, _candidates);
            int bestId = -1;
            float bestScore = float.MinValue;
            float currentScore = float.MinValue;

            if (soldier.CoverPointId >= 0)
            {
                CoverPoint current = _map.GetCoverPoint(soldier.CoverPointId);
                if (current != null)
                {
                    currentScore = Score(current, soldier, threat, sim.Time);
                }
            }

            for (int i = 0; i < _candidates.Count; i++)
            {
                CoverPoint point = _map.GetCoverPoint(_candidates[i]);
                if (point == null || !point.IsAvailable(soldier.Id, sim.Time))
                {
                    continue;
                }

                if (Vec2.Distance(point.Position, soldier.Position) > maxDistance)
                {
                    continue;
                }

                float score = Score(point, soldier, threat, sim.Time);
                if (score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                bestId = point.Id;
            }

            if (bestId < 0)
            {
                return -1;
            }

            // Порог 15 очков не даёт солдату метаться между почти равными укрытиями.
            if (soldier.CoverPointId >= 0 && currentScore > float.MinValue && bestScore < currentScore + 15f)
            {
                return soldier.CoverPointId;
            }

            return bestId;
        }

        public float Score(CoverPoint point, Soldier soldier, Vec2 threat, float time)
        {
            if (point.IsOwnedByOther(soldier.Id) && time < point.ReservedUntil)
            {
                return float.MinValue;
            }

            Vec2 toThreat = (threat - point.Position).Normalized;
            float protection = Math2.Clamp01(Vec2.Dot(-point.Normal, toThreat));
            float distance = Vec2.Distance(soldier.Position, point.Position);
            Vec2 orderPoint = soldier.HasOrderPosition ? soldier.OrderPosition :
                soldier.HasMoveTarget ? soldier.MoveTarget : soldier.Position;
            float orderDistance = Vec2.Distance(point.Position, orderPoint);
            float canShoot = HasLineOfFire(point, threat) ? 1f : 0f;
            float heightBonus = point.Height == CoverHeight.High ? 6f : 0f;

            return protection * 50f + canShoot * 25f + heightBonus
                   - distance * 2f - orderDistance * 1.5f;
        }

        public bool HasLineOfFire(CoverPoint point, Vec2 threat)
        {
            Vec2 origin = point.Position + point.Normal * 0.45f;
            float eyeHeight = point.Height == CoverHeight.High ? 1.82f : 1.2f;
            return !_map.BlocksSight(origin, threat, eyeHeight, point.ObstacleId);
        }

        public void Reserve(CoverPoint point, int soldierId, float time)
        {
            if (point.OwnerSoldierId >= 0 && point.OwnerSoldierId != soldierId && time < point.ReservedUntil)
            {
                return;
            }

            point.OwnerSoldierId = soldierId;
            point.ReservedUntil = time + 12f;
        }

        public void Release(Soldier soldier)
        {
            // Ищем по владельцу: CoverPointId мог быть уже перезаписан новой точкой.
            for (int i = 0; i < _map.CoverPoints.Count; i++)
            {
                CoverPoint point = _map.CoverPoints[i];
                if (point.OwnerSoldierId == soldier.Id)
                {
                    point.OwnerSoldierId = -1;
                    point.ReservedUntil = -1f;
                }
            }

            soldier.CoverPointId = -1;
        }

        public float GetProtection(Soldier target, Vec2 threat)
        {
            if (target.CoverPointId < 0)
            {
                return 0f;
            }

            CoverPoint point = _map.GetCoverPoint(target.CoverPointId);
            if (point == null)
            {
                return 0f;
            }

            if (Vec2.Distance(target.Position, point.Position) > CoverArriveTolerance)
            {
                return 0f;
            }

            Vec2 toThreat = (threat - point.Position).Normalized;
            float alignment = Math2.Clamp01(Vec2.Dot(-point.Normal, toThreat));
            float height = point.Height == CoverHeight.High ? 0.9f : 0.55f;
            return alignment * height;
        }
    }
}
