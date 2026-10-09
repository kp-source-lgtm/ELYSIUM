using System.Collections.Generic;
using UnityEngine;

public static class Ragdoll
{
    private const float JointLimit = 35f;
    private const float LimbRadiusRatio = 0.2f;

    public static bool TryBuild(GameObject root, Vector3 knockback)
    {
        Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        foreach (Transform child in root.GetComponentsInChildren<Transform>())
            bones[child.name] = child;

        if (!bones.TryGetValue("DEF-spine", out Transform hips) ||
            !bones.TryGetValue("DEF-spine.003", out Transform chest) ||
            !bones.TryGetValue("DEF-spine.004", out Transform neck) ||
            !bones.TryGetValue("DEF-spine.006", out Transform head) ||
            !bones.TryGetValue("DEF-thigh.L", out Transform leftThigh) ||
            !bones.TryGetValue("DEF-thigh.R", out Transform rightThigh))
            return false;

        foreach (Animator animator in root.GetComponentsInChildren<Animator>())
            animator.enabled = false;

        foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            skin.updateWhenOffscreen = true;

        float torsoRadius = 0.5f * Vector3.Distance(leftThigh.position, rightThigh.position);
        List<Rigidbody> bodies = new List<Rigidbody>();
        List<Collider> colliders = new List<Collider>();

        Rigidbody hipsBody = AddCapsule(hips, chest.position, torsoRadius, null, bodies, colliders);
        Rigidbody chestBody = AddCapsule(chest, neck.position, torsoRadius, hipsBody, bodies, colliders);
        AddHead(head, neck, torsoRadius * 0.8f, colliders);

        AddLimb(bones, "DEF-thigh.L", "DEF-shin.L", "DEF-foot.L", hipsBody, bodies, colliders);
        AddLimb(bones, "DEF-thigh.R", "DEF-shin.R", "DEF-foot.R", hipsBody, bodies, colliders);
        AddLimb(bones, "DEF-upper_arm.L", "DEF-forearm.L", "DEF-hand.L", chestBody, bodies, colliders);
        AddLimb(bones, "DEF-upper_arm.R", "DEF-forearm.R", "DEF-hand.R", chestBody, bodies, colliders);

        AttachLooseBones(root, bodies);
        IgnoreSelfCollisions(colliders);

        foreach (Rigidbody body in bodies)
            body.AddForce(knockback, ForceMode.VelocityChange);

        return true;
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
        joint.lowTwistLimit = new SoftJointLimit { limit = -JointLimit };
        joint.highTwistLimit = new SoftJointLimit { limit = JointLimit };
        joint.swing1Limit = new SoftJointLimit { limit = JointLimit };
        joint.swing2Limit = new SoftJointLimit { limit = JointLimit };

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
