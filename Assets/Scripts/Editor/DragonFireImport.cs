#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets the dragon fire pictures up as crisp pixel-art sprites (Tools / Battle Tower / Dragon / Import fire frames).
/// Run it once after generating or changing the pictures. It does nothing on its own.
/// </summary>
public static class DragonFireImport
{
    private const string Folder = "Assets/Art/Enemies/Dragon";

    [MenuItem("Tools/Battle Tower/Dragon/Import fire frames")]
    public static void Import()
    {
        AssetDatabase.Refresh();
        int count = 0;
        foreach (string path in Directory.GetFiles(Folder, "Dragon_*.png"))
        {
            string assetPath = path.Replace(Path.DirectorySeparatorChar, '/');
            if (assetPath.EndsWith("Dragon_Fire_Sheet.png")) continue;      // the sheet is only for looking at
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;   // every frame shares the same feet position
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            count++;
        }
        Debug.Log("Dragon fire: set up " + count + " sprites in " + Folder);
    }
}
#endif
