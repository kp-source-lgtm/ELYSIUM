using System.Collections.Generic;
using UnityEngine;

public static class Ragdoll
{
    private const float MinJointLimit = 25f;
    private const float MaxJointLimit = 50f;
    private const float LimbRadiusRatio = 0.2f;
    private const float PoseJitter = 25f;
    private const float KnockbackSpread = 30f;
    private const float MinKnockbackScale = 0.75f;
    private const float MaxKnockbackScale = 1.25f;
    private const float LimbKick = 2.5f;
    private const float LimbSpin = 8f;
    private const float BodySpin = 5f;

    private static float jointLimit = MinJointLimit;

    private static readonly string[][] Rigs =
    {
  
        new[]
        {
            "DEF-spine", "DEF-spine.003", "DEF-spine.004", "DEF-spine.006",
            "DEF-thigh.L", "DEF-shin.L", "DEF-foot.L",
            "DEF-thigh.R", "DEF-shin.R", "DEF-foot.R",
            "DEF-upper_arm.L", "DEF-forearm.L", "DEF-hand.L",
            "DEF-upper_arm.R", "DEF-forearm.R", "DEF-hand.R"
        },
    
        new[]
        {
            "hips", "chest", "neck", "head",
            "thigh_L", "shin_L", "foot_L",
            "thigh_R", "shin_R", "foot_R",
            "upper_arm_L", "forearm_L", "hand_L",
            "upper_arm_R", "forearm_R", "hand_R"
        }
    };

    public static bool TryBuild(GameObject root, Vector3 knockback)
    {
        Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        foreach (Transform child in root.GetComponentsInChildren<Transform>())
            bones[child.name] = child;

        string[] rig = null;
        foreach (string[] candidate in Rigs)
        {
            if (bones.ContainsKey(candidate[0]) && bones.ContainsKey(candidate[1]) &&
                bones.ContainsKey(candidate[2]) && bones.ContainsKey(candidate[3]) &&
                bones.ContainsKey(candidate[4]) && bones.ContainsKey(candidate[7]))
            {
                rig = candidate;
                break;
            }
        }

        if (rig == null)
            return false;

        Transform hips = bones[rig[0]];
        Transform chest = bones[rig[1]];
        Transform neck = bones[rig[2]];
        Transform head = bones[rig[3]];
        Transform leftThigh = bones[rig[4]];
        Transform rightThigh = bones[rig[7]];

        foreach (Animator animator in root.GetComponentsInChildren<Animator>())
            animator.enabled = false;

        foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            skin.updateWhenOffscreen = true;

        jointLimit = Random.Range(MinJointLimit, MaxJointLimit);
        RandomizePose(bones, rig);

        float torsoRadius = 0.5f * Vector3.Distance(leftThigh.position, rightThigh.position);
        List<Rigidbody> bodies = new List<Rigidbody>();
        List<Collider> colliders = new List<Collider>();

        Rigidbody hipsBody = AddCapsule(hips, chest.position, torsoRadius, null, bodies, colliders);
        Rigidbody chestBody = AddCapsule(chest, neck.position, torsoRadius, hipsBody, bodies, colliders);
        AddHead(head, neck, torsoRadius * 0.8f, colliders);

        AddLimb(bones, rig[4], rig[5], rig[6], hipsBody, bodies, colliders);
        AddLimb(bones, rig[7], rig[8], rig[9], hipsBody, bodies, colliders);
        AddLimb(bones, rig[10], rig[11], rig[12], chestBody, bodies, colliders);
        AddLimb(bones, rig[13], rig[14], rig[15], chestBody, bodies, colliders);

        AttachLooseBones(root, bodies);
        IgnoreSelfCollisions(colliders);

        Launch(knockback, hipsBody, bodies);

        return true;
    }

    private static void RandomizePose(Dictionary<string, Transform> bones, string[] rig)
    {
        for (int i = 1; i < rig.Length; i++)
        {
            if (i == 2 || !bones.TryGetValue(rig[i], out Transform bone))
                continue;

            bone.localRotation = Quaternion.Euler(Random.insideUnitSphere * PoseJitter) * bone.localRotation;
        }
    }

    private static void Launch(Vector3 knockback, Rigidbody hipsBody, List<Rigidbody> bodies)
    {
        Quaternion spread = Quaternion.AngleAxis(Random.Range(-KnockbackSpread, KnockbackSpread), Vector3.up);
        Vector3 launch = spread * knockback * Random.Range(MinKnockbackScale, MaxKnockbackScale);

        foreach (Rigidbody body in bodies)
        {
            body.AddForce(launch + Random.insideUnitSphere * LimbKick, ForceMode.VelocityChange);
            body.AddTorque(Random.insideUnitSphere * LimbSpin, ForceMode.VelocityChange);
        }

        hipsBody.AddTorque(Random.onUnitSphere * BodySpin, ForceMode.VelocityChange);
    }

