using System;
using System.Collections.Generic;
using Rubezh.Sim;

namespace Rubezh.Tests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            Console.WriteLine("Rubezh simulation tests");
            Console.WriteLine("========================");

            Run("Map and cover generation", TestMapAndCover);
            Run("Cover protection direction", TestCoverProtection);
            Run("Squad movement", TestSquadMovement);
            Run("Suppression decay", TestSuppression);
            Run("Front line order", TestFrontLine);
            Run("Bounding overwatch", TestBounding);
            Run("Return fire discipline", TestReturnFire);
            Run("Focus fire", TestFocusFire);
            Run("Kharkiv front assault", TestKharkivFrontAssault);
            Run("Combat damage", TestCombat);
            Run("Attack order", TestAttackOrder);
            Run("Capture point", TestCapture);
            Run("Wounded rescue", TestRescue);
            Run("Retreat under contact", TestRetreat);
            Run("Contact visibility reset", TestContactVisibility);
            Run("Duel convergence", TestDuelConvergence);
            Run("Full 4v4 battle", TestFullBattle);

            Console.WriteLine("========================");
            if (_failures == 0)
            {
                Console.WriteLine("OK: all checks passed.");
                return 0;
            }

            Console.WriteLine($"FAIL: {_failures} checks failed.");
            return 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine($"  OK  {name}");
            }
            catch (Exception exception)
            {
                _failures++;
                Console.WriteLine($"  FAIL {name}: {exception.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Tick(BattleSimulation simulation, float seconds)
        {
            int ticks = (int)MathF.Ceiling(seconds / BattleSimulation.FixedDeltaTime);
            for (int i = 0; i < ticks; i++)
            {
                simulation.Tick(BattleSimulation.FixedDeltaTime);
            }
        }

        private static void TestMapAndCover()
        {
            MapData map = MapData.CreateKharkiv();
            Assert(map.CoverPoints.Count > 100, $"too few cover points: {map.CoverPoints.Count}");
            Assert(map.NavGrid != null, "NavGrid was not built");
            List<Vec2> path = map.NavGrid.FindPath(map.BlueSpawn, map.CapturePoint);
            Assert(path.Count > 0, "no path from blue spawn to capture point");
            int unwalkableCover = 0;
            for (int i = 0; i < map.CoverPoints.Count; i++)
            {
                if (!map.NavGrid.IsWalkable(map.CoverPoints[i].Position))
                {
                    unwalkableCover++;
                }
            }

            Console.WriteLine($"      cover points: {map.CoverPoints.Count}, unwalkable: {unwalkableCover}");
            Assert(unwalkableCover <= map.CoverPoints.Count / 20, "too many cover points inside blocked nav cells");

            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, map.CapturePoint + new Vec2(10f, 0f), "Test");
            var squadIds = new System.Collections.Generic.HashSet<int>();
            for (int si = 0; si < simulation.Soldiers.Count; si++)
            {
                squadIds.Add(simulation.Soldiers[si].SquadId);
            }
            Console.WriteLine($"      squad ids: {string.Join(",", squadIds)}");
            Soldier soldier = simulation.GetSoldier(squad.SoldierIds[0]);
            int coverId = simulation.Cover.FindBestCover(simulation, soldier, map.CapturePoint, 30f);
            Assert(coverId >= 0, "no cover found near the central point");
            Assert(map.GetCoverPoint(coverId) != null, "cover id does not map to a point");
        }

        private static void TestCoverProtection()
        {
            var map = new MapData(200f, 200f);
            map.CapturePoint = new Vec2(150f, 100f);
            map.AddObstacle("Wall", new Vec2(100f, 100f), new Vec2(1f, 10f), 2f, true, true, CoverHeight.High);
            map.Build();
            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, new Vec2(90f, 100f), "Test");
            Soldier soldier = simulation.GetSoldier(squad.SoldierIds[0]);

            CoverPoint best = null;
            for (int i = 0; i < map.CoverPoints.Count; i++)
            {
                CoverPoint point = map.CoverPoints[i];
                if (point.Normal.X < -0.9f && MathF.Abs(point.Position.Y - 100f) < 1f)
                {
                    best = point;
                    break;
                }
            }

            Assert(best != null, "no cover point on the west side of the wall");
            soldier.Position = best.Position;
            soldier.CoverPointId = best.Id;
            simulation.Cover.Reserve(best, soldier.Id, simulation.Time);
            Assert(best.OwnerSoldierId == soldier.Id, "cover was not reserved");
            simulation.Cover.Release(soldier);
            Assert(best.OwnerSoldierId == -1, "cover was not released");

            soldier.Position = best.Position;
            soldier.CoverPointId = best.Id;
            float protection = simulation.Cover.GetProtection(soldier, new Vec2(110f, 100f));
            float flankProtection = simulation.Cover.GetProtection(soldier, new Vec2(100f, 110f));
            Assert(protection > 0.6f, $"cover protection too low: {protection:0.00}");
            Assert(protection > flankProtection + 0.4f,
                $"flank should bypass cover: front {protection:0.00}, flank {flankProtection:0.00}");
        }

        private static void TestSquadMovement()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, new Vec2(40f, 100f), "Test");
            Vec2 start = simulation.GetSquadCentroid(squad);
            simulation.EnqueueCommand(SquadCommand.Move(squad.Id, new Vec2(100f, 100f)));
            Tick(simulation, 30f);
            Vec2 end = simulation.GetSquadCentroid(squad);
            float travelled = Vec2.Distance(start, end);
            Assert(travelled > 45f, $"squad travelled only {travelled:0.0} m");
            Assert(simulation.GetSquadSoldiers(squad, true).Count == 6, "squad lost soldiers without combat");
        }

        private static void TestSuppression()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, new Vec2(80f, 100f), "Test");
            Soldier soldier = simulation.GetSoldier(squad.SoldierIds[0]);
            simulation.AddSuppression(soldier, 100f);
            Assert(soldier.Suppression >= 99f, "suppression was not applied");
            Tick(simulation, 2f);
            Assert(soldier.Suppression < 90f, "suppression did not decay");
        }

        private static void TestFrontLine()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, new Vec2(100f, 40f), "Test");
            simulation.EnqueueCommand(SquadCommand.Front(squad.Id, new Vec2(100f, 70f), new Vec2(1f, 0f), 12f, false));
            Tick(simulation, 0.5f);

            float minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < squad.SoldierIds.Count; i++)
            {
                Soldier soldier = simulation.GetSoldier(squad.SoldierIds[i]);
                Assert(soldier.HasOrderPosition, "front order did not reach a soldier");
                minX = MathF.Min(minX, soldier.OrderPosition.X);
                maxX = MathF.Max(maxX, soldier.OrderPosition.X);
            }

            Assert(maxX - minX > 10f, $"front is too narrow: {maxX - minX:0.0} m");
            Tick(simulation, 25f);
            Vec2 center = simulation.GetSquadCentroid(squad);
            Assert(Vec2.Distance(center, new Vec2(100f, 70f)) < 8f,
                $"squad did not reach the front: {Vec2.Distance(center, new Vec2(100f, 70f)):0.0} m");
        }

        private static void TestBounding()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 4242);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(60f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(120f, 100f), "Red");
            simulation.EnqueueCommand(SquadCommand.AttackMove(blue.Id, new Vec2(112f, 100f)));

            bool sawBounding = false;
            for (int i = 0; i < 60; i++)
            {
                Tick(simulation, 0.5f);
                if (blue.IsBounding)
                {
                    sawBounding = true;
                    break;
                }
            }

            Assert(sawBounding, "bounding overwatch never started under contact");
            bool someoneMoving = false;
            for (int i = 0; i < blue.SoldierIds.Count; i++)
            {
                Soldier soldier = simulation.GetSoldier(blue.SoldierIds[i]);
                if (soldier.BoundingMove) someoneMoving = true;
            }

            Assert(someoneMoving, "no soldier was assigned to the moving fire team");
        }

        private static void TestReturnFire()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 5150);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(95f, 100f), "Blue");
            Squad red = simulation.CreateSquad(Team.Red, new Vec2(105f, 100f), "Red");
            blue.FireMode = FireMode.ReturnFire;
            red.FireMode = FireMode.HoldFire;
            Tick(simulation, 5f);

            int spent = 0;
            for (int i = 0; i < blue.SoldierIds.Count; i++)
            {
                Soldier soldier = simulation.GetSoldier(blue.SoldierIds[i]);
                spent += soldier.Weapon.Magazine - soldier.Ammo;
            }

            Assert(spent == 0, $"return-fire squad opened fire without being shot at: {spent} rounds");

            red.FireMode = FireMode.Free;
            Tick(simulation, 7f);
            int after = 0;
            for (int i = 0; i < blue.SoldierIds.Count; i++)
            {
                Soldier soldier = simulation.GetSoldier(blue.SoldierIds[i]);
                after += soldier.Weapon.Magazine - soldier.Ammo;
            }

            Assert(after > 0, "return-fire squad did not answer enemy fire");
        }

        private static void TestFocusFire()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 909);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(95f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(108f, 100f), "Red");
            Tick(simulation, 4f);

            Assert(blue.FocusTargetId >= 0, "squad did not designate a focus target");
            int focused = 0;
            for (int i = 0; i < blue.SoldierIds.Count; i++)
            {
                Soldier soldier = simulation.GetSoldier(blue.SoldierIds[i]);
                if (soldier.TargetSoldierId == blue.FocusTargetId) focused++;
            }

            Assert(focused >= 2, $"only {focused} soldiers fired at the squad target");
        }

        private static void TestKharkivFrontAssault()
        {
            MapData map = MapData.CreateKharkiv();
            var simulation = new BattleSimulation(map, 2026);
            Squad a = simulation.CreateSquad(Team.Blue, KharkivScene.BlueSpawn, "Альфа", true);
            Squad b = simulation.CreateSquad(Team.Blue, KharkivScene.BlueSpawn + new Vec2(-14f, -6f), "Браво", true);
            Vec2 line = KharkivScene.CapturePoint + new Vec2(0f, -30f);
            simulation.EnqueueCommand(SquadCommand.Front(a.Id, line + new Vec2(0f, 12f), new Vec2(1f, 0f), 10f, true));
            simulation.EnqueueCommand(SquadCommand.Front(b.Id, line + new Vec2(0f, -12f), new Vec2(1f, 0f), 10f, true));
            Tick(simulation, 40f);

            Assert(float.IsFinite(simulation.GetSquadCentroid(a).X), "front assault produced NaN");
            float moved = Vec2.Distance(simulation.GetSquadCentroid(a), KharkivScene.BlueSpawn);
            Assert(moved > 25f, $"front squad barely moved: {moved:0.0} m");
            Assert(simulation.GetSquadSoldiers(a, true).Count > 0, "front squad wiped out without contact");
        }

        private static void TestCombat()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 777);
            simulation.CreateSquad(Team.Blue, new Vec2(95f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(105f, 100f), "Red");
            Tick(simulation, 20f);

            bool damaged = false;
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                Soldier soldier = simulation.Soldiers[i];
                if (soldier.Health < soldier.MaxHealth || soldier.IsWounded || soldier.IsDead)
                {
                    damaged = true;
                    break;
                }
            }

            Assert(damaged, "nobody took damage in 20 seconds");
        }

        private static void TestAttackOrder()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 99);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(80f, 100f), "Blue");
            Squad red = simulation.CreateSquad(Team.Red, new Vec2(110f, 100f), "Red");
            Soldier target = simulation.GetSoldier(red.SoldierIds[0]);
            simulation.EnqueueCommand(SquadCommand.Attack(blue.Id, target.Id, target.Position));
            Tick(simulation, 25f);

            bool damaged = false;
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                Soldier soldier = simulation.Soldiers[i];
                if (soldier.Team == Team.Red && (soldier.Health < soldier.MaxHealth || soldier.IsWounded || soldier.IsDead))
                {
                    damaged = true;
                    break;
                }
            }

            Assert(damaged, "attack order produced no damage on the red squad");
        }

        private static void TestCapture()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map);
            simulation.CreateSquad(Team.Blue, map.CapturePoint, "Test");
            Tick(simulation, 20f);
            Assert(simulation.Capture.Control > 50f, $"capture is not progressing: {simulation.Capture.Control:0.0}");
            Assert(simulation.Capture.Owner == Team.Blue, $"unexpected owner: {simulation.Capture.Owner}");
        }

        private static void TestRescue()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map);
            Squad squad = simulation.CreateSquad(Team.Blue, new Vec2(80f, 100f), "Test");
            Soldier wounded = simulation.GetSoldier(squad.SoldierIds[0]);
            Soldier rescuer = simulation.GetSoldier(squad.SoldierIds[1]);
            rescuer.Position = wounded.Position + new Vec2(0.8f, 0f);
            simulation.Wound(wounded);
            Tick(simulation, 10f);
            Assert(!wounded.IsWounded, "wounded soldier was not rescued in 10 seconds");
            Assert(wounded.Health > 0f, "rescued soldier has no health");
        }

        private static void TestRetreat()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 555);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(120f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(132f, 100f), "Red");
            Vec2 start = simulation.GetSquadCentroid(blue);
            simulation.EnqueueCommand(SquadCommand.Retreat(blue.Id, map.BlueSpawn));
            Tick(simulation, 12f);
            Vec2 end = simulation.GetSquadCentroid(blue);
            float moved = Vec2.Distance(start, end);
            Console.WriteLine($"      retreat moved {moved:0.0} m in 12s");
            Assert(moved > 20f, $"retreat did not move the squad: {moved:0.0} m");
        }

        private static void TestContactVisibility()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 123);
            Squad blue = simulation.CreateSquad(Team.Blue, new Vec2(95f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(115f, 100f), "Red");
            Tick(simulation, 1f);
            Contact contact = null;
            foreach (Contact value in blue.Contacts.Values)
            {
                contact = value;
                break;
            }

            Assert(contact != null, "no contact was established");
            Assert(contact.Visible, "contact should be visible while the enemy is in sight");

            Soldier red = simulation.GetSoldier(contact.SoldierId);
            red.Position = new Vec2(190f, 190f);
            Tick(simulation, 1f);
            Assert(!contact.Visible, "contact stayed visible after the enemy left line of sight");
        }

        private static void TestDuelConvergence()
        {
            MapData map = MapData.CreateEmpty();
            var simulation = new BattleSimulation(map, 777);
            simulation.CreateSquad(Team.Blue, new Vec2(95f, 100f), "Blue");
            simulation.CreateSquad(Team.Red, new Vec2(105f, 100f), "Red");

            float lastShot = -1f;
            int ticks = (int)MathF.Ceiling(90f / BattleSimulation.FixedDeltaTime);
            for (int i = 0; i < ticks; i++)
            {
                simulation.Tick(BattleSimulation.FixedDeltaTime);
                for (int e = 0; e < simulation.Events.Count; e++)
                {
                    if (simulation.Events[e].Type == SimEventType.Shot)
                    {
                        lastShot = simulation.Time;
                    }
                }
            }

            int blueActive = 0;
            int redActive = 0;
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                Soldier soldier = simulation.Soldiers[i];
                if (!soldier.IsAlive)
                {
                    continue;
                }

                if (soldier.Team == Team.Blue) blueActive++;
                else redActive++;
            }

            Console.WriteLine($"      90s duel: blue active {blueActive}, red active {redActive}, last shot {lastShot:0.0}s");
            Assert(blueActive + redActive > 0, "duel has no active soldiers");
            Assert(blueActive == 0 || redActive == 0 || lastShot > 85f,
                $"combat froze while both sides are active; last shot {lastShot:0.0}s");
        }

        private static void TestFullBattle()
        {
            BattleSimulation simulation = PrototypeBattle.Create(4242);
            Tick(simulation, 120f);

            int blueAlive = 0;
            int redAlive = 0;
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                Soldier soldier = simulation.Soldiers[i];
                if (soldier.IsAlive)
                {
                    if (soldier.Team == Team.Blue)
                    {
                        blueAlive++;
                    }
                    else
                    {
                        redAlive++;
                    }
                }
            }

            var ids = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                ids.Add(simulation.Soldiers[i].SquadId);
            }
            Console.WriteLine($"      squads in battle: {string.Join(",", ids)}");
            Console.WriteLine($"      after 120s: blue {blueAlive}/24, red {redAlive}/24, " +
                              $"control {simulation.Capture.Control:0}, owner {simulation.Capture.Owner}");
            Assert(blueAlive + redAlive > 0, "both sides were completely wiped out");
            Assert(simulation.Time >= 119.9f, "simulation clock did not advance");
        }
    }
}
