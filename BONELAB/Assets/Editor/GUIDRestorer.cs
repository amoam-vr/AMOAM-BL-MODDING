using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;

public class GUIDRestorer
{
    [MenuItem("GUID Restorer/Save GUIDs (DO THIS BEFORE PATCH 7)", priority = 0)]
    private void SaveGUIDs()
    {
        if (File.Exists("savedguids.txt")) return;

        File.Create("savedguids.txt");
        //File.WriteAllText();
    }
}
