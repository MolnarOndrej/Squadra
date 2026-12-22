using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Plays every scene of the project for a few seconds in a headless editor. For each it writes down the
    /// errors and exceptions logged and the objects with a missing script, and saves a picture.
    /// <c>python Checks/check.py scenes</c> starts it and prints its report. It presses nothing, so it
    /// shows that a scene starts and draws, not that it plays right.
    /// </summary>
    static class SceneSmokeCheck
    {
        const string OutputArgument = "-smokeOutput";
        const double SecondsPerScene = 3;
        const int FewestFrames = 30;
        const double SecondsToChangeMode = 60;
        const int Width = 1920;
        const int Height = 1080;

        static readonly StringBuilder report = new StringBuilder();
        // What the scene being played has logged and lacks, each once with how often it came up.
        static readonly Dictionary<string, int> problems = new Dictionary<string, int>();
        static readonly Dictionary<string, int> warnings = new Dictionary<string, int>();
        static readonly HashSet<string> missingScripts = new HashSet<string>();

        static string output;
        static string[] scenes;
        static int current;
        static int failedScenes;
        static double phaseStarted;
        static int firstFrame;
        static int framesPlayed;
        static Phase phase;
        static Camera camera;
        static RenderTexture screen;

        enum Phase { Entering, Playing, Leaving }

        static string SceneName => Path.GetFileNameWithoutExtension(scenes[current]);

        static double PhaseSeconds => EditorApplication.timeSinceStartup - phaseStarted;

        /// <summary>Entry point for <c>-executeMethod</c>. Ends the editor: 0 when every scene is clean, 1 when not.</summary>
        public static void Run()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError("Squadra: the scene smoke check ends the editor when it is done, so it only runs in batch mode.");
                return;
            }

            string[] arguments = Environment.GetCommandLineArgs();
            output = arguments[Array.IndexOf(arguments, OutputArgument) + 1];

            // The check lives in static fields, which a domain reload on entering Play Mode would clear.
            if (!EditorSettings.enterPlayModeOptionsEnabled
                || !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload))
            {
                report.AppendLine("Not run: the check needs Play Mode to start without a domain reload (Project Settings > Editor).");
                Finish(1);
                return;
            }

            scenes = AssetDatabase.FindAssets("t:Scene", new[] { ProjectFolders.Root })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            // Otherwise a shader seen for the first time is still a placeholder in the picture.
            ShaderUtil.allowAsyncCompilation = false;
            SetScreenSize();
            Application.logMessageReceived += Note;
            EditorApplication.update += Step;
            Enter();
        }

        // Without a Game view the game is laid out for a 640x480 screen, and no public call changes that. One
        // that is never shown is enough to set the size, and leaves the user's list of Game view sizes alone.
        static void SetScreenSize()
        {
            Type gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            PropertyInfo size = gameView?.GetProperty("targetSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (size == null) report.AppendLine("The screen size could not be set, so the pictures are stretched: this Unity's GameView has no targetSize.");
            else size.SetValue(ScriptableObject.CreateInstance(gameView), new Vector2(Width, Height));
        }

        static void Enter()
        {
            problems.Clear();
            warnings.Clear();
            missingScripts.Clear();
            framesPlayed = 0;
            StartPhase(Phase.Entering);
            EditorSceneManager.OpenScene(scenes[current]);
            FindMissingScripts();
            EditorApplication.EnterPlaymode();
        }

        static void StartPhase(Phase next)
        {
            phase = next;
            phaseStarted = EditorApplication.timeSinceStartup;
        }

        static void Step()
        {
            try
            {
                // Silent for whoever is at the machine. EditorUtility.audioMasterMute would be saved as a
                // preference, and an editor the user has open shares those.
                if (EditorApplication.isPlaying) AudioListener.volume = 0f;

                switch (phase)
                {
                    case Phase.Entering when EditorApplication.isPlaying:
                        firstFrame = Time.frameCount;
                        ShowOnScreen();
                        StartPhase(Phase.Playing);
                        break;

                    case Phase.Playing when PhaseSeconds >= SecondsPerScene && Time.frameCount - firstFrame >= FewestFrames:
                        framesPlayed = Time.frameCount - firstFrame;
                        FindMissingScripts();
                        TakePicture();
                        StartPhase(Phase.Leaving);
                        EditorApplication.ExitPlaymode();
                        break;

                    case Phase.Leaving when !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying:
                        EndScene();
                        break;

                    default:
                        if (PhaseSeconds < SecondsToChangeMode) break;
                        report.AppendLine(SceneName + ": FAILED, stuck while " + phase.ToString().ToLowerInvariant() + "; the scenes after it were not played");
                        AppendFindings();
                        Finish(1);
                        break;
                }
            }
            catch (Exception exception)
            {
                report.AppendLine(SceneName + ": FAILED, the check itself threw: " + exception);
                Finish(1);
            }
        }

        static void EndScene()
        {
            bool clean = problems.Count == 0 && missingScripts.Count == 0;
            if (!clean) failedScenes++;
            report.AppendLine(SceneName + ": " + (clean ? "ok" : "FAILED") + ", " + framesPlayed + " frames");
            AppendFindings();

            current++;
            if (current < scenes.Length) Enter();
            else Finish(failedScenes == 0 ? 0 : 1);
        }

        static void AppendFindings()
        {
            foreach (string path in missingScripts) report.AppendLine("  missing script: " + path);
            foreach (KeyValuePair<string, int> problem in problems) report.AppendLine("  " + problem.Value + "x " + problem.Key);
            foreach (KeyValuePair<string, int> warning in warnings) report.AppendLine("  " + warning.Value + "x " + warning.Key);
        }

        static void Finish(int exitCode)
        {
            File.WriteAllText(Path.Combine(output, "report.txt"), report.ToString());
            EditorApplication.Exit(exitCode);
        }

        static void Note(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;
            // Unity's own search index throws while a headless editor starts; the game has no part in it.
            if (stackTrace.Contains("UnityEditor.Search.SearchDatabase")) return;
            // The Game view of SetScreenSize, which misses the window it was never shown in.
            if (stackTrace.Contains("UnityEditor.GameView.OnPlayModeStateChanged")) return;

            string text = type + ": " + message.Trim().Replace("\n", "\n    ");
            string source = stackTrace.Split('\n').FirstOrDefault(line => line.Contains("Assets/Squadra"));
            if (source != null) text += "\n    " + source.Trim();

            Dictionary<string, int> found = type == LogType.Warning ? warnings : problems;
            found[text] = found.TryGetValue(text, out int count) ? count + 1 : 1;
        }

        static void FindMissingScripts()
        {
            foreach (GameObject candidate in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(candidate) == 0) continue;

                string path = candidate.name;
                for (Transform parent = candidate.transform.parent; parent != null; parent = parent.parent)
                    path = parent.name + "/" + path;
                missingScripts.Add(path);
            }
        }

        // The camera draws into a texture all the while the scene plays, so the game fits its view to that size.
        static void ShowOnScreen()
        {
            camera = Camera.main != null ? Camera.main : Camera.allCameras.FirstOrDefault();
            if (camera == null) return;

            screen = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = screen;
        }

        static void TakePicture()
        {
            if (camera == null)
            {
                problems["No camera to take a picture with"] = 1;
                return;
            }

            // The render pipeline draws the UI only for a camera that draws to a screen. It is drawn once the
            // whole stack is done, since the cameras stacked on this one would cover it.
            void DrawUI(ScriptableRenderContext context, List<Camera> rendered)
            {
                if (!rendered.Contains(camera)) return;

                var commands = new CommandBuffer();
                commands.SetRenderTarget(screen);
                context.ExecuteCommandBuffer(commands);
                commands.Release();
                context.DrawUIOverlay(camera);
                context.Submit();
            }

            RenderPipelineManager.endContextRendering += DrawUI;
            camera.Render();
            RenderPipelineManager.endContextRendering -= DrawUI;
            camera.targetTexture = null;

            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture.active = screen;
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(output, SceneName + ".png"), picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            UnityEngine.Object.DestroyImmediate(screen);
        }
    }
}
