using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class AoeMarker : MonoBehaviour
{
    private const float GroundOffset = 0.02f;
    private const float AreaThickness = 0.01f;
    private const float FillThickness = 0.012f;
    private const float FillLift = 0.01f;
    private const float FillAlphaScale = 1.8f;

    private readonly List<Material> ownedMaterials = new List<Material>();
    private Transform fill;
    private float radius;

    public static AoeMarker Create(Vector3 center, float radius, Color color, Material material)
    {
        GameObject root = new GameObject("AoeMarker");
        root.transform.position = center + Vector3.up * GroundOffset;

        AoeMarker marker = root.AddComponent<AoeMarker>();
        marker.Build(radius, color, material);
        return marker;
    }

    public void SetProgress(float progress)
    {
        if (fill == null)
            return;

        float diameter = radius * 2f * Mathf.Clamp01(progress);
        fill.localScale = new Vector3(diameter, FillThickness, diameter);
    }

    private void Build(float markerRadius, Color color, Material material)
    {
        radius = Mathf.Max(markerRadius, 0f);

        Color fillColor = color;
        fillColor.a = Mathf.Clamp01(color.a * FillAlphaScale);

        CreateDisc("Area", radius * 2f, AreaThickness, 0f, color, material);
        fill = CreateDisc("Fill", 0f, FillThickness, FillLift, fillColor, material);
        SetProgress(0f);
    }

    private Transform CreateDisc(string discName, float diameter, float thickness, float lift, Color color, Material material)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = discName;

        Collider discCollider = disc.GetComponent<Collider>();
        if (discCollider != null)
        {
            discCollider.enabled = false;
            Destroy(discCollider);
        }

        disc.transform.SetParent(transform, false);
        disc.transform.localPosition = Vector3.up * lift;
        disc.transform.localScale = new Vector3(diameter, thickness, diameter);

        MeshRenderer discRenderer = disc.GetComponent<MeshRenderer>();
        discRenderer.shadowCastingMode = ShadowCastingMode.Off;
        discRenderer.receiveShadows = false;

        Material discMaterial = new Material(material);
        discMaterial.color = color;
        ownedMaterials.Add(discMaterial);
        discRenderer.sharedMaterial = discMaterial;

        return disc.transform;
    }

    private void OnDestroy()
    {
        foreach (Material ownedMaterial in ownedMaterials)
        {
            if (ownedMaterial != null)
                Destroy(ownedMaterial);
        }

        ownedMaterials.Clear();
    }
}
