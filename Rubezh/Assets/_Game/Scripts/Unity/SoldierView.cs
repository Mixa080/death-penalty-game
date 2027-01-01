using Rubezh.Sim;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>
    /// Процедурная модель солдата: каска, разгрузка, руки, ноги и оружие.
    /// Без скелета и аниматора — поза и походка считаются из состояния симуляции.
    /// </summary>
    public sealed class SoldierView
    {
        private readonly Soldier _soldier;
        private readonly GameObject _root;
        private readonly Transform _visual;
        private readonly Transform _hips;
        private readonly Transform _torso;
        private readonly Transform _head;
        private readonly Transform _armLeft;
        private readonly Transform _armRight;
        private readonly Transform _legLeft;
        private readonly Transform _legRight;
        private readonly Transform _rifle;
        private readonly Transform _muzzle;
        private readonly GameObject _flash;
        private readonly Renderer[] _teamRenderers;

        private Vector3 _displayPosition;
        private Vector3 _lastPosition;
        private float _walkPhase;
        private float _speed;
        private float _flashTimer;
        private float _smoothFacing = 0f;
        private bool _hasFacing;

        public SoldierView(Soldier soldier, Transform parent)
        {
            _soldier = soldier;
            Material uniform = ProceduralMaterials.TeamUniform(soldier.Team);
            Material vest = ProceduralMaterials.Vest();
            Material helmet = ProceduralMaterials.TeamUniform(soldier.Team, true);
            Material skin = ProceduralMaterials.Skin();
            Material boot = ProceduralMaterials.Boot();
            Material accent = ProceduralMaterials.TeamAccent(soldier.Team);
            Material weapon = ProceduralMaterials.DarkMetal();

            _root = new GameObject($"Soldier_{soldier.Id}_{soldier.Name}");
            _root.transform.SetParent(parent, false);
            _root.transform.position = ToVector3(soldier.Position);
            _displayPosition = _root.transform.position;
            _lastPosition = _displayPosition;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(_root.transform, false);

            _hips = new GameObject("Hips").transform;
            _hips.SetParent(_visual, false);
            _hips.localPosition = new Vector3(0f, 0.9f, 0f);

            _torso = Part(PrimitiveType.Capsule, "Torso", _hips, new Vector3(0f, 0.22f, 0f),
                new Vector3(0.46f, 0.32f, 0.30f), uniform);
            Part(PrimitiveType.Cube, "Vest", _hips, new Vector3(0f, 0.20f, 0.04f),
                new Vector3(0.50f, 0.42f, 0.30f), vest);
            Part(PrimitiveType.Cube, "Backpack", _hips, new Vector3(0f, 0.26f, -0.23f),
                new Vector3(0.38f, 0.44f, 0.18f), vest);
            Part(PrimitiveType.Cube, "Team patch", _hips, new Vector3(-0.25f, 0.33f, 0.10f),
                new Vector3(0.09f, 0.12f, 0.04f), accent);

            _head = Part(PrimitiveType.Sphere, "Head", _hips, new Vector3(0f, 0.72f, 0f),
                new Vector3(0.34f, 0.36f, 0.34f), skin);
            Part(PrimitiveType.Sphere, "Helmet", _hips, new Vector3(0f, 0.83f, -0.01f),
                new Vector3(0.43f, 0.27f, 0.43f), helmet);
            Part(PrimitiveType.Cube, "Helmet band", _hips, new Vector3(0f, 0.80f, 0.16f),
                new Vector3(0.44f, 0.06f, 0.08f), accent);
            Part(PrimitiveType.Cube, "Goggles", _hips, new Vector3(0f, 0.75f, 0.17f),
                new Vector3(0.27f, 0.075f, 0.05f), weapon);

            _armLeft = Limb("Arm L", new Vector2(-0.28f, 0.38f), uniform, skin, -1f);
            _armRight = Limb("Arm R", new Vector2(0.28f, 0.38f), uniform, skin, 1f);

            _legLeft = Leg("Leg L", -0.14f, uniform, boot);
            _legRight = Leg("Leg R", 0.14f, uniform, boot);

            _rifle = new GameObject("Weapon").transform;
            _rifle.SetParent(_hips, false);
            _rifle.localPosition = new Vector3(0.19f, 0.38f, 0.25f);
            BuildWeapon(weapon);

            _flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _flash.name = "Muzzle flash";
            _flash.transform.SetParent(_rifle, false);
            _flash.transform.localPosition = new Vector3(0f, 0f, 0.95f);
            _flash.transform.localScale = Vector3.one * 0.18f;
            _flash.GetComponent<Renderer>().sharedMaterial = ProceduralMaterials.Unlit(new Color(1f, 0.78f, 0.3f));
            Object.Destroy(_flash.GetComponent<Collider>());
            _flash.SetActive(false);

            _muzzle = new GameObject("Muzzle").transform;
            _muzzle.SetParent(_rifle, false);
            _muzzle.localPosition = new Vector3(0f, 0f, 0.95f);

            BuildTeamRing();

            _teamRenderers = _root.GetComponentsInChildren<Renderer>();
        }

        /// <summary>Цветное кольцо под бойцом: сразу видно, где свои, а где чужие.</summary>
        private void BuildTeamRing()
        {
            Color color = _soldier.Team == Team.Blue
                ? new Color(0.25f, 0.55f, 1f, 0.34f)
                : new Color(1f, 0.32f, 0.24f, 0.34f);

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Team ring";
            ring.transform.SetParent(_root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            ring.transform.localScale = new Vector3(1.7f, 0.012f, 1.7f);
            Object.Destroy(ring.GetComponent<Collider>());
            var renderer = ring.GetComponent<Renderer>();
            renderer.sharedMaterial = ProceduralMaterials.UnlitTransparent(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public Soldier Soldier => _soldier;
        public Vector3 MuzzleWorld => _muzzle.position;

        public void Sync(float dt)
        {
            Vector3 target = ToVector3(_soldier.Position);
            _displayPosition = Vector3.Lerp(_displayPosition, target, 1f - Mathf.Exp(-22f * Mathf.Max(0.001f, dt)));
            _root.transform.position = _displayPosition;

            Vector3 delta = target - _lastPosition;
            _lastPosition = target;
            _speed = Mathf.Clamp(delta.magnitude / Mathf.Max(0.001f, dt), 0f, 8f);

            Vector3 facing = new Vector3(_soldier.Facing.X, 0f, _soldier.Facing.Y);
            if (facing.sqrMagnitude > 0.001f)
            {
                float targetYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                if (!_hasFacing)
                {
                    _smoothFacing = targetYaw;
                    _hasFacing = true;
                }
                else
                {
                    _smoothFacing = Mathf.LerpAngle(_smoothFacing, targetYaw, 1f - Mathf.Exp(-12f * Mathf.Max(0.001f, dt)));
                }
                _root.transform.rotation = Quaternion.Euler(0f, _smoothFacing, 0f);
            }

            bool dead = _soldier.IsDead;
            bool wounded = _soldier.IsWounded;
            bool moving = _speed > 0.35f && !dead && !wounded;
            bool crouch = _soldier.IsCrouched;
            bool prone = _soldier.IsProne;

            _visual.localPosition = dead || wounded || prone
                ? new Vector3(0f, 0.24f, 0f)
                : Vector3.zero;
            _visual.localRotation = dead || wounded || prone
                ? Quaternion.Euler(90f, _soldier.Id * 17f % 360f, 0f)
                : Quaternion.identity;
            _visual.localScale = crouch && !prone && !dead && !wounded ? new Vector3(1f, 0.84f, 1f) : Vector3.one;

            _walkPhase += _speed * dt * 3.1f;
            float swing = moving ? Mathf.Sin(_walkPhase) * 26f : 0f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.035f : 0f;
            _hips.localPosition = new Vector3(0f, 0.9f - bob, 0f);

            if (prone)
            {
                _legLeft.localRotation = Quaternion.Euler(0f, 0f, 0f);
                _legRight.localRotation = Quaternion.Euler(0f, 0f, 0f);
                _armLeft.localRotation = Quaternion.Euler(80f, 0f, 0f);
                _armRight.localRotation = Quaternion.Euler(80f, 0f, 0f);
            }
            else
            {
                _legLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
                _legRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                _armLeft.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
                _armRight.localRotation = Quaternion.Euler(swing * 0.55f - 20f, 0f, 0f);

                Soldier targetSoldier = _soldier.TargetSoldierId >= 0 ? null : null;
                if (!dead && !wounded && _soldier.TargetSoldierId >= 0)
                {
                    // Прицеливание: корпус и оружие разворачиваются в сторону цели.
                    _armRight.localRotation = Quaternion.Euler(-58f, 0f, 0f);
                    _armLeft.localRotation = Quaternion.Euler(-48f, 0f, 0f);
                }
            }

            _torso.localRotation = Quaternion.Euler(prone ? 0f : (crouch ? 10f : 0f), 0f, 0f);
            _rifle.localRotation = Quaternion.Euler(prone ? -80f : -4f, 0f, 0f);

            if (dead)
            {
                _rifle.gameObject.SetActive(false);
                _visual.localScale = Vector3.one;
            }
            else if (wounded)
            {
                _rifle.gameObject.SetActive(false);
                _visual.localScale = Vector3.one;
            }
            else
            {
                _rifle.gameObject.SetActive(true);
            }

            _flashTimer -= dt;
            if (_flashTimer <= 0f && _flash.activeSelf)
            {
                _flash.SetActive(false);
            }
        }

        public void Flash()
        {
            _flash.SetActive(true);
            _flashTimer = 0.055f;
        }

        public void SetVisible(bool visible)
        {
            _root.SetActive(visible);
        }

        private Transform Limb(string name, Vector2 shoulder, Material uniform, Material skin, float side)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_hips, false);
            pivot.localPosition = new Vector3(shoulder.x, shoulder.y, 0f);
            Part(PrimitiveType.Capsule, name + " upper", pivot, new Vector3(0f, -0.24f, 0f),
                new Vector3(0.14f, 0.28f, 0.14f), uniform);
            Part(PrimitiveType.Capsule, name + " fore", pivot, new Vector3(0f, -0.52f, 0.02f),
                new Vector3(0.12f, 0.26f, 0.12f), uniform);
            Part(PrimitiveType.Sphere, name + " hand", pivot, new Vector3(0f, -0.72f, 0.03f),
                Vector3.one * 0.12f, skin);
            return pivot;
        }

        private Transform Leg(string name, float x, Material uniform, Material boot)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_hips, false);
            pivot.localPosition = new Vector3(x, 0f, 0f);
            Part(PrimitiveType.Capsule, name + " thigh", pivot, new Vector3(0f, -0.22f, 0f),
                new Vector3(0.18f, 0.24f, 0.18f), uniform);
            Part(PrimitiveType.Capsule, name + " shin", pivot, new Vector3(0f, -0.50f, 0f),
                new Vector3(0.16f, 0.24f, 0.16f), uniform);
            Part(PrimitiveType.Cube, name + " boot", pivot, new Vector3(0f, -0.73f, 0.07f),
                new Vector3(0.21f, 0.15f, 0.38f), boot);
            return pivot;
        }

        private void BuildWeapon(Material material)
        {
            bool mg = _soldier.Weapon.Kind == WeaponKind.MachineGun;
            float length = mg ? 1.05f : 0.82f;
            Part(PrimitiveType.Cube, "Receiver", _rifle, Vector3.zero,
                new Vector3(mg ? 0.11f : 0.09f, mg ? 0.14f : 0.11f, length * 0.52f), material);
            Part(PrimitiveType.Cube, "Stock", _rifle, new Vector3(0f, -0.01f, -length * 0.38f),
                new Vector3(0.09f, 0.11f, length * 0.30f), material);
            Part(PrimitiveType.Cube, "Barrel", _rifle, new Vector3(0f, 0.01f, length * 0.48f),
                new Vector3(0.045f, 0.045f, length * 0.6f), material);
            Part(PrimitiveType.Cube, "Magazine", _rifle, new Vector3(0f, -0.16f, 0.08f),
                new Vector3(mg ? 0.14f : 0.08f, mg ? 0.26f : 0.18f, 0.10f), material);
            Part(PrimitiveType.Cube, "Grip", _rifle, new Vector3(0f, -0.11f, -0.08f),
                new Vector3(0.06f, 0.16f, 0.07f), material);
            if (mg)
            {
                Part(PrimitiveType.Cylinder, "Bipod", _rifle, new Vector3(0f, -0.22f, 0.42f),
                    new Vector3(0.025f, 0.2f, 0.025f), material, Quaternion.Euler(0f, 0f, 30f));
            }
        }

        private Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, Quaternion? localRotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            go.transform.localScale = localScale;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go.transform;
        }

        public static Vector3 ToVector3(Vec2 value) => new Vector3(value.X, 0f, value.Y);
    }
}
