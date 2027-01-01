using System.Collections.Generic;
using System.Text;
using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>Тактический HUD: силы, контроль точки, карточки отрядов и мини-карта.</summary>
    public sealed class PrototypeHUD : MonoBehaviour
    {
        private BattleSimulation _simulation;
        private SelectionController _selection;
        private BattleView _view;
        private RtsCameraController _camera;

        private GUIStyle _title;
        private GUIStyle _subtitle;
        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _center;
        private GUIStyle _world;
        private GUIStyle _invisible;
        private GUIStyle _cardTitle;
        private GUIStyle _cardSmall;
        private Texture2D _minimap;
        private float _scale = 1f;
        private float _nextMapTime;

        // Интерактивная миникарта и отслеживание курсора над панелями.
        private Rect _minimapImageRect;
        private Rect _topBarRect;
        private Rect _squadCardsRect;
        private Rect _selectionRect;
        private Rect _helpRect;
        private Rect _minimapPanelRect;
        private bool _minimapDragging;
        private bool _showControls;
        public static bool PointerOverPanelStatic;

        public void Initialize(BattleSimulation simulation, SelectionController selection, BattleView view, RtsCameraController camera)
        {
            _simulation = simulation;
            _selection = selection;
            _view = view;
            _camera = camera;
            _scale = Mathf.Clamp(Screen.height / 1080f, 0.8f, 1.5f);
            BuildMinimap();
        }

        /// <summary>Курсор над любой панелью HUD (клики туда не уходят в мир).</summary>
        public bool PointerOverHud(Vector2 point)
        {
            return _topBarRect.Contains(point) || _squadCardsRect.Contains(point)
                || _selectionRect.Contains(point) || _helpRect.Contains(point)
                || _minimapPanelRect.Contains(point) || (_showControls && _controlsRect.Contains(point));
        }

        private Rect _controlsRect;

        private void Update()
        {
            if (_simulation == null)
            {
                PointerOverPanelStatic = false;
                return;
            }

            Vector2 mouse = InputCompat.MousePosition;
            PointerOverPanelStatic = PointerOverHud(mouse);

            if (!GameMenu.UiBlocksInput && InputCompat.KeyDown(InputCompat.GameKey.F1))
            {
                _showControls = !_showControls;
            }

            HandleMinimapInput(mouse);
        }

        private void HandleMinimapInput(Vector2 mouse)
        {
            if (_camera == null || _minimapImageRect.width <= 0f)
            {
                return;
            }

            if (!_minimapImageRect.Contains(mouse))
            {
                _minimapDragging = false;
                return;
            }

            Vec2 world = MinimapToWorld(mouse);
            if (InputCompat.LeftDown)
            {
                _minimapDragging = true;
            }

            if (_minimapDragging && InputCompat.LeftHeld)
            {
                _camera.FocusOn(new Vector3(world.X, 0f, world.Y));
            }

            if (InputCompat.LeftUp)
            {
                _minimapDragging = false;
            }

            if (InputCompat.RightUp && _selection != null)
            {
                _selection.IssueMoveOrderAtWorld(world, InputCompat.KeyHeld(InputCompat.GameKey.Shift));
            }
        }

        private Vec2 MinimapToWorld(Vector2 mouse)
        {
            float x = (mouse.x - _minimapImageRect.x) / _minimapImageRect.width * _simulation.Map.Width;
            float y = (1f - (mouse.y - _minimapImageRect.y) / _minimapImageRect.height) * _simulation.Map.Height;
            return new Vec2(Mathf.Clamp(x, 0f, _simulation.Map.Width), Mathf.Clamp(y, 0f, _simulation.Map.Height));
        }

        private Vector2 WorldToMinimap(Vec2 world)
        {
            return new Vector2(
                _minimapImageRect.x + world.X / _simulation.Map.Width * _minimapImageRect.width,
                _minimapImageRect.yMax - world.Y / _simulation.Map.Height * _minimapImageRect.height);
        }

        private static Color TeamColor(Team team)
        {
            return team == Team.Blue ? new Color(0.2f, 0.55f, 1f) : new Color(1f, 0.25f, 0.16f);
        }

        private void EnsureStyles()
        {
            if (_title != null)
            {
                return;
            }

            _title = Style(23, FontStyle.Bold, new Color(0.92f, 0.90f, 0.82f));
            _subtitle = Style(11, FontStyle.Normal, new Color(0.60f, 0.66f, 0.70f));
            _label = Style(13, FontStyle.Normal, new Color(0.82f, 0.82f, 0.78f));
            _small = Style(10, FontStyle.Normal, new Color(0.62f, 0.66f, 0.68f));
            _center = Style(12, FontStyle.Bold, new Color(0.85f, 0.82f, 0.62f));
            _center.alignment = TextAnchor.MiddleCenter;
            _world = Style(11, FontStyle.Bold, Color.white);
            _world.alignment = TextAnchor.MiddleCenter;
            _cardTitle = Style(15, FontStyle.Bold, new Color(0.92f, 0.91f, 0.84f));
            _cardSmall = Style(10, FontStyle.Normal, new Color(0.65f, 0.69f, 0.70f));
            _invisible = new GUIStyle(GUIStyle.none);
        }

        private static GUIStyle Style(int size, FontStyle fontStyle, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(size * (Screen.height / 1080f)),
                fontStyle = fontStyle,
                wordWrap = false,
                richText = false
            };
            style.normal.textColor = color;
            return style;
        }

        private void OnGUI()
        {
            if (_simulation == null)
            {
                return;
            }

            EnsureStyles();
            GUI.depth = 0;
            DrawTopBar();
            DrawSquadCards();
            DrawSelection();
            DrawWorldLabels();
            DrawHelp();
            DrawMinimap();
            if (_showControls)
            {
                DrawControlsOverlay();
            }
        }

        private void DrawTopBar()
        {
            float s = Screen.height / 1080f;
            float margin = 16f * s;
            Rect panel = new Rect(margin, margin, Screen.width - margin * 2f, 66f * s);
            _topBarRect = panel;
            Panel(panel, new Color(0.045f, 0.055f, 0.06f, 0.86f));
            Line(new Rect(panel.x, panel.yMax - 2f, panel.width, 2f), new Color(0.55f, 0.48f, 0.26f, 0.9f));

            GUI.Label(new Rect(panel.x + 16f * s, panel.y + 7f * s, 300f * s, 32f * s),
                "РУБЕЖ", _title);
            GUI.Label(new Rect(panel.x + 17f * s, panel.y + 35f * s, 420f * s, 20f * s),
                "МАЙДАН СВОБОДИ · ХАРЬКОВ · 2026", _subtitle);

            DrawCaptureBar(new Rect(Screen.width * 0.5f - 150f * s, panel.y + 6f * s, 300f * s, 54f * s));

            int blue = 0, red = 0;
            for (int i = 0; i < _simulation.Soldiers.Count; i++)
            {
                Soldier soldier = _simulation.Soldiers[i];
                if (!soldier.IsAlive) continue;
                if (soldier.Team == Team.Blue) blue++; else red++;
            }

            GUI.Label(new Rect(panel.xMax - 260f * s, panel.y + 9f * s, 244f * s, 22f * s),
                $"{Teams.Name(Team.Blue).ToUpperInvariant()} {blue:00}   {Teams.Name(Team.Red).ToUpperInvariant()} {red:00}", _label);
            _label.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(panel.xMax - 260f * s, panel.y + 32f * s, 244f * s, 20f * s),
                $"ВРЕМЯ {FormatTime(_simulation.Time)}   {CaptureOwnerLabel()}", _small);
            _small.alignment = TextAnchor.MiddleRight;
            _label.alignment = TextAnchor.UpperLeft;
            _small.alignment = TextAnchor.UpperLeft;
        }

        private void DrawCaptureBar(Rect rect)
        {
            float control = _simulation.Capture.NormalizedControl;
            Panel(rect, new Color(0.06f, 0.075f, 0.08f, 0.92f));
            GUI.Label(new Rect(rect.x, rect.y + 2f * _scale, rect.width, 16f * _scale),
                "КОНТРОЛЬ ТОЧКИ", _center);

            Rect bar = new Rect(rect.x + 10f * _scale, rect.y + 22f * _scale, rect.width - 20f * _scale, 12f * _scale);
            Panel(bar, new Color(0.15f, 0.16f, 0.15f, 0.95f));
            float half = bar.width * 0.5f;
            Rect center = new Rect(bar.center.x - 1f, bar.y - 2f, 2f, bar.height + 4f);
            Panel(center, new Color(0.8f, 0.75f, 0.5f, 0.8f));

            if (control > 0f)
            {
                Panel(new Rect(bar.center.x, bar.y, half * control, bar.height), new Color(0.12f, 0.38f, 0.86f, 0.95f));
            }
            else if (control < 0f)
            {
                float w = half * -control;
                Panel(new Rect(bar.center.x - w, bar.y, w, bar.height), new Color(0.82f, 0.16f, 0.11f, 0.95f));
            }

            string owner = _simulation.Capture.Owner == Team.None
                ? "НЕЙТРАЛЬНО"
                : Teams.Name(_simulation.Capture.Owner).ToUpperInvariant();
            GUI.Label(new Rect(rect.x, bar.yMax + 2f * _scale, rect.width, 16f * _scale),
                $"{owner} · {Mathf.Abs(control) * 100f:0}%", _center);
        }

        private void DrawSquadCards()
        {
            float s = _scale;
            float x = 16f * s;
            float y = 94f * s;
            float w = 306f * s;
            float h = 60f * s;

            int shown = 0;
            Color accent = TeamColor(_simulation.PlayerTeam);
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                Squad squad = _simulation.Squads[i];
                if (squad.Team != _simulation.PlayerTeam) continue;

                Rect card = new Rect(x, y + shown * (h + 7f * s), w, h);
                _squadCardsRect = shown == 0
                    ? card
                    : Rect.MinMaxRect(_squadCardsRect.xMin, _squadCardsRect.yMin, card.xMax, card.yMax);
                bool selected = _selection != null && _selection.SelectedSquad == squad;
                Panel(card, selected
                    ? new Color(0.10f, 0.16f, 0.22f, 0.94f)
                    : new Color(0.055f, 0.07f, 0.075f, 0.82f));
                if (selected)
                {
                    Line(new Rect(card.x, card.y, 3f * s, card.height), new Color(accent.r, accent.g, accent.b, 1f));
                }

                if (GUI.Button(card, GUIContent.none, _invisible))
                {
                    _selection?.SelectSquadById(squad.Id);
                }

                var soldiers = _simulation.GetSquadSoldiers(squad, true);
                float suppression = 0f;
                int ammo = 0;
                for (int k = 0; k < soldiers.Count; k++)
                {
                    suppression += soldiers[k].Suppression;
                    ammo += soldiers[k].Ammo;
                }
                if (soldiers.Count > 0) suppression /= soldiers.Count;

                GUI.Label(new Rect(card.x + 12f * s, card.y + 6f * s, 30f * s, 22f * s),
                    (shown + 1).ToString(), _cardTitle);
                GUI.Label(new Rect(card.x + 40f * s, card.y + 5f * s, 180f * s, 22f * s),
                    squad.Name.ToUpperInvariant(), _cardTitle);
                GUI.Label(new Rect(card.x + 40f * s, card.y + 25f * s, 250f * s, 16f * s),
                    $"{soldiers.Count}/6 чел · {OrderLabel(squad.OrderType)}", _cardSmall);
                GUI.Label(new Rect(card.x + 40f * s, card.y + 41f * s, 250f * s, 16f * s),
                    $"под {suppression:00} · патр {ammo} · {FireLabel(squad.FireMode)}", _cardSmall);

                // Полоска численности.
                Rect hp = new Rect(card.xMax - 8f * s - 54f * s, card.y + 9f * s, 54f * s, 4f * s);
                Panel(hp, new Color(0.12f, 0.14f, 0.14f));
                Panel(new Rect(hp.x, hp.y, hp.width * (soldiers.Count / 6f), hp.height), accent);
                shown++;
            }

            if (shown == 0)
            {
                _squadCardsRect = new Rect(0f, 0f, 0f, 0f);
            }
        }

        private void DrawSelection()
        {
            if (_selection == null || _selection.SelectedSquad == null) return;
            Squad squad = _selection.SelectedSquad;
            var soldiers = _simulation.GetSquadSoldiers(squad, true);
            float s = _scale;
            Rect panel = new Rect(16f * s, Screen.height - 176f * s, 454f * s, 112f * s);
            _selectionRect = panel;
            Panel(panel, new Color(0.045f, 0.055f, 0.06f, 0.9f));
            Color accent = TeamColor(_simulation.PlayerTeam);
            Line(new Rect(panel.x, panel.y, 3f * s, panel.height), new Color(accent.r, accent.g, accent.b, 0.9f));

            int selectedCount = _selection.SelectedCount;
            string title = selectedCount > 1
                ? $"{squad.Name.ToUpperInvariant()} · {soldiers.Count}/6 · ВЫБРАНО {selectedCount}"
                : $"{squad.Name.ToUpperInvariant()} · {soldiers.Count}/6";
            GUI.Label(new Rect(panel.x + 14f * s, panel.y + 7f * s, 400f * s, 24f * s), title, _cardTitle);
            string orderLine = $"{OrderLabel(squad.OrderType)} · {FireLabel(squad.FireMode)} · {StanceLabel(squad.Stance)}";
            if (squad.IsBounding)
            {
                orderLine += " · ПЕРЕКАТ";
            }

            GUI.Label(new Rect(panel.x + 14f * s, panel.y + 30f * s, 430f * s, 18f * s), orderLine, _label);

            float y = panel.y + 52f * s;
            int shown = 0;
            for (int i = 0; i < soldiers.Count && shown < 4; i++)
            {
                Soldier soldier = soldiers[i];
                string state = StateLabel(soldier.State);
                GUI.Label(new Rect(panel.x + 14f * s, y, 100f * s, 16f * s), soldier.Name, _small);
                GUI.Label(new Rect(panel.x + 118f * s, y, 100f * s, 16f * s), state, _small);
                GUI.Label(new Rect(panel.x + 236f * s, y, 80f * s, 16f * s),
                    $"{soldier.Health:0} HP", _small);
                GUI.Label(new Rect(panel.x + 320f * s, y, 110f * s, 16f * s),
                    $"под {soldier.Suppression:0} · {soldier.Ammo}", _small);
                y += 14f * s;
                shown++;
            }
        }

        private void DrawWorldLabels()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            float s = _scale;
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                Squad squad = _simulation.Squads[i];
                if (squad.Team != _simulation.PlayerTeam && !IsSquadVisible(squad)) continue;
                var soldiers = _simulation.GetSquadSoldiers(squad, true);
                if (soldiers.Count == 0) continue;
                Vec2 center = _simulation.GetSquadCentroid(squad);
                Vector3 screen = cam.WorldToScreenPoint(new Vector3(center.X, 2.4f, center.Y));
                if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height)
                    continue;

                Rect r = new Rect(screen.x - 31f * s, Screen.height - screen.y - 14f * s, 62f * s, 24f * s);
                bool own = squad.Team == _simulation.PlayerTeam;
                Color c = own ? new Color(0.10f, 0.30f, 0.66f, 0.88f) : new Color(0.62f, 0.12f, 0.09f, 0.88f);
                Panel(r, c);
                string label = own
                    ? $"{(squad.Id % 4) + 1} · {soldiers.Count}"
                    : $"{squad.Name.ToUpperInvariant()} · {soldiers.Count}";
                GUI.Label(r, label, _world);
            }
        }

        private bool IsSquadVisible(Squad target)
        {
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                Squad squad = _simulation.Squads[i];
                if (squad.Team != _simulation.PlayerTeam) continue;
                for (int k = 0; k < target.SoldierIds.Count; k++)
                {
                    if (squad.Contacts.TryGetValue(target.SoldierIds[k], out Contact contact) && contact.Visible)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void DrawHelp()
        {
            float s = _scale;
            Rect panel = new Rect(16f * s, Screen.height - 54f * s, Screen.width - 32f * s, 38f * s);
            _helpRect = panel;
            Panel(panel, new Color(0.035f, 0.045f, 0.05f, 0.84f));
            GUI.Label(new Rect(panel.x + 12f * s, panel.y + 4f * s, panel.width - 24f * s, 17f * s),
                "ЛКМ — выбрать · Shift+ЛКМ — добавить · ПКМ — приказ · ПКМ+протяжка — фронт · Shift+ПКМ — атака с ходу · миникарта: ЛКМ камера, ПКМ приказ", _small);
            GUI.Label(new Rect(panel.x + 12f * s, panel.y + 20f * s, panel.width - 24f * s, 15f * s),
                "1–9 — группы (Ctrl+цифра — задать) · H/X — держать · R — отход · F — огонь · T — стойка · Space — к отряду · F1 — управление · Esc — пауза", _small);
        }

        private void DrawMinimap()
        {
            if (_minimap == null) return;
            float s = _scale;
            float width = 196f * s;
            float height = width * (_simulation.Map.Height / _simulation.Map.Width);
            Rect panel = new Rect(Screen.width - width - 30f * s, 94f * s, width + 14f * s, height + 30f * s);
            _minimapPanelRect = panel;
            Panel(panel, new Color(0.035f, 0.045f, 0.05f, 0.86f));
            GUI.Label(new Rect(panel.x + 8f * s, panel.y + 2f * s, panel.width - 16f * s, 16f * s),
                "МАЙДАН СВОБОДИ · ХАРЬКОВ", _small);
            Rect image = new Rect(panel.x + 7f * s, panel.y + 20f * s, width, height);
            _minimapImageRect = image;
            GUI.color = Color.white;
            GUI.DrawTexture(image, _minimap, ScaleMode.StretchToFill, false);

            // Точка захвата: цвет владельца.
            Color ownerColor = _simulation.Capture.Owner == Team.None
                ? new Color(0.9f, 0.78f, 0.3f)
                : TeamColor(_simulation.Capture.Owner);
            Vector2 cp = WorldToMinimap(_simulation.Capture.Position);
            float cr = _simulation.Capture.Radius / _simulation.Map.Width * image.width;
            DrawLine(cp + new Vector2(-cr, 0f), cp + new Vector2(cr, 0f), ownerColor, 2f * s);
            DrawLine(cp + new Vector2(0f, -cr), cp + new Vector2(0f, cr), ownerColor, 2f * s);

            // Прямоугольник камеры.
            if (_camera != null)
            {
                Vector2[] corners = new Vector2[4];
                bool ok = true;
                Vector2[] screenCorners =
                {
                    new Vector2(0f, 0f), new Vector2(Screen.width, 0f),
                    new Vector2(Screen.width, Screen.height), new Vector2(0f, Screen.height)
                };
                for (int i = 0; i < 4; i++)
                {
                    if (!_camera.TryGetGroundPoint(screenCorners[i], out Vector3 ground))
                    {
                        ok = false;
                        break;
                    }

                    corners[i] = WorldToMinimap(new Vec2(ground.x, ground.z));
                }

                if (ok)
                {
                    Color camColor = new Color(1f, 1f, 1f, 0.55f);
                    for (int i = 0; i < 4; i++)
                    {
                        DrawLine(corners[i], corners[(i + 1) % 4], camColor, 1.5f * s);
                    }
                }
            }

            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                Squad squad = _simulation.Squads[i];
                if (squad.Team != _simulation.PlayerTeam && !IsSquadVisible(squad)) continue;
                var soldiers = _simulation.GetSquadSoldiers(squad, true);
                if (soldiers.Count == 0) continue;
                Vec2 center = _simulation.GetSquadCentroid(squad);
                Vector2 p = WorldToMinimap(center);
                Color c = TeamColor(squad.Team);
                Panel(new Rect(p.x - 3f * s, p.y - 3f * s, 6f * s, 6f * s), c);
                if (_selection != null && _selection.SelectedSquad == squad)
                {
                    Panel(new Rect(p.x - 6f * s, p.y - 6f * s, 12f * s, 12f * s), new Color(1f, 0.82f, 0.1f, 0.35f));
                }
            }
        }

        private void DrawLine(Vector2 a, Vector2 b, Color color, float thickness)
        {
            float length = Vector2.Distance(a, b);
            if (length < 0.5f)
            {
                return;
            }

            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, a);
            Panel(new Rect(a.x, a.y - thickness * 0.5f, length, thickness), color);
            GUI.matrix = old;
        }

        private void DrawControlsOverlay()
        {
            float s = _scale;
            float w = 760f * s;
            float h = 560f * s;
            Rect panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            _controlsRect = panel;
            Panel(panel, new Color(0.035f, 0.045f, 0.05f, 0.97f));
            Line(new Rect(panel.x, panel.y, panel.width, 3f * s), new Color(0.55f, 0.48f, 0.26f, 0.9f));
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
                "Shift + ЛКМ — добавить",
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
                "T — стойка",
                "",
                "ИНТЕРФЕЙС",
                "F1 — закрыть этот экран",
                "Esc — пауза",
                "F5/F6/F7 — отладка"
            };

            float colW = (panel.width - 60f * s) * 0.5f;
            float y0 = panel.y + 56f * s;
            for (int i = 0; i < left.Length; i++)
            {
                bool header = left[i].Length > 0 && !left[i].Contains(" ") && !left[i].Contains("—");
                if (header)
                {
                    _center.alignment = TextAnchor.UpperLeft;
                    GUI.Label(new Rect(panel.x + 24f * s, y0 + i * 24f * s, colW, 22f * s), left[i], _center);
                    _center.alignment = TextAnchor.MiddleCenter;
                }
                else
                {
                    GUI.Label(new Rect(panel.x + 24f * s, y0 + i * 24f * s, colW, 22f * s), left[i], _small);
                }
            }

            for (int i = 0; i < right.Length; i++)
            {
                bool header = right[i].Length > 0 && !right[i].Contains(" ") && !right[i].Contains("—");
                if (header)
                {
                    _center.alignment = TextAnchor.UpperLeft;
                    GUI.Label(new Rect(panel.x + 36f * s + colW, y0 + i * 24f * s, colW, 22f * s), right[i], _center);
                    _center.alignment = TextAnchor.MiddleCenter;
                }
                else
                {
                    GUI.Label(new Rect(panel.x + 36f * s + colW, y0 + i * 24f * s, colW, 22f * s), right[i], _small);
                }
            }

            GUI.Label(new Rect(panel.x, panel.yMax - 30f * s, panel.width, 20f * s),
                "F1 — закрыть", _small);
        }

        private void BuildMinimap()
        {
            MapData map = _simulation.Map;
            int width = 200;
            int height = Mathf.Max(64, Mathf.RoundToInt(width * (map.Height / map.Width)));
            _minimap = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Kharkiv minimap",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[width * height];
            Color bg = new Color(0.09f, 0.105f, 0.10f);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Площадь Свободы — светлая полоса вдоль Держпрома.
            FillWorldRect(pixels, width, height, map, 234f, 250f, 366f, 690f, new Color(0.20f, 0.205f, 0.19f));
            FillWorldRect(pixels, width, height, map, 268f, 690f, 332f, 940f, new Color(0.16f, 0.17f, 0.16f));

            // Здания: чем выше, тем светлее.
            for (int i = 0; i < map.Obstacles.Count; i++)
            {
                Obstacle obstacle = map.Obstacles[i];
                if (!obstacle.HasPolygon) continue;
                Color c = obstacle.Height > 30f
                    ? new Color(0.44f, 0.41f, 0.35f)
                    : obstacle.Height > 8f
                        ? new Color(0.34f, 0.33f, 0.30f)
                        : new Color(0.26f, 0.26f, 0.24f);
                FillPolygon(pixels, width, height, map, obstacle.Polygon, c);
            }

            _minimap.SetPixels(pixels);
            _minimap.Apply(false, false);
        }

        private static void FillWorldRect(Color[] pixels, int width, int height, MapData map,
            float x0, float y0, float x1, float y1, Color color)
        {
            int px0 = Mathf.Clamp(Mathf.FloorToInt(x0 / map.Width * width), 0, width - 1);
            int px1 = Mathf.Clamp(Mathf.CeilToInt(x1 / map.Width * width), 0, width - 1);
            int py0 = Mathf.Clamp(Mathf.FloorToInt((1f - y1 / map.Height) * height), 0, height - 1);
            int py1 = Mathf.Clamp(Mathf.CeilToInt((1f - y0 / map.Height) * height), 0, height - 1);
            for (int y = py0; y <= py1; y++)
            {
                for (int x = px0; x <= px1; x++)
                {
                    pixels[y * width + x] = color;
                }
            }
        }

        private static void FillPolygon(Color[] pixels, int width, int height, MapData map,
            IReadOnlyList<Vec2> polygon, Color color)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < polygon.Count; i++)
            {
                minX = Mathf.Min(minX, polygon[i].X);
                maxX = Mathf.Max(maxX, polygon[i].X);
                minY = Mathf.Min(minY, polygon[i].Y);
                maxY = Mathf.Max(maxY, polygon[i].Y);
            }

            int px0 = Mathf.Clamp(Mathf.FloorToInt(minX / map.Width * width), 0, width - 1);
            int px1 = Mathf.Clamp(Mathf.CeilToInt(maxX / map.Width * width), 0, width - 1);
            int py0 = Mathf.Clamp(Mathf.FloorToInt((1f - maxY / map.Height) * height), 0, height - 1);
            int py1 = Mathf.Clamp(Mathf.CeilToInt((1f - minY / map.Height) * height), 0, height - 1);
            for (int y = py0; y <= py1; y++)
            {
                for (int x = px0; x <= px1; x++)
                {
                    float wx = (x + 0.5f) / width * map.Width;
                    float wz = (1f - (y + 0.5f) / height) * map.Height;
                    if (Geometry2.PointInPolygon(new Vec2(wx, wz), polygon))
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        private void Panel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Line(Rect rect, Color color) => Panel(rect, color);

        private string CaptureOwnerLabel()
        {
            return _simulation.Capture.Owner == Team.None
                ? "НЕЙТРАЛЬНО"
                : Teams.Name(_simulation.Capture.Owner).ToUpperInvariant();
        }

        private static string FormatTime(float time)
        {
            int seconds = Mathf.Max(0, Mathf.FloorToInt(time));
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private static string OrderLabel(SquadOrderType order)
        {
            switch (order)
            {
                case SquadOrderType.Move: return "идти";
                case SquadOrderType.AttackMove: return "атака с ходу";
                case SquadOrderType.Hold: return "держать";
                case SquadOrderType.Retreat: return "отход";
                case SquadOrderType.AttackTarget: return "атака цели";
                default: return "ожидание";
            }
        }

        private static string FireLabel(FireMode mode)
        {
            switch (mode)
            {
                case FireMode.Free: return "огонь свободный";
                case FireMode.ReturnFire: return "ответный";
                default: return "не стрелять";
            }
        }

        private static string StanceLabel(StanceMode stance) => stance == StanceMode.Hold ? "держать" : "преследовать";

        private static string StateLabel(SoldierState state)
        {
            switch (state)
            {
                case SoldierState.Idle: return "ожидает";
                case SoldierState.Move: return "движение";
                case SoldierState.InCover: return "в укрытии";
                case SoldierState.Peek: return "выглядывает";
                case SoldierState.Fire: return "огонь";
                case SoldierState.Reload: return "перезарядка";
                case SoldierState.Suppressed: return "подавлен";
                case SoldierState.Retreat: return "отход";
                case SoldierState.Wounded: return "ранен";
                case SoldierState.Rescue: return "спасает";
                case SoldierState.Dead: return "убит";
                default: return state.ToString();
            }
        }
    }
}
