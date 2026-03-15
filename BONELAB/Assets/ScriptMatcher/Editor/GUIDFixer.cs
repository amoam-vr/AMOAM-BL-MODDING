using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using static UnityEditor.TypeCache;

// By AMOAM

public static class GUIDFixer
{
    private static int scriptsRead = 0;
    private static int prefabsRead = 0;
    private static int scenesRead = 0;
    private static TypeCollection allBehaviours;

    private static string projectPath;
    private static string[] packageWhitelist =
    {
        "com.holadivinus.blpreviewtool",
        "com.holadivinus.blxrcomp",
        "com.stresslevelzero.marrow.sdk.extended",
        "com.stresslevelzero.static-batching"
    };

    private struct ScriptInfo
    {
        public string scriptName;
        public string scriptPath;
        public string scriptGUID;
        public Type scriptType;
        public FieldInfo[] scriptFields;
    }

    private struct PrefabInfo
    {
        public string prefabName;
        public string prefabPath;
    }

    private struct SceneInfo
    {
        public string sceneName;
        public string scenePath;
    }

    private static List<ScriptInfo> scripts = new();
    private static List<PrefabInfo> prefabs = new();
    private static List<SceneInfo> scenes = new();

    //[MenuItem("GUID Fixer/Fix GUIDs")]
    public static void RepairGUIDs()
    {
        scripts.Clear();
        prefabs.Clear();
        scenes.Clear();

        projectPath = Directory.GetCurrentDirectory();

        allBehaviours = GetTypesDerivedFrom<Behaviour>();

        scriptsRead = 0;
        prefabsRead = 0;
        scenesRead = 0;

        ProcessDirectory(projectPath + "\\Assets");
        ProcessDirectory(projectPath + "\\Library\\PackageCache");

        Debug.Log("[GUIDFixer] FOUND " + scriptsRead + " SCRIPTS");
        Debug.Log("[GUIDFixer] FOUND " + prefabsRead + " PREFABS");
        Debug.Log("[GUIDFixer] FOUND " + scenesRead + " SCENES");

        foreach (PrefabInfo prefab in prefabs)
        {
            FileStream prefabFile = File.OpenRead("\\\\?\\" + prefab.prefabPath);

            string prefabContent = new StreamReader(prefabFile, Encoding.UTF8).ReadToEnd();

            string[] prefabComponents = Regex.Split(prefabContent, "---");

            foreach (string prefabComponent in prefabComponents)
            {
                if (Regex.IsMatch(prefabComponent, "\\nMonoBehaviour:"))
                {
                    string[] fields = Regex.Split(prefabComponent, "\\n");

                    string fieldCombo = "";

                    for (int f = 12; f < fields.Length - 1; f++)
                    {
                        if (Regex.IsMatch(fields[f], "^\\s\\s\\w"))
                        {
                            fieldCombo = fieldCombo + " | " + Regex.Replace(fields[f], ":.*|\\s", "");
                        }
                    }

                    Debug.Log(fieldCombo + "\n" + prefabComponent);
                }
            }
        }
    }

    private static void ProcessDirectory(string dir)
    {
        bool whitelisted = false;

        foreach (string package in packageWhitelist)
        {
            whitelisted = dir.Contains(package) || whitelisted;
        }

        if (!whitelisted && dir.Contains("PackageCache") && !dir.EndsWith("PackageCache")) return;

        foreach (string fileName in Directory.GetFiles(dir))
        {
            if (fileName.Contains("GUIDFixer")) return;

            string file = Regex.Replace(fileName, Regex.Escape(dir + "\\"), "");

            if (fileName.Contains(".cs") && !fileName.Contains(".meta"))
            {
                FileStream metaFile = File.OpenRead("\\\\?\\" + fileName + ".meta");

                string metaContent = new StreamReader(metaFile, Encoding.UTF8).ReadToEnd();
                string guid = Regex.Replace(Regex.Match(metaContent, "guid: [0-9a-zA-Z]*").Value, "guid: ", "");

                foreach (Type t in allBehaviours)
                {
                    if (file.Equals(t.Name + ".cs"))
                    {
                        string scriptFieldCombo = "";

                        scripts.Add(new ScriptInfo()
                        {
                            scriptName = file,
                            scriptPath = fileName,
                            scriptGUID = guid,
                            scriptType = t,
                            scriptFields = t.GetFields()
                        });

                        scriptsRead++;

                        break;
                    }
                }

                metaFile.Close();
                metaFile.Dispose();
;           }

            if (fileName.Contains(".prefab") && !fileName.Contains(".meta"))
            {
                prefabs.Add(new PrefabInfo()
                {
                    prefabName = file,
                    prefabPath = fileName
                });

                prefabsRead++;
            }

            if (fileName.Contains(".scene") && !fileName.Contains(".meta"))
            {
                scenes.Add(new SceneInfo()
                {
                    sceneName = file,
                    scenePath = fileName
                });

                scenesRead++;
            }
        }

        string[] directories = Directory.GetDirectories(dir);

        if (directories.Length == 0) return;

        foreach (string nextDir in directories)
        {
            ProcessDirectory(nextDir);
        }
    }
}
