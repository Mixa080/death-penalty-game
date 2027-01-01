// Минимальные заглушки Unity API только для проверки компиляции вне редактора.
// Они не участвуют в сборке игры.
using System;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static void Destroy(Object obj) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object => new T[0];
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject != null ? gameObject.transform : null;
        public T GetComponent<T>() where T : Component => gameObject != null ? gameObject.GetComponent<T>() : null;
    }

    public class Behaviour : Component
    {
        public bool enabled;
    }
    public class MonoBehaviour : Behaviour
    {
        protected void StartCoroutine(System.Collections.IEnumerator routine) { }
        protected void StopCoroutine(System.Collections.IEnumerator routine) { }
    }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public sealed class GameObject : Object
    {
        public Transform transform { get; } = new Transform();
        public string tag;
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject();
        public T AddComponent<T>() where T : Component, new()
        {
            var component = new T { gameObject = this };
            return component;
        }
        public T GetComponent<T>() where T : Component => null;
        public T[] GetComponentsInChildren<T>() where T : Component => new T[0];
        public void SetActive(bool active) { }
        public bool activeSelf => true;
        public bool isStatic;
    }

    public sealed class Transform : Object
    {
        public GameObject gameObject { get; internal set; }
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale;
        public Quaternion rotation;
        public Quaternion localRotation;
        public Vector3 forward => Vector3.forward;
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public void SetParent(Transform parent) { }
    }

    public struct Vector2
    {
        public float x;
        public float y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0f, 0f);
        public static float Distance(Vector2 a, Vector2 b) => 0f;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => this;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
    }

    public struct Quaternion
    {
        public static Quaternion identity => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => new Quaternion();
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => new Quaternion();
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color red => new Color(1f, 0f, 0f);
        public static Color green => new Color(0f, 1f, 0f);
        public static Color blue => new Color(0f, 0f, 1f);
        public static Color cyan => new Color(0f, 1f, 1f);
        public static Color magenta => new Color(1f, 0f, 1f);
        public static Color yellow => new Color(1f, 1f, 0f);
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color a, float b) => new Color(a.r * b, a.g * b, a.b * b, a.a * b);
        public static Color operator *(float b, Color a) => a * b;
        public float maxColorComponent => r > g ? (r > b ? r : b) : (g > b ? g : b);
        public Color linear => this;
    }

    public static class Mathf
    {
        public const float PI = 3.1415927f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public static float Clamp(float value, float min, float max) => value;
        public static int Clamp(int value, int min, int max) => value < min ? min : (value > max ? max : value);
        public static float Clamp01(float value) => value;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Abs(float value) => MathF.Abs(value);
        public static int FloorToInt(float value) => (int)value;
        public static int CeilToInt(float value) => (int)value;
        public static int RoundToInt(float value) => (int)MathF.Round(value);
        public static float Cos(float value) => MathF.Cos(value);
        public static float Sin(float value) => MathF.Sin(value);
        public static float Atan(float value) => MathF.Atan(value);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float value) => MathF.Sqrt(value);
        public static float Exp(float value) => MathF.Exp(value);
        public static float Pow(float value, float power) => MathF.Pow(value, power);
        public static float Sign(float value) => MathF.Sign(value);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpAngle(float a, float b, float t) => a;
        public static float PerlinNoise(float x, float y) => 0.5f;
    }

    public static class Random
    {
        public static float value => 0.5f;
        public static Vector3 insideUnitSphere => Vector3.zero;
        public static float Range(float min, float max) => min;
        public static int Range(int min, int max) => min;
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Vector2 center => new Vector2(x + width * 0.5f, y + height * 0.5f);
        public float xMin => x;
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;
        public bool Contains(Vector2 point) => false;
        public static Rect MinMaxRect(float xmin, float ymin, float xmax, float ymax) => new Rect(xmin, ymin, xmax - xmin, ymax - ymin);
    }

    public sealed class Texture2D : Object
    {
        public static Texture2D whiteTexture { get; } = new Texture2D();
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public int anisoLevel;
        public int width;
        public int height;
        public Texture2D() { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear) { }
        public void SetPixels(Color[] pixels) { }
        public Color[] GetPixels() => new Color[0];
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public bool LoadImage(byte[] data) => true;
    }

    public sealed class Shader : Object
    {
        public static Shader Find(string name) => new Shader();
    }

    public sealed class Material : Object
    {
        public Color color;
        public Texture2D mainTexture;
        public int renderQueue;
        public bool enableInstancing;
        public MaterialGlobalIlluminationFlags globalIlluminationFlags;
        public Material(Shader shader) { }
        public Material(Material source) { }
        public bool HasProperty(string name) => false;
        public void SetColor(string name, Color value) { }
        public void SetFloat(string name, float value) { }
        public void SetTexture(string name, Texture2D value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetTextureScale(string name, Vector2 value) { }
        public void EnableKeyword(string keyword) { }
    }

    public class Renderer : Component
    {
        public Material sharedMaterial;
        public Material material;
        public Material[] sharedMaterials;
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode;
        public bool receiveShadows;
        public UnityEngine.Rendering.LightProbeUsage lightProbeUsage;
        public UnityEngine.Rendering.ReflectionProbeUsage reflectionProbeUsage;
    }

    public sealed class Collider : Component { }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public sealed class Camera : Behaviour
    {
        public static Camera main { get; set; }
        public float fieldOfView;
        public float nearClipPlane;
        public float farClipPlane;
        public bool allowHDR;
        public Color backgroundColor;
        public CameraClearFlags clearFlags;
        public Ray ScreenPointToRay(Vector2 screenPoint) => new Ray();
        public Vector3 WorldToScreenPoint(Vector3 position) => position;
    }

    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }

    public sealed class Light : Behaviour
    {
        public LightType type;
        public float intensity;
        public float range;
        public float spotAngle;
        public float shadowStrength;
        public float shadowBias;
        public float shadowNormalBias;
        public float shadowNearPlane;
        public LightShadows shadows;
        public Color color;
    }

    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }

    public static class RenderSettings
    {
        public static Color ambientLight;
        public static Material skybox;
        public static Light sun;
        public static UnityEngine.Rendering.AmbientMode ambientMode;
        public static float ambientIntensity;
        public static bool fog;
        public static Color fogColor;
        public static float fogDensity;
        public static FogMode fogMode;
        public static float reflectionIntensity;
        public static int defaultReflectionResolution;
        public static UnityEngine.Rendering.DefaultReflectionMode defaultReflectionMode;
    }

    public struct Ray
    {
        public Vector3 GetPoint(float distance) => Vector3.zero;
    }

    public struct Plane
    {
        public Plane(Vector3 normal, Vector3 point) { }
        public bool Raycast(Ray ray, out float enter) { enter = 0f; return false; }
    }

    public class LineRenderer : Renderer
    {
        public bool useWorldSpace;
        public bool loop;
        public float widthMultiplier;
        public int numCapVertices;
        public Material material;
        public int positionCount;
        public Color startColor;
        public Color endColor;
        public void SetPosition(int index, Vector3 position) { }
    }

    public enum KeyCode
    {
        None, W, A, S, D, Q, E, H, R, F, G, T, X, LeftShift, LeftControl, Space, Escape, Tab,
        Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        F1, F2, F3, F5, F6, F7
    }

    public static class Input
    {
        public static Vector3 mousePosition;
        public static Vector2 mouseScrollDelta;
        public static bool GetMouseButtonDown(int button) => false;
        public static bool GetMouseButtonUp(int button) => false;
        public static bool GetMouseButton(int button) => false;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKey(KeyCode key) => false;
        public static float GetAxisRaw(string axis) => 0f;
    }

    public static class Time
    {
        public static float deltaTime;
        public static float unscaledDeltaTime;
        public static float time;
    }

    public static class Screen
    {
        public static int width;
        public static int height;
    }

    public static class Gizmos
    {
        public static Color color;
        public static void DrawCube(Vector3 center, Vector3 size) { }
        public static void DrawLine(Vector3 from, Vector3 to) { }
        public static void DrawWireSphere(Vector3 center, float radius) { }
    }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }

    public enum TextAnchor
    {
        UpperLeft, UpperCenter, UpperRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        LowerLeft, LowerCenter, LowerRight
    }

    public sealed class GUIStyleState
    {
        public Color textColor;
    }

    public sealed class GUIStyle
    {
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public bool wordWrap;
        public bool richText;
        public float fixedHeight;
        public GUIStyleState normal = new GUIStyleState();
        public GUIStyleState hover = new GUIStyleState();
        public static GUIStyle none => new GUIStyle();
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
    }

    public sealed class GUISkin
    {
        public GUIStyle label = new GUIStyle();
        public GUIStyle box = new GUIStyle();
        public GUIStyle button = new GUIStyle();
        public GUIStyle textField = new GUIStyle();
    }

    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public static class GUI
    {
        public static GUISkin skin = new GUISkin();
        public static Color color;
        public static int depth;
        public static Matrix4x4 matrix;
        public static void Box(Rect rect, GUIContent content, GUIStyle style) { }
        public static void Box(Rect rect, string text) { }
        public static void Label(Rect rect, string text) { }
        public static void Label(Rect rect, string text, GUIStyle style) { }
        public static bool Button(Rect rect, string text) => false;
        public static bool Button(Rect rect, string text, GUIStyle style) => false;
        public static bool Button(Rect rect, GUIContent content, GUIStyle style) => false;
        public static string TextField(Rect rect, string text) => text;
        public static void DrawTexture(Rect rect, Texture2D texture) { }
        public static void DrawTexture(Rect rect, Texture2D texture, ScaleMode scaleMode, bool alphaBlend) { }
    }

    public struct Matrix4x4
    {
        public static Matrix4x4 identity => new Matrix4x4();
    }

    public static class GUIUtility
    {
        public static void RotateAroundPivot(float angle, Vector2 pivotPoint) { }
    }

    public sealed class GUIContent
    {
        public static GUIContent none => new GUIContent();
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute
    {
        public string menuName;
        public string fileName;
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class RequireComponent : Attribute
    {
        public RequireComponent(Type type) { }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RangeAttribute : Attribute
    {
        public RangeAttribute(float min, float max) { }
    }

    public enum RuntimeInitializeLoadType { BeforeSceneLoad, AfterSceneLoad, BeforeSplashScreen, SubsystemRegistration, AfterAssembliesLoaded }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public int buildIndex;
    }

    public static class SceneManager
    {
        public static Scene GetActiveScene() => new Scene();
        public static void LoadScene(int buildIndex) { }
        public static void LoadScene(string sceneName) { }
    }
}

namespace UnityEditor
{
    using UnityEngine;
    using UnityEngine.SceneManagement;

    public sealed class SceneAsset : Object { }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : Object => null;
        public static bool IsValidFolder(string path) => true;
        public static string CreateFolder(string parent, string name) => string.Empty;
        public static void SaveAssets() { }
    }

    public static class EditorUtility
    {
        public static bool DisplayDialog(string title, string message, string ok, string cancel) => true;
    }

    public static class Selection
    {
        public static GameObject activeGameObject;
    }

    public sealed class EditorBuildSettingsScene
    {
        public string path;
        public bool enabled;
        public EditorBuildSettingsScene(string path, bool enabled) { this.path = path; this.enabled = enabled; }
    }

    public static class EditorBuildSettings
    {
        public static EditorBuildSettingsScene[] scenes = Array.Empty<EditorBuildSettingsScene>();
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute
    {
        public MenuItem(string itemName, bool isValidateFunction, int priority) { }
    }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;

    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => new Scene();
        public static bool SaveScene(Scene scene, string path) => true;
        public static Scene OpenScene(string path) => new Scene();
    }

    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
}


