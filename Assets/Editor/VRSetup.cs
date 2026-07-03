using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

// One-click VR setup: Tools > Island Survival > Enable OpenXR.
// Assigns the OpenXR loader for Standalone and enables common controller profiles.
public static class VRSetup
{
    [MenuItem("Tools/Island Survival/Enable OpenXR (PC VR)")]
    public static void EnableOpenXR()
    {
        try
        {
            var group = BuildTargetGroup.Standalone;

            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                if (!AssetDatabase.IsValidFolder("Assets/XR"))
                {
                    AssetDatabase.CreateFolder("Assets", "XR");
                }
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            var settings = perTarget.SettingsForBuildTarget(group);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                perTarget.SetSettingsForBuildTarget(group, settings);
                AssetDatabase.AddObjectToAsset(settings, perTarget);
            }
            if (settings.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                settings.Manager = manager;
                AssetDatabase.AddObjectToAsset(manager, perTarget);
            }

            bool assigned = XRPackageMetadataStore.AssignLoader(settings.Manager,
                "UnityEngine.XR.OpenXR.OpenXRLoader", group);
            Debug.Log(assigned
                ? "[VRSetup] OpenXR loader assigned for Standalone."
                : "[VRSetup] Could not assign OpenXR loader (is the OpenXR package installed?).");

            EnableInteractionProfiles(group);

            AssetDatabase.SaveAssets();
            Debug.Log("[VRSetup] Done. Check Project Settings > XR Plug-in Management to verify.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[VRSetup] Failed: " + e.Message +
                "\nEnable OpenXR manually in Project Settings > XR Plug-in Management.");
        }
    }

    static void EnableInteractionProfiles(BuildTargetGroup group)
    {
        var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (openXr == null)
        {
            Debug.LogWarning("[VRSetup] OpenXR settings not found; add a controller interaction profile manually.");
            return;
        }

        EnableFeature(openXr.GetFeature<OculusTouchControllerProfile>(), "Oculus/Meta Touch");
        EnableFeature(openXr.GetFeature<ValveIndexControllerProfile>(), "Valve Index");
        EnableFeature(openXr.GetFeature<HTCViveControllerProfile>(), "HTC Vive");
        EnableFeature(openXr.GetFeature<KHRSimpleControllerProfile>(), "Khronos Simple");
    }

    static void EnableFeature(UnityEngine.XR.OpenXR.Features.OpenXRFeature feature, string label)
    {
        if (feature != null)
        {
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
            Debug.Log($"[VRSetup] Enabled interaction profile: {label}");
        }
    }
}
