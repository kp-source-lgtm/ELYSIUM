using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterPool : MonoBehaviour
{
    [SerializeField] private Vector2[] outline;
    [SerializeField] private float uvScale = 0.15f;
    [SerializeField, Range(1, 32)] private int subdivisions = 10;

    private Mesh mesh;
    private bool dirty = true;

    private void OnEnable()
    {
        dirty = true;
        Build();
    }

    private void OnValidate()
    {
        dirty = true;
    }

    private void Update()
    {
        if (dirty)
            Build();
    }

    private void OnDisable()
    {
        if (mesh == null)
            return;

        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);

        mesh = null;
    }

    private void Build()
    {
        dirty = false;

        if (outline == null || outline.Length < 3)
            return;

        if (mesh == null)
        {
            mesh = new Mesh { name = "Water Pool", hideFlags = HideFlags.HideAndDontSave };
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        Vector2 center = Vector2.zero;
        foreach (Vector2 point in outline)
            center += point;
        center /= outline.Length;

        int steps = Mathf.Max(1, subdivisions);
        int perTriangle = (steps + 1) * (steps + 2) / 2;
        Vector3[] vertices = new Vector3[outline.Length * perTriangle];
        Vector2[] uvs = new Vector2[vertices.Length];
        Vector3[] normals = new Vector3[vertices.Length];
        int[] triangles = new int[outline.Length * steps * steps * 3];
        Vector3 middle = new Vector3(center.x, 0f, center.y);
        int vertex = 0;
        int index = 0;

        for (int edge = 0; edge < outline.Length; edge++)
        {
            Vector2 from = outline[edge];
            Vector2 to = outline[(edge + 1) % outline.Length];
            Vector3 a = new Vector3(from.x, 0f, from.y) - middle;
            Vector3 b = new Vector3(to.x, 0f, to.y) - new Vector3(from.x, 0f, from.y);
            int first = vertex;

            for (int row = 0; row <= steps; row++)
            {
                for (int column = 0; column <= row; column++)
                {
                    Vector3 position = middle + a * row / steps + b * column / steps;
                    vertices[vertex] = position;
                    uvs[vertex] = new Vector2(position.x, position.z) * uvScale;
                    normals[vertex] = Vector3.up;
                    vertex++;
                }
            }

            for (int row = 0; row < steps; row++)
            {
                int rowStart = first + row * (row + 1) / 2;
                int nextStart = first + (row + 1) * (row + 2) / 2;

                for (int column = 0; column <= row; column++)
                {
                    triangles[index++] = rowStart + column;
                    triangles[index++] = nextStart + column;
                    triangles[index++] = nextStart + column + 1;

                    if (column < row)
                    {
                        triangles[index++] = rowStart + column;
                        triangles[index++] = nextStart + column + 1;
                        triangles[index++] = rowStart + column + 1;
                    }
                }
            }
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }
}
