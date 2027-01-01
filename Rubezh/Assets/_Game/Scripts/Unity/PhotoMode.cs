using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>
    /// Снимает набор кадров из игры: удобно проверять визуал без ручного запуска.
    /// Включается аргументом командной строки -shots.
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        private struct Pose
        {
            public Vector3 Pivot;
            public float Yaw;
            public float Pitch;
            public float Distance;
            public string Name;

            public Pose(float x, float z, float yaw, float pitch, float distance, string name)
            {
                Pivot = new Vector3(x, 0f, z);
                Yaw = yaw;
                Pitch = pitch;
                Distance = distance;
                Name = name;
            }
        }

        private static readonly Pose[] Poses =
        {
            new Pose(300f, 810f, 0f, 12f, 280f, "01_square_wide"),
            new Pose(300f, 810f, -35f, 22f, 270f, "02_square_three_quarter"),
            new Pose(300f, 895f, 0f, 16f, 170f, "03_derzhprom"),
            new Pose(456f, 792f, 0f, 35f, 110f, "04_university_main"),
            new Pose(144f, 792f, 0f, 35f, 110f, "05_university_north"),
            new Pose(300f, 800f, 0f, 82f, 280f, "06_top"),
            new Pose(300f, 830f, 0f, 6f, 80f, "07_low")
        };

        private string _folder;

        private void Start()
        {
            bool enabledByArgs = false;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-shots") enabledByArgs = true;
            }

            if (!enabledByArgs)
            {
                enabled = false;
                return;
            }

            _folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "shots");
            Directory.CreateDirectory(_folder);
            StartCoroutine(CaptureAll());
        }

        private IEnumerator CaptureAll()
        {
            yield return new WaitForSeconds(2.5f);
            BattleRunner runner = FindFirstObjectByType<BattleRunner>();
            if (runner == null || runner.CameraController == null)
            {
                Debug.LogError("PhotoMode: no battle runner");
                yield break;
            }

            for (int i = 0; i < Poses.Length; i++)
            {
                Pose pose = Poses[i];
                RtsCameraController camera = runner.CameraController;
                camera.InputEnabled = false;
                camera.Pivot = pose.Pivot;
                camera.Yaw = pose.Yaw;
                camera.Pitch = pose.Pitch;
                camera.Distance = pose.Distance;
                camera.FocusOn(pose.Pivot);
                yield return new WaitForSeconds(0.6f);
                yield return new WaitForEndOfFrame();
                Capture(pose.Name);
                yield return new WaitForSeconds(0.4f);
            }
        }

        private void Capture(string name)
        {
            StartCoroutine(CaptureNextFrame(name));
        }

        private IEnumerator CaptureNextFrame(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
            Debug.Log("PhotoMode captured " + name);
        }
    }
}
