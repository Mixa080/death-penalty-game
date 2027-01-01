using System;

namespace Rubezh.Sim
{
    public sealed partial class BattleSimulation
    {
        private void UpdateCombat(float dt)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (soldier.IsDead || soldier.IsWounded)
                {
                    continue;
                }

                soldier.FireCooldown = MathF.Max(0f, soldier.FireCooldown - dt);
                soldier.GrenadeCooldown = MathF.Max(0f, soldier.GrenadeCooldown - dt);

                if (soldier.ReloadTimer > 0f)
                {
                    soldier.ReloadTimer -= dt;
                    if (soldier.ReloadTimer <= 0f)
                    {
                        soldier.ReloadTimer = 0f;
                        soldier.Ammo = soldier.Weapon.Magazine;
                        if (soldier.State == SoldierState.Reload)
                        {
                            soldier.State = SoldierState.Idle;
                        }
                    }

                    continue;
                }

                if (soldier.Suppression >= 75f)
                {
                    soldier.BurstRemaining = 0;
                    continue;
                }

                Squad squad = GetSquad(soldier.SquadId);
                if (squad != null && squad.FireMode == FireMode.HoldFire)
                {
                    soldier.BurstRemaining = 0;
                    continue;
                }

                // «Только в ответ»: открывать огонь можно, лишь если по отряду стреляли.
                if (squad != null && squad.FireMode == FireMode.ReturnFire)
                {
                    float last = MathF.Max(soldier.LastUnderFireTime, squad.LastUnderFireTime);
                    if (Time - last > 6f)
                    {
                        soldier.BurstRemaining = 0;
                        continue;
                    }
                }

                Soldier target = GetSoldier(soldier.TargetSoldierId);
                if (target == null || !target.IsAlive || !IsVisibleTo(soldier, target))
                {
                    soldier.BurstRemaining = 0;
                    continue;
                }

                float distance = Vec2.Distance(soldier.Position, target.Position);
                if (distance > soldier.Weapon.Range)
                {
                    soldier.BurstRemaining = 0;
                    continue;
                }

                if (soldier.State != SoldierState.Fire &&
                    soldier.State != SoldierState.InCover &&
                    soldier.State != SoldierState.Peek)
                {
                    continue;
                }

                if (soldier.Ammo <= 0)
                {
                    StartReload(soldier);
                    continue;
                }

                Vec2 toTarget = (target.Position - soldier.Position).Normalized;
                if (toTarget.SqrMagnitude > 0.01f)
                {
                    soldier.Facing = toTarget;
                }

