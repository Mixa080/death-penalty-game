using Rubezh.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rubezh.Unity
{
    /// <summary>Главное меню, пауза (Esc) и итог боя. IMGUI в стиле остального HUD.
    /// Блокирует игровой ввод, пока открыт любой экран меню.</summary>
    public sealed class GameMenu : MonoBehaviour
    {
        public enum MenuState { Main, Playing, Paused, Over }

        public static GameMenu Instance { get; private set; }
        public static bool UiBlocksInput => Instance != null && Instance.State != MenuState.Playing;

        public BattleRunner Runner;
        public MenuState State = MenuState.Main;

        private Team _side = Team.Blue;
        private AiDifficulty _difficulty = AiDifficulty.Veteran;
        private string _seedText = "12345";
        private bool _showControls;
        private bool _lastBlocked;
        private bool _uiShots;
        private float _uiTime;
        private int _uiStage;
        private float _stageTime;

        private GUIStyle _title;
        private GUIStyle _titleCenter;
        private GUIStyle _subtitleCenter;
        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _smallCenter;
        private GUIStyle _center;
        private GUIStyle _section;
        private GUIStyle _button;
        private GUIStyle _buttonActive;

        private void Awake()
        {
            Instance = this;
            _uiShots = BattleRunner.HasArg("-uishots") || BattleRunner.HasArg("-menushot");
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void OnBattleStarted()
        {
            State = MenuState.Playing;
            _showControls = false;
        }

        private void Update()
        {
            if (Runner == null)
            {
                return;
            }

            if (Runner.Simulation == null)
            {
                State = MenuState.Main;
            }
            else if (State == MenuState.Main)
            {
                State = MenuState.Playing;
            }
            else if (State == MenuState.Playing && Runner.Simulation.IsOver)
            {
                State = MenuState.Over;
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.Escape))
            {
                if (State == MenuState.Playing)
                {
                    State = MenuState.Paused;
                }
                else if (State == MenuState.Paused)
                {
                    State = MenuState.Playing;
                }
            }

            ApplyInputBlocking();

            if (_uiShots)
            {
                RunUiShots();
            }
        }

        /// <summary>Сценарий автосъёмки экранов: меню → бой → пауза → итог (-uishots).</summary>
        private void RunUiShots()
        {
            _uiTime += Time.unscaledDeltaTime;
            // ВАЖНО: CaptureScreenshot фиксирует кадр ПОСЛЕ OnGUI текущего кадра,
            // а Update идёт раньше OnGUI. Поэтому съёмка и смена состояния разведены
            // по разным стадиям с задержкой, иначе скриншот попадает уже в новое состояние.
            switch (_uiStage)
            {
                case 0:
                    if (_uiTime >= 1.2f)
                    {
                        CaptureUi("00_menu.png");
                        _uiStage = 1;
                        _stageTime = _uiTime;
                    }
                    break;
                case 1:
                    if (_uiTime >= _stageTime + 0.3f)
                    {
                        StartBattleFromMenu();
                        _uiStage = 2;
                        _stageTime = _uiTime;
                    }
                    break;
                case 2:
                    if (_uiTime >= _stageTime + 2.8f)
                    {
                        State = MenuState.Paused;
                        _uiStage = 3;
                        _stageTime = _uiTime;
                    }
                    break;
                case 3:
                    if (_uiTime >= _stageTime + 0.6f)
                    {
                        CaptureUi("00_pause.png");
                        _uiStage = 4;
                        _stageTime = _uiTime;
                    }
                    break;
                case 4:
                    if (_uiTime >= _stageTime + 0.3f)
                    {
                        State = MenuState.Playing;
                        _uiStage = 5;
                        _stageTime = _uiTime;
                    }
                    break;
                case 5:
                    if (_uiTime >= _stageTime + 1.0f && Runner.Simulation != null)
                    {
                        Runner.Simulation.EndBattle(Runner.Simulation.PlayerTeam);
                        _uiStage = 6;
                        _stageTime = _uiTime;
                    }
                    break;
                case 6:
                    if (_uiTime >= _stageTime + 0.6f)
                    {
                        CaptureUi("00_over.png");
                        _uiStage = 7;
                    }
                    break;
            }
        }

        private static void CaptureUi(string name)
        {
            string folder = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".", "shots");
            System.IO.Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name));
        }

        private void ApplyInputBlocking()
        {
            bool blocked = State != MenuState.Playing;
            if (blocked == _lastBlocked)
            {
                return;
            }

            _lastBlocked = blocked;
            if (Runner.CameraController != null)
            {
                Runner.CameraController.InputEnabled = !blocked;
            }

            if (Runner.Selection != null)
            {
                Runner.Selection.InputEnabled = !blocked;
            }

            Runner.Paused = blocked;
        }

        private void StartBattleFromMenu()
        {
            int seed = 12345;
            int.TryParse(_seedText, out seed);
            Runner.StartBattle(_side, _difficulty, seed);
        }

        private void RestartBattle()
        {
            BattleSession.PendingAutoStart = true;
            BattleSession.PlayerTeam = _side;
            BattleSession.Difficulty = _difficulty;
            int seed = 12345;
            int.TryParse(_seedText, out seed);
            BattleSession.Seed = seed;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void QuitToMenu()
        {
            BattleSession.PendingAutoStart = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---------------------------------------------------------------- GUI

        private void EnsureStyles()
        {
            if (_title != null)
            {
                return;
            }

            float s = Mathf.Clamp(Screen.height / 1080f, 0.8f, 1.5f);
            _title = Style(44, FontStyle.Bold, new Color(0.92f, 0.90f, 0.82f), s, TextAnchor.UpperLeft);
            _titleCenter = Style(44, FontStyle.Bold, new Color(0.92f, 0.90f, 0.82f), s, TextAnchor.MiddleCenter);
            _subtitleCenter = Style(14, FontStyle.Normal, new Color(0.60f, 0.66f, 0.70f), s, TextAnchor.MiddleCenter);
            _label = Style(15, FontStyle.Normal, new Color(0.82f, 0.82f, 0.78f), s, TextAnchor.UpperLeft);
            _small = Style(12, FontStyle.Normal, new Color(0.62f, 0.66f, 0.68f), s, TextAnchor.UpperLeft);
            _smallCenter = Style(12, FontStyle.Normal, new Color(0.62f, 0.66f, 0.68f), s, TextAnchor.MiddleCenter);
            _center = Style(15, FontStyle.Bold, new Color(0.85f, 0.82f, 0.62f), s, TextAnchor.MiddleCenter);
            _section = Style(13, FontStyle.Bold, new Color(0.85f, 0.82f, 0.62f), s, TextAnchor.UpperLeft);
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(15f * s),
                fontStyle = FontStyle.Bold,
                fixedHeight = 34f * s
            };
            _button.normal.textColor = new Color(0.85f, 0.84f, 0.78f);
            _button.hover.textColor = Color.white;
            _buttonActive = new GUIStyle(_button);
            _buttonActive.normal.textColor = new Color(1f, 0.85f, 0.35f);
        }

        private static GUIStyle Style(int size, FontStyle fontStyle, Color color, float s, TextAnchor anchor)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(size * s),
                fontStyle = fontStyle,
                wordWrap = false,
                alignment = anchor
            };
            style.normal.textColor = color;
            return style;
        }

        private void Panel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnGUI()
        {
            if (Runner == null || State == MenuState.Playing)
            {
                return;
            }

            EnsureStyles();
            float s = Mathf.Clamp(Screen.height / 1080f, 0.8f, 1.5f);
            GUI.depth = -10;

            switch (State)
            {
                case MenuState.Main: DrawMainMenu(s); break;
                case MenuState.Paused: DrawPause(s); break;
                case MenuState.Over: DrawBattleOver(s); break;
            }

            if (_showControls)
            {
                DrawControlsPanel(s);
            }
        }

        private void DrawDim(float alpha)
        {
            Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.035f, alpha));
        }

        private void DrawMainMenu(float s)
        {
            DrawDim(0.93f);
            float w = 560f * s;
            float h = 640f * s;
            Rect panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Panel(panel, new Color(0.045f, 0.055f, 0.06f, 0.97f));
            Panel(new Rect(panel.x, panel.y, panel.width, 3f * s), new Color(0.55f, 0.48f, 0.26f, 0.9f));

            GUI.Label(new Rect(panel.x, panel.y + 26f * s, panel.width, 56f * s), "РУБЕЖ", _titleCenter);
            GUI.Label(new Rect(panel.x, panel.y + 84f * s, panel.width, 24f * s),
                "МАЙДАН СВОБОДИ · ХАРЬКОВ · ТАКТИЧЕСКАЯ RTS", _subtitleCenter);

            float x = panel.x + 40f * s;
            float cw = panel.width - 80f * s;
            float y = panel.y + 130f * s;

            GUI.Label(new Rect(x, y, cw, 22f * s), "СТОРОНА", _small);
            y += 26f * s;
            DrawSideButton(new Rect(x, y, cw * 0.5f - 6f * s, 36f * s), Team.Blue, "УКРАИНА");
            DrawSideButton(new Rect(x + cw * 0.5f + 6f * s, y, cw * 0.5f - 6f * s, 36f * s), Team.Red, "РОССИЯ");
            y += 48f * s;

            GUI.Label(new Rect(x, y, cw, 22f * s), "СЛОЖНОСТЬ ИИ ПРОТИВНИКА", _small);
            y += 26f * s;
            float bw = (cw - 16f * s) / 3f;
            DrawDifficultyButton(new Rect(x, y, bw, 34f * s), AiDifficulty.Recruit, "РЕКРУТ");
            DrawDifficultyButton(new Rect(x + bw + 8f * s, y, bw, 34f * s), AiDifficulty.Veteran, "ВЕТЕРАН");
            DrawDifficultyButton(new Rect(x + (bw + 8f * s) * 2f, y, bw, 34f * s), AiDifficulty.Elite, "ЭЛИТА");
            y += 40f * s;
            GUI.Label(new Rect(x, y, cw, 20f * s), DifficultyDescription(), _small);
            y += 32f * s;

            GUI.Label(new Rect(x, y, 120f * s, 24f * s), "СИД КАРТЫ", _small);
            _seedText = GUI.TextField(new Rect(x + 130f * s, y, 160f * s, 26f * s), _seedText);
            y += 44f * s;

            if (GUI.Button(new Rect(x, y, cw, 44f * s), "В БОЙ", _button))
            {
                StartBattleFromMenu();
            }

            y += 54f * s;
            if (GUI.Button(new Rect(x, y, cw * 0.5f - 6f * s, 36f * s), "УПРАВЛЕНИЕ", _button))
            {
                _showControls = !_showControls;
            }

            if (GUI.Button(new Rect(x + cw * 0.5f + 6f * s, y, cw * 0.5f - 6f * s, 36f * s), "ВЫХОД", _button))
            {
                Application.Quit();
            }

            GUI.Label(new Rect(panel.x, panel.yMax - 30f * s, panel.width, 20f * s),
                "Esc — пауза в бою · F1 — управление · миникарта: ЛКМ камера, ПКМ приказ", _smallCenter);
        }

        private void DrawSideButton(Rect rect, Team team, string label)
        {
            bool active = _side == team;
            Panel(rect, active ? new Color(0.16f, 0.22f, 0.30f, 1f) : new Color(0.08f, 0.09f, 0.10f, 1f));
            if (GUI.Button(rect, label, active ? _buttonActive : _button))
            {
                _side = team;
            }
        }

        private void DrawDifficultyButton(Rect rect, AiDifficulty difficulty, string label)
        {
            bool active = _difficulty == difficulty;
            Panel(rect, active ? new Color(0.16f, 0.22f, 0.30f, 1f) : new Color(0.08f, 0.09f, 0.10f, 1f));
            if (GUI.Button(rect, label, active ? _buttonActive : _button))
            {
                _difficulty = difficulty;
            }
        }

        private string DifficultyDescription()
        {
            switch (_difficulty)
            {
                case AiDifficulty.Recruit: return "Рекрут: ИИ думает медленно, стреляет неточно, атакует частью сил.";
                case AiDifficulty.Elite: return "Элита: ИИ реагирует быстро, метко, атакует всеми отрядами и флангами.";
                default: return "Ветеран: сбалансированная реакция, точность и агрессивность ИИ.";
            }
        }

        private void DrawPause(float s)
        {
            DrawDim(0.55f);
            float w = 420f * s;
            float h = 400f * s;
            Rect panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Panel(panel, new Color(0.045f, 0.055f, 0.06f, 0.97f));
            Panel(new Rect(panel.x, panel.y, panel.width, 3f * s), new Color(0.55f, 0.48f, 0.26f, 0.9f));

            GUI.Label(new Rect(panel.x, panel.y + 22f * s, panel.width, 40f * s), "ПАУЗА", _center);

            float x = panel.x + 40f * s;
            float cw = panel.width - 80f * s;
            float y = panel.y + 84f * s;
            if (GUI.Button(new Rect(x, y, cw, 40f * s), "ПРОДОЛЖИТЬ", _button)) State = MenuState.Playing;
            y += 50f * s;
            if (GUI.Button(new Rect(x, y, cw, 40f * s), "ЗАНОВО", _button)) RestartBattle();
            y += 50f * s;
            if (GUI.Button(new Rect(x, y, cw, 40f * s), "УПРАВЛЕНИЕ", _button)) _showControls = !_showControls;
            y += 50f * s;
            if (GUI.Button(new Rect(x, y, cw, 40f * s), "В ГЛАВНОЕ МЕНЮ", _button)) QuitToMenu();
            y += 50f * s;
            if (GUI.Button(new Rect(x, y, cw, 40f * s), "ВЫХОД", _button)) Application.Quit();
        }

        private void DrawBattleOver(float s)
        {
            DrawDim(0.6f);
            float w = 560f * s;
            float h = 340f * s;
            Rect panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Panel(panel, new Color(0.045f, 0.055f, 0.06f, 0.97f));
            Team winner = Runner.Simulation != null ? Runner.Simulation.Winner : Team.None;
            Team player = Runner.Simulation != null ? Runner.Simulation.PlayerTeam : Team.Blue;
            Panel(new Rect(panel.x, panel.y, panel.width, 3f * s),
                winner == player ? new Color(0.25f, 0.55f, 0.30f, 0.95f) : new Color(0.65f, 0.22f, 0.16f, 0.95f));

            string title;
            if (winner == Team.None)
            {
                title = "НИЧЬЯ";
            }
            else if (winner == player)
            {
                title = "ПОБЕДА — " + Teams.Name(winner).ToUpperInvariant();
            }
            else
            {
                title = "ПОРАЖЕНИЕ · ПОБЕДИЛА " + Teams.Name(winner).ToUpperInvariant();
            }

            GUI.Label(new Rect(panel.x, panel.y + 30f * s, panel.width, 50f * s), title, _center);
            GUI.Label(new Rect(panel.x, panel.y + 86f * s, panel.width, 24f * s),
                $"Время боя {FormatTime(Runner.Simulation != null ? Runner.Simulation.Time : 0f)} · сторона: {Teams.Name(player)}", _smallCenter);

            float x = panel.x + 40f * s;
            float cw = panel.width - 80f * s;
            float y = panel.y + 140f * s;
            if (GUI.Button(new Rect(x, y, cw, 42f * s), "ЗАНОВО", _button)) RestartBattle();
            y += 52f * s;
            if (GUI.Button(new Rect(x, y, cw, 42f * s), "В ГЛАВНОЕ МЕНЮ", _button)) QuitToMenu();
            y += 52f * s;
            if (GUI.Button(new Rect(x, y, cw, 42f * s), "ВЫХОД", _button)) Application.Quit();
        }

        private void DrawControlsPanel(float s)
        {
            float w = 760f * s;
            float h = 560f * s;
            Rect panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            Panel(panel, new Color(0.035f, 0.045f, 0.05f, 0.98f));
            Panel(new Rect(panel.x, panel.y, panel.width, 3f * s), new Color(0.55f, 0.48f, 0.26f, 0.9f));
            GUI.Label(new Rect(panel.x, panel.y + 14f * s, panel.width, 30f * s), "УПРАВЛЕНИЕ", _center);

            string[] left =
            {
                "КАМЕРА",
                "WASD / края экрана — движение",
                "Q / E — поворот камеры",
                "Колесо мыши — зум",
                "СКМ + протяжка — панорама",
                "Space — камера к отряду",
                "Миникарта: ЛКМ — камера",
                "",
                "ВЫДЕЛЕНИЕ",
                "ЛКМ — выбрать отряд",
                "Shift + ЛКМ — добавить к выделению",
                "ЛКМ + протяжка — рамка",
                "1–9 — контрольные группы",
                "Ctrl + 1–9 — назначить группу",
                "Tab — следующий отряд"
            };
            string[] right =
            {
                "ПРИКАЗЫ",
                "ПКМ — идти / атаковать цель",
                "Shift + ПКМ — атака с ходу",
                "ПКМ + протяжка — приказ фронтом",
                "Миникарта: ПКМ — приказ в точку",
                "H — держать позицию",
                "X — держать позицию",
                "R — отход к спавну",
                "F — режим огня",
                "T — стойка (держать/преследовать)",
                "",
                "ИНТЕРФЕЙС",
                "F1 — этот экран управления",
                "Esc — пауза",
                "F5/F6/F7 — отладка (укрытия/пути/LOS)"
            };

            float colW = (panel.width - 60f * s) * 0.5f;
            float y0 = panel.y + 56f * s;
            for (int i = 0; i < left.Length; i++)
            {
                bool header = left[i].Length > 0 && !left[i].Contains(" ") && !left[i].Contains("—");
                GUI.Label(new Rect(panel.x + 24f * s, y0 + i * 24f * s, colW, 22f * s), left[i], header ? _section : _small);
            }

            for (int i = 0; i < right.Length; i++)
            {
                bool header = right[i].Length > 0 && !right[i].Contains(" ") && !right[i].Contains("—");
                GUI.Label(new Rect(panel.x + 36f * s + colW, y0 + i * 24f * s, colW, 22f * s), right[i], header ? _section : _small);
            }

            if (GUI.Button(new Rect(panel.xMax - 140f * s, panel.yMax - 44f * s, 120f * s, 32f * s), "ЗАКРЫТЬ", _button))
            {
                _showControls = false;
            }
        }

        private static string FormatTime(float time)
        {
            int seconds = Mathf.Max(0, Mathf.FloorToInt(time));
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
