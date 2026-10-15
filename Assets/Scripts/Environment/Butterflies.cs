using UnityEngine;

public class Butterflies : MonoBehaviour
{
    [SerializeField] private Vector3 areaSize = new Vector3(12f, 4f, 12f);
    [SerializeField] private int count = 8;
    [SerializeField] private Color[] palette = new Color[]
    {
        new Color(1f, 0.92f, 0.25f, 1f), // Vibrant yellow
        new Color(0.96f, 0.98f, 1f, 1f), // Pure white
        new Color(0.4f, 0.9f, 1f, 1f),   // Pale cyan / electric blue
        new Color(1f, 0.58f, 0.15f, 1f)  // Warm orange
    };
    [SerializeField] private float flightSpeed = 1.4f;
    [SerializeField] private float flapSpeed = 22f;
    [SerializeField] private float wingSize = 0.18f;

    private class ButterflyInstance
    {
        public GameObject root;
        public Transform transform;
        public Transform leftWing;
        public Transform rightWing;
        public Vector3 localPos;
        public Vector3 velocity;
        public float perlinSeed;
        public float flapPhase;
        public float pauseTimer;
        public bool isPausing;
        public float nextPauseTime;
    }

    private ButterflyInstance[] butterflies;
    private Mesh wingMesh;
    private Material sharedMaterial;

    public Vector3 AreaSize
    {
        get => areaSize;
        set => areaSize = value;
    }

    public int Count
    {
        get => count;
        set => count = value;
    }

    public Color[] Palette
    {
        get => palette;
        set => palette = value;
    }

    private void Awake()
    {
        wingMesh = CreateWingMesh(wingSize);
        sharedMaterial = CreateButterflyMaterial();

        if (palette == null || palette.Length == 0)
        {
            palette = new Color[] { new Color(1f, 0.9f, 0.3f), Color.white };
        }

        butterflies = new ButterflyInstance[Mathf.Max(1, count)];
        for (int i = 0; i < butterflies.Length; i++)
        {
            butterflies[i] = SpawnButterfly(i);
        }
    }

    private ButterflyInstance SpawnButterfly(int index)
    {
        GameObject bRoot = new GameObject($"Butterfly_{index}");
        bRoot.transform.SetParent(transform, false);

        Vector3 initialLocal = new Vector3(
            Random.Range(-areaSize.x * 0.4f, areaSize.x * 0.4f),
            Random.Range(-areaSize.y * 0.3f, areaSize.y * 0.3f),
            Random.Range(-areaSize.z * 0.4f, areaSize.z * 0.4f)
        );
        bRoot.transform.localPosition = initialLocal;

        Color bColor = palette[index % palette.Length];
        Material mat = new Material(sharedMaterial);
        mat.color = bColor;

        // Left wing
        GameObject leftGo = new GameObject("LeftWing");
        leftGo.transform.SetParent(bRoot.transform, false);
        leftGo.transform.localPosition = new Vector3(-0.02f, 0f, 0f);
        MeshFilter mfL = leftGo.AddComponent<MeshFilter>();
        mfL.sharedMesh = wingMesh;
        MeshRenderer mrL = leftGo.AddComponent<MeshRenderer>();
        mrL.sharedMaterial = mat;
        mrL.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrL.receiveShadows = false;

        // Right wing
        GameObject rightGo = new GameObject("RightWing");
        rightGo.transform.SetParent(bRoot.transform, false);
        rightGo.transform.localPosition = new Vector3(0.02f, 0f, 0f);
        rightGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        MeshFilter mfR = rightGo.AddComponent<MeshFilter>();
        mfR.sharedMesh = wingMesh;
        MeshRenderer mrR = rightGo.AddComponent<MeshRenderer>();
        mrR.sharedMaterial = mat;
        mrR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrR.receiveShadows = false;

        ButterflyInstance inst = new ButterflyInstance
        {
            root = bRoot,
            transform = bRoot.transform,
            leftWing = leftGo.transform,
            rightWing = rightGo.transform,
            localPos = initialLocal,
            velocity = Random.insideUnitSphere.normalized * flightSpeed,
            perlinSeed = index * 17.31f + Random.Range(5f, 50f),
            flapPhase = Random.Range(0f, Mathf.PI * 2f),
            nextPauseTime = Random.Range(4f, 12f)
        };
        return inst;
    }