                if (soldier.BurstRemaining > 0)
                {
                    soldier.BurstTimer -= dt;
                    int guard = 0;
                    while (soldier.BurstRemaining > 0 && soldier.BurstTimer <= 0f && guard++ < 32)
                    {
                        FireShot(soldier, target);
                        soldier.BurstTimer += soldier.Weapon.BurstInterval;
                    }
                }
                else if (soldier.FireCooldown <= 0f)
                {
                    StartBurst(soldier, target);
                }
            }
        }

        private void StartBurst(Soldier soldier, Soldier target)
        {
            if (soldier.Ammo <= 0)
            {
                StartReload(soldier);
                return;
            }

            soldier.BurstRemaining = soldier.Weapon.RoundsPerBurst;
            soldier.BurstTimer = 0f;
            soldier.FireCooldown = soldier.Weapon.BurstCooldown;
            if (soldier.Weapon.SuppressionOnBurst > 0f)
            {
                AddSuppression(target, soldier.Weapon.SuppressionOnBurst);
            }
        }

        private void FireShot(Soldier soldier, Soldier target)
        {
            if (soldier.Ammo <= 0 || soldier.BurstRemaining <= 0)
            {
                soldier.BurstRemaining = 0;
                return;
            }

            soldier.Ammo--;
            soldier.BurstRemaining--;
            target.LastUnderFireTime = Time;
            Squad targetSquad = GetSquad(target.SquadId);
            if (targetSquad != null)
            {
                targetSquad.LastUnderFireTime = Time;
            }

            Emit(SimEventType.Shot, soldier.Position, soldier.Id, target.Id, 0f, soldier.Team);

            float chance = CalculateHitChance(soldier, target);
            if (Rng.NextDouble() < chance)
            {
                float damage = soldier.Weapon.Damage;
                target.Health -= damage;
                Emit(SimEventType.Hit, target.Position, soldier.Id, target.Id, damage, soldier.Team);
                if (target.Health <= 0f)
                {
                    Wound(target);
                }
            }
            else
            {
                AddSuppression(target, soldier.Weapon.SuppressionPerShot);
                for (int i = 0; i < Soldiers.Count; i++)
                {
                    Soldier nearby = Soldiers[i];
                    if (nearby.Team == soldier.Team || !nearby.IsAlive || nearby.Id == target.Id)
                    {
                        continue;
                    }

                    if (Vec2.Distance(nearby.Position, target.Position) <= 2.5f)
                    {
                        AddSuppression(nearby, soldier.Weapon.SuppressionPerShot * 0.5f);
                    }
                }
            }
        }

        public float CalculateHitChance(Soldier shooter, Soldier target)
        {
            float distance = Vec2.Distance(shooter.Position, target.Position);
            float rangeMultiplier = shooter.Weapon.DistanceMultiplier(distance);
            float stanceMultiplier = shooter.IsProne ? 1.12f : shooter.IsCrouched ? 1.18f : 1f;
            float coverProtection = Cover.GetProtection(target, shooter.Position);
            float suppressionMultiplier = 1f - Math2.Clamp01(shooter.Suppression / 100f) * 0.6f;
            float chance = Math2.Clamp01(
                shooter.Weapon.Accuracy *
                rangeMultiplier *
                stanceMultiplier *
                (1f - coverProtection) *
                suppressionMultiplier);
            if (shooter.Team == AiTeam)
            {
                chance = Math2.Clamp01(chance * AiAccuracyMultiplier);
            }

            return chance;
        }

        public void StartReload(Soldier soldier)
        {
            if (soldier == null || soldier.IsDead || soldier.IsWounded || soldier.ReloadTimer > 0f)
            {
                return;
            }

            if (soldier.Ammo >= soldier.Weapon.Magazine)
            {
                return;
            }

            soldier.ReloadTimer = soldier.Weapon.ReloadTime;
            soldier.BurstRemaining = 0;
            soldier.State = SoldierState.Reload;
        }

        public void AddSuppression(Soldier soldier, float amount)
        {
            if (soldier == null || !soldier.IsAlive || amount <= 0f)
            {
                return;
            }

            float before = soldier.Suppression;
            soldier.Suppression = Math2.Clamp(soldier.Suppression + amount, 0f, 100f);
            soldier.LastSuppressedTime = Time;
            if (before < 75f && soldier.Suppression >= 75f)
            {
                Emit(SimEventType.Suppressed, soldier.Position, soldier.Id, -1, soldier.Suppression, soldier.Team);
            }
        }

        private void UpdateSuppression(float dt)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (!soldier.IsAlive)
                {
                    continue;
                }

                if (Time - soldier.LastSuppressedTime > 0.6f && soldier.Suppression > 0f)
                {
                    soldier.Suppression = MathF.Max(0f, soldier.Suppression - 10f * dt);
                }
            }
        }

        public void Wound(Soldier soldier)
        {
            if (soldier == null || soldier.IsDead || soldier.IsWounded)
            {
                return;
            }

            soldier.IsWounded = true;
            soldier.Health = 0f;
            soldier.BleedoutTimer = 45f;
            soldier.State = SoldierState.Wounded;
            soldier.BurstRemaining = 0;
            soldier.HasMoveTarget = false;
            ClearPath(soldier);
            Cover.Release(soldier);
            soldier.RescuerId = -1;
            soldier.RescueProgress = 0f;
            soldier.TargetSoldierId = -1;
            ClearTargetsOn(soldier.Id);
            Emit(SimEventType.Wounded, soldier.Position, soldier.Id, -1, 0f, soldier.Team);
        }

        public void Kill(Soldier soldier)
        {
            if (soldier == null || soldier.IsDead)
            {
                return;
            }

            soldier.IsDead = true;
            soldier.IsWounded = false;
            soldier.Health = 0f;
            soldier.State = SoldierState.Dead;
            soldier.BurstRemaining = 0;
            soldier.HasMoveTarget = false;
            ClearPath(soldier);
            Cover.Release(soldier);
            soldier.TargetSoldierId = -1;
            ClearTargetsOn(soldier.Id);
            Emit(SimEventType.Died, soldier.Position, soldier.Id, -1, 0f, soldier.Team);

            for (int i = 0; i < Soldiers.Count; i++)
            {
                if (Soldiers[i].RescuerId == soldier.Id)
                {
                    Soldiers[i].RescuerId = -1;
                }
            }
        }

        private void ClearTargetsOn(int targetId)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                if (Soldiers[i].TargetSoldierId == targetId)
                {
                    Soldiers[i].TargetSoldierId = -1;
                }
            }
        }

        private void UpdateWounded(float dt)
        {
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier wounded = Soldiers[i];
                if (!wounded.IsWounded || wounded.IsDead)
                {
                    continue;
                }

                wounded.BleedoutTimer -= dt;
                if (wounded.BleedoutTimer <= 0f)
                {
                    Kill(wounded);
                    continue;
                }

                if (wounded.RescuerId < 0)
                {
                    continue;
                }

                Soldier rescuer = GetSoldier(wounded.RescuerId);
                if (rescuer == null || !rescuer.IsAlive || rescuer.Suppression >= 70f)
                {
                    wounded.RescuerId = -1;
                    wounded.RescueProgress = 0f;
                    continue;
                }

                if (Vec2.Distance(rescuer.Position, wounded.Position) > 1.8f)
                {
                    continue;
                }

                rescuer.State = SoldierState.Rescue;
                StopMoving(rescuer);
                wounded.RescueProgress += dt / 4f;
                if (wounded.RescueProgress >= 1f)
                {
                    wounded.IsWounded = false;
                    wounded.Health = 30f;
                    wounded.State = SoldierState.Idle;
                    wounded.RescuerId = -1;
                    wounded.RescueProgress = 0f;
                    rescuer.State = SoldierState.Idle;
                    Emit(SimEventType.Rescued, wounded.Position, rescuer.Id, wounded.Id, 30f, wounded.Team);
                }
            }
        }

        public bool TryThrowGrenade(Soldier thrower, Soldier target)
        {
            if (thrower == null || target == null || !thrower.IsAlive || !target.IsAlive)
            {
                return false;
            }

            if (thrower.Grenades <= 0 || thrower.GrenadeCooldown > 0f)
            {
                return false;
            }

            float distance = Vec2.Distance(thrower.Position, target.Position);
            if (distance < 7f || distance > 25f)
            {
                return false;
            }

            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier ally = Soldiers[i];
                if (ally.Team == thrower.Team && ally.IsAlive &&
                    Vec2.Distance(ally.Position, target.Position) <= WeaponSpec.Grenade.ExplosionRadius)
                {
                    return false;
                }
            }

            thrower.Grenades--;
            thrower.GrenadeCooldown = 20f;
            _grenades.Add(new GrenadeProjectile
            {
                ThrowerId = thrower.Id,
                Team = thrower.Team,
                Start = thrower.Position,
                Target = target.Position,
                Duration = 2.1f,
                Timer = 2.1f
            });
            Emit(SimEventType.Grenade, thrower.Position, thrower.Id, target.Id, 0f, thrower.Team);
            return true;
        }

        private void UpdateGrenades(float dt)
        {
            for (int i = _grenades.Count - 1; i >= 0; i--)
            {
                GrenadeProjectile grenade = _grenades[i];
                grenade.Timer -= dt;
                if (grenade.Timer > 0f)
                {
                    continue;
                }

                ExplodeGrenade(grenade);
                _grenades.RemoveAt(i);
            }
        }

        private void ExplodeGrenade(GrenadeProjectile grenade)
        {
            Emit(SimEventType.Explosion, grenade.Target, grenade.ThrowerId, -1, WeaponSpec.Grenade.ExplosionRadius, grenade.Team);
            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (soldier.IsDead)
                {
                    continue;
                }

                float distance = Vec2.Distance(soldier.Position, grenade.Target);
                if (distance > WeaponSpec.Grenade.ExplosionRadius)
                {
                    continue;
                }

                float falloff = 1f - distance / WeaponSpec.Grenade.ExplosionRadius;
                float damage = WeaponSpec.Grenade.Damage * Math2.Clamp(falloff, 0.25f, 1f);
                soldier.Health -= damage;
                AddSuppression(soldier, 50f * falloff);
                Emit(SimEventType.Hit, soldier.Position, grenade.ThrowerId, soldier.Id, damage, grenade.Team);
                if (soldier.Health <= 0f)
                {
                    Wound(soldier);
                }
            }
        }
    }
}