namespace UnityEngine.InputSystem
{
    public enum Key
    {
        None, W, A, S, D, Q, E, H, R, F, G, T, X, LeftShift, LeftCtrl, Space, Escape, Tab,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
        F1, F2, F3, F5, F6, F7
    }

    public sealed class KeyControl
    {
        public bool wasPressedThisFrame;
        public bool isPressed;
    }

    public sealed class ButtonControl
    {
        public bool wasPressedThisFrame;
        public bool wasReleasedThisFrame;
        public bool isPressed;
    }

    public struct Vector2Control
    {
        public Vector2 ReadValue() => Vector2.zero;
    }

    public sealed class Mouse
    {
        public static Mouse current;
        public Vector2Control position;
        public Vector2Control scroll;
        public Vector2Control delta;
        public ButtonControl leftButton = new ButtonControl();
        public ButtonControl rightButton = new ButtonControl();
        public ButtonControl middleButton = new ButtonControl();
    }

    public sealed class Keyboard
    {
        public static Keyboard current;
        public KeyControl this[Key key] => new KeyControl();
    }
}

// ---- Дополнения 2026-01: меню, миникарта, флаг захвата, погода, рендер ----
namespace UnityEngine
{
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum MaterialGlobalIlluminationFlags { None, RealtimeEmissive, BakedEmissive, AnyEmissive }

