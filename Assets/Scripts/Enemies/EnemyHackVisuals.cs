using System.Collections.Generic;
using UnityEngine;

// Sends the same state to every body mesh, not just the first/legacy renderer.
public static class EnemyHackVisuals
{
    public static Renderer[] Collect(Transform root)
    {
        var targets = new List<Renderer>();
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
                continue;
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.HasProperty("_HackAmount"))
                {
                    targets.Add(renderer);
                    break;
                }
            }
        }
        return targets.ToArray();
    }

    public static void Set(Renderer[] targets, MaterialPropertyBlock block, string name, float value)
    {
        if (targets == null || block == null) return;
        // Give all parts of a multi-mesh enemy the same vertical scan interval.
        Bounds whole = default;
        bool found = false;
        foreach (Renderer renderer in targets)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!found) { whole = renderer.bounds; found = true; }
            else whole.Encapsulate(renderer.bounds);
        }
        foreach (Renderer renderer in targets)
        {
            if (renderer == null) continue;
            Bounds bounds = found ? whole : renderer.bounds;
            renderer.GetPropertyBlock(block);
            Apply(block, renderer, bounds, name, value);
            renderer.SetPropertyBlock(block);
            // Per-material blocks override renderer-level blocks. Preserve and update
            // existing slot overrides as well, without creating unnecessary new ones.
            Material[] materials = renderer.sharedMaterials;
            for (int slot = 0; slot < materials.Length; slot++)
            {
                if (materials[slot] == null || !materials[slot].HasProperty("_HackAmount")) continue;
                renderer.GetPropertyBlock(block, slot);
                if (block.isEmpty) continue;
                Apply(block, renderer, bounds, name, value);
                renderer.SetPropertyBlock(block, slot);
            }
        }
    }

    private static void Apply(MaterialPropertyBlock block, Renderer renderer, Bounds bounds, string name, float value)
    {
        if (name == "_HackAmount" && value > 0f)
        {
            block.SetFloat("_HackStartTime", Time.time);
            float originY = renderer.transform.position.y;
            block.SetVector("_HackBounds", new Vector4(bounds.min.y - originY, bounds.max.y - originY, 0, 0));
        }
        block.SetFloat(name, value);
    }
}
