using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PlayerFog : MonoBehaviour
{
    [SerializeField] private Shader fogShader;
    [SerializeField] private Transform player;
    [SerializeField] private Color fogColor = new Color(0.07f, 0.09f, 0.19f, 1f);
    [SerializeField] private float clearRadius = 6f;
    [SerializeField] private float fogRadius = 18f;
    [SerializeField, Range(0f, 1f)] private float maxDensity = 1f;

    private Camera cam;
    private Material material;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.depthTextureMode |= DepthTextureMode.Depth;

        if (fogShader == null)
            fogShader = Shader.Find("Hidden/PlayerFog");

        if (fogShader != null && fogShader.isSupported)
            material = new Material(fogShader);

        if (player == null)
        {
            PlayerController playerController = FindAnyObjectByType<PlayerController>();
            if (playerController != null)
                player = playerController.transform;
        }
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null || player == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        cam.CalculateFrustumCorners(new Rect(0f, 0f, 1f, 1f), cam.farClipPlane, Camera.MonoOrStereoscopicEye.Mono, corners);

        material.SetVector("_CornerBottomLeft", transform.TransformVector(corners[0]));
        material.SetVector("_CornerTopLeft", transform.TransformVector(corners[1]));
        material.SetVector("_CornerTopRight", transform.TransformVector(corners[2]));
        material.SetVector("_CornerBottomRight", transform.TransformVector(corners[3]));
        material.SetVector("_CameraPosition", transform.position);
        material.SetVector("_PlayerPosition", player.position);
        material.SetColor("_FogColor", fogColor);
        material.SetFloat("_ClearRadius", clearRadius);
        material.SetFloat("_FogRadius", Mathf.Max(fogRadius, clearRadius + 0.01f));
        material.SetFloat("_MaxDensity", maxDensity);

        Graphics.Blit(source, destination, material);
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
