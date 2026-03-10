using SLZ.Marrow;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class BoneLabScriptMigrator : EditorWindow
{
    static string sdkScriptsToGather = "Assets";
    static string sdkPackage = "input sdk package path here (com.slz thingy in packagecache)";
    static string tmpPackage = "input tmp package path here (also in packagecache)";
    static string targetFolder = "set this to your raw rip's script folder";
    static string limitFolder = "Assets";
    static string assetSearch = "*.prefab";

    static List<RipScriptPair> pairCache = new List<RipScriptPair>();

    public void OnGUI()
    {
        GUILayout.Label("Script Finding Paths");
        sdkScriptsToGather = EditorGUILayout.TextField("SDK Assets Scripts", sdkScriptsToGather);
        sdkPackage = EditorGUILayout.TextField("SDK Package Path", sdkPackage);
        tmpPackage = EditorGUILayout.TextField("TextMeshPro Package Path", tmpPackage);
        GUILayout.Space(5);
        targetFolder = EditorGUILayout.TextField("Rip Folder", targetFolder);
        if (GUILayout.Button("Gather GUIDs"))
        {
            pairCache.Clear();
            pairCache.AddRange(GatherScriptsAndGUIDs(sdkScriptsToGather));
            pairCache.AddRange(GatherScriptsAndGUIDs(sdkPackage));
            pairCache.AddRange(GatherScriptsAndGUIDs(tmpPackage));
        }
        if (pairCache.Count > 0)
        {
            GUILayout.Label($"Total of {pairCache.Count} Rip/SDK Script Pairs found");
            if (GUILayout.Button("Clear GUIDs"))
            {
                pairCache.Clear();
            }
        }
            GUILayout.Space(20);
        GUILayout.Label("Asset Searching (Choose assets to migrate scripts)");
        limitFolder = EditorGUILayout.TextField("Limit search to folder", limitFolder);
        assetSearch = EditorGUILayout.TextField("Asset Type or Name Search", assetSearch);
        if(pairCache.Count > 0)
        {
            if (GUILayout.Button("Convert Assets"))
            {
                ConvertScriptPairsInFile(pairCache.ToArray(), assetSearch, limitFolder);
            }
        }
    }

    public static void ConvertScriptPairsInFile(RipScriptPair[] ripScriptPairs, string fileExtension, string searchFolder = "Assets")
    {
        string folder = FileUtil.GetPhysicalPath(searchFolder);

        string[] assets = Directory.GetFiles(folder, assetSearch, SearchOption.AllDirectories);

        for (int i = 0; i < assets.Length; i++) 
        {
            string path = assets[i];
            string contents = File.ReadAllText(path);

            for(int j = 0; j < ripScriptPairs.Length; j++)
            {
                RipScriptPair pair = ripScriptPairs[j];
                if (EditorUtility.DisplayCancelableProgressBar("Replacing GUID if applicable", $"Replacing GUID {pair.ripGUID} in asset {path}. ({i * ripScriptPairs.Length + j}/{assets.Length * ripScriptPairs.Length})", 0)) break;
                contents = contents.Replace(pair.ripGUID, pair.sdkGUID);
            }

            File.WriteAllText(path, contents);
        }
        EditorUtility.ClearProgressBar();
    }

    public static RipScriptPair[] GatherScriptsAndGUIDs(string path)
    {
        string[] sdkScripts = Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories);
        //string[] ripScripts = Directory.GetFiles(ripFolder, "*.cs", SearchOption.AllDirectories);

        List<RipScriptPair> results = new List<RipScriptPair>();

        for(int i = 0; i < sdkScripts.Length; i++)
        {
            string scriptPath = sdkScripts[i];

            //if(Path.GetFileName(scriptPath) != "SurfaceData.cs") continue;

            if (EditorUtility.DisplayCancelableProgressBar("Generating Script GUID Table", Path.GetFileName(scriptPath) + ", " + (i + 1) + "/" + sdkScripts.Length, i / sdkScripts.Length)) break;
            var fileget = Directory.GetFiles(targetFolder, Path.GetFileName(scriptPath), SearchOption.AllDirectories);

            if (fileget.Length > 0)
            {
                //Debug.Log("Found " + Path.GetFileName(scriptPath) + " in Rip with path " + fileget[0]);
                results.Add(new RipScriptPair { scriptName = Path.GetFileName(scriptPath), sdkGUID = GetGUIDFromAssetPath(scriptPath), ripGUID = GetGUIDFromAssetPath(fileget[0]) });
                //ConvertGUIDsInAssetType(GetGUIDFromAssetPath(fileget[0]), GetGUIDFromAssetPath(scriptPath), ".unity");
            }
        }
        EditorUtility.ClearProgressBar();

        return results.ToArray();
    }

    public static string GetGUIDFromAssetPath(string path)
    {
        string metaPath = path + ".meta";
        string metaFile = File.ReadAllText(metaPath);
        string guid = metaFile.Split("guid: ")[1].Substring(0, 32);
        return guid;
    }


    [MenuItem("Tools/EvroDev/GUID Reference Converter")]
    public static void Init()
    {
        var window = GetWindow<BoneLabScriptMigrator>();
        window.Show();
    }
}

public struct RipScriptPair
{
    public string scriptName;
    public string ripGUID;
    public string sdkGUID;
}

public struct ScriptGUIDPair
{
    public string scriptName;
    public string scriptGUID;
}