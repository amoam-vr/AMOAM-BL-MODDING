using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class TextureShrinker : EditorWindow
{
    private static string inResX = "256";
    private static string inResY = "256";
    private static string inMargin = "4";
    private static Vector2Int resolution;
    private static List<string> textureFiles;

    [MenuItem("AMOAM/Texture Shrinker")]
    public static void Open()
    {
        GetWindow<TextureShrinker>("Texture Shrinker");
    }

    private void OnGUI()
    {
        GUILayout.Label("Enter target resolution below.");

        GUILayout.BeginHorizontal();

        GUILayout.Label(" X", GUILayout.Width(50));

        inResX = GUILayout.TextField(Regex.Replace(inResX, "(\\D)|(?<=.{5,}).", ""), GUILayout.Width(50));

        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        
        GUILayout.Label(" Y", GUILayout.Width(50));

        inResY = GUILayout.TextField(Regex.Replace(inResY, "(\\D)|(?<=.{5,}).", ""), GUILayout.Width(50));
        
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        
        GUILayout.Label(" Margin", GUILayout.Width(50));

        inResY = GUILayout.TextField(Regex.Replace(inMargin, "(\\D)|(?<=.{5,}).", ""), GUILayout.Width(50));
        
        GUILayout.EndHorizontal();

        GUILayout.Space(20);

        if (GUILayout.Button("Fetch Textures"))
        {

        }
    }
}