    public static class Application
    {
        public static int targetFrameRate;
        public static string dataPath => string.Empty;
        public static string streamingAssetsPath => string.Empty;
        public static bool isPlaying => true;
        public static void Quit() { }
    }

    public static class QualitySettings
    {
        public static int vSyncCount;
        public static int antiAliasing;
        public static int shadowCascades;
        public static float shadowDistance;
        public static ShadowResolution shadowResolution;
        public static ColorSpace activeColorSpace;
    }

    public static class ScreenCapture
    {
        public static void CaptureScreenshot(string filename) { }
    }

    public class ParticleSystem : Component
    {
        public struct MinMaxCurve
        {
            public MinMaxCurve(float constant) { }
            public MinMaxCurve(float min, float max) { }
        }

        public sealed class MainModule
        {
            public bool loop;
            public MinMaxCurve startLifetime;
            public MinMaxCurve startSpeed;
            public MinMaxCurve startSize;
            public Color startColor;
            public ParticleSystemSimulationSpace simulationSpace;
            public int maxParticles;
            public float gravityModifier;
        }

        public sealed class EmissionModule { public float rateOverTime; }

        public sealed class ShapeModule
        {
            public ParticleSystemShapeType shapeType;
            public Vector3 scale;
        }

        public sealed class VelocityOverLifetimeModule
        {
            public bool enabled;
            public ParticleSystemSimulationSpace space;
            public MinMaxCurve x;
            public MinMaxCurve y;
            public MinMaxCurve z;
        }

