using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


class AssetBundleElement
{
    public string name = "BundleName";
    public List<string> paths = new();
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
                    assetNames = bundle.paths.ToArray()
                });
            }

            BuildPipeline.BuildAssetBundles("Assets/BUILTASSETS", buildAssets.ToArray(), BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
        }

        for (int a = 0; a < bundles.Count; a++)
        {
            bundles[a].name = GUILayout.TextField(bundles[a].name);

            for (int b = 0; b < bundles[a].paths.Count; b++)
            {
                GUILayout.BeginHorizontal();

                GUILayout.Space(30);

                bundles[a].paths[b] = GUILayout.TextField(bundles[a].paths[b]);

                GUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Add Path"))
            {
                bundles[a].paths.Add("Assets/");
            }
        }

        GUILayout.Space(20);

        if (GUILayout.Button("Add Bundle"))
        {
            AssetBundleElement newElement = new();

            newElement.paths.Add("Assets/");

            bundles.Add(newElement);
        }
    }
}
