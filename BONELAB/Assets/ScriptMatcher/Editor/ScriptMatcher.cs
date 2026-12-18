using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using static UnityEditor.TypeCache;

// SCRIPT MATCHER
// By AMOAM

/* TODO:

- Use old GUIDFixer code to compare fields to scripts and make suggestions to match the missing script

*/

public class ScriptMatcher : EditorWindow
{
    private struct MissingScriptInfo
    {
        public string source;
        public string sourcePath;
        public string gameObjectName;
        public string gameObjectID;
        public List<string> serializedFields;
        public string[] allFields;
        public string mainFieldCode;
    }

    private struct BehaviourInfo
    {
        public string name;
        public string guid;
        public Type type;
    }

    private static List<MissingScriptInfo> missingScripts = new();
    private static List<BehaviourInfo> behaviours = new();
    private static TypeCollection allBehaviours;
    private static string projectPath;
    private static Vector2 scroll;
    private static Vector2 scroll2;
    private static Vector2 scroll3;
    private static bool showSubfields = false;
    private static Texture2D[] scriptButton = { null, null };
    private static string targetScript = "";
    private static BehaviourInfo selectedBehaviour = new()
    {
        name = "No Behaviour Selected",
        guid = "",
        type = null
    };

    private static MissingScriptInfo selectedScript = new()
    { 
        gameObjectName = "None Selected",
        source = "None Selected",
        serializedFields = new()
    };

    private static string[] packageWhitelist =
    {
        "com.holadivinus.blpreviewtool",
        "com.holadivinus.blxrcomp",
        "com.stresslevelzero.marrow.sdk.extended",
        "com.stresslevelzero.static-batching"
    };

    [MenuItem("AMOAM/Script Matcher")]
    public static void Open()
    {
        scriptButton[0] = Resources.Load<Texture2D>("ScriptButtonUp");
        scriptButton[1] = Resources.Load<Texture2D>("ScriptButtonDown");

        GetWindow<ScriptMatcher>("Script Matcher");
    }

    private static void Refresh()
    {
        projectPath = Directory.GetCurrentDirectory();

        missingScripts.Clear();
        behaviours.Clear();

        allBehaviours = GetTypesDerivedFrom<Behaviour>();

        scriptButton[0] = Resources.Load<Texture2D>("ScriptButtonUp");
        scriptButton[1] = Resources.Load<Texture2D>("ScriptButtonDown");

        ProcessDirectory(projectPath + "\\Assets");
        ProcessDirectory(projectPath + "\\Library\\PackageCache");
    }

