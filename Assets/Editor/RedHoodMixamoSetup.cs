using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RedHoodSurvivor.Editor
{
    /// <summary>
    /// Configures the Generic 65-bone RedHood_Mixamo.fbx clips (Idle & Running) and builds
    /// the RuntimeAnimatorController (Idle <-> Running) without Humanoid retargeting distortion.
    /// </summary>
    public static class RedHoodMixamoSetup
    {
        public const string MixamoFbxPath = "Assets/Resources/Models/RedHood_Mixamo.fbx";
        public const string MixamoAlbedoPath = "Assets/Resources/Models/RedHood_Mixamo_Albedo.png";
        public const string LegacyIdleClipPath = "Assets/Resources/Models/RedHood_Mixamo_Idle.anim";
        public const string ControllerPath = "Assets/Resources/Models/RedHood_Mixamo.controller";

        public static string BuildHumanoidRigAndController()
        {
            AssetDatabase.ImportAsset(MixamoAlbedoPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(MixamoFbxPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(MixamoFbxPath) as ModelImporter;
            if (importer == null) return "ERROR: ModelImporter not found for RedHood_Mixamo.fbx";

            importer.useFileScale = true;
            importer.globalScale = 1.0f;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.importAnimation = true;

            var defaults = importer.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                var clips = new ModelImporterClipAnimation[defaults.Length];
                for (int i = 0; i < defaults.Length; i++)
                {
                    var c = defaults[i];
                    string src = (c.takeName ?? c.name ?? "").ToLowerInvariant();
                    if (src.Contains("idle")) c.name = "Idle";
                    else if (src.Contains("run")) c.name = "Running";
                    c.loopTime = true;
                    c.loopPose = false;
                    clips[i] = c;
                }
                importer.clipAnimations = clips;
            }
            importer.SaveAndReimport();

            // Remove obsolete muscle-space Idle clip asset if present
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(LegacyIdleClipPath) != null)
            {
                AssetDatabase.DeleteAsset(LegacyIdleClipPath);
            }

            AnimationClip idleClip = null;
            AnimationClip runClip = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(MixamoFbxPath))
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    if (ac.name == "Idle" || ac.name.EndsWith("|Idle")) idleClip = ac;
                    else if (ac.name == "Running" || ac.name.EndsWith("|Running")) runClip = ac;
                }
            }

            if (idleClip == null) return "ERROR: Embedded Idle AnimationClip not found in RedHood_Mixamo.fbx";
            if (runClip == null) return "ERROR: Embedded Running AnimationClip not found in RedHood_Mixamo.fbx";

            // Build AnimatorController with Idle <-> Running transitions
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("RunRate", AnimatorControllerParameterType.Float);

            var parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "RunRate") parameters[i].defaultFloat = 1.0f;
            }
            controller.parameters = parameters;

            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var runState = sm.AddState("Running");
            runState.motion = runClip;
            runState.speed = 1.0f;
            runState.speedParameterActive = true;
            runState.speedParameter = "RunRate";

            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.12f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.10f, "Speed");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.14f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Measure TRUE baked vertex bounds in Idle pose (not conservative bone AABB)
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoFbxPath);
            string bakedInfo = "none";
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab);
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                idleClip.SampleAnimation(inst, 0f);

                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    var baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    Vector3[] verts = baked.vertices;
                    float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
                    float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
                    Transform tr = smr.transform;
                    Matrix4x4 localToWorldNoScale = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 w = localToWorldNoScale.MultiplyPoint3x4(verts[i]);
                        if (w.y < minY) minY = w.y;
                        if (w.y > maxY) maxY = w.y;
                        if (w.x < minX) minX = w.x;
                        if (w.x > maxX) maxX = w.x;
                    }
                    Object.DestroyImmediate(baked);
                    bakedInfo = $"bakedMinY={minY:F4}, bakedMaxY={maxY:F4}, height={maxY - minY:F4}, X=[{minX:F4},{maxX:F4}]";
                }
                Object.DestroyImmediate(inst);
            }

            return $"MixamoGenericSetupOK | IdleClip={idleClip.name}({idleClip.length:F2}s, loop={idleClip.isLooping}) | RunClip={runClip.name}({runClip.length:F2}s, loop={runClip.isLooping}) | {bakedInfo}";
        }
    }
}
