using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;

public class AudioEmissionBaker : EditorWindow
{
    AudioClip audioClip;
    Renderer targetRenderer;
    Color baseEmissionColor = Color.white;
    float sensitivity = 10f;
    float emissionMultiplier = 5f;
    float sampleRate = 0.05f;
    float maxIntensity = 20f;

    [MenuItem("Tools/Bake Bass-Approximate EmissionColor HDR (Material 0)")]
    public static void ShowWindow()
    {
        GetWindow<AudioEmissionBaker>("Bass Approx Emission Baker");
    }

    void OnGUI()
    {
        GUILayout.Label("Bake Bass-Approximate EmissionColor HDR Animation (First Material Only)", EditorStyles.boldLabel);

        audioClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", audioClip, typeof(AudioClip), false);
        targetRenderer = (Renderer)EditorGUILayout.ObjectField("Target Renderer", targetRenderer, typeof(Renderer), true);
        baseEmissionColor = EditorGUILayout.ColorField("Base Emission Color", baseEmissionColor);
        sensitivity = EditorGUILayout.FloatField("Sensitivity", sensitivity);
        emissionMultiplier = EditorGUILayout.FloatField("Emission Multiplier", emissionMultiplier);
        maxIntensity = EditorGUILayout.FloatField("Max HDR Intensity Clamp", maxIntensity);
        sampleRate = EditorGUILayout.Slider("Sample Rate (seconds)", sampleRate, 0.01f, 0.5f);

        if (GUILayout.Button("Bake + Assign"))
        {
            if (audioClip == null || targetRenderer == null)
            {
                EditorUtility.DisplayDialog("Missing Fields", "Please assign an AudioClip and a Renderer.", "OK");
                return;
            }

            BakeAndAssign();
        }
    }

    void BakeAndAssign()
    {
        GameObject go = targetRenderer.gameObject;

        string basePath = "Assets/GeneratedEmission/";
        Directory.CreateDirectory(basePath);

        string animName = $"{go.name}_{audioClip.name}_BassApproxEmission.mat0.anim";
        string controllerName = $"{go.name}_BassApproxEmissionController.controller";

        string animPath = Path.Combine(basePath, animName);
        string controllerPath = Path.Combine(basePath, controllerName);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = 1f / sampleRate;

        int samplesPerStep = Mathf.FloorToInt(sampleRate * audioClip.frequency);
        int totalSteps = Mathf.FloorToInt(audioClip.length / sampleRate);

        List<Keyframe> rKeys = new();
        List<Keyframe> gKeys = new();
        List<Keyframe> bKeys = new();

        float[] samples = new float[audioClip.samples * audioClip.channels];
        audioClip.GetData(samples, 0);

        for (int step = 0; step < totalSteps; step++)
        {
            int start = step * samplesPerStep;
            int end = Mathf.Min(start + samplesPerStep, samples.Length);

            // Approximate bass by averaging absolute value of samples with a smoothing filter
            // Here: we sum only every Nth sample to emphasize slower oscillations (bass)
            float sum = 0f;
            int count = 0;
            int downsampleRate = 20; // higher = more focus on lower freq

            for (int i = start; i < end; i += downsampleRate)
            {
                sum += Mathf.Abs(samples[i]);
                count++;
            }

            float avg = (count > 0) ? sum / count : 0f;

            float intensity = avg * sensitivity * emissionMultiplier;
            intensity = Mathf.Min(intensity, maxIntensity);

            Color emission = baseEmissionColor * intensity;

            float time = step * sampleRate;
            rKeys.Add(new Keyframe(time, emission.r));
            gKeys.Add(new Keyframe(time, emission.g));
            bKeys.Add(new Keyframe(time, emission.b));
        }

        clip.SetCurve("", typeof(Renderer), "material._EmissionColor.r", new AnimationCurve(rKeys.ToArray()));
        clip.SetCurve("", typeof(Renderer), "material._EmissionColor.g", new AnimationCurve(gKeys.ToArray()));
        clip.SetCurve("", typeof(Renderer), "material._EmissionColor.b", new AnimationCurve(bKeys.ToArray()));

        AssetDatabase.CreateAsset(clip, animPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var state = controller.layers[0].stateMachine.AddState("BassApproxEmission");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        Animator animator = go.GetComponent<Animator>();
        if (!animator)
            animator = go.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;

        EditorUtility.DisplayDialog("Done!", $"Bass-approximate emission animation baked and assigned to {go.name}.", "OK");
        Selection.activeObject = go;
    }
}