    // ====================== INTERFACE ====================== \\
    private void OnGUI()
    {
        if (GUILayout.Button("Refresh (takes a second)", GUILayout.Width(220)))
        {
            Refresh();

            // SORT BEHAVIOURS AFTER THEY ARE COLLECTED
        }

        GUILayout.BeginHorizontal(GUILayout.Width(600));

        scroll = GUILayout.BeginScrollView(scroll, false, true, GUILayout.Width(200));

        // ====================== SCRIPT LIST ====================== \\
        foreach (MissingScriptInfo missingScript in missingScripts)
        {
            if (GUILayout.Button("<color=#cccccc>   Asset: </color><color=#ffffff>" + missingScript.source + "</color>\n   <color=#cccccc>GO: </color><color=#ffffff>" + missingScript.gameObjectName + "</color>", new GUIStyle()
            {
                stretchHeight = false,
                stretchWidth = false,
                fixedHeight = 50,
                fixedWidth = 200,
                alignment = TextAnchor.MiddleLeft,
                active = new()
                {
                    background = scriptButton[1]
                },
                normal = new()
                {
                    background = scriptButton[0]
                },
                hover = new()
                {
                    background = scriptButton[0]
                }
            }))
            {
                selectedScript = missingScript;
            }
        }

        GUILayout.EndScrollView();

        GUILayout.BeginVertical(GUILayout.Width(300));

        // ====================== SCRIPT MENU ====================== \\
        GUILayout.Label("<color=#cccccc>   Asset: </color><color=#ffffff>" + selectedScript.source + "</color>", new GUIStyle()
        { 
            richText = true,
            fontSize = 15,
            stretchHeight = false,
            stretchWidth = false,
            fixedHeight = 30,
            fixedWidth = 250,
            alignment = TextAnchor.MiddleLeft
        });

        GUILayout.Label("<color=#cccccc>   GameObject: </color><color=#ffffff>" + selectedScript.gameObjectName + "</color>", new GUIStyle()
        { 
            richText = true,
            fontSize = 15,
            stretchHeight = false,
            stretchWidth = false,
            fixedHeight = 30,
            fixedWidth = 250,
            alignment = TextAnchor.MiddleLeft
        });

        showSubfields = GUILayout.Toggle(showSubfields, " Show Subfields");

        GUILayout.Space(20);

        if (selectedScript.serializedFields.Count == 0)
        {
            GUILayout.Label("<color=#cccccc>   The selected script has no visible fields.</color>", new GUIStyle()
            {
                richText = true,
                fontSize = 15,
                stretchHeight = false,
                stretchWidth = false,
                fixedHeight = 20,
                fixedWidth = 250,
                alignment = TextAnchor.MiddleLeft
            });
        }
        else
        {
            // ====================== FIELD LIST ====================== \\

            scroll2 = GUILayout.BeginScrollView(scroll2, true, false, GUILayout.ExpandWidth(true), GUILayout.Width(300));

            for (int f = 0; f < selectedScript.serializedFields.Count; f++)
            {
                string field = selectedScript.serializedFields[f];

                bool displayField = showSubfields || !Regex.IsMatch(field, "bbbbbb");

                if (displayField)
                {
                    GUILayout.Label(field, new GUIStyle()
                    {
                        richText = true,
                        fontSize = 15,
                        stretchHeight = false,
                        stretchWidth = true,
                        fixedHeight = 20,
                        fixedWidth = 400,
                        alignment = TextAnchor.MiddleLeft
                    });
                }
            }

            GUILayout.EndScrollView();
        }

        GUILayout.EndVertical();

        // ====================== MATCH LIST ====================== \\

        GUILayout.BeginVertical(GUILayout.Width(300));

        GUILayout.Label("  <color=#cccccc>Find a script to match.</color>", new GUIStyle()
        { 
            richText = true,
            fontSize = 15,
            stretchHeight = false,
            stretchWidth = false,
            fixedHeight = 20,
            fixedWidth = 300,
            alignment = TextAnchor.MiddleLeft
        });

        targetScript = GUILayout.TextField(targetScript, GUILayout.Width(300));

        scroll3 = GUILayout.BeginScrollView(scroll3, false, true, GUILayout.Width(300));

        foreach (BehaviourInfo behaviour in behaviours)
        {
            if (Regex.IsMatch(behaviour.name, targetScript, RegexOptions.IgnoreCase))
            {
                if (GUILayout.Button(behaviour.name))
                {
                    selectedBehaviour = behaviour;
                }
            }
        }

        GUILayout.EndScrollView();

        GUILayout.Label("Behaviour: " + selectedBehaviour.name);

        GUILayout.Label("GUID: " + selectedBehaviour.guid);

        // Write the GUID to the asset
        if (GUILayout.Button("MATCH SCRIPT", GUILayout.Height(30)) && selectedBehaviour.guid.Length > 5)
        {
            ReplaceGUID(selectedScript);

            selectedScript = new()
            {
                gameObjectName = "None Selected",
                source = "None Selected",
                serializedFields = new()
            };

            missingScripts.Remove(selectedScript);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }

        GUILayout.Space(20);

        // Write all similar scripts
        if (GUILayout.Button("MATCH ALL SIMILAR SCRIPTS", GUILayout.Height(30)) && selectedBehaviour.guid.Length > 5)
        {
            foreach (MissingScriptInfo missingScript in missingScripts)
            {
                if (selectedScript.mainFieldCode.Equals(missingScript.mainFieldCode))
                {
                    ReplaceGUID(missingScript);
                }
            }

            selectedBehaviour = new()
            {
                name = "No Behaviour Selected",
                guid = "",
                type = null
            };

            Refresh();

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }

        GUILayout.Space(20);

        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
    }

    private static void ReplaceGUID(MissingScriptInfo missing)
    {
        string targetAssetContent = File.ReadAllText(missing.sourcePath);

        Match targetGUID = Regex.Match(targetAssetContent, "(?<=\\&" + Regex.Match(missing.allFields[0], "\\d{5,}").Value + "[\\s\\S]*?)m_Script:\\s\\{fileID:\\s11500000,\\sguid: \\w*,\\stype:\\s\\d\\}");

        if (!targetGUID.Success)
        {
            Debug.Log("WRITING FAILED, GUID NOT FOUND");

            return;
        }
        else
        {
            int guidByteLocation = Encoding.UTF8.GetByteCount(targetAssetContent.Substring(0, targetGUID.Index));

            using (FileStream targetAsset = new FileStream(missing.sourcePath, FileMode.Open))
            {
                targetAsset.Seek(guidByteLocation, SeekOrigin.Begin);

                byte[] newGUIDBytes = Encoding.UTF8.GetBytes("m_Script: {fileID: 11500000, guid: " + Regex.Match(selectedBehaviour.guid, "\\w*").Value + ", type: 3");

                targetAsset.Write(newGUIDBytes, 0, newGUIDBytes.Length);
            }
        }
    }

