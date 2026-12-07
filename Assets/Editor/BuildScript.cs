using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    private const string IconPath = "Assets/Sprites/UIs/iconebrunasbrew.png";
    private const string OutputExe = "Builds/Windows/Bruna's Brew.exe";
    private const string OutputWebGL = "Builds/WebGL";
    private const string ProductName = "Bruna's Brew";

    [MenuItem("Build/Configurar Icone e Gerar Build Windows")]
    public static void BuildWindows()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerSettings.productName = ProductName;

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            Texture2D[] standaloneIcons = Enumerable.Repeat(icon, Mathf.Max(1, sizes.Length)).ToArray();
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildScript] Ícone aplicado: " + IconPath);
        }
        else
        {
            Debug.LogWarning("[BuildScript] Ícone não encontrado em: " + IconPath);
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        Directory.CreateDirectory(Path.GetDirectoryName(OutputExe));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputExe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[BuildScript] Build falhou: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[BuildScript] Build Windows concluída com sucesso em: " + OutputExe);
    }

    [MenuItem("Build/Gerar Build WebGL (itch.io)")]
    public static void BuildWebGL()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerSettings.productName = ProductName;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.template = "PROJECT:ItchIO";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        Directory.CreateDirectory(OutputWebGL);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputWebGL,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[BuildScript] Build WebGL falhou: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[BuildScript] Build WebGL concluída com sucesso em: " + OutputWebGL);
    }
}
