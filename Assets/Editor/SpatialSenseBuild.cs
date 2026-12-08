using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpatialSense;
public static class SpatialSenseBuild {
 [MenuItem("SpatialSense/Generate Main Scene")]
 public static void GenerateMainScene(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var cam=new GameObject("Main Camera");cam.tag="MainCamera";var c=cam.AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.015f,.03f,.05f);cam.transform.position=new Vector3(0,0,-10);
  new GameObject("SpatialSense App").AddComponent<SpatialSenseApp>();
  Directory.CreateDirectory("Assets/Scenes");const string path="Assets/Scenes/Main.unity";EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),path);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
 }
 public static void BuildAndroid(){
  GenerateMainScene();PlayerSettings.productName="SpatialSense";PlayerSettings.companyName="SpatialSense";PlayerSettings.applicationIdentifier="com.spatialsense.app";
  PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
  PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.runInBackground=true;EditorUserBuildSettings.buildAppBundle=false;
  string output=Environment.GetEnvironmentVariable("SPATIALSENSE_APK_PATH");if(string.IsNullOrEmpty(output))output="Build/SpatialSense.apk";Directory.CreateDirectory(Path.GetDirectoryName(output));
  var options=new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None};
  var report=BuildPipeline.BuildPlayer(options);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed: "+report.summary.result);
 }
}