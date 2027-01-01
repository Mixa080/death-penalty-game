using System.Collections.Generic;
using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>
    /// Управление игрока: выделение нескольких отрядов, группы 1–9, приказы
    /// точкой и протяжкой фронта, режимы огня и стойки.
    /// </summary>
    public sealed class SelectionController : MonoBehaviour
    {
        private const int ControlGroups = 9;

        private BattleSimulation _simulation;
        private BattleView _view;
        private RtsCameraController _camera;

        private readonly List<Squad> _selected = new List<Squad>(8);
        private readonly List<Squad>[] _groups = new List<Squad>[ControlGroups];

        // Выделение рамкой.
        private Vector2 _dragStart;
        private Vector2 _dragCurrent;
        private bool _dragging;
        private bool _dragMoved;

        // Приказ протяжкой: линия фронта.
        private Vector2 _orderStart;
        private Vector2 _orderCurrent;
        private bool _ordering;
        private bool _orderMoved;

        public Squad SelectedSquad => _selected.Count > 0 ? _selected[0] : null;
        public IReadOnlyList<Squad> SelectedSquads => _selected;
        public int SelectedCount => _selected.Count;
        public bool IsDraggingOrder => _ordering && _orderMoved;
        public Vector2 OrderStartScreen => _orderStart;
        public Vector2 OrderCurrentScreen => _orderCurrent;
        public bool InputEnabled = true;
        public PrototypeHUD Hud;

        public void Initialize(BattleSimulation simulation, BattleView view, RtsCameraController camera)
        {
            _simulation = simulation;
            _view = view;
            _camera = camera;
            for (int i = 0; i < ControlGroups; i++)
            {
                _groups[i] = new List<Squad>(8);
            }

            ClearSelection();
        }

        private void Update()
        {
            if (_simulation == null || !InputEnabled || GameMenu.UiBlocksInput)
            {
                return;
            }

            PruneSelection();
            HandleHotkeys();
            HandleSelection();
            HandleOrders();
        }

        private void PruneSelection()
        {
            for (int i = _selected.Count - 1; i >= 0; i--)
            {
                Squad squad = _selected[i];
                if (squad == null || _simulation.GetSquadSoldiers(squad, true).Count == 0)
                {
                    _selected.RemoveAt(i);
                }
            }

            for (int g = 0; g < ControlGroups; g++)
            {
                for (int i = _groups[g].Count - 1; i >= 0; i--)
                {
                    Squad squad = _groups[g][i];
                    if (squad == null || _simulation.GetSquadSoldiers(squad, true).Count == 0)
                    {
                        _groups[g].RemoveAt(i);
                    }
                }
            }

            RefreshHighlight();
        }

        private void HandleSelection()
        {
            if (InputCompat.LeftDown && !PointerOverHud())
            {
                _dragStart = InputCompat.MousePosition;
                _dragCurrent = _dragStart;
                _dragging = true;
                _dragMoved = false;
            }

            if (_dragging && InputCompat.LeftHeld)
            {
                _dragCurrent = InputCompat.MousePosition;
                if (Vector2.Distance(_dragStart, _dragCurrent) > 7f)
                {
                    _dragMoved = true;
                }
            }

            if (_dragging && InputCompat.LeftUp)
            {
                _dragCurrent = InputCompat.MousePosition;
                _dragging = false;
                bool additive = InputCompat.KeyHeld(InputCompat.GameKey.Shift);
                if (_dragMoved)
                {
                    SelectInRect(_dragStart, _dragCurrent, additive);
                }
                else
                {
                    Squad squad = FindSquadAtScreenPoint(InputCompat.MousePosition);
                    if (additive)
                    {
                        ToggleSquad(squad);
                    }
                    else
                    {
                        SetSelection(squad);
                    }
                }
            }
        }

        private void HandleOrders()
        {
            if (InputCompat.RightDown && !PointerOverHud())
            {
                _orderStart = InputCompat.MousePosition;
                _orderCurrent = _orderStart;
                _ordering = true;
                _orderMoved = false;
            }

            if (_ordering && InputCompat.RightHeld)
            {
                _orderCurrent = InputCompat.MousePosition;
                if (Vector2.Distance(_orderStart, _orderCurrent) > 16f)
                {
                    _orderMoved = true;
                }
            }

            if (_ordering && InputCompat.RightUp)
            {
                _orderCurrent = InputCompat.MousePosition;
                _ordering = false;
                if (_selected.Count == 0)
                {
                    return;
                }

                if (_orderMoved)
                {
                    IssueFrontOrder(_orderStart, _orderCurrent);
                }
                else
                {
                    IssuePointOrder(_orderCurrent);
                }
            }
        }

        private bool PointerOverHud()
        {
            return Hud != null && Hud.PointerOverHud(InputCompat.MousePosition);
        }

        private void HandleHotkeys()
        {
            if (InputCompat.KeyDown(InputCompat.GameKey.H) && _selected.Count > 0)
            {
                for (int i = 0; i < _selected.Count; i++)
                {
                    Squad squad = _selected[i];
                    _simulation.EnqueueCommand(SquadCommand.Hold(squad.Id, _simulation.GetSquadCentroid(squad)));
                }
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.X) && _selected.Count > 0)
            {
                for (int i = 0; i < _selected.Count; i++)
                {
                    Squad squad = _selected[i];
                    _simulation.EnqueueCommand(SquadCommand.Hold(squad.Id, _simulation.GetSquadCentroid(squad)));
                }
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.R) && _selected.Count > 0)
            {
                for (int i = 0; i < _selected.Count; i++)
                {
                    Squad squad = _selected[i];
                    Vec2 rear = squad.Team == Team.Blue ? _simulation.Map.BlueSpawn : _simulation.Map.RedSpawn;
                    _simulation.EnqueueCommand(SquadCommand.Retreat(squad.Id, rear));
                }
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.F))
            {
                for (int i = 0; i < _selected.Count; i++)
                {
                    Squad squad = _selected[i];
                    squad.FireMode = squad.FireMode == FireMode.Free
                        ? FireMode.ReturnFire
                        : squad.FireMode == FireMode.ReturnFire
                            ? FireMode.HoldFire
                            : FireMode.Free;
                }
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.T))
            {
                for (int i = 0; i < _selected.Count; i++)
                {
                    Squad squad = _selected[i];
                    squad.Stance = squad.Stance == StanceMode.Hold ? StanceMode.Pursue : StanceMode.Hold;
                }
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.Space) && _selected.Count > 0 && _camera != null)
            {
                Vec2 center = _simulation.GetSquadCentroid(_selected[0]);
                _camera.FocusOn(new Vector3(center.X, 0f, center.Y));
            }

            if (InputCompat.KeyDown(InputCompat.GameKey.Tab))
            {
                SelectNextSquad();
            }

            bool assigning = InputCompat.KeyHeld(InputCompat.GameKey.Ctrl);
            if (InputCompat.KeyDown(InputCompat.GameKey.One)) HandleGroupKey(0, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Two)) HandleGroupKey(1, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Three)) HandleGroupKey(2, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Four)) HandleGroupKey(3, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Five)) HandleGroupKey(4, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Six)) HandleGroupKey(5, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Seven)) HandleGroupKey(6, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Eight)) HandleGroupKey(7, assigning);
            if (InputCompat.KeyDown(InputCompat.GameKey.Nine)) HandleGroupKey(8, assigning);

            if (_view != null)
            {
                if (InputCompat.KeyDown(InputCompat.GameKey.F5)) _view.ShowCover = !_view.ShowCover;
                if (InputCompat.KeyDown(InputCompat.GameKey.F6)) _view.ShowPaths = !_view.ShowPaths;
                if (InputCompat.KeyDown(InputCompat.GameKey.F7)) _view.ShowLos = !_view.ShowLos;
            }
        }

        private void HandleGroupKey(int index, bool assign)
        {
            if (assign)
            {
                if (_selected.Count == 0)
                {
                    return;
                }

                _groups[index].Clear();
                _groups[index].AddRange(_selected);
                return;
            }

            if (_groups[index].Count > 0)
            {
                SetSelection(_groups[index]);
                return;
            }

            // Группа не задана — ведём себя как раньше: цифра выбирает отряд по порядку.
            SelectSquadByIndex(index);
        }

        private void IssuePointOrder(Vector2 screenPoint)
        {
            if (!TryGetGroundPoint(screenPoint, out Vector3 ground))
            {
                return;
            }

            Vec2 point = new Vec2(ground.x, ground.z);
            Soldier enemy = FindEnemyNear(point, 4f);
            bool attackMove = InputCompat.KeyHeld(InputCompat.GameKey.Shift);
            IssuePointOrderAt(point, enemy, attackMove);
        }

        /// <summary>Приказ в мировую точку (используется миникартой).</summary>
        public void IssueMoveOrderAtWorld(Vec2 point, bool attackMove)
        {
            if (_simulation == null || _selected.Count == 0)
            {
                return;
            }

            IssuePointOrderAt(point, FindEnemyNear(point, 4f), attackMove);
        }

        private void IssuePointOrderAt(Vec2 point, Soldier enemy, bool attackMove)
        {
            int count = _selected.Count;
            Vec2 right = Vec2.Right;
            if (_camera != null)
            {
                Quaternion rotation = Quaternion.Euler(0f, _camera.Yaw, 0f);
                Vector3 side = rotation * Vector3.right;
                right = new Vec2(side.x, side.z).Normalized;
            }

            for (int i = 0; i < count; i++)
            {
                Squad squad = _selected[i];
                Vec2 target = point;
                if (count > 1)
                {
                    float offset = (i - (count - 1) * 0.5f) * 9f;
                    target = point + right * offset;
                    if (_simulation.Map.NavGrid != null)
                    {
                        target = _simulation.Map.NavGrid.NearestWalkable(target);
                    }
                }

                if (enemy != null)
                {
                    _simulation.EnqueueCommand(SquadCommand.Attack(squad.Id, enemy.Id, enemy.Position));
                }
                else if (attackMove)
                {
                    _simulation.EnqueueCommand(SquadCommand.AttackMove(squad.Id, target));
                }
                else
                {
                    _simulation.EnqueueCommand(SquadCommand.Move(squad.Id, target));
                }
            }
        }

        private void IssueFrontOrder(Vector2 startScreen, Vector2 endScreen)
        {
            if (!TryGetGroundPoint(startScreen, out Vector3 start) ||
                !TryGetGroundPoint(endScreen, out Vector3 end))
            {
                return;
            }

            Vec2 a = new Vec2(start.x, start.z);
            Vec2 b = new Vec2(end.x, end.z);
            Vec2 delta = b - a;
            float length = delta.Magnitude;
            if (length < 4f)
            {
                IssuePointOrder(endScreen);
                return;
            }

            Vec2 right = delta / length;
            Vec2 center = (a + b) * 0.5f;
            bool attackMove = InputCompat.KeyHeld(InputCompat.GameKey.Shift);
            int count = _selected.Count;
            float segment = length / count;

            for (int i = 0; i < count; i++)
            {
                Squad squad = _selected[i];
                float t = count == 1 ? 0f : ((i + 0.5f) / count) - 0.5f;
                Vec2 squadCenter = center + right * (t * length);
                float halfWidth = count == 1 ? length * 0.5f : segment * 0.45f;
                _simulation.EnqueueCommand(SquadCommand.Front(squad.Id, squadCenter, right, halfWidth, attackMove));
            }
        }

        private Squad FindSquadAtScreenPoint(Vector2 screenPoint)
        {
            if (!TryGetGroundPoint(screenPoint, out Vector3 ground))
            {
                return null;
            }

            Vec2 point = new Vec2(ground.x, ground.z);
            Squad best = null;
            float bestDistance = 6f;
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                Squad squad = _simulation.Squads[i];
                if (squad.Team != _simulation.PlayerTeam)
                {
                    continue;
                }

                for (int s = 0; s < squad.SoldierIds.Count; s++)
                {
                    Soldier soldier = _simulation.GetSoldier(squad.SoldierIds[s]);
                    if (soldier == null || !soldier.IsAlive)
                    {
                        continue;
                    }

                    float distance = Vec2.Distance(point, soldier.Position);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = squad;
                    }
                }
            }

            return best;
        }

        private void SelectInRect(Vector2 a, Vector2 b, bool additive)
        {
            Camera camera = _camera != null ? _camera.GetComponent<Camera>() : Camera.main;
            if (camera == null)
            {
                return;
            }

            Rect rect = Rect.MinMaxRect(
                Mathf.Min(a.x, b.x),
                Mathf.Min(a.y, b.y),
                Mathf.Max(a.x, b.x),
                Mathf.Max(a.y, b.y));

            var found = new List<Squad>(8);
            for (int i = 0; i < _simulation.Soldiers.Count; i++)
            {
                Soldier soldier = _simulation.Soldiers[i];
                if (soldier.Team != _simulation.PlayerTeam || !soldier.IsAlive)
                {
                    continue;
                }

                Vector3 screen = camera.WorldToScreenPoint(new Vector3(soldier.Position.X, 1f, soldier.Position.Y));
                if (screen.z < 0f || !rect.Contains(new Vector2(screen.x, screen.y)))
                {
                    continue;
                }

                Squad squad = _simulation.GetSquad(soldier.SquadId);
                if (squad != null && !found.Contains(squad))
                {
                    found.Add(squad);
                }
            }

            if (additive)
            {
                for (int i = 0; i < found.Count; i++)
                {
                    if (!_selected.Contains(found[i]))
                    {
                        _selected.Add(found[i]);
                    }
                }

                RefreshHighlight();
            }
            else
            {
                SetSelection(found);
            }
        }

        private void SelectNextSquad()
        {
            var blueSquads = new List<Squad>();
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                if (_simulation.Squads[i].Team == _simulation.PlayerTeam && _simulation.GetSquadSoldiers(_simulation.Squads[i], true).Count > 0)
                {
                    blueSquads.Add(_simulation.Squads[i]);
                }
            }

            if (blueSquads.Count == 0)
            {
                return;
            }

            int current = _selected.Count == 0 ? -1 : blueSquads.IndexOf(_selected[0]);
            SetSelection(blueSquads[(current + 1) % blueSquads.Count]);
        }

        private void SelectSquadByIndex(int index)
        {
            var blueSquads = new List<Squad>();
            for (int i = 0; i < _simulation.Squads.Count; i++)
            {
                if (_simulation.Squads[i].Team == _simulation.PlayerTeam && _simulation.GetSquadSoldiers(_simulation.Squads[i], true).Count > 0)
                {
                    blueSquads.Add(_simulation.Squads[i]);
                }
            }

            if (index >= 0 && index < blueSquads.Count)
            {
                SetSelection(blueSquads[index]);
            }
        }

        public void SelectSquadById(int squadId)
        {
            if (_simulation == null)
            {
                return;
            }

            SetSelection(_simulation.GetSquad(squadId));
        }

        private void ToggleSquad(Squad squad)
        {
            if (squad == null)
            {
                return;
            }

            if (_selected.Contains(squad))
            {
                _selected.Remove(squad);
                RefreshHighlight();
            }
            else
            {
                _selected.Add(squad);
                RefreshHighlight();
                if (_selected.Count == 1)
                {
                    FocusOn(squad);
                }
            }
        }

        private void SetSelection(Squad squad)
        {
            _selected.Clear();
            if (squad != null)
            {
                _selected.Add(squad);
            }

            RefreshHighlight();
            if (squad != null)
            {
                FocusOn(squad);
            }
        }

        private void SetSelection(IReadOnlyList<Squad> squads)
        {
            _selected.Clear();
            for (int i = 0; i < squads.Count; i++)
            {
                if (squads[i] != null && !_selected.Contains(squads[i]))
                {
                    _selected.Add(squads[i]);
                }
            }

            RefreshHighlight();
            if (_selected.Count == 1)
            {
                FocusOn(_selected[0]);
            }
        }

        private void ClearSelection()
        {
            _selected.Clear();
            RefreshHighlight();
        }

        private void FocusOn(Squad squad)
        {
            if (squad == null || _camera == null)
            {
                return;
            }

            Vec2 center = _simulation.GetSquadCentroid(squad);
            _camera.FocusOn(new Vector3(center.X, 0f, center.Y));
        }

        private void RefreshHighlight()
        {
            if (_view != null)
            {
                _view.SetHighlightedSquad(_selected.Count > 0 ? _selected[0].Id : -1);
            }
        }

        private Soldier FindEnemyNear(Vec2 point, float radius)
        {
            Soldier best = null;
            float bestDistance = radius;
            for (int i = 0; i < _simulation.Soldiers.Count; i++)
            {
                Soldier soldier = _simulation.Soldiers[i];
                if (soldier.Team == Team.Blue || !soldier.IsAlive)
                {
                    continue;
                }

                float distance = Vec2.Distance(point, soldier.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = soldier;
                }
            }

            return best;
        }

        private bool TryGetGroundPoint(Vector2 screenPoint, out Vector3 point)
        {
            if (_camera != null)
            {
                return _camera.TryGetGroundPoint(screenPoint, out point);
            }

            point = Vector3.zero;
            return false;
        }

        private void OnGUI()
        {
            Camera camera = _camera != null ? _camera.GetComponent<Camera>() : Camera.main;
            if (camera == null)
            {
                return;
            }

            if (_dragging && _dragMoved)
            {
                float x = Mathf.Min(_dragStart.x, _dragCurrent.x);
                float y = Screen.height - Mathf.Max(_dragStart.y, _dragCurrent.y);
                float width = Mathf.Abs(_dragCurrent.x - _dragStart.x);
                float height = Mathf.Abs(_dragCurrent.y - _dragStart.y);
                GUI.color = new Color(0.2f, 0.8f, 1f, 0.18f);
                GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (IsDraggingOrder)
            {
                DrawWorldLine(camera, _orderStart, _orderCurrent, new Color(1f, 0.78f, 0.25f, 0.9f));
            }
        }

        private void DrawWorldLine(Camera camera, Vector2 a, Vector2 b, Color color)
        {
            if (!TryGetGroundPoint(a, out Vector3 start) || !TryGetGroundPoint(b, out Vector3 end))
            {
                return;
            }

            Vector3 screenA = camera.WorldToScreenPoint(start + Vector3.up * 0.4f);
            Vector3 screenB = camera.WorldToScreenPoint(end + Vector3.up * 0.4f);
            if (screenA.z < 0f || screenB.z < 0f)
            {
                return;
            }

            Color old = GUI.color;
            GUI.color = color;
            DrawLine(new Vector2(screenA.x, Screen.height - screenA.y),
                new Vector2(screenB.x, Screen.height - screenB.y), 2.5f);
            GUI.DrawTexture(new Rect(screenA.x - 3f, Screen.height - screenA.y - 3f, 6f, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(screenB.x - 3f, Screen.height - screenB.y - 3f, 6f, 6f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void DrawLine(Vector2 a, Vector2 b, float width)
        {
            Matrix4x4 old = GUI.matrix;
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float length = Vector2.Distance(a, b);
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, length, width), Texture2D.whiteTexture);
            GUI.matrix = old;
        }
    }
}
