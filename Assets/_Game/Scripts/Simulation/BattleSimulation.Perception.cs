using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    public sealed partial class BattleSimulation
    {
        private const float BaseDetectionRange = 78f;
        private const float FieldOfViewDot = 0.45f; // примерно 126 градусов суммарно

        public bool IsVisibleTo(Soldier observer, Soldier target)
        {
            if (observer == null || target == null || observer.IsDead || target.IsDead)
            {
                return false;
            }

            float distance = Vec2.Distance(observer.Position, target.Position);
            float detectionRange = BaseDetectionRange - observer.Suppression * 0.12f;
            if (target.IsProne)
            {
                detectionRange *= 0.85f;
            }

            if (distance > detectionRange)
            {
                return false;
            }

            Vec2 toTarget = (target.Position - observer.Position).Normalized;
            Vec2 facing = observer.Facing.SqrMagnitude < 0.01f ? Vec2.Up : observer.Facing.Normalized;
            if (distance > 3f && Vec2.Dot(facing, toTarget) < FieldOfViewDot)
            {
                return false;
            }

            float eyeHeight = MathF.Max(0.65f, MathF.Min(observer.EyeHeight, target.EyeHeight));
            return !Map.BlocksSight(observer.Position, target.Position, eyeHeight);
        }

        public bool HasLineOfSight(Vec2 from, Vec2 to, float eyeHeight = 1.45f)
        {
            return !Map.BlocksSight(from, to, eyeHeight);
        }

        private void UpdatePerception()
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier observer = Soldiers[i];
                if (!observer.IsAlive || Time < observer.NextPerceptionTime)
                {
                    continue;
                }

                observer.NextPerceptionTime = Time + 0.2f + (observer.Id % 4) * 0.01f;
                Squad squad = GetSquad(observer.SquadId);
                if (squad == null)
                {
                    continue;
                }

                for (int j = 0; j < Soldiers.Count; j++)
                {
                    Soldier target = Soldiers[j];
                    if (target.Team == observer.Team || !target.IsAlive)
                    {
                        continue;
                    }

                    if (!IsVisibleTo(observer, target))
                    {
                        continue;
                    }

                    if (squad.Contacts.TryGetValue(target.Id, out Contact contact))
                    {
                        contact.LastKnownPosition = target.Position;
                        contact.LastSeenTime = Time;
                        contact.Visible = true;
                    }
                    else
                    {
                        squad.Contacts[target.Id] = new Contact(target.Id, target.Position, Time, true);
                    }
                }
            }
        }

        private Contact GetBestContact(Squad squad)
        {
            if (squad == null || squad.Contacts.Count == 0)
            {
                return null;
            }

            Vec2 centroid = GetSquadCentroid(squad);
            Contact best = null;
            float bestScore = float.MinValue;
            foreach (KeyValuePair<int, Contact> pair in squad.Contacts)
            {
                Contact contact = pair.Value;
                if (Time - contact.LastSeenTime > 12f)
                {
                    continue;
                }

                Soldier target = GetSoldier(contact.SoldierId);
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                float distance = Vec2.Distance(centroid, contact.LastKnownPosition);
                contact.Visible = Time - contact.LastSeenTime <= 0.35f;
                float score = (contact.Visible ? 100f : 0f) - distance;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = contact;
                }
            }

            return best;
        }

        private void UpdateSquads()
        {
            for (int i = 0; i < Squads.Count; i++)
            {
                Squad squad = Squads[i];
                if (Time < squad.NextThinkTime)
                {
                    continue;
                }

                squad.NextThinkTime = Time + 0.45f;
                var stale = new List<int>();
                foreach (KeyValuePair<int, Contact> pair in squad.Contacts)
                {
                    if (Time - pair.Value.LastSeenTime > 14f)
                    {
                        stale.Add(pair.Key);
                    }
                }

                for (int s = 0; s < stale.Count; s++)
                {
                    squad.Contacts.Remove(stale[s]);
                }

                if (squad.OrderType == SquadOrderType.AttackTarget)
                {
                    continue;
                }

                Contact contact = GetBestContact(squad);
                if (contact != null)
                {
                    Soldier target = GetSoldier(contact.SoldierId);
                    if (target != null && target.IsAlive)
                    {
                        squad.OrderTargetSoldierId = target.Id;
                    }
                }

                UpdateSquadFocus(squad, contact);
                UpdateBounding(squad, contact);
            }
        }

        /// <summary>Общая цель отряда: видимая и недавно замеченная.</summary>
        private void UpdateSquadFocus(Squad squad, Contact best)
        {
            if (best == null || Time - best.LastSeenTime > 0.6f)
            {
                squad.FocusTargetId = -1;
                return;
            }

            Soldier target = GetSoldier(best.SoldierId);
            squad.FocusTargetId = target != null && target.IsAlive ? target.Id : -1;
        }

        /// <summary>
        /// Перекаты: одна огневая группа идёт вперёд, вторая лежит и прикрывает.
        /// Включается только на «атаку с ходу» и только когда впереди есть контакт.
        /// </summary>
        private void UpdateBounding(Squad squad, Contact contact)
        {
            if (squad.OrderType != SquadOrderType.AttackMove || squad.HasFront)
            {
                StopBounding(squad);
                return;
            }

            bool hasContact = contact != null && Time - contact.LastSeenTime < 3.5f;
            Vec2 centroid = GetSquadCentroid(squad);
            float remaining = Vec2.Distance(centroid, squad.OrderPosition);
            if (!hasContact || remaining < 34f)
            {
                StopBounding(squad);
                return;
            }

            if (!squad.IsBounding)
            {
                squad.IsBounding = true;
                squad.BoundTeam = 0;
                squad.NextBoundTime = Time + 1.2f;
                AssignBound(squad);
                return;
            }

            if (Time >= squad.NextBoundTime)
            {
                squad.BoundTeam = 1 - squad.BoundTeam;
                squad.NextBoundTime = Time + 3.4f;
                AssignBound(squad);
            }
        }

        private void AssignBound(Squad squad)
        {
            Vec2 centroid = GetSquadCentroid(squad);
            Vec2 direction = (squad.OrderPosition - centroid).Normalized;
            if (direction.SqrMagnitude < 0.01f)
            {
                direction = Vec2.Up;
            }

            Vec2 right = Vec2.Perpendicular(direction);
            int moving = 0;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                bool isMoving = soldier.FireTeam == squad.BoundTeam;
                soldier.BoundingMove = isMoving;
                if (isMoving)
                {
                    float side = (moving % 3 - 1) * 2.2f;
                    Vec2 target = soldier.Position + direction * 11f + right * side;
                    if (Map.NavGrid != null)
                    {
                        target = Map.NavGrid.NearestWalkable(target);
                    }

                    Cover.Release(soldier);
                    soldier.OrderPosition = target;
                    soldier.HasOrderPosition = true;
                    soldier.State = SoldierState.Move;
                    RequestPath(soldier, target);
                    moving++;
                }
                else
                {
                    soldier.OrderPosition = soldier.Position;
                    soldier.HasOrderPosition = true;
                    StopMoving(soldier);
                    if (soldier.CoverPointId >= 0)
                    {
                        soldier.State = SoldierState.InCover;
                    }
                    else
                    {
                        soldier.State = SoldierState.Fire;
                    }
                }
            }
        }

        private void StopBounding(Squad squad)
        {
            if (!squad.IsBounding)
            {
                return;
            }

            squad.IsBounding = false;
            squad.NextBoundTime = 0f;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = GetSoldier(squad.SoldierIds[i]);
                if (soldier != null)
                {
                    soldier.BoundingMove = false;
                }
            }
        }
    }
}
