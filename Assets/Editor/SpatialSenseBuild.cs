using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;
using SpatialSense.Scanner3D;

public static class SpatialSenseBuild
{
    [MenuItem("SpatialSense/Generate Scanner Scene")]
    public static void GenerateScannerScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        new GameObject("AR Session").AddComponent<ARSession>();

        GameObject originObject = new GameObject("XR Origin");
        XROrigin origin = originObject.AddComponent<XROrigin>();
        GameObject offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originObject.transform, false);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(offset.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        cameraObject.AddComponent<ARCameraManager>();
        cameraObject.AddComponent<ARCameraBackground>();
        origin.Camera = camera;
        origin.CameraFloorOffsetObject = offset;

        originObject.AddComponent<ARPlaneManager>();
        originObject.AddComponent<ARPointCloudManager>();
        originObject.AddComponent<ARRaycastManager>();

        new GameObject("SpatialSense Scanner").AddComponent<PointCloudScanner>();
        new GameObject("Scanner HUD").AddComponent<ScannerHUD>();

        Directory.CreateDirectory("Assets/Scenes");
        string scenePath = "Assets/Scenes/Scanner3D.unity";
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        Debug.Log("SpatialSense Scanner3D scene generated.");
    }

    public static void BuildAndroid()
    {
        GenerateScannerScene();
        PlayerSettings.productName = "SpatialSense";
        PlayerSettings.companyName = "SpatialSense";
        PlayerSettings.applicationIdentifier = "com.spatialsense.app";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        EditorUserBuildSettings.buildAppBundle = false;

        string output = Environment.GetEnvironmentVariable("SPATIALSENSE_APK_PATH");
        if (string.IsNullOrEmpty(output)) output = "Build/SpatialSense.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(output));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Scanner3D.unity" },
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Android build failed: " + report.summary.result);
    }
}
