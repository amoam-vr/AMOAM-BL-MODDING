using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;

public class MASModelExporterWindow : EditorWindow
{
    private GameObject exportTarget;
    private string exportFolder = "Assets";

    [MenuItem("Tools/MASModel Exporter")]
    public static void ShowWindow()
    {
        GetWindow<MASModelExporterWindow>("MASModel Exporter");
    }

    private void OnGUI()
    {
        GUILayout.Label("MASModel Exporter", EditorStyles.boldLabel);
        exportTarget = (GameObject)EditorGUILayout.ObjectField("Object to Export", exportTarget, typeof(GameObject), true);
        exportFolder = EditorGUILayout.TextField("Export Folder", exportFolder);

        if (GUILayout.Button("Export .MasModel"))
        {
            if (exportTarget != null)
                Export(exportTarget, exportFolder);
        }
    }

    private void Export(GameObject obj, string folder)
    {
        string path = EditorUtility.SaveFilePanel("Save MASModel", folder, obj.name, "MasModel");
        if (string.IsNullOrEmpty(path)) return;

        MASModel modelData = new MASModel();
        modelData.objects = new List<MASObject>();
        modelData.materials = new List<MASMaterialWrapper>();

        Dictionary<Material, string> materialMap = new Dictionary<Material, string>();

        Transform[] all = obj.GetComponentsInChildren<Transform>();
        foreach (Transform t in all)
        {
            MeshFilter mf = t.GetComponent<MeshFilter>();
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) continue;

            Mesh mesh = mf.sharedMesh;
            MASObject masObj = new MASObject();
            masObj.name = t.name;
            masObj.mesh = new MASMesh();
            masObj.mesh.vertices = new List<float>();
            masObj.mesh.triangles = new List<int>();
            masObj.mesh.uvs = new List<float>();

            foreach (Vector3 v in mesh.vertices)
            {
                masObj.mesh.vertices.Add(v.x);
                masObj.mesh.vertices.Add(v.y);
                masObj.mesh.vertices.Add(v.z);
            }

            foreach (Vector2 uv in mesh.uv)
            {
                masObj.mesh.uvs.Add(uv.x);
                masObj.mesh.uvs.Add(uv.y);
            }

            foreach (int tIdx in mesh.triangles)
                masObj.mesh.triangles.Add(tIdx);

            Material mat = mr.sharedMaterial;
            if (!materialMap.ContainsKey(mat))
            {
                string matName = mat.name;
                materialMap[mat] = matName;

                MASMaterial masMat = new MASMaterial();
                masMat.name = matName;
                masMat.textures = new List<TextureWrapper>();

                // BaseColor
                Texture2D baseTex = mat.GetTexture("_BaseMap") as Texture2D;
                if (baseTex != null)
                    masMat.textures.Add(new TextureWrapper { type = "baseColor", file = ExportTexture(baseTex, folder) });

                // Normal
                Texture2D normalTex = mat.GetTexture("_BumpMap") as Texture2D;
                if (normalTex != null)
                    masMat.textures.Add(new TextureWrapper { type = "normal", file = ExportTexture(normalTex, folder, true) });

                // MAS
                Texture2D masTex = mat.GetTexture("_MetallicGlossMap") as Texture2D;
                if (masTex != null)
                    masMat.textures.Add(new TextureWrapper { type = "mas", file = ExportTexture(masTex, folder, true) });

                modelData.materials.Add(new MASMaterialWrapper { material = masMat });
            }

            masObj.material = materialMap[mat];
            modelData.objects.Add(masObj);
        }

        string json = JsonUtility.ToJson(modelData, true);
        File.WriteAllText(path, json);
        AssetDatabase.Refresh();
        Debug.Log("Exported .MasModel to: " + path);
    }

    private string ExportTexture(Texture2D tex, string folder, bool nonReadable = false)
    {
        string path = Path.Combine(folder, tex.name + ".png");
        Texture2D readable = tex;
        if (!tex.isReadable || nonReadable)
        {
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height);
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            readable.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
        }
        File.WriteAllBytes(path, readable.EncodeToPNG());
        return Path.GetFileName(path);
    }

    [System.Serializable]
    public class MASModel
    {
        public List<MASObject> objects;
        public List<MASMaterialWrapper> materials;
    }

    [System.Serializable]
    public class MASObject
    {
        public string name;
        public MASMesh mesh;
        public string material;
    }

    [System.Serializable]
    public class MASMesh
    {
        public List<float> vertices;
        public List<int> triangles;
        public List<float> uvs;
    }

    [System.Serializable]
    public class MASMaterialWrapper
    {
        public MASMaterial material;
    }

    [System.Serializable]
    public class MASMaterial
    {
        public string name;
        public List<TextureWrapper> textures;
    }

    [System.Serializable]
    public class TextureWrapper
    {
        public string type; // "baseColor", "normal", "mas"
        public string file;
    }
}