    private void Update()
    {
        if (butterflies == null) return;

        float dt = Time.deltaTime;
        float halfX = areaSize.x * 0.5f;
        float halfY = areaSize.y * 0.5f;
        float halfZ = areaSize.z * 0.5f;

        for (int i = 0; i < butterflies.Length; i++)
        {
            ButterflyInstance b = butterflies[i];
            if (b == null || b.transform == null) continue;

            // Pause / glide timer
            b.pauseTimer += dt;
            if (!b.isPausing && b.pauseTimer >= b.nextPauseTime)
            {
                b.isPausing = true;
                b.pauseTimer = 0f;
            }
            else if (b.isPausing && b.pauseTimer >= Random.Range(0.8f, 2.2f))
            {
                b.isPausing = false;
                b.pauseTimer = 0f;
                b.nextPauseTime = Random.Range(4f, 12f);
            }

            // Perlin steering
            float t = Time.time * 0.45f;
            float nx = (Mathf.PerlinNoise(b.perlinSeed + t, 0.1f) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(0.2f, b.perlinSeed + t * 0.8f) - 0.48f) * 1.5f;
            float nz = (Mathf.PerlinNoise(b.perlinSeed + 12.3f, t) - 0.5f) * 2f;

            Vector3 desiredDir = new Vector3(nx, ny, nz).normalized;

            // Soft box bounds steering
            if (Mathf.Abs(b.localPos.x) > halfX * 0.75f)
                desiredDir.x -= Mathf.Sign(b.localPos.x) * 2f;
            if (Mathf.Abs(b.localPos.y) > halfY * 0.75f)
                desiredDir.y -= Mathf.Sign(b.localPos.y) * 2f;
            if (Mathf.Abs(b.localPos.z) > halfZ * 0.75f)
                desiredDir.z -= Mathf.Sign(b.localPos.z) * 2f;

            desiredDir.Normalize();

            float targetSpeed = b.isPausing ? flightSpeed * 0.25f : flightSpeed;
            b.velocity = Vector3.Lerp(b.velocity, desiredDir * targetSpeed, dt * 2.5f);
            b.localPos += b.velocity * dt;

            // Clamp local pos
            b.localPos.x = Mathf.Clamp(b.localPos.x, -halfX, halfX);
            b.localPos.y = Mathf.Clamp(b.localPos.y, -halfY, halfY);
            b.localPos.z = Mathf.Clamp(b.localPos.z, -halfZ, halfZ);
            b.transform.localPosition = b.localPos;

            // Facing direction
            if (b.velocity.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(b.velocity.normalized, Vector3.up);
                b.transform.localRotation = Quaternion.Slerp(b.transform.localRotation, targetRot, dt * 5f);
            }

            // Flapping motion
            float currentFlapRate = b.isPausing ? 4f : flapSpeed;
            b.flapPhase += dt * currentFlapRate;
            float flapAngle = Mathf.Sin(b.flapPhase) * (b.isPausing ? 15f : 55f);

            b.leftWing.localRotation = Quaternion.Euler(0f, 0f, flapAngle);
            b.rightWing.localRotation = Quaternion.Euler(0f, 180f, -flapAngle);
        }
    }

    private Mesh CreateWingMesh(float size)
    {
        Mesh mesh = new Mesh { name = "ButterflyWing" };
        float w = size;
        float h = size * 1.35f;

        Vector3[] vertices = new Vector3[]
        {
            Vector3.zero,
            new Vector3(-w * 0.75f, 0f, h * 0.6f),
            new Vector3(-w, 0f, 0f),
            new Vector3(-w * 0.65f, 0f, -h * 0.45f)
        };

        // Double-sided quad triangles
        int[] triangles = new int[]
        {
            0, 1, 2,
            0, 2, 3,
            0, 2, 1,
            0, 3, 2
        };

        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0f, 0.5f),
            new Vector2(0.5f, 1f),
            new Vector2(1f, 0.5f),
            new Vector2(0.5f, 0f)
        };

        Vector3[] normals = new Vector3[]
        {
            Vector3.up, Vector3.up, Vector3.up, Vector3.up
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }

    private Material CreateButterflyMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        return mat;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.4f);
        Gizmos.DrawWireCube(transform.position, areaSize);
    }
}
