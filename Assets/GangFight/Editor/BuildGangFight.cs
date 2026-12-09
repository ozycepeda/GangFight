using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GangFight.Editor
{
    public static class BuildGangFight
    {
        private const string PlayScene = "Assets/GangFight/Scenes/Play.unity";
        private const string TrainingScene = "Assets/GangFight/Scenes/Training.unity";

        [MenuItem("GangFight/Abrir arena jugable")]
        public static void OpenArena()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(PlayScene);
        }

        [MenuItem("GangFight/Compilar/Linux para entrenamiento")]
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "builds/Linux/GangFight.x86_64", true);
        [MenuItem("GangFight/Compilar/macOS")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "builds/macOS/GangFight.app", false);
        [MenuItem("GangFight/Compilar/macOS para entrenamiento")]
        public static void MacTraining() => Build(BuildTarget.StandaloneOSX,
            // GF_BUILD permite compilar en otra carpeta mientras una corrida usa la de siempre.
            Environment.GetEnvironmentVariable("GF_BUILD") ?? "builds/macOS-training/GangFight.app", true);
        [MenuItem("GangFight/Compilar/Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "builds/Windows/GangFight.exe", false);

        // The browser build: only the Play scene, IL2CPP (the web has no Mono) and Brotli files that unpack themselves where
        // the server sends no Content-Encoding, like GitHub Pages. GF_WEB_QUICK=1 trades the wasm's speed for a faster build
        // while iterating. (Link-time optimization was left out: its single-threaded link ran over an hour.)
        [MenuItem("GangFight/Compilar/Web")]
        public static void Web()
        {
            const string destination = "builds/Web";
            var web = UnityEditor.Build.NamedBuildTarget.WebGL;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new InvalidOperationException("Instala el módulo Web Build Support.");
            bool quick = Environment.GetEnvironmentVariable("GF_WEB_QUICK") == "1";
            PlayerSettings.productName = "GangFight";
            PlayerSettings.companyName = "GangFight";
            PlayerSettings.SetScriptingBackend(web, ScriptingImplementation.IL2CPP);
            // IL2CPP cannot turn stripping off: Minimal leaves the game's and packages' code whole, and the engine keeps every
            // module, since the game adds components and builds meshes at runtime.
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Minimal);
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SetIl2CppCodeGeneration(web, quick ? UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize : UnityEditor.Build.Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetIl2CppCompilerConfiguration(web, Il2CppCompilerConfiguration.Release);
            EditorUserBuildSettings.SetPlatformSettings(BuildPipeline.GetBuildTargetName(BuildTarget.WebGL), "CodeOptimization", quick ? "BuildTimes" : "RuntimeSpeed");
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.WebGL.maximumMemorySize = 4096;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            if (Directory.Exists(destination))
                Directory.Delete(destination, true);
            var request = new BuildPlayerOptions
            {
                target = BuildTarget.WebGL,
                scenes = new[] { PlayScene },
                locationPathName = destination,
                options = BuildOptions.StrictMode
            };
            BuildReport result = BuildPipeline.BuildPlayer(request);
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"La compilación web terminó con {result.summary.result}.");
            FillWindow(Path.Combine(destination, "index.html"));
            Debug.Log($"GANGFIGHT_BUILD_OK {destination} {(quick ? "rápida" : "final")}");
        }

        // Unity's Default page shows the game in a 960x600 box on white. This one fills the window on the game's dark
        // background, and draws one pixel per CSS pixel (?dpr=2 asks for Retina sharpness): the GPU sets the web's frame
        // rate, and the coliseo ran at half speed at 1.5.
        private static void FillWindow(string page)
        {
            string html = File.ReadAllText(page);
            string Replace(string text, string from, string to) =>
                text.Contains(from) ? text.Replace(from, to) : throw new InvalidOperationException($"La plantilla web cambió: falta «{from}».");
            html = Replace(html, "<title>Unity Web Player | GangFight</title>", "<title>GangFight</title>");
            html = Replace(html, "</head>", "  <style>html, body { background: #1F1F20; overflow: hidden }</style>\n  </head>");
            html = Replace(html, "canvas.style.width = \"960px\";\n        canvas.style.height = \"600px\";",
                "document.querySelector(\"#unity-container\").className = \"unity-mobile\";\n        canvas.className = \"unity-mobile\";\n" +
                "        var asked = parseFloat(new URLSearchParams(location.search).get(\"dpr\"));\n" +
                "        config.devicePixelRatio = asked > 0 ? asked : 1;");
            File.WriteAllText(page, html);
        }

        private static void Build(BuildTarget target, string destination, bool training)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"Instala el módulo de compilación para {target}.");
            PlayerSettings.productName = "GangFight";
            PlayerSettings.companyName = "GangFight";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // Runtime-created primitive meshes and physics components must be available in player builds.
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
            if (target == BuildTarget.StandaloneOSX)
                PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 1);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var request = new BuildPlayerOptions
            {
                target = target,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                scenes = training ? new[] { TrainingScene, PlayScene } : new[] { PlayScene, TrainingScene },
                locationPathName = destination,
                options = BuildOptions.StrictMode
            };
            BuildReport result = BuildPipeline.BuildPlayer(request);
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"La compilación de {target} terminó con {result.summary.result}.");
            Debug.Log($"GANGFIGHT_BUILD_OK {destination}");
        }
    }
}
