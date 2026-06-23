using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class TextureShrinker : EditorWindow
{
    [MenuItem("AMOAM/Texture Shrinker")]
    public static void Open()
    {
        GetWindow<ScriptMatcher>("Texture Shrinker");
    }

    void OnGui()
    {
        
    }
}
