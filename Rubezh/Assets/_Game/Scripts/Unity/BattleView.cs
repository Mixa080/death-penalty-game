using System.Collections.Generic;
using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>Строит и обновляет визуальное представление боя из чистой симуляции.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        public bool ShowCover;
        public bool ShowPaths;
        public bool ShowLos;

        private BattleSimulation _simulation;
        private Transform _worldRoot;
        private Transform _unitsRoot;
        private KharkivEnvironment _environment;
        private CombatFx _fx;
        private readonly Dictionary<int, SoldierView> _soldierViews = new Dictionary<int, SoldierView>();
        private LineRenderer _captureRing;
        private LineRenderer _captureRingInner;
        private LineRenderer _squadMarker;
        // Флаг точки захвата: поднимается по прогрессу, цвет — сторона-лидер.
        private Renderer _zoneRenderer;
        private Renderer _beamRenderer;
        private Material _zoneMaterial;
        private Material _beamMaterial;
        private LineRenderer _progressArc;
        private Transform _flagRoot;
        private Transform _flagCloth;
        private Material _flagMaterial;
        private Vector3 _captureCenter;
        private int _highlightedSquadId = -1;
        private GameObject _coverDebugRoot;
        private readonly Dictionary<int, LineRenderer> _pathLines = new Dictionary<int, LineRenderer>();
        private readonly Dictionary<int, LineRenderer> _losLines = new Dictionary<int, LineRenderer>();

        public void Initialize(BattleSimulation simulation)
        {
            _simulation = simulation;
            BuildWorld();
            for (int i = 0; i < simulation.Soldiers.Count; i++)
            {
                Soldier soldier = simulation.Soldiers[i];
                _soldierViews[soldier.Id] = new SoldierView(soldier, _unitsRoot);
            }

            BuildCaptureRing();
            BuildSquadMarker();
            BuildCoverDebug();
            _fx = gameObject.AddComponent<CombatFx>();
            Sync();
        }

        public void Sync()
        {
            if (_simulation == null)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.08f);
            for (int i = 0; i < _simulation.Soldiers.Count; i++)
            {
                Soldier soldier = _simulation.Soldiers[i];
                if (_soldierViews.TryGetValue(soldier.Id, out SoldierView view))
                {
                    view.Sync(dt);
                }
            }

            if (_coverDebugRoot != null)
            {
                _coverDebugRoot.SetActive(ShowCover);
            }

            SyncDebugLines();
            UpdateCaptureVisual();
            UpdateSquadMarker();
        }

        public void ProcessEvents(IReadOnlyList<SimEvent> events)
        {
            if (events == null) return;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                switch (e.Type)
                {
                    case SimEventType.Shot:
                    {
                        if (!_soldierViews.TryGetValue(e.SoldierId, out SoldierView shooter)) break;
                        Vector3 from = shooter.MuzzleWorld;
                        Vector3 to;
                        Soldier target = _simulation.GetSoldier(e.TargetId);
                        if (target != null)
                        {
                            to = SoldierView.ToVector3(target.Position) + Vector3.up * 1.15f;
                        }
                        else
                        {
                            to = from + SoldierView.ToVector3(shooter.Soldier.Facing) * 25f;
                        }
                        Color color = e.Team == Team.Blue
                            ? new Color(1f, 0.78f, 0.35f, 0.9f)
                            : new Color(1f, 0.45f, 0.22f, 0.9f);
                        _fx.Tracer(from, to, color);
                        shooter.Flash();
                        break;
                    }
                    case SimEventType.Hit:
                        _fx.Blood(new Vector3(e.Position.X, 1.0f, e.Position.Y));
                        break;
                    case SimEventType.Wounded:
                        _fx.Blood(new Vector3(e.Position.X, 0.7f, e.Position.Y));
                        break;
                    case SimEventType.Died:
                        _fx.Blood(new Vector3(e.Position.X, 0.5f, e.Position.Y));
                        break;
                    case SimEventType.Explosion:
                        _fx.Explosion(new Vector3(e.Position.X, 0.6f, e.Position.Y));
                        break;
                }
            }
        }

        public void SetHighlightedSquad(int squadId)
        {
            _highlightedSquadId = squadId;
        }

        public void SetSoldierVisibility(int soldierId, bool visible)
        {
            if (_soldierViews.TryGetValue(soldierId, out SoldierView view))
            {
                view.SetVisible(visible);
            }
        }

        private void BuildWorld()
        {
            if (_worldRoot != null)
            {
                Destroy(_worldRoot.gameObject);
            }

            _worldRoot = new GameObject("Rubezh World").transform;
            _worldRoot.SetParent(transform, false);
            _unitsRoot = new GameObject("Units").transform;
            _unitsRoot.SetParent(_worldRoot, false);

            _environment = new KharkivEnvironment();
            _environment.Build(_simulation, _worldRoot);
        }

        private void BuildCaptureRing()
        {
            var ringObject = new GameObject("Capture Ring");
            ringObject.transform.SetParent(_worldRoot, false);
            Vector3 center = new Vector3(_simulation.Capture.Position.X, 0f, _simulation.Capture.Position.Y);
            ringObject.transform.position = center + Vector3.up * 0.12f;
            _captureRing = ringObject.AddComponent<LineRenderer>();
            _captureRing.useWorldSpace = false;
            _captureRing.loop = true;
            _captureRing.widthMultiplier = 0.34f;
            _captureRing.numCapVertices = 4;
            _captureRing.material = ProceduralMaterials.Unlit(new Color(0.9f, 0.75f, 0.25f, 0.9f));
            _captureRing.positionCount = 96;
            for (int i = 0; i < 96; i++)
            {
                float angle = i / 96f * Mathf.PI * 2f;
                _captureRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * _simulation.Capture.Radius,
                    0f, Mathf.Sin(angle) * _simulation.Capture.Radius));
            }

            var innerObject = new GameObject("Capture Inner");
            innerObject.transform.SetParent(_worldRoot, false);
            innerObject.transform.position = center + Vector3.up * 0.13f;
            _captureRingInner = innerObject.AddComponent<LineRenderer>();
            _captureRingInner.useWorldSpace = false;
            _captureRingInner.loop = true;
            _captureRingInner.widthMultiplier = 0.08f;
            _captureRingInner.material = ProceduralMaterials.Unlit(new Color(0.95f, 0.9f, 0.65f, 0.55f));
            _captureRingInner.positionCount = 96;
            for (int i = 0; i < 96; i++)
            {
                float angle = i / 96f * Mathf.PI * 2f;
                _captureRingInner.SetPosition(i, new Vector3(Mathf.Cos(angle) * (_simulation.Capture.Radius - 0.8f),
                    0f, Mathf.Sin(angle) * (_simulation.Capture.Radius - 0.8f)));
            }

            BuildCaptureBeacon(center);
            BuildCaptureFlag(center);
        }

        /// <summary>Флагшток с флагом: флаг поднимается по мере захвата, цвет — сторона-лидер.</summary>
        private void BuildCaptureFlag(Vector3 center)
        {
            _captureCenter = center;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Capture Flag Pole";
            pole.transform.SetParent(_worldRoot, false);
            pole.transform.position = center + Vector3.up * 5f;
            pole.transform.localScale = new Vector3(0.14f, 5f, 0.14f);
            Object.Destroy(pole.GetComponent<Collider>());
            pole.GetComponent<Renderer>().sharedMaterial = ProceduralMaterials.Unlit(new Color(0.25f, 0.26f, 0.28f));

            _flagRoot = new GameObject("Capture Flag").transform;
            _flagRoot.SetParent(_worldRoot, false);
            _flagRoot.position = center;

            var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloth.name = "Capture Flag Cloth";
            cloth.transform.SetParent(_flagRoot, false);
            cloth.transform.localScale = new Vector3(2.4f, 1.4f, 0.06f);
            Object.Destroy(cloth.GetComponent<Collider>());
            var clothRenderer = cloth.GetComponent<Renderer>();
            _flagMaterial = ProceduralMaterials.Unlit(new Color(0.7f, 0.7f, 0.7f));
            clothRenderer.sharedMaterial = _flagMaterial;
            clothRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flagCloth = cloth.transform;

            var arcObject = new GameObject("Capture Progress Arc");
            arcObject.transform.SetParent(_worldRoot, false);
            arcObject.transform.position = center + Vector3.up * 0.16f;
            _progressArc = arcObject.AddComponent<LineRenderer>();
            _progressArc.useWorldSpace = false;
            _progressArc.loop = false;
            _progressArc.widthMultiplier = 0.5f;
            _progressArc.numCapVertices = 4;
            _progressArc.material = ProceduralMaterials.Unlit(new Color(1f, 1f, 1f, 0.95f));
            _progressArc.positionCount = 0;
        }

        /// <summary>Заливка зоны и световой столб: точку захвата видно из любого ракурса.</summary>
        private void BuildCaptureBeacon(Vector3 center)
        {
            float radius = _simulation.Capture.Radius;

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Capture Zone";
            disc.transform.SetParent(_worldRoot, false);
            disc.transform.position = center + Vector3.up * 0.09f;
            disc.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            Object.Destroy(disc.GetComponent<Collider>());
            var discRenderer = disc.GetComponent<Renderer>();
            _zoneMaterial = ProceduralMaterials.UnlitTransparent(new Color(0.98f, 0.80f, 0.26f, 0.30f));
            discRenderer.sharedMaterial = _zoneMaterial;
            _zoneRenderer = discRenderer;
            discRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            discRenderer.receiveShadows = false;

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Capture Beam";
            beam.transform.SetParent(_worldRoot, false);
            beam.transform.position = center + Vector3.up * 45f;
            beam.transform.localScale = new Vector3(2.4f, 45f, 2.4f);
            Object.Destroy(beam.GetComponent<Collider>());
            var beamRenderer = beam.GetComponent<Renderer>();
            _beamMaterial = ProceduralMaterials.UnlitTransparent(new Color(1f, 0.88f, 0.45f, 0.22f));
            beamRenderer.sharedMaterial = _beamMaterial;
            _beamRenderer = beamRenderer;
            beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;
        }

        private void BuildSquadMarker()
        {
            var markerObject = new GameObject("Squad Marker");
            markerObject.transform.SetParent(_worldRoot, false);
            _squadMarker = markerObject.AddComponent<LineRenderer>();
            _squadMarker.useWorldSpace = false;
            _squadMarker.loop = true;
            _squadMarker.widthMultiplier = 0.28f;
            _squadMarker.numCapVertices = 4;
            _squadMarker.material = ProceduralMaterials.Unlit(new Color(1f, 0.82f, 0.1f, 0.95f));
            _squadMarker.positionCount = 64;
            for (int i = 0; i < 64; i++)
            {
                float angle = i / 64f * Mathf.PI * 2f;
                _squadMarker.SetPosition(i, new Vector3(Mathf.Cos(angle) * 3.1f, 0f, Mathf.Sin(angle) * 3.1f));
            }

            markerObject.SetActive(false);
        }

        private void BuildCoverDebug()
        {
            _coverDebugRoot = new GameObject("Cover Debug");
            _coverDebugRoot.transform.SetParent(_worldRoot, false);
            var mesh = new MeshBuilder(2);
            for (int i = 0; i < _simulation.Map.CoverPoints.Count; i++)
            {
                CoverPoint point = _simulation.Map.CoverPoints[i];
                int submesh = point.Height == CoverHeight.High ? 1 : 0;
                float y = 0.16f;
                float s = 0.22f;
                Vector3 a = new Vector3(point.Position.X - s, y, point.Position.Y);
                Vector3 b = new Vector3(point.Position.X, y, point.Position.Y - s);
                Vector3 c = new Vector3(point.Position.X + s, y, point.Position.Y);
                Vector3 d = new Vector3(point.Position.X, y, point.Position.Y + s);
                mesh.AddQuad(submesh, a, b, c, d, Vector3.up,
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }

            mesh.Build("Cover points", _coverDebugRoot.transform, new[]
            {
                ProceduralMaterials.Unlit(new Color(1f, 0.80f, 0.12f, 0.7f)),
                ProceduralMaterials.Unlit(new Color(0.1f, 0.9f, 1f, 0.7f))
            }, false);
            _coverDebugRoot.SetActive(false);
        }

        private void SyncDebugLines()
        {
            for (int i = 0; i < _simulation.Soldiers.Count; i++)
            {
                Soldier soldier = _simulation.Soldiers[i];

                if (!_pathLines.TryGetValue(soldier.Id, out LineRenderer pathLine))
                {
                    pathLine = CreateDebugLine($"Path_{soldier.Id}", new Color(0.1f, 0.85f, 1f, 0.9f));
                    _pathLines[soldier.Id] = pathLine;
                }

                if (ShowPaths && soldier.IsAlive && soldier.HasPath && soldier.PathIndex < soldier.Path.Count)
                {
                    pathLine.positionCount = soldier.Path.Count - soldier.PathIndex + 1;
                    pathLine.SetPosition(0, new Vector3(soldier.Position.X, 0.22f, soldier.Position.Y));
                    for (int p = soldier.PathIndex; p < soldier.Path.Count; p++)
                    {
                        pathLine.SetPosition(p - soldier.PathIndex + 1, new Vector3(soldier.Path[p].X, 0.22f, soldier.Path[p].Y));
                    }

                    pathLine.gameObject.SetActive(true);
                }
                else
                {
                    pathLine.gameObject.SetActive(false);
                }

                if (!_losLines.TryGetValue(soldier.Id, out LineRenderer losLine))
                {
                    losLine = CreateDebugLine($"LOS_{soldier.Id}", Color.white);
                    losLine.positionCount = 2;
                    _losLines[soldier.Id] = losLine;
                }

                Soldier target = _simulation.GetSoldier(soldier.TargetSoldierId);
                if (ShowLos && soldier.IsAlive && target != null)
                {
                    bool visible = _simulation.IsVisibleTo(soldier, target);
                    Color color = visible ? new Color(0.2f, 1f, 0.4f, 0.9f) : new Color(1f, 0.25f, 0.2f, 0.9f);
                    losLine.startColor = color;
                    losLine.endColor = color;
                    losLine.SetPosition(0, new Vector3(soldier.Position.X, 1.1f, soldier.Position.Y));
                    losLine.SetPosition(1, new Vector3(target.Position.X, 1.1f, target.Position.Y));
                    losLine.gameObject.SetActive(true);
                }
                else
                {
                    losLine.gameObject.SetActive(false);
                }
            }
        }

        private LineRenderer CreateDebugLine(string name, Color color)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(_worldRoot, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 0.07f;
            line.material = ProceduralMaterials.Unlit(color);
            line.startColor = color;
            line.endColor = color;
            line.positionCount = 0;
            lineObject.SetActive(false);
            return line;
        }

        private void UpdateCaptureVisual()
        {
            if (_captureRing == null) return;
            CaptureState capture = _simulation.Capture;
            Color ownerColor = capture.Owner == Team.Blue
                ? new Color(0.16f, 0.48f, 1f)
                : capture.Owner == Team.Red
                    ? new Color(1f, 0.22f, 0.14f)
                    : new Color(0.88f, 0.78f, 0.3f);
            float pulse = 0.85f + Mathf.Sin(Time.time * 2.4f) * 0.15f;
            bool contested = capture.BluePresence > 0 && capture.RedPresence > 0;
            if (contested)
            {
                pulse = 0.7f + Mathf.Sin(Time.time * 9f) * 0.3f;
            }

            _captureRing.startColor = ownerColor * pulse;
            _captureRing.endColor = ownerColor * pulse;
            _captureRingInner.startColor = new Color(ownerColor.r, ownerColor.g, ownerColor.b, 0.55f);
            _captureRingInner.endColor = new Color(ownerColor.r, ownerColor.g, ownerColor.b, 0.55f);

            // Заливка зоны и столб — цвет владельца.
            if (_zoneMaterial != null)
            {
                _zoneMaterial.color = new Color(ownerColor.r, ownerColor.g, ownerColor.b, contested ? 0.42f : 0.30f);
            }

            if (_beamMaterial != null)
            {
                _beamMaterial.color = new Color(ownerColor.r, ownerColor.g, ownerColor.b, 0.22f);
            }

            // Лидер захвата: чей контроль больше по модулю.
            float control = capture.NormalizedControl;
            float progress = Mathf.Abs(control);
            Team leader = control > 0.001f ? Team.Blue : control < -0.001f ? Team.Red : capture.Owner;
            Color leaderColor = leader == Team.Blue
                ? new Color(0.25f, 0.55f, 1f)
                : leader == Team.Red
                    ? new Color(1f, 0.30f, 0.20f)
                    : new Color(0.75f, 0.75f, 0.75f);

            // Флаг: поднимается по прогрессу, развевается.
            if (_flagCloth != null)
            {
                float height = capture.Owner != Team.None ? 8.6f : 1.6f + progress * 7f;
                _flagCloth.localPosition = new Vector3(1.25f, height, 0f);
                _flagCloth.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 3f) * 18f, Mathf.Sin(Time.time * 2.2f) * 6f);
                if (_flagMaterial != null)
                {
                    _flagMaterial.color = leaderColor;
                }
            }

            // Дуга прогресса по земле вокруг точки.
            if (_progressArc != null)
            {
                if (progress < 0.02f)
                {
                    _progressArc.positionCount = 0;
                }
                else
                {
                    const int segments = 40;
                    _progressArc.positionCount = segments + 1;
                    _progressArc.startColor = leaderColor;
                    _progressArc.endColor = leaderColor;
                    float radius = capture.Radius + 1.6f;
                    float sweep = progress * Mathf.PI * 2f;
                    for (int i = 0; i <= segments; i++)
                    {
                        float angle = -Mathf.PI * 0.5f + sweep * (i / (float)segments);
                        _progressArc.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
                    }
                }
            }
        }

        private void UpdateSquadMarker()
        {
            if (_squadMarker == null) return;
            if (_highlightedSquadId < 0)
            {
                _squadMarker.gameObject.SetActive(false);
                return;
            }

            Squad squad = _simulation.GetSquad(_highlightedSquadId);
            if (squad == null || _simulation.GetSquadSoldiers(squad, true).Count == 0)
            {
                _squadMarker.gameObject.SetActive(false);
                return;
            }

            Vec2 center = _simulation.GetSquadCentroid(squad);
            _squadMarker.transform.position = new Vector3(center.X, 0.14f, center.Y);
            _squadMarker.gameObject.SetActive(true);
        }

        private void OnDrawGizmos()
        {
            if (_simulation == null) return;
            if (ShowCover)
            {
                for (int i = 0; i < _simulation.Map.CoverPoints.Count; i++)
                {
                    CoverPoint point = _simulation.Map.CoverPoints[i];
                    Gizmos.color = point.Height == CoverHeight.High
                        ? new Color(0.1f, 0.9f, 1f, 0.65f)
                        : new Color(1f, 0.85f, 0.15f, 0.65f);
                    Gizmos.DrawCube(new Vector3(point.Position.X, 0.18f, point.Position.Y), Vector3.one * 0.22f);
                }
            }
        }
    }
}
