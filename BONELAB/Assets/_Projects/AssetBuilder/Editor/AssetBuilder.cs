using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

class AssetBundleElement
{
    public string name = "BundleName";
    public string path = "Assets/";
    public List<string> assetPaths = new();
}

public class AssetBuilder : EditorWindow
{
    private List<AssetBundleElement> bundles = new();

    [MenuItem("AMOAM/Build Asset")]
    public static void Open()
    {
        GetWindow<AssetBuilder>("Asset Builder");
    }

    private void OnGUI()
    {
        if (GUILayout.Button("BUILD"))
        {
            List<AssetBundleBuild> buildAssets = new();

            foreach (AssetBundleElement bundle in bundles)
            {
                buildAssets.Add(new()
                {
                    assetBundleName = bundle.name,
                    assetNames = bundle.assetPaths.ToArray()
                });
            }

            BuildPipeline.BuildAssetBundles("BuiltAssets", buildAssets.ToArray(), BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        }

        GUILayout.Space(20);

        if (GUILayout.Button("Add Bundle"))
        {
            AssetBundleElement newElement = new();

            bundles.Add(newElement);
        }

        foreach (AssetBundleElement bundle in bundles)
        {
            GUILayout.Label("Bundle Name");

            bundle.name = GUILayout.TextField(bundle.name);

            GUILayout.Space(20);

            GUILayout.Label("Folder Path");

            bundle.path = GUILayout.TextField(bundle.path);
            
            if (GUILayout.Button("Prepare Folder"))
            {
                bundle.assetPaths.Clear();

                SearchDirectory(bundle.path, bundle);
            }


            foreach (string assetPath in bundle.assetPaths)
            {
                GUILayout.Label(assetPath);
            }

            GUILayout.Space(20);
        }
    }

    private void SearchDirectory(string path, AssetBundleElement targetBundle)
    {
        foreach (string file in Directory.GetFiles(path))
        {
            if (!file.EndsWith(".meta")) targetBundle.assetPaths.Add(file);
        }

        foreach (string dir in Directory.GetDirectories(path))
        {
            SearchDirectory(dir, targetBundle);
        }
    }
}
