using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;

public class BassReactiveRotationBaker : EditorWindow
{
    AudioClip audioClip;
    GameObject targetObject;

    Vector3 rotationAxis = Vector3.up;
    float baseRotationSpeed = 30f;
    float thumpRotationSpeed = 120f;
    float bassThreshold = 0.02f;
    float sampleRate = 0.05f;
    float easingSpeed = 5f; // how quickly speed changes (higher = faster ease)

    [MenuItem("Tools/Bake Bass-Reactive Rotation (Smooth Easing)")]
    public static void ShowWindow()
    {
        GetWindow<BassReactiveRotationBaker>("Bass Reactive Rotation");
    }

    void OnGUI()
    {
        GUILayout.Label("Bass Reactive Rotation Animation Baker", EditorStyles.boldLabel);

        audioClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", audioClip, typeof(AudioClip), false);
        targetObject = (GameObject)EditorGUILayout.ObjectField("Target GameObject", targetObject, typeof(GameObject), true);

        rotationAxis = EditorGUILayout.Vector3Field("Rotation Axis", rotationAxis.normalized);
        baseRotationSpeed = EditorGUILayout.FloatField("Base Rotation Speed (deg/sec)", baseRotationSpeed);
        thumpRotationSpeed = EditorGUILayout.FloatField("Thump Rotation Speed", thumpRotationSpeed);
        bassThreshold = EditorGUILayout.FloatField("Bass Threshold (sensitivity)", bassThreshold);
        easingSpeed = EditorGUILayout.FloatField("Easing Factor (lerp speed)", easingSpeed);
        sampleRate = EditorGUILayout.Slider("Sample Rate (seconds)", sampleRate, 0.01f, 0.5f);

        if (GUILayout.Button("Bake Rotation Animation"))
        {
            if (audioClip == null || targetObject == null)
            {
                EditorUtility.DisplayDialog("Missing Fields", "Please assign an AudioClip and a Target GameObject.", "OK");
                return;
            }

            BakeRotationAnimation();
        }
    }

    void BakeRotationAnimation()
    {
        string basePath = "Assets/GeneratedRotation/";
        Directory.CreateDirectory(basePath);

        string animName = $"{targetObject.name}_{audioClip.name}_BassReactiveRotation_Eased.anim";
        string controllerName = $"{targetObject.name}_BassReactiveRotationController.controller";

        string animPath = Path.Combine(basePath, animName);
        string controllerPath = Path.Combine(basePath, controllerName);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = 1f / sampleRate;

        float[] samples = new float[audioClip.samples * audioClip.channels];
        audioClip.GetData(samples, 0);

        int samplesPerStep = Mathf.FloorToInt(sampleRate * audioClip.frequency);
        int totalSteps = Mathf.FloorToInt(audioClip.length / sampleRate);
        int downsampleRate = 20;

        Vector3 cumulativeRotation = Vector3.zero;
        float currentSpeed = baseRotationSpeed;

        List<Keyframe> xKeys = new();
        List<Keyframe> yKeys = new();
        List<Keyframe> zKeys = new();

        for (int step = 0; step < totalSteps; step++)
        {
            float time = step * sampleRate;

            // Approximate bass
            int start = step * samplesPerStep;
            int end = Mathf.Min(start + samplesPerStep, samples.Length);
            float bassSum = 0f;
            int count = 0;
            for (int i = start; i < end; i += downsampleRate)
            {
                bassSum += Mathf.Abs(samples[i]);
                count++;
            }
            float bassAvg = (count > 0) ? bassSum / count : 0f;

            // Smooth easing
            float targetSpeed = (bassAvg > bassThreshold) ? thumpRotationSpeed : baseRotationSpeed;
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, easingSpeed * sampleRate);

            // Apply rotation
            float deltaAngle = currentSpeed * sampleRate;
            cumulativeRotation += rotationAxis.normalized * deltaAngle;

            xKeys.Add(new Keyframe(time, cumulativeRotation.x));
            yKeys.Add(new Keyframe(time, cumulativeRotation.y));
            zKeys.Add(new Keyframe(time, cumulativeRotation.z));
        }

        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.x", new AnimationCurve(xKeys.ToArray()));
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.y", new AnimationCurve(yKeys.ToArray()));
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(zKeys.ToArray()));

        AssetDatabase.CreateAsset(clip, animPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var state = controller.layers[0].stateMachine.AddState("BassReactiveRotation");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        Animator animator = targetObject.GetComponent<Animator>();
        if (!animator)
            animator = targetObject.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;

        EditorUtility.DisplayDialog("Done!", $"Smoothed bass-reactive rotation animation baked and assigned to {targetObject.name}.", "OK");
        Selection.activeObject = targetObject;
    }
}

