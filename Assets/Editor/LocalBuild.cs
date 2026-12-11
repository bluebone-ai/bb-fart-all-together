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
