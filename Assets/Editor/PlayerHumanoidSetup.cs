using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Switches the player model to a Humanoid rig so animations from Mixamo,
// Quaternius and similar packs can play on it. Run once from
// Tools > Player > Set Up Humanoid Rig, then check the Console.
public static class PlayerHumanoidSetup
{
    const string MainPath = "Assets/MainCharacter_Rigged.fbx";
    const string ParryPath = "Assets/MainCharacter_Rigged 1.fbx";

    // Unity humanoid bone -> bone in the Rigify skeleton
    static readonly Dictionary<string, string> BoneMap = new Dictionary<string, string>
    {
        { "Hips", "torso" },
        { "Spine", "spine_fk.002" },
        { "Chest", "spine_fk.003" },
        { "Neck", "ORG-spine.004" },
        { "Head", "ORG-spine.006" },

        { "LeftShoulder", "ORG-shoulder.L" },
        { "LeftUpperArm", "DEF-upper_arm.L" },
        { "LeftLowerArm", "DEF-forearm.L" },
        { "LeftHand", "DEF-hand.L" },
        { "RightShoulder", "ORG-shoulder.R" },
        { "RightUpperArm", "DEF-upper_arm.R" },
        { "RightLowerArm", "DEF-forearm.R" },
        { "RightHand", "DEF-hand.R" },

        { "LeftUpperLeg", "DEF-thigh.L" },
        { "LeftLowerLeg", "DEF-shin.L" },
        { "LeftFoot", "DEF-foot.L" },
        { "LeftToes", "DEF-toe.L" },
        { "RightUpperLeg", "DEF-thigh.R" },
        { "RightLowerLeg", "DEF-shin.R" },
        { "RightFoot", "DEF-foot.R" },
        { "RightToes", "DEF-toe.R" },
    };

    static readonly (string human, string rig)[] Fingers =
    {
        ("Thumb", "thumb"), ("Index", "f_index"), ("Middle", "f_middle"),
        ("Ring", "f_ring"), ("Little", "f_pinky"),
    };

    [MenuItem("Tools/Player/Set Up Humanoid Rig")]
    public static void Run()
    {
        var main = (ModelImporter)AssetImporter.GetAtPath(MainPath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(MainPath);
        if (main == null || model == null)
        {
            Debug.LogError($"[PlayerHumanoidSetup] Could not find {MainPath}");
            return;
        }

        var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
        var human = new List<HumanBone>();
        foreach (var pair in BoneMap)
            AddBone(human, names, pair.Key, pair.Value);
        foreach (var side in new[] { ("Left", "L"), ("Right", "R") })
        {
            foreach (var finger in Fingers)
            {
                AddBone(human, names, $"{side.Item1} {finger.human} Proximal", $"DEF-{finger.rig}.01.{side.Item2}");
                AddBone(human, names, $"{side.Item1} {finger.human} Intermediate", $"DEF-{finger.rig}.02.{side.Item2}");
                AddBone(human, names, $"{side.Item1} {finger.human} Distal", $"DEF-{finger.rig}.03.{side.Item2}");
            }
        }

        var skeleton = model.GetComponentsInChildren<Transform>(true)
            .Select(t => new SkeletonBone
            {
                name = t.name,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale,
            })
            .ToArray();

        var description = main.humanDescription;
        description.human = human.ToArray();
        description.skeleton = skeleton;
        description.upperArmTwist = 0.5f;
        description.lowerArmTwist = 0.5f;
        description.upperLegTwist = 0.5f;
        description.lowerLegTwist = 0.5f;
        description.armStretch = 0.05f;
        description.legStretch = 0.05f;
        description.feetSpacing = 0f;
        description.hasTranslationDoF = false;

        main.animationType = ModelImporterAnimationType.Human;
        main.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        main.humanDescription = description;
        KeepClipsInPlace(main);
        main.SaveAndReimport();

        var avatar = AssetDatabase.LoadAllAssetsAtPath(MainPath).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            Debug.LogError("[PlayerHumanoidSetup] The Humanoid avatar is not valid. Open the model's Rig tab > Configure to see which bone Unity rejects.");
            return;
        }

        var parry = (ModelImporter)AssetImporter.GetAtPath(ParryPath);
        if (parry != null)
        {
            parry.animationType = ModelImporterAnimationType.Human;
            parry.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            parry.sourceAvatar = avatar;
            KeepClipsInPlace(parry);
            parry.SaveAndReimport();
        }

        Debug.Log($"[PlayerHumanoidSetup] Done. {human.Count} bones mapped; the player is now Humanoid.");
    }

    static void AddBone(List<HumanBone> list, HashSet<string> names, string humanName, string boneName)
    {
        if (!names.Contains(boneName))
        {
            Debug.LogWarning($"[PlayerHumanoidSetup] Bone {boneName} not found, skipping {humanName}");
            return;
        }
        var bone = new HumanBone { humanName = humanName, boneName = boneName };
        bone.limit.useDefaultValues = true;
        list.Add(bone);
    }

    // The game moves the player in code, so bake all root movement into the
    // pose to keep the clips playing in place, as they did with the Generic rig.
    static void KeepClipsInPlace(ModelImporter importer)
    {
        var clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
    }
}
