using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[InitializeOnLoad]
public static class HackedAnimationBuilder
{
    const string HackedSource = "Assets/Animations/Hacked/Remy@Agony.fbx";
    const string MixamoFolder = "Assets/Animations/Mixamo";
    const string OutputFolder = "Assets/Animations/Hacked";
    const string BakedFolder = "Assets/Animations/Mixamo/Baked";
    const string HackedState = "Hacked";
    const string SessionKey = "HackedAnimationBuilder.Tried.5";
    const float BakeFrameRate = 30f;

    const string GolemModel = "Assets/Golem_Rigged.fbx";
    const string MushroomModel = "Assets/Mushroom_Rigged.fbx";
    const string RangedController = "Assets/Animations/RangedAnimator.controller";
    const string MushroomController = "Assets/Animations/ControllerAnimator.controller";
    const string RobotController = "Assets/Animations/RobotMeleeAnimator.controller";

    static readonly string[] LoopingClips = { "Walking", "Zombie Idle", "Zombie Running" };

    static readonly (HumanBodyBones source, string[] targets)[] RotationBones =
    {
        (HumanBodyBones.Hips, new[] { "torso", "DEF-spine" }),
        (HumanBodyBones.Spine, new[] { "spine_fk.002", "DEF-spine.001" }),
        (HumanBodyBones.Chest, new[] { "DEF-spine.002" }),
        (HumanBodyBones.UpperChest, new[] { "spine_fk.003", "DEF-spine.003" }),
        (HumanBodyBones.Neck, new[] { "DEF-spine.004" }),
        (HumanBodyBones.Head, new[] { "DEF-spine.005", "DEF-spine.006" }),
        (HumanBodyBones.LeftShoulder, new[] { "ORG-shoulder.L" }),
        (HumanBodyBones.RightShoulder, new[] { "ORG-shoulder.R" }),
    };

    static readonly (HumanBodyBones source, HumanBodyBones sourceChild, string target, string targetChild)[] DirectionBones =
    {
        (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "DEF-upper_arm.L", "DEF-forearm.L"),
        (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "DEF-forearm.L", "DEF-hand.L"),
        (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "DEF-upper_arm.R", "DEF-forearm.R"),
        (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "DEF-forearm.R", "DEF-hand.R"),
        (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "DEF-thigh.L", "DEF-shin.L"),
        (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "DEF-shin.L", "DEF-foot.L"),
        (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, "DEF-foot.L", "DEF-toe.L"),
        (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "DEF-thigh.R", "DEF-shin.R"),
        (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "DEF-shin.R", "DEF-foot.R"),
        (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, "DEF-foot.R", "DEF-toe.R"),
    };

    static readonly string[] HipTargets = { "torso", "DEF-spine" };

    static HackedAnimationBuilder()
    {
        EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;
        if (AssetImporter.GetAtPath(HackedSource) == null || AssetImporter.GetAtPath(MixamoPath("Walking")) == null)
            return;
        if (!NeedsBuild())
            return;

        SessionState.SetBool(SessionKey, true);
        Run();
    }