        public sealed class NoiseModule
        {
            public bool enabled;
            public float strength;
            public float frequency;
            public float scrollSpeed;
        }

        public MainModule main => new MainModule();
        public EmissionModule emission => new EmissionModule();
        public ShapeModule shape => new ShapeModule();
        public VelocityOverLifetimeModule velocityOverLifetime => new VelocityOverLifetimeModule();
        public NoiseModule noise => new NoiseModule();

        public void Play() { }
        public void Stop() { }
    }

    public class ParticleSystemRenderer : Renderer
    {
        public ParticleSystemRenderMode renderMode;
        public float sortingFudge;
    }

    public enum ParticleSystemRenderMode { Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh }
    public enum ParticleSystemSimulationSpace { Local, World, Custom }
    public enum ParticleSystemShapeType { Box, Sphere, Cone }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum CullMode { Off, Front, Back }
    public enum ReflectionProbeUsage { Off, BlendProbes, BlendProbesAndSkybox, Simple }
    public enum LightProbeUsage { Off, BlendProbes, UseDefault }
    public enum AmbientMode { Skybox, Trilight, Flat }

    public static class DynamicGI
    {
        public static void UpdateEnvironment() { }
    }
}

namespace UnityEngine.Rendering.Universal
{
}

// ---- Дополнения 2026-01 (2): mesh, URP post-processing, частицы, misc ----
namespace UnityEngine
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum MeshTopology { Triangles, Quads, Lines, LineStrip, Points }
    public enum FogMode { Linear, Exponential, ExponentialSquared }
    public enum ColorSpace { Gamma, Linear }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public struct Bounds
    {
        public Vector3 center;
        public Vector3 size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public void Encapsulate(Bounds bounds) { }
    }

    public sealed class Mesh : Object
    {
        public IndexFormat indexFormat;
        public Bounds bounds;
        public int subMeshCount;
        public void SetVertices(System.Collections.Generic.List<Vector3> vertices) { }
        public void SetVertices(Vector3[] vertices) { }
        public void SetNormals(System.Collections.Generic.List<Vector3> normals) { }
        public void SetNormals(Vector3[] normals) { }
        public void SetUVs(int channel, System.Collections.Generic.List<Vector2> uvs) { }
        public void SetUVs(int channel, Vector2[] uvs) { }
        public void SetIndices(int[] indices, MeshTopology topology, int submesh, bool calculateBounds) { }
        public void SetTriangles(System.Collections.Generic.List<int> triangles, int submesh) { }
        public void SetTriangles(System.Collections.Generic.List<int> triangles, int submesh, bool calculateBounds) { }
        public void SetTriangles(int[] triangles, int submesh) { }
        public void SetTriangles(int[] triangles, int submesh, bool calculateBounds) { }
        public void RecalculateBounds() { }
        public uint GetIndexCount(int submesh) => 0;
    }

    public sealed class MeshFilter : Component
    {
        public Mesh sharedMesh;
    }

    public class MeshRenderer : Renderer { }

    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction
    {
        public WaitForSeconds(float seconds) { }
    }
    public sealed class WaitForEndOfFrame : YieldInstruction { }
}

