using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

public class BoneFixer : EditorWindow
{
    private static Transform targetArmature = null;
    private static Transform lastArmature = null;
    private static SkinnedMeshRenderer targetRig = null;
    private static SkinnedMeshRenderer lastRig = null;
    private static string alert1 = "Plug in the fbx's armature (look for a package icon) above.";
    private static string alert2 = "Plug in the target rig's mesh above.";
    private static List<Transform> rigBones = new();
    private static List<Transform> armatureBones = new();
    private static List<Transform> assignRigBones = new();
    private static bool validArmature = false;
    private static Vector2 boneScroll = new();
    private static Vector2 bindScroll = new();

    [MenuItem("AMOAM/Bone Fixer")]
    public static void Open()
    {
        GetWindow<BoneFixer>("Bone Fixer");

        lastArmature = null;
        targetArmature = null;
    }

    private void OnGUI()
    {
        targetArmature = (Transform)EditorGUILayout.ObjectField("FBX Armature", targetArmature, typeof(Transform), false);

        GUILayout.Label(alert1);

        GUILayout.Space(20);

        targetRig = (SkinnedMeshRenderer)EditorGUILayout.ObjectField("Target Rig Mesh", targetRig, typeof(SkinnedMeshRenderer), true);

        GUILayout.Label(alert2);

        if (targetArmature != lastArmature)
        {
            if (targetArmature != null)
            {
                validArmature = targetArmature.GetComponents<Component>().Length == 1;

                alert1 = validArmature ? "Done" : "Not an armature! Look for a package icon.";

                if (validArmature)
                {
                    armatureBones.Clear();

                    GetBones(targetArmature);
                }
            }
            else
            {
                armatureBones.Clear();

                alert1 = "Plug in the fbx's armature (look for a package icon) above.";
            }
        }

        if (targetRig != lastRig)
        {
            if (targetRig != null)
            {
                alert2 = "Done";

                rigBones.Clear();

                foreach (Transform bone in targetRig.bones)
                {
                    assignRigBones = new(targetRig.bones);
                    rigBones.Add(bone);
                }
            }
            else
            {
                rigBones.Clear();

                alert2 = "Plug in the target rig's mesh above.";
            }
        }

        lastArmature = targetArmature;
        lastRig = targetRig;

        if (GUILayout.Button("Align Bones"))
        {
            if (validArmature && targetRig != null)
            {
                foreach (Transform rigBone in rigBones)
                {
                    foreach (Transform armatureBone in armatureBones)
                    {
                        if (rigBone.name.Equals(armatureBone.name))
                        {
                            rigBone.localPosition = armatureBone.localPosition;
                            rigBone.localRotation = armatureBone.localRotation;
                            rigBone.localScale = armatureBone.localScale;

                            break;
                        }
                    }
                }
            }
            else
            {
                Debug.Log("[Bone Fixer] Fill in all values!");
            }
        }

        if (targetRig != null)
        {
            GUILayout.BeginHorizontal();

            boneScroll = GUILayout.BeginScrollView(boneScroll);
            
            for (int bone = 0; bone < targetRig.bones.Length; bone++)
            {
                assignRigBones[bone] = (Transform)EditorGUILayout.ObjectField("Bone " + bone, assignRigBones[bone], typeof(Transform), false);
            }

            GUILayout.EndScrollView();

            bindScroll = GUILayout.BeginScrollView(bindScroll);

            for (int bind = 0; bind < targetRig.sharedMesh.bindposes.Length; bind++)
            {
                GUILayout.Label("BONE INDEX: " + bind + "\n" + targetRig.sharedMesh.bindposes[bind].ToString());
            }

            GUILayout.EndScrollView();

            GUILayout.EndHorizontal();
        }
    }

    private void GetBones(Transform bone)
    {
        armatureBones.Add(bone);

        if (bone.childCount > 0)
        {
            for (int b = 0; b < bone.childCount; b++)
            {
                GetBones(bone.GetChild(b));
            }
        }
    }
}
