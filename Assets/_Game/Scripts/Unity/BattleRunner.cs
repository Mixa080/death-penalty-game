using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>Точка входа прототипа: тикает симуляцию и связывает её с представлением.
    /// Бой стартует из главного меню (GameMenu) или автоматически при аргументе -shots.</summary>
    public sealed class BattleRunner : MonoBehaviour
    {
        public int Seed = 12345;
        [Range(0.25f, 4f)] public float SimulationSpeed = 1f;

        public BattleSimulation Simulation { get; private set; }
        public BattleView View { get; private set; }
        public RtsCameraController CameraController { get; private set; }
        public SelectionController Selection { get; private set; }
        public PrototypeHUD Hud { get; private set; }
        public GameMenu Menu { get; private set; }

        public bool Paused { get; set; }

        private float _accumulator;

        private void Awake()
        {
            Menu = GetComponent<GameMenu>();
            if (Menu == null)
            {
                Menu = gameObject.AddComponent<GameMenu>();
            }

            Menu.Runner = this;

            // Кадры для скриншотов: -uishots сам ведёт меню и стартует бой,
            // -shots стартует бой сразу, без меню.
            if (HasArg("-uishots") || HasArg("-menushot"))
            {
                return;
            }

            if (HasArg("-shots"))
            {
                StartBattle(Team.Blue, AiDifficulty.Veteran, Seed);
            }
            else if (BattleSession.PendingAutoStart)
            {
                BattleSession.PendingAutoStart = false;
                StartBattle(BattleSession.PlayerTeam, BattleSession.Difficulty, BattleSession.Seed);
            }
        }

        public static bool HasArg(string arg)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == arg)
                {
                    return true;
                }
            }

            return false;
        }

        public void StartBattle(Team playerTeam, AiDifficulty difficulty, int seed)
        {
            Seed = seed;
            Paused = false;
            _accumulator = 0f;
            Build(playerTeam, difficulty, seed);
            if (Menu != null)
            {
                Menu.OnBattleStarted();
            }
        }

        private void Build(Team playerTeam, AiDifficulty difficulty, int seed)
        {
            if (Simulation != null)
            {
                return;
            }

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Simulation = PrototypeBattle.Create(seed, playerTeam, difficulty, battleEnd: true);

            var viewObject = new GameObject("Battle View");
            viewObject.transform.SetParent(transform, false);
            View = viewObject.AddComponent<BattleView>();
            View.Initialize(Simulation);

            Camera camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("RTS Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                camera.backgroundColor = new Color(0.08f, 0.11f, 0.13f);
                camera.clearFlags = CameraClearFlags.SolidColor;
            }

            CameraController = camera.GetComponent<RtsCameraController>();
            if (CameraController == null)
            {
                CameraController = camera.gameObject.AddComponent<RtsCameraController>();
            }

            // Стартовый кадр: вся площадь и точка захвата сразу в поле зрения.
            CameraController.Yaw = 0f;
            CameraController.Pitch = 50f;
            CameraController.Distance = 320f;
            CameraController.MinDistance = 18f;
            CameraController.MaxDistance = 470f;
            CameraController.Initialize(new Vector3(
                Simulation.Map.CapturePoint.X,
                0f,
                Simulation.Map.CapturePoint.Y + 60f), Simulation.Map.Width, Simulation.Map.Height);

            Selection = gameObject.GetComponent<SelectionController>();
            if (Selection == null)
            {
                Selection = gameObject.AddComponent<SelectionController>();
            }

            Selection.Initialize(Simulation, View, CameraController);

            Hud = gameObject.GetComponent<PrototypeHUD>();
            if (Hud == null)
            {
                Hud = gameObject.AddComponent<PrototypeHUD>();
            }

            Hud.Initialize(Simulation, Selection, View, CameraController);
            Selection.Hud = Hud;
        }

        private void Update()
        {
            if (Simulation == null || Paused)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.25f) * SimulationSpeed;
            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= BattleSimulation.FixedDeltaTime && steps < 12)
            {
                Simulation.Tick(BattleSimulation.FixedDeltaTime);
                View.ProcessEvents(Simulation.Events);
                _accumulator -= BattleSimulation.FixedDeltaTime;
                steps++;
            }

            View.Sync();
        }
    }

    /// <summary>Параметры боя, переживающие перезагрузку сцены (рестарт/в меню).</summary>
    public static class BattleSession
    {
        public static bool PendingAutoStart;
        public static Team PlayerTeam = Team.Blue;
        public static AiDifficulty Difficulty = AiDifficulty.Veteran;
        public static int Seed = 12345;
    }

    /// <summary>
    /// Позволяет нажать Play в любой сцене: если BattleRunner не найден, он создаётся сам.
    /// Это удобно для первого запуска до сборки отдельной сцены.
    /// </summary>
    public static class AutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBattle()
        {
            if (Object.FindFirstObjectByType<BattleRunner>() != null)
            {
                return;
            }

            var runner = new GameObject("Rubezh Battle");
            runner.AddComponent<BattleRunner>();
            runner.AddComponent<PhotoMode>();
        }
    }
}
