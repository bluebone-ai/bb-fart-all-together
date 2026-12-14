using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class LocalBuild
{
    private const string Menu = "Assets/_Game/Scenes/MainMenu.unity";
    private const string Gameplay = "Assets/_Game/Scenes/Gameplay.unity";

    [MenuItem("Fart Squad/Build macOS")]
    public static void Build()
    {
        Configure();
        EnsureFxMaterials();
        Directory.CreateDirectory("Builds");
        BuildReport report = BuildPipeline.BuildPlayer(new[] { Menu, Gameplay },
            "Builds/Fart All Together.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log($"Local macOS build complete ({report.summary.totalSize / 1048576f:F1} MB)");
    }

    // WebGL build for the Wira web app: wasm, gzip with a JS decompression fallback, cached data and plain
    // file names (the page loads Build/farttogether.*). Output folder: FART_WEBGL_DIR, default Builds/WebGL.
    // Switch the active target with SwitchToWebGL in its own batch run before calling BuildWebGL.
    public static void SwitchToWebGL()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        Debug.Log("Active build target: " + EditorUserBuildSettings.activeBuildTarget);
    }

    public static void SwitchToMac()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
        Debug.Log("Active build target: " + EditorUserBuildSettings.activeBuildTarget);
    }

    [MenuItem("Fart Squad/Build WebGL")]
    public static void BuildWebGL()
    {
        Configure();
        EnsureFxMaterials();
        PlayerSettings.WebGL.linkerTarget = WebGLLinkerTarget.Wasm;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
        PlayerSettings.SplashScreen.backgroundColor = new Color32(64, 170, 240, 255);
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
        // ASTC makes this editor crash while loading the scenes for the build; keep the default format.
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.Generic;

        string output = System.Environment.GetEnvironmentVariable("FART_WEBGL_DIR");
        output = Path.GetFullPath(string.IsNullOrWhiteSpace(output) ? "Builds/WebGL" : output);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Menu, Gameplay },
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log($"WebGL build complete ({report.summary.totalSize / 1048576f:F1} MB) -> {output}");
    }

    // Particle materials for ParticleFx (colours from the original M_Puff / M_Foam / M_Droplet / M_Confetti).
    // They sit in Resources so the particle shader ships with the build.
    [MenuItem("Fart Squad/Create Particle Materials")]
    public static void EnsureFxMaterials()
    {
        const string folder = "Assets/Resources/Fx";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Resources", "Fx");
        Shader shader = Shader.Find("Particles/Standard Surface");
        CreateFxMaterial(folder + "/Puff.mat", shader, new Color(.6f, .86f, .26f), 0f);
        CreateFxMaterial(folder + "/Foam.mat", shader, new Color(.93f, .98f, 1f), .25f);
        CreateFxMaterial(folder + "/Droplet.mat", shader, new Color(.75f, .92f, 1f), .25f);
        CreateFxMaterial(folder + "/Confetti.mat", shader, Color.white, .25f);
        AssetDatabase.SaveAssets();
    }

    private static void CreateFxMaterial(string path, Shader shader, Color color, float gloss)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.color = color;
        material.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(material);
    }

    public static void Configure()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Menu, true),
            new EditorBuildSettingsScene(Gameplay, true),
        };

        PlayerSettings.companyName = "Local";
        PlayerSettings.productName = "Fart All Together";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "local.fartsquad.recovery");
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 810;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.runInBackground = true;
        EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXArchitecture", "ARM64");

        AssetDatabase.SaveAssets();
    }

}
