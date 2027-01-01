namespace Rubezh.Sim
{
    public static class PrototypeBattle
    {
        public static BattleSimulation Create(int seed = 12345, Team playerTeam = Team.Blue,
            AiDifficulty difficulty = AiDifficulty.Veteran, bool battleEnd = false)
        {
            MapData map = MapData.CreateKharkiv();
            var simulation = new BattleSimulation(map, seed);
            simulation.PlayerTeam = playerTeam;
            simulation.Difficulty = difficulty;
            simulation.BattleEndEnabled = battleEnd;

            // Синие (Украина) наступают от Харьковского университета, красные (Россия) — от Держпрома.
            SpawnSide(simulation, Team.Blue, map.BlueSpawn, new[] { "Альфа", "Браво", "Чарли", "Дельта" }, playerTeam);
            SpawnSide(simulation, Team.Red, map.RedSpawn, new[] { "Волк-1", "Волк-2", "Волк-3", "Волк-4" }, playerTeam);

            return simulation;
        }

        private static void SpawnSide(BattleSimulation simulation, Team team, Vec2 center, string[] names, Team playerTeam)
        {
            Vec2 forward = (simulation.Map.CapturePoint - center).Normalized;
            if (forward.SqrMagnitude < 0.01f)
            {
                forward = Vec2.Up;
            }

            Vec2 right = Vec2.Perpendicular(forward);
            for (int i = 0; i < names.Length; i++)
            {
                float lateral = (i - (names.Length - 1) * 0.5f) * 9f;
                float depth = (i % 2 == 0 ? -5f : 5f);
                Vec2 position = center + right * lateral + forward * depth;
                simulation.CreateSquad(team, position, names[i], team == playerTeam);
            }
        }
    }
}