    // ====================== ASSET SEARCHER ====================== \\
    private static void ProcessDirectory(string dir)
    {
        foreach (string fileName in Directory.GetFiles(dir))
        {
            bool whitelistedAsset = false || !fileName.Contains("PackageCache");

            foreach (string whitelist in packageWhitelist)
            {
                whitelistedAsset = fileName.Contains(whitelist) || whitelistedAsset;
            }

            if (!whitelistedAsset) continue;

            // Look only for script meta files
            if (fileName.EndsWith(".cs.meta"))
            {
                string scriptName = Regex.Match(fileName, "\\w*(?=\\.cs\\.meta)").Value;

                // Make sure script is a Behavior
                bool isBehavior = false;
                Type matchingType = null;

                foreach (Type behaviour in allBehaviours)
                {
                    if (scriptName.Equals(behaviour.Name))
                    {
                        isBehavior = true;
                        matchingType = behaviour;

                        break;
                    }
                }

                if (!isBehavior || matchingType == null) continue;

                // Get meta file and save name, guid and type
                string metaContent = File.ReadAllText("\\\\?\\" + fileName);

                string scriptGUID = Regex.Match(metaContent, "(?<=guid:\\s+).*").Value;

                behaviours.Add(new BehaviourInfo()
                {
                    name = scriptName,
                    guid = scriptGUID,
                    type = matchingType
                });
            }

            // Look only for scenes and prefabs
            if (fileName.EndsWith(".prefab") || fileName.EndsWith(".scene"))
            {
                string assetContent = File.ReadAllText("\\\\?\\" + fileName);

                // Split each component
                string[] assetComponents = Regex.Split(assetContent, "---");

                List<string[]> assetGameObjects = new();
                List<string[]> assetObjects = new();

                try
                {
                    foreach (string assetComponent in assetComponents)
                    {
                        string[] gameObjectFields = Regex.Split(assetComponent, "\\n");

                        if (Regex.IsMatch(gameObjectFields[1], "GameObject"))
                        {
                            assetGameObjects.Add(gameObjectFields);
                        }
                    }
                } catch { }
                // Look for all GameObjects

                // Look for all MonoBehaviours
                foreach (string assetComponent in assetComponents)
                {
                    string[] fields = Regex.Split(assetComponent, "\\n");
                    
                    try
                    {
                        if (Regex.IsMatch(fields[1], "MonoBehaviour"))
                        {
                            // Check if the GUID exists in the project. If it does not exist, save the script
                            if (!string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(Regex.Match(fields[9], "(?<=guid: ).*(?=,)").Value))) continue;

                            // Get the associated GameObject's name
                            string gameObjectName = "";

                            foreach (string[] gameObjectFields in assetGameObjects)
                            {
                                if (fields[6].Contains(Regex.Match(gameObjectFields[0], "\\d{5,}").Value))
                                {
                                    gameObjectName = Regex.Match(string.Join("!!!!!", gameObjectFields), "(?<=m_Name:\\s).*?(?=!!!!!)").Value;

                                    break;
                                }
                            }

                            List<string> behaviourFields = new();

                            string fieldCode = "|";

                            // Start at the 12th element, since the first 11 elements are constant across all MonoBehaviours
                            for (int f = 12; f < fields.Length - 1; f++)
                            {
                                string field = Regex.Replace(fields[f], "^\\s\\s", "");

                                bool isMainField = Regex.IsMatch(field, "^\\w");

                                if (isMainField)
                                {
                                    fieldCode = fieldCode + Regex.Replace(field, ":.*", "") + "|";
                                }

                                Match internalReferenceID = Regex.Match(field, "(?<=\\{fileID:\\s*)\\d*(?=\\})");

                                Match externalAssetID = Regex.Match(field, "(?<=guid:\\s*)\\d*");

                                field = Regex.Replace(field, "-", "");

                                field = Regex.Replace(field, "(?<=^\\s*)_", "");

                                field = Regex.Replace(field, "(?<=^\\s*?)\\s", "  ");

                                bool isWholeField = !Regex.IsMatch(field, "(?<=^\\s*\\w*):");

                                if (!isWholeField)
                                {
                                    field = Regex.Replace(field, "(?<=^\\s*\\w*):", ":<color=#76fcfa>") + "</color>";

                                    if (isMainField)
                                    {
                                        field = "<color=#ffffff>" + field + "</color>";
                                    }
                                    else
                                    {
                                        field = "<color=#bbbbbb>" + field + "</color>";
                                    }
                                }
                                else
                                {
                                    field = "<color=#76fcfa>" + field + "</color>";
                                }

                                behaviourFields.Add("   " + field);

                            }

                            // Save the missing script
                            missingScripts.Add(new MissingScriptInfo()
                            {
                                source = Regex.Replace(fileName, ".*\\\\", ""),
                                sourcePath = fileName,
                                gameObjectName = gameObjectName,
                                gameObjectID = fields[6],
                                serializedFields = behaviourFields,
                                allFields = fields,
                                mainFieldCode = fieldCode
                            });
                        }
                    } catch { }
                }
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