    static bool NeedsBuild()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(OutputFolder + "/GolemHacked.anim") == null)
            return true;
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(BakedFolder + "/Golem Walking.anim") == null)
            return true;
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(BakedFolder + "/Mushroom Walking.anim") == null)
            return true;
        return !HasState(RobotController, "Scream")
            || !HasState(RangedController, "Start Walking") || !HasState(MushroomController, "Start Walking") || !HasState(RobotController, HackedState);
    }

    static bool HasState(string controllerPath, string stateName)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        return controller != null && FindState(controller, stateName) != null;
    }

    static string MixamoPath(string clipName) => MixamoFolder + "/Ch46_nonPBR@" + clipName + ".fbx";

    [MenuItem("Tools/Enemies/Build Enemy Animations")]
    public static void Run()
    {
        var agony = ImportHumanoid(HackedSource, "Agony");
        if (agony == null)
        {
            Debug.LogError("[HackedAnimationBuilder] Could not load the Agony clip from " + HackedSource);
            return;
        }

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var name in new[] { "Walking", "Start Walking", "Stop Walking", "Zombie Scream", "Zombie Idle", "Zombie Running", "Zombie Attack" })
        {
            var clip = ImportHumanoid(MixamoPath(name), name);
            if (clip == null)
            {
                Debug.LogError("[HackedAnimationBuilder] Could not load " + MixamoPath(name));
                return;
            }
            clips[name] = clip;
        }

        if (!AssetDatabase.IsValidFolder(BakedFolder))
            AssetDatabase.CreateFolder(MixamoFolder, "Baked");

        var golemHacked = Bake(agony, HackedSource, GolemModel, OutputFolder + "/GolemHacked.anim", false);
        var mushroomHacked = Bake(agony, HackedSource, MushroomModel, OutputFolder + "/MushroomHacked.anim", false);

        var golem = new Dictionary<string, AnimationClip>();
        foreach (var name in new[] { "Walking", "Start Walking", "Stop Walking" })
            golem[name] = Bake(clips[name], MixamoPath(name), GolemModel, BakedFolder + "/Golem " + name + ".anim", LoopingClips.Contains(name));

        var mushroom = new Dictionary<string, AnimationClip>();
        foreach (var name in new[] { "Walking", "Start Walking", "Stop Walking" })
            mushroom[name] = Bake(clips[name], MixamoPath(name), MushroomModel, BakedFolder + "/Mushroom " + name + ".anim", LoopingClips.Contains(name));

        if (golem.Values.Any(c => c == null) || mushroom.Values.Any(c => c == null) || golemHacked == null || mushroomHacked == null)
        {
            Debug.LogError("[HackedAnimationBuilder] A bake failed, controllers were left unchanged");
            return;
        }

        var ranged = Load(RangedController);
        SetHackedState(ranged, golemHacked);
        SetUpWalking(ranged, golem);
        EditorUtility.SetDirty(ranged);

        var controller = Load(MushroomController);
        SetHackedState(controller, mushroomHacked);
        SetUpWalking(controller, mushroom);
        EditorUtility.SetDirty(controller);

        var robot = Load(RobotController);
        SetHackedState(robot, agony);
        SetUpZombie(robot, clips);
        EditorUtility.SetDirty(robot);

        AssetDatabase.SaveAssets();
        Debug.Log("[HackedAnimationBuilder] Done.");
    }

    static AnimatorController Load(string path) => AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

    static AnimationClip ImportHumanoid(string path, string clipName)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
            return null;

        bool loop = LoopingClips.Contains(clipName);
        bool changed = importer.animationType != ModelImporterAnimationType.Human
            || importer.materialImportMode != ModelImporterMaterialImportMode.None;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;

        var clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            importer.SaveAndReimport();
            clips = importer.defaultClipAnimations;
            changed = true;
        }

        foreach (var clip in clips)
        {
            changed |= clip.name != clipName || !clip.lockRootRotation || !clip.lockRootHeightY || clip.lockRootPositionXZ || clip.loopTime != loop;
            clip.name = clipName;
            clip.loopTime = loop;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = false;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }

        if (changed)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }

    static AnimationClip Bake(AnimationClip source, string sourcePath, string modelPath, string outputPath, bool loop)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        var sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<Avatar>().FirstOrDefault();
        if (model == null || sourceModel == null || sourceAvatar == null || !sourceAvatar.isHuman)
        {
            Debug.LogError("[HackedAnimationBuilder] Missing model or humanoid avatar for " + outputPath);
            return null;
        }

        var target = (GameObject)Object.Instantiate(model);
        var actor = (GameObject)Object.Instantiate(sourceModel);
        target.hideFlags = HideFlags.HideAndDontSave;
        actor.hideFlags = HideFlags.HideAndDontSave;
        target.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var graph = PlayableGraph.Create("EnemyBake");

        try
        {
            var animator = actor.GetComponent<Animator>();
            if (animator == null)
                animator = actor.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.avatar = sourceAvatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();

            var bones = target.GetComponentsInChildren<Transform>(true).Where(t => t != target.transform).ToArray();
            var order = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++)
                order[bones[i]] = i;
            var byName = new Dictionary<string, Transform>();
            foreach (var bone in bones)
                byName.TryAdd(bone.name, bone);

            var restLocalRotation = bones.Select(t => t.localRotation).ToArray();
            var restLocalPosition = bones.Select(t => t.localPosition).ToArray();
            var restWorldRotation = bones.ToDictionary(t => t, t => t.rotation);
            var restWorldPosition = bones.ToDictionary(t => t, t => t.position);

            var sourceBones = new Dictionary<HumanBodyBones, Transform>();
            foreach (HumanBodyBones id in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (id == HumanBodyBones.LastBone)
                    continue;
                var t = animator.GetBoneTransform(id);
                if (t != null)
                    sourceBones[id] = t;
            }
            if (!sourceBones.ContainsKey(HumanBodyBones.UpperChest) && sourceBones.ContainsKey(HumanBodyBones.Chest))
                sourceBones[HumanBodyBones.UpperChest] = sourceBones[HumanBodyBones.Chest];

            var sourceRestRotation = sourceBones.ToDictionary(p => p.Key, p => p.Value.rotation);
            Vector3 sourceRestHips = sourceBones[HumanBodyBones.Hips].position;

            Vector3 sourceRight = actor.transform.right;
            Vector3 targetRight = byName["DEF-thigh.R"].position - byName["DEF-thigh.L"].position;
            targetRight.y = 0f;
            Quaternion facing = Quaternion.FromToRotation(sourceRight.normalized, targetRight.normalized);
            float scale = byName["DEF-spine"].position.y / Mathf.Max(0.01f, sourceRestHips.y);

            var steps = new List<(int order, System.Action apply)>();
            foreach (var entry in RotationBones)
            {
                if (!sourceBones.TryGetValue(entry.source, out var src))
                    continue;
                var id = entry.source;
                foreach (var name in entry.targets)
                {
                    if (!byName.TryGetValue(name, out var tgt))
                        continue;
                    bool moveHips = id == HumanBodyBones.Hips && HipTargets.Contains(name);
                    steps.Add((order[tgt], () =>
                    {
                        Quaternion delta = src.rotation * Quaternion.Inverse(sourceRestRotation[id]);
                        tgt.rotation = facing * delta * Quaternion.Inverse(facing) * restWorldRotation[tgt];
                        if (moveHips)
                            tgt.position = restWorldPosition[tgt] + facing * (src.position - sourceRestHips) * scale;
                    }));
                }
            }
            foreach (var entry in DirectionBones)
            {
                if (!sourceBones.TryGetValue(entry.source, out var src) || !sourceBones.TryGetValue(entry.sourceChild, out var srcChild))
                    continue;
                if (!byName.TryGetValue(entry.target, out var tgt) || !byName.TryGetValue(entry.targetChild, out var tgtChild))
                    continue;
                steps.Add((order[tgt], () =>
                {
                    Vector3 current = tgtChild.position - tgt.position;
                    Vector3 wanted = facing * (srcChild.position - src.position);
                    if (current.sqrMagnitude > 1e-8f && wanted.sqrMagnitude > 1e-8f)
                        tgt.rotation = Quaternion.FromToRotation(current, wanted) * tgt.rotation;
                }));
            }
            steps.Sort((x, y) => x.order.CompareTo(y.order));

            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Bake", animator);
            var playable = AnimationClipPlayable.Create(graph, source);
            playable.SetApplyFootIK(false);
            output.SetSourcePlayable(playable);

            int frameCount = Mathf.Max(2, Mathf.CeilToInt(source.length * BakeFrameRate) + 1);
            var rotations = new Quaternion[bones.Length, frameCount];
            var positions = new Vector3[bones.Length, frameCount];

            for (int f = 0; f < frameCount; f++)
            {
                playable.SetTime(Mathf.Min(f / BakeFrameRate, source.length));
                graph.Evaluate(0f);

                for (int b = 0; b < bones.Length; b++)
                {
                    bones[b].localRotation = restLocalRotation[b];
                    bones[b].localPosition = restLocalPosition[b];
                }
                foreach (var step in steps)
                    step.apply();

                for (int b = 0; b < bones.Length; b++)
                {
                    rotations[b, f] = bones[b].localRotation;
                    positions[b, f] = bones[b].localPosition;
                }
            }

            var clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(outputPath), frameRate = BakeFrameRate };
            int animated = 0;

            for (int b = 0; b < bones.Length; b++)
            {
                string path = AnimationUtility.CalculateTransformPath(bones[b], target.transform);
                bool rotates = false;
                bool moves = false;
                for (int f = 0; f < frameCount; f++)
                {
                    rotates |= Quaternion.Angle(restLocalRotation[b], rotations[b, f]) > 0.05f;
                    moves |= (restLocalPosition[b] - positions[b, f]).sqrMagnitude > 1e-8f;
                }

                if (rotates)
                {
                    var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                    Quaternion previous = rotations[b, 0];
                    for (int f = 0; f < frameCount; f++)
                    {
                        Quaternion q = rotations[b, f];
                        if (Quaternion.Dot(previous, q) < 0f)
                            q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        previous = q;
                        float t = f / BakeFrameRate;
                        curves[0].AddKey(t, q.x);
                        curves[1].AddKey(t, q.y);
                        curves[2].AddKey(t, q.z);
                        curves[3].AddKey(t, q.w);
                    }
                    clip.SetCurve(path, typeof(Transform), "localRotation.x", curves[0]);
                    clip.SetCurve(path, typeof(Transform), "localRotation.y", curves[1]);
                    clip.SetCurve(path, typeof(Transform), "localRotation.z", curves[2]);
                    clip.SetCurve(path, typeof(Transform), "localRotation.w", curves[3]);
                    animated++;
                }

                if (moves)
                {
                    var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                    for (int f = 0; f < frameCount; f++)
                    {
                        float t = f / BakeFrameRate;
                        curves[0].AddKey(t, positions[b, f].x);
                        curves[1].AddKey(t, positions[b, f].y);
                        curves[2].AddKey(t, positions[b, f].z);
                    }
                    clip.SetCurve(path, typeof(Transform), "localPosition.x", curves[0]);
                    clip.SetCurve(path, typeof(Transform), "localPosition.y", curves[1]);
                    clip.SetCurve(path, typeof(Transform), "localPosition.z", curves[2]);
                }
            }

            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);
                EditorUtility.SetDirty(existing);
                clip = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(clip, outputPath);
            }

            Debug.Log($"[HackedAnimationBuilder] Baked {clip.name}: {animated} bones, {source.length:F2}s");
            return clip;
        }
        finally
        {
            graph.Destroy();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(actor);
        }
    }

    static AnimatorState FindState(AnimatorController controller, string name)
    {
        return controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
    }

    static AnimatorState GetOrAddState(AnimatorController controller, string name, Vector3 position)
    {
        var state = FindState(controller, name);
        if (state == null)
            state = controller.layers[0].stateMachine.AddState(name, position);
        state.writeDefaultValues = true;
        return state;
    }

    static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (controller.parameters.All(p => p.name != name))
            controller.AddParameter(name, type);
    }

    static void ClearTransitions(AnimatorState state, System.Func<AnimatorStateTransition, bool> match)
    {
        foreach (var transition in state.transitions.Where(match).ToArray())
            state.RemoveTransition(transition);
    }

    static bool UsesParameter(AnimatorStateTransition transition, string parameter)
    {
        return transition.conditions.Any(c => c.parameter == parameter);
    }

    static AnimatorStateTransition Connect(AnimatorState from, AnimatorState to, float duration, float? exitTime, params (AnimatorConditionMode mode, string parameter)[] conditions)
    {
        var transition = from.AddTransition(to);
        transition.duration = duration;
        transition.hasExitTime = exitTime.HasValue;
        transition.exitTime = exitTime ?? 0f;
        transition.hasFixedDuration = true;
        foreach (var condition in conditions)
            transition.AddCondition(condition.mode, 0f, condition.parameter);
        return transition;
    }

    static void SetHackedState(AnimatorController controller, AnimationClip clip)
    {
        var state = GetOrAddState(controller, HackedState, new Vector3(250f, 380f, 0f));
        state.motion = clip;
    }

    static void SetUpWalking(AnimatorController controller, Dictionary<string, AnimationClip> clips)
    {
        EnsureParameter(controller, "IsMoving", AnimatorControllerParameterType.Bool);

        var idle = FindState(controller, "rig|Idle");
        var walk = FindState(controller, "rig|Walk");
        var start = GetOrAddState(controller, "Start Walking", new Vector3(500f, 0f, 0f));
        var stop = GetOrAddState(controller, "Stop Walking", new Vector3(500f, 200f, 0f));

        walk.motion = clips["Walking"];
        start.motion = clips["Start Walking"];
        stop.motion = clips["Stop Walking"];
        start.speed = 1.5f;
        stop.speed = 1.5f;

        foreach (var state in new[] { idle, walk, start, stop })
            ClearTransitions(state, t => UsesParameter(t, "IsMoving") || t.destinationState == start || t.destinationState == stop || (state == start || state == stop));

        Connect(idle, start, 0.15f, null, (AnimatorConditionMode.If, "IsMoving"));
        Connect(start, walk, 0.2f, 0.6f);
        Connect(start, stop, 0.15f, null, (AnimatorConditionMode.IfNot, "IsMoving"));
        Connect(walk, stop, 0.15f, null, (AnimatorConditionMode.IfNot, "IsMoving"));
        Connect(stop, idle, 0.25f, 0.6f);
        Connect(stop, start, 0.15f, null, (AnimatorConditionMode.If, "IsMoving"));
    }

    static void SetUpZombie(AnimatorController controller, Dictionary<string, AnimationClip> clips)
    {
        var idle = FindState(controller, "Idle");
        var run = FindState(controller, "Run");
        var attack = FindState(controller, "Attack");
        idle.motion = clips["Zombie Idle"];
        run.motion = clips["Zombie Running"];
        attack.motion = clips["Zombie Attack"];

        var scream = GetOrAddState(controller, "Scream", new Vector3(0f, 250f, 0f));
        scream.motion = clips["Zombie Scream"];
        ClearTransitions(scream, t => true);
        Connect(scream, idle, 0.25f, 0.9f);
    }
}
