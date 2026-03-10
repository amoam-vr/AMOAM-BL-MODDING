using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;

public static class CreateMaterialFromTexture
{
    [MenuItem("Assets/Create Material From Selected Texture")] // This creates a menu item
    public static void CreateDiffuseMaterial()
    {
        var selectedAssets = Selection.GetFiltered(typeof(Object), SelectionMode.DeepAssets);
        var cnt = selectedAssets.Length * 1.0f;
        var idx = 0f;

        foreach (Object obj in selectedAssets)
        {
            idx++;
            EditorUtility.DisplayProgressBar("Creating Materials", "Creating material for: " + obj.name, idx / cnt);

            if (obj is Texture2D)
            {
                CreateMAtFromTx(obj as Texture2D, Shader.Find("SLZ/LitMAS/LitMAS Standard")); // Use the Standard shader
            }
        }
        EditorUtility.ClearProgressBar();
    }

    private static void CreateMAtFromTx(Texture2D tx2D, Shader shader)
    {
        var path = AssetDatabase.GetAssetPath(tx2D);
        if (File.Exists(path))
        {
            path = Path.GetDirectoryName(path);
        }

        var mat = new Material(shader) { mainTexture = tx2D };
        AssetDatabase.CreateAsset(mat, Path.Combine(path, string.Format("{0}.mat", tx2D.name)));
        AssetDatabase.SaveAssets();
    }
}
