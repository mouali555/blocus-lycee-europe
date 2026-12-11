using System.Linq;
using CoeurDePierre.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CoeurDePierre.EditorTools
{
    /// <summary>Menu « Cœur de Pierre > Créer la scène du duel » : crée Assets/Game/Duel.unity et la met en premier dans le build.</summary>
    public static class DuelSceneSetup
    {
        public const string ScenePath = "Assets/Game/Duel.unity";

        [MenuItem("Cœur de Pierre/Créer la scène du duel")]
        public static string Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera));
            cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>();
            c.orthographic = true;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.05f, 0.04f, 0.05f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.AddComponent<AudioListener>();

            new GameObject("Duel").AddComponent<BattleController>();
            new GameObject("Menu").AddComponent<MainMenu>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            return ScenePath;
        }
    }
}