namespace UnityEngine.Rendering
{
    public enum DefaultReflectionMode { Skybox, Custom }
}

namespace UnityEngine.Rendering.Universal
{
    using UnityEngine;

    public enum TonemappingMode { None, Neutral, ACES, Custom }
    public enum FilmGrainLookup { Thin1, Thin2, Medium1, Medium2, Medium3, Large1, Large2 }
    public enum AntialiasingMode { None, FXAA, SMAA, TAA }

    public class VolumeParameter<T>
    {
        public T value;
        public void Override(T value) { this.value = value; }
    }

    public class VolumeComponent : ScriptableObject { }

    public class Tonemapping : VolumeComponent { public VolumeParameter<TonemappingMode> mode = new VolumeParameter<TonemappingMode>(); }
    public class Bloom : VolumeComponent
    {
        public VolumeParameter<float> threshold = new VolumeParameter<float>();
        public VolumeParameter<float> intensity = new VolumeParameter<float>();
        public VolumeParameter<float> scatter = new VolumeParameter<float>();
    }
    public class ColorAdjustments : VolumeComponent
    {
        public VolumeParameter<float> postExposure = new VolumeParameter<float>();
        public VolumeParameter<float> contrast = new VolumeParameter<float>();
        public VolumeParameter<float> saturation = new VolumeParameter<float>();
    }
    public class WhiteBalance : VolumeComponent
    {
        public VolumeParameter<float> temperature = new VolumeParameter<float>();
        public VolumeParameter<float> tint = new VolumeParameter<float>();
    }
    public class Vignette : VolumeComponent
    {
        public VolumeParameter<float> intensity = new VolumeParameter<float>();
        public VolumeParameter<float> smoothness = new VolumeParameter<float>();
    }
    public class FilmGrain : VolumeComponent
    {
        public VolumeParameter<FilmGrainLookup> type = new VolumeParameter<FilmGrainLookup>();
        public VolumeParameter<float> intensity = new VolumeParameter<float>();
        public VolumeParameter<float> response = new VolumeParameter<float>();
    }
    public class ShadowsMidtonesHighlights : VolumeComponent
    {
        public VolumeParameter<Vector4> shadows = new VolumeParameter<Vector4>();
        public VolumeParameter<Vector4> midtones = new VolumeParameter<Vector4>();
        public VolumeParameter<Vector4> highlights = new VolumeParameter<Vector4>();
    }

    public sealed class VolumeProfile : ScriptableObject
    {
        public T Add<T>() where T : VolumeComponent, new() => new T();
        public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
    }

    public sealed class Volume : MonoBehaviour
    {
        public bool isGlobal;
        public float priority;
        public VolumeProfile profile;
    }

    public sealed class UniversalAdditionalCameraData
    {
        public bool renderPostProcessing;
        public AntialiasingMode antialiasing;
    }

    public static class UniversalCameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => new UniversalAdditionalCameraData();
    }
}

// ---- Дополнения 2026-01 (3) ----
namespace UnityEngine
{
    public static class JsonUtility
    {
        public static T FromJson<T>(string json) => default;
        public static string ToJson(object obj) => string.Empty;
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
        public static Object Load(string path) => null;
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string htmlString, out Color color) { color = default; return true; }
        public static string ToHtmlStringRGB(Color c) => "FFFFFF";
        public static string ToHtmlStringRGBA(Color c) => "FFFFFFFF";
    }
}

namespace UnityEngine.Rendering
{
    public enum BlendMode { Zero = 0, One = 1, SrcAlpha = 5, OneMinusSrcAlpha = 10 }
    public enum RenderQueue { Background = 1000, Geometry = 2000, AlphaTest = 2450, Transparent = 3000, Overlay = 4000 }
}

