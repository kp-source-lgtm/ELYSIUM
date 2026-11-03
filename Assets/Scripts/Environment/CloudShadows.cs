using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CloudShadows : MonoBehaviour
{
    [SerializeField] private Shader cloudShader;
    [SerializeField] private Color shadowColor = new Color(0.62f, 0.64f, 0.72f, 1f);
    [SerializeField] private float cloudScale = 16f;
    [SerializeField, Range(0f, 1f)] private float coverage = 0.52f;
    [SerializeField, Range(0.01f, 0.5f)] private float softness = 0.05f;
    [SerializeField, Range(0f, 1f)] private float strength = 1f;
    [SerializeField] private float shadeProtection = 3f;
    [SerializeField] private Vector2 windVelocity = new Vector2(1.4f, 0.6f);

    private static Vector2 sharedSeed;
    private static bool seeded;

    private Camera cam;
    private Material material;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.depthTextureMode |= DepthTextureMode.Depth;

        if (cloudShader == null)
            cloudShader = Shader.Find("Hidden/CloudShadows");

        if (cloudShader != null && cloudShader.isSupported)
            material = new Material(cloudShader);

        if (!seeded)
        {
            sharedSeed = new Vector2(Random.Range(0f, 500f), Random.Range(0f, 500f));
            seeded = true;
        }
    }

    [ImageEffectOpaque]
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Matrix4x4 clipToWorld = (GL.GetGPUProjectionMatrix(cam.projectionMatrix, false) * cam.worldToCameraMatrix).inverse;
        Vector3 sunDirection = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up;

        material.SetMatrix("_ClipToWorld", clipToWorld);
        material.SetVector("_SunDirection", sunDirection);
        material.SetColor("_ShadowColor", shadowColor);
        material.SetVector("_CloudOffset", sharedSeed - windVelocity * Time.time);
        material.SetFloat("_CloudScale", Mathf.Max(cloudScale, 0.1f));
        material.SetFloat("_Coverage", coverage);
        material.SetFloat("_Softness", softness);
        material.SetFloat("_Strength", strength);
        material.SetFloat("_ShadeProtection", shadeProtection);

        Graphics.Blit(source, destination, material);
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