    private static void AddLimb(
        Dictionary<string, Transform> bones,
        string upper,
        string lower,
        string end,
        Rigidbody parent,
        List<Rigidbody> bodies,
        List<Collider> colliders)
    {
        if (!bones.TryGetValue(upper, out Transform upperBone) ||
            !bones.TryGetValue(lower, out Transform lowerBone) ||
            !bones.TryGetValue(end, out Transform endBone))
            return;

        float upperRadius = Vector3.Distance(upperBone.position, lowerBone.position) * LimbRadiusRatio;
        float lowerRadius = Vector3.Distance(lowerBone.position, endBone.position) * LimbRadiusRatio;

        Rigidbody upperBody = AddCapsule(upperBone, lowerBone.position, upperRadius, parent, bodies, colliders);
        AddCapsule(lowerBone, endBone.position, lowerRadius, upperBody, bodies, colliders);
    }

    private static Rigidbody AddCapsule(
        Transform bone,
        Vector3 end,
        float radius,
        Rigidbody parent,
        List<Rigidbody> bodies,
        List<Collider> colliders)
    {
        Vector3 localEnd = bone.InverseTransformPoint(end);
        int axis = LongestAxis(localEnd);

        CapsuleCollider capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = axis;
        capsule.center = localEnd * 0.5f;
        capsule.height = Mathf.Abs(localEnd[axis]);
        capsule.radius = radius / Mathf.Abs(bone.lossyScale.x);
        colliders.Add(capsule);

        return AddBody(bone, parent, bodies);
    }

    private static void AddHead(Transform head, Transform neck, float radius, List<Collider> colliders)
    {
        Vector3 up = (head.position - neck.position).normalized;

        SphereCollider sphere = head.gameObject.AddComponent<SphereCollider>();
        sphere.center = head.InverseTransformPoint(head.position + up * radius);
        sphere.radius = radius / Mathf.Abs(head.lossyScale.x);
        colliders.Add(sphere);
    }

    private static Rigidbody AddBody(Transform bone, Rigidbody parent, List<Rigidbody> bodies)
    {
        Rigidbody body = bone.gameObject.AddComponent<Rigidbody>();
        bodies.Add(body);

        if (parent == null)
            return body;

        CharacterJoint joint = bone.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = parent;
        joint.enableProjection = true;
        joint.lowTwistLimit = new SoftJointLimit { limit = -jointLimit };
        joint.highTwistLimit = new SoftJointLimit { limit = jointLimit };
        joint.swing1Limit = new SoftJointLimit { limit = jointLimit };
        joint.swing2Limit = new SoftJointLimit { limit = jointLimit };

        return body;
    }

    private static void AttachLooseBones(GameObject root, List<Rigidbody> bodies)
    {
        HashSet<Transform> bodyBones = new HashSet<Transform>();
        foreach (Rigidbody body in bodies)
            bodyBones.Add(body.transform);

        foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            foreach (Transform bone in skin.bones)
            {
                if (bone == null || FollowsBody(bone, bodyBones))
                    continue;

                bone.SetParent(NearestBody(bone.position, bodies), true);
            }
        }
    }

    private static bool FollowsBody(Transform bone, HashSet<Transform> bodyBones)
    {
        for (Transform current = bone; current != null; current = current.parent)
        {
            if (bodyBones.Contains(current))
                return true;
        }

        return false;
    }

    private static Transform NearestBody(Vector3 position, List<Rigidbody> bodies)
    {
        Transform nearest = bodies[0].transform;
        float nearestDistance = float.MaxValue;

        foreach (Rigidbody body in bodies)
        {
            float distance = (body.transform.position - position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = body.transform;
            }
        }

        return nearest;
    }

    private static void IgnoreSelfCollisions(List<Collider> colliders)
    {
        for (int i = 0; i < colliders.Count; i++)
        {
            for (int j = i + 1; j < colliders.Count; j++)
                Physics.IgnoreCollision(colliders[i], colliders[j]);
        }
    }

    private static int LongestAxis(Vector3 vector)
    {
        Vector3 size = new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));

        if (size.x >= size.y && size.x >= size.z)
            return 0;

        return size.y >= size.z ? 1 : 2;
    }
}
