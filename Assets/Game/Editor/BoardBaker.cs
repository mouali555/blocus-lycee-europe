using System.IO;
using CoeurDePierre.Presentation.Art;
using UnityEditor;
using UnityEngine;

namespace CoeurDePierre.EditorTools
{
    /// <summary>
    /// Peint en haute définition le fond du menu et le fond de chaque plateau, et les enregistre en PNG
    /// dans Assets/Game/Resources. À relancer après avoir modifié un thème.
    /// </summary>
    public static class BoardBaker
    {
        const string BoardsDir = "Assets/Game/Resources/Boards";
        const string MenuDir = "Assets/Game/Resources/Menu";

        [MenuItem("Le Cœur de Pierre/Peindre les plateaux et le menu")]
        public static void BakeAll()
        {
            Directory.CreateDirectory(BoardsDir);
            Directory.CreateDirectory(MenuDir);
            try
            {
                int i = 0;
                foreach (var key in BoardThemes.Keys)
                {
                    EditorUtility.DisplayProgressBar("Peinture des plateaux", key, i++ / 5f);
                    var theme = BoardThemes.ByKey(key);
                    if (theme == null) continue;
                    Save(theme.PaintBackgroundTexture(1920, 1080), BoardsDir + "/board_" + key + ".png");
                }
                EditorUtility.DisplayProgressBar("Peinture du menu", "menu", 0.9f);
                Save(MenuArt.PaintTexture(1920, 1080), MenuDir + "/menu_background.png");
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh();
            Debug.Log("Plateaux et menu peints dans Assets/Game/Resources.");
        }

        public static void BakeOne(string key)
        {
            Directory.CreateDirectory(BoardsDir);
            var theme = BoardThemes.ByKey(key);
            if (theme != null) Save(theme.PaintBackgroundTexture(1920, 1080), BoardsDir + "/board_" + key + ".png");
            AssetDatabase.Refresh();
        }

        public static void BakeMenu()
        {
            Directory.CreateDirectory(MenuDir);
            Save(MenuArt.PaintTexture(1920, 1080), MenuDir + "/menu_background.png");
            AssetDatabase.Refresh();
        }

        static void Save(Texture2D tex, string path)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
