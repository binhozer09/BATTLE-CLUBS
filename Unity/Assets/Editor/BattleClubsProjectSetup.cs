#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using BattleClubs;
public static class BattleClubsProjectSetup {
 public static void GenerateForCI(){
  Directory.CreateDirectory("Assets/Scenes");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var root=new GameObject("BATTLE CLUBS GAME");root.AddComponent<BattleClubsGame>();
  EditorSceneManager.SaveScene(scene,"Assets/Scenes/BattleClubs.unity");
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/BattleClubs.unity",true)};
  AssetDatabase.SaveAssets();
 }
 [MenuItem("Battle Clubs/Generate Mobile Scene")]
 public static void Generate(){
  GenerateForCI();
  if(!Application.isBatchMode)EditorUtility.DisplayDialog("Battle Clubs","Cena mobile criada. Aperte Play para testar.","OK");
 }
 [InitializeOnLoadMethod] static void FirstOpen(){
  EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlaying && !File.Exists("Assets/Scenes/BattleClubs.unity"))Generate();};
 }
}
#endif
