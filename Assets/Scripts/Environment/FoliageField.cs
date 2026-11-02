using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class FoliageField : MonoBehaviour
{
    [SerializeField] private Material material;
    [SerializeField] private bool castShadows = true;
    [SerializeField] private float chunkSize = 12f;
    [SerializeField] private int seed = 1;

    [Tooltip("xyz = root position, w = height")]
    [SerializeField] private List<Vector4> grass = new List<Vector4>();
    [Tooltip("xyz = root position, w = height")]
    [SerializeField] private List<Vector4> flowers = new List<Vector4>();
    [Tooltip("xyz = centre, w = size")]
    [SerializeField] private List<Vector4> leaves = new List<Vector4>();
    [Tooltip("Leaf orientation quaternions, one per leaf")]
    [SerializeField] private List<Vector4> leafRotations = new List<Vector4>();
    [Tooltip("Wind weight per leaf: 0 = pinned to a wall, 1 = dangling")]
    [SerializeField] private List<float> leafWind = new List<float>();
    [Tooltip("xyz = centre, w = size")]
    [SerializeField] private List<Vector4> bushes = new List<Vector4>();
    [Tooltip("xyz = centre, w = radius")]
    [SerializeField] private List<Vector4> moss = new List<Vector4>();
    [Tooltip("Chunks deleted in the editor. Remove an entry to bring that chunk back.")]
    [SerializeField] private List<Vector2Int> removedChunks = new List<Vector2Int>();

    static readonly Color[] GrassTips =
    {
        new Color(0.46f, 0.74f, 0.2f), new Color(0.56f, 0.8f, 0.24f), new Color(0.66f, 0.76f, 0.3f), new Color(0.36f, 0.66f, 0.2f),
    };
    static readonly Color[] LeafColors =
    {
        new Color(0.3f, 0.62f, 0.16f), new Color(0.44f, 0.72f, 0.2f), new Color(0.22f, 0.5f, 0.18f), new Color(0.55f, 0.75f, 0.22f),
    };
    static readonly Color[] FlowerColors =
    {
        new Color(0.95f, 0.22f, 0.15f), new Color(1f, 0.82f, 0.2f), new Color(0.96f, 0.95f, 0.88f), new Color(1f, 0.5f, 0.15f), new Color(0.66f, 0.42f, 0.9f),
    };
    static readonly Color GrassBase = new Color(0.17f, 0.34f, 0.1f, 0f);
    static readonly Color MossColor = new Color(0.3f, 0.47f, 0.16f, 0f);

    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<Vector2Int> spawnedChunks = new List<Vector2Int>();
    private int builtRemovedCount;
    private System.Random rng;

    public void Configure(Material foliageMaterial, bool shadows, List<Vector4> grassTufts, List<Vector4> flowerTufts,
        List<Vector4> leafInstances, List<Vector4> leafOrientations, List<float> leafWindWeights, List<Vector4> bushInstances, List<Vector4> mossPads)
    {
        material = foliageMaterial;
        castShadows = shadows;
        grass = grassTufts;
        flowers = flowerTufts;
        leaves = leafInstances;
        leafRotations = leafOrientations;
        leafWind = leafWindWeights;
        bushes = bushInstances;
        moss = mossPads;
        Rebuild();
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged += ForgetDeletedChunks;
        UnityEditor.Undo.undoRedoPerformed += RebuildAfterUndo;
#endif
        Rebuild();
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged -= ForgetDeletedChunks;
        UnityEditor.Undo.undoRedoPerformed -= RebuildAfterUndo;
#endif
        Clear();
    }

#if UNITY_EDITOR
    private void ForgetDeletedChunks()
    {
        if (this == null || Application.isPlaying)
            return;

        bool changed = false;
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            if (spawned[i] != null)
                continue;
            if (!changed)
                UnityEditor.Undo.RecordObject(this, "Delete Foliage Chunk");
            changed = true;
            if (!removedChunks.Contains(spawnedChunks[i]))
                removedChunks.Add(spawnedChunks[i]);
            spawned.RemoveAt(i);
            spawnedChunks.RemoveAt(i);
        }

        if (!changed)
            return;
        builtRemovedCount = removedChunks.Count;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private void RebuildAfterUndo()
    {
        if (this == null || Application.isPlaying)
            return;

        bool stale = builtRemovedCount != removedChunks.Count;
        foreach (Transform child in transform)
        {
            if ((child.gameObject.hideFlags & HideFlags.DontSave) != 0 && !spawned.Contains(child.gameObject))
                stale = true;
        }
        if (stale)
            Rebuild();
    }
#endif

    public void Rebuild()
    {
        Clear();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if ((child.hideFlags & HideFlags.DontSave) == 0)
                continue;
            var mf = child.GetComponent<MeshFilter>();
            if (mf != null) Discard(mf.sharedMesh);
            Discard(child);
        }
        builtRemovedCount = removedChunks.Count;
        if (material == null)
            return;

        rng = new System.Random(seed);
        var chunks = new Dictionary<Vector2Int, Chunk>();
        Chunk At(Vector3 p)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / chunkSize), Mathf.FloorToInt(p.z / chunkSize));
            if (!chunks.TryGetValue(key, out var c)) chunks[key] = c = new Chunk();
            return c;
        }

        foreach (var g in grass) Tuft(At(g), g, g.w, rng.Next(7, 11), null);
        foreach (var f in flowers) Tuft(At(f), f, f.w, 4, FlowerColors[rng.Next(FlowerColors.Length)]);
        for (int i = 0; i < leaves.Count; i++)
        {
            var r = i < leafRotations.Count ? leafRotations[i] : new Vector4(0f, 0f, 0f, 1f);
            Leaf(At(leaves[i]), leaves[i], leaves[i].w, new Quaternion(r.x, r.y, r.z, r.w), i < leafWind.Count ? leafWind[i] : 0.2f);
        }
        foreach (var b in bushes) Bush(At(b), b, b.w);
        foreach (var m in moss) Blob(At(m), m, new Vector3(m.w, m.w * 0.07f, m.w * Range(0.7f, 1.1f)), MossColor, 0f);

        foreach (var kv in chunks)
        {
            if (removedChunks.Contains(kv.Key))
                continue;
            var go = new GameObject($"Foliage {kv.Key.x},{kv.Key.y}") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            go.transform.SetParent(transform, false);
            var mesh = kv.Value.ToMesh(go.name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            spawned.Add(go);
            spawnedChunks.Add(kv.Key);
        }
    }

    private void Clear()
    {
        foreach (var go in spawned)
        {
            if (go == null) continue;
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) Discard(mf.sharedMesh);
            Discard(go);
        }
        spawned.Clear();
        spawnedChunks.Clear();
    }

    private static void Discard(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    private float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    private void Tuft(Chunk c, Vector3 root, float height, int blades, Color? flower)
    {
        var tip = GrassTips[rng.Next(GrassTips.Length)];
        for (int b = 0; b < blades; b++)
        {
            float yaw = Range(0f, Mathf.PI * 2f);
            var outward = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            var side = new Vector3(-outward.z, 0f, outward.x);
            float h = height * Range(0.55f, 1f);
            float lean = Range(0.15f, 0.55f);
            float w = Mathf.Max(0.035f, height * Range(0.1f, 0.16f));
            var basePoint = root + outward * Range(0f, 0.1f) * height;
            var mid = basePoint + outward * (h * lean * 0.35f) + Vector3.up * h * 0.55f;
            var top = basePoint + outward * (h * lean) + Vector3.up * h;
            var midColor = Color.Lerp(GrassBase, tip, 0.55f);
            midColor.a = 0.45f;
            var tipColor = tip;
            tipColor.a = 1f;
            Vector3 bl = basePoint - side * w, br = basePoint + side * w, ml = mid - side * w * 0.6f, mr = mid + side * w * 0.6f;
            if (h < 0.45f)
            {
                c.Tri(bl, br, top, GrassBase, GrassBase, tipColor);
                continue;
            }
            c.Tri(bl, br, mr, GrassBase, GrassBase, midColor);
            c.Tri(bl, mr, ml, GrassBase, midColor, midColor);
            c.Tri(ml, mr, top, midColor, midColor, tipColor);
        }
        if (flower.HasValue)
        {
            var head = root + Vector3.up * height * 1.05f;
            float s = Mathf.Max(0.06f, height * 0.12f);
            var col = flower.Value;
            col.a = 1f;
            var stem = Color.Lerp(GrassBase, tip, 0.5f);
            stem.a = 0.4f;
            c.Tri(root - Vector3.right * 0.012f, root + Vector3.right * 0.012f, head, GrassBase, GrassBase, col);
            float spin = Range(0f, 90f);
            for (int k = 0; k < 2; k++)
            {
                var a = Quaternion.Euler(0f, spin + k * 90f, 0f) * Vector3.right * s;
                var up = Vector3.up * s * 0.5f;
                c.Quad(head - a - up * 0.3f, head + up - a * 0.2f, head + a - up * 0.3f, head - up, col);
            }
            c.Quad(head + new Vector3(-s, 0.02f, 0f), head + new Vector3(0f, 0.02f, s), head + new Vector3(s, 0.02f, 0f), head + new Vector3(0f, 0.02f, -s), col);
        }
    }

    private void Leaf(Chunk c, Vector3 center, float size, Quaternion rot, float wind)
    {
        var col = LeafColors[rng.Next(LeafColors.Length)] * Range(0.85f, 1.1f);
        col.a = wind;
        float h = size, w = size * Range(0.55f, 0.8f);
        Vector3 Local(float x, float y) => center + rot * new Vector3(x, y - h * 0.5f, 0f);
        c.Quad(Local(0f, 0f), Local(-w * 0.5f, h * 0.45f), Local(0f, h), Local(w * 0.5f, h * 0.45f), col, center - rot * Vector3.forward);
    }

    private void Bush(Chunk c, Vector3 p, float size)
    {
        int n = rng.Next(5, 8);
        for (int k = 0; k < n; k++)
        {
            var o = new Vector3(Range(-size, size), Range(0.15f, 0.8f) * size, Range(-size, size)) * 0.75f;
            var col = LeafColors[rng.Next(LeafColors.Length)] * Range(0.7f, 0.9f);
            Blob(c, p + o, Vector3.one * size * Range(0.35f, 0.6f), col, 0.08f);
        }
    }

    static readonly int[] IcoFaces =
    {
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
    };

    static readonly Vector3[] IcoVerts = BuildIco();

    static Vector3[] BuildIco()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var v = new[]
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
        return v;
    }

    private void Blob(Chunk c, Vector3 center, Vector3 radii, Color col, float wind)
    {
        col.a = wind;
        var rot = Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), 0f);
        if (radii.y < radii.x * 0.5f) rot = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        var p = new Vector3[12];
        for (int i = 0; i < 12; i++)
            p[i] = center + rot * Vector3.Scale(IcoVerts[i] * (1f + Range(-0.25f, 0.25f)), radii);
        for (int f = 0; f < IcoFaces.Length; f += 3)
        {
            var shade = col * Range(0.9f, 1.08f);
            shade.a = wind;
            c.Tri(p[IcoFaces[f]], p[IcoFaces[f + 1]], p[IcoFaces[f + 2]], shade, shade, shade, center);
        }
    }

    private class Chunk
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Color ca, Color cb, Color cd, Vector3? inside = null)
        {
            var nrm = Vector3.Cross(b - a, d - a).normalized;
            if (inside.HasValue && Vector3.Dot(nrm, (a + b + d) / 3f - inside.Value) < 0f)
            {
                (b, d) = (d, b);
                (cb, cd) = (cd, cb);
                nrm = -nrm;
            }
            else if (!inside.HasValue && nrm.y < 0f)
                nrm = -nrm;
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            n.Add(nrm); n.Add(nrm); n.Add(nrm);
            c.Add(ca); c.Add(cb); c.Add(cd);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, Vector3? inside = null)
        {
            Tri(a, b, d, col, col, col, inside);
            Tri(a, d, e, col, col, col, inside);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
