using System;

namespace Rubezh.Sim
{
    public sealed partial class BattleSimulation
    {
        private void UpdateCapture(float dt)
        {
            int blue = 0;
            int red = 0;
            float radiusSquared = Capture.Radius * Capture.Radius;

            for (int i = 0; i < Soldiers.Count; i++)
            {
                Soldier soldier = Soldiers[i];
                if (!soldier.IsAlive)
                {
                    continue;
                }

                if (Vec2.SqrDistance(soldier.Position, Capture.Position) > radiusSquared)
                {
                    continue;
                }

                if (soldier.Team == Team.Blue)
                {
                    blue++;
                }
                else if (soldier.Team == Team.Red)
                {
                    red++;
                }
            }

            Capture.BluePresence = blue;
            Capture.RedPresence = red;

            if (blue > red)
            {
                Capture.Control += (blue - red) * 1.35f * dt;
            }
            else if (red > blue)
            {
                Capture.Control -= (red - blue) * 1.35f * dt;
            }
            else
            {
                Capture.Control = MoveTowards(Capture.Control, 0f, 2f * dt);
            }

            Capture.Control = Math2.Clamp(Capture.Control, -100f, 100f);
            Team previousOwner = Capture.Owner;
            if (Capture.Control >= 100f)
            {
                Capture.Owner = Team.Blue;
            }
            else if (Capture.Control <= -100f)
            {
                Capture.Owner = Team.Red;
            }
            else if (MathF.Abs(Capture.Control) < 0.01f)
            {
                Capture.Owner = Team.None;
            }

            if (Capture.Owner != previousOwner)
            {
                Capture.LastCaptureTime = Time;
                OwnerSince = Time;
                Emit(SimEventType.Capture, Capture.Position, -1, -1, Capture.Control, Capture.Owner);
            }
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + MathF.Sign(target - current) * maxDelta;
        }
    }
}
