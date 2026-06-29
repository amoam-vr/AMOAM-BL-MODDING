using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public struct TextureInfo
{
    public string path;
    public string texname;
    public Texture texture;
}

public class TextureShrinker : EditorWindow
{
    private static string inResX = "256";
    private static string inResY = "256";
    private static string inMargin = "4";
    private static Vector2Int targetResolution;
    private static int targetMargin;
    private static List<TextureInfo> targetTextures = new();

    [MenuItem("AMOAM/Texture Shrinker")]
    public static void Open()
    {
        GetWindow<TextureShrinker>("Texture Shrinker");
    }

    private void SearchDirectory(string path)
    {
        string[] files = Directory.GetFiles(path);

        foreach (string file in files)
        {
            if (Regex.IsMatch(file, "\\.png$") || Regex.IsMatch(file, "\\.jpg$"))
            {
                Texture textureAsset = (Texture)AssetDatabase.LoadAssetAtPath(file, typeof(Texture));

                bool withinXMargin = textureAsset.width >= targetResolution.x - targetMargin && textureAsset.width <= targetResolution.x + targetMargin;
                bool withinYMargin = textureAsset.height >= targetResolution.y - targetMargin && textureAsset.height <= targetResolution.y + targetMargin;

                if (withinXMargin && withinYMargin)
                {
                    targetTextures.Add(new TextureInfo()
                    {
                        path = file,
                        texname = Regex.Replace(file, ".*\\\\|\\.png$", ""),
                        texture = textureAsset
                    });
                }
            }
        }

        string[] dirs = Directory.GetDirectories(path);

        foreach (string dir in dirs)
        {
            SearchDirectory(dir);
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("Enter target resolution below.");

        GUILayout.BeginHorizontal();

        GUILayout.Label(" X", GUILayout.Width(50));

        inResX = GUILayout.TextField(Regex.Replace(inResX, "\\D|(?<=.{5,}).", ""), GUILayout.Width(50));

        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        
        GUILayout.Label(" Y", GUILayout.Width(50));

        inResY = GUILayout.TextField(Regex.Replace(inResY, "\\D|(?<=.{5,}).", ""), GUILayout.Width(50));
        
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        
        GUILayout.Label(" Margin", GUILayout.Width(50));

        inMargin = GUILayout.TextField(Regex.Replace(inMargin, "\\D|(?<=.{5,}).", ""), GUILayout.Width(50));
        
        GUILayout.EndHorizontal();

        GUILayout.Space(20);

        if (GUILayout.Button("Fetch Textures"))
        {
            targetTextures.Clear();

            targetResolution = new Vector2Int(int.Parse(inResX), int.Parse(inResY));

            targetMargin = int.Parse(inMargin);

            SearchDirectory("Assets");

            foreach (TextureInfo ti in targetTextures)
            {
                Debug.Log(ti.texname + ": " + ti.texture.width + ", " + ti.texture.height);

                ((Texture2D)ti.texture).GetPixels();
            }
        }
    }
}
