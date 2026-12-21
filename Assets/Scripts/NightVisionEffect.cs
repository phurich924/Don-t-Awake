
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class NightVisionEffect : MonoBehaviour
{
    public Shader nightVisionShader;

    [Header("CCTV Image Settings")]
    [Range(1f, 3f)]
    public float brightness = 1.5f;

    [Range(0f, 0.1f)]
    public float noise = 0.012f;

    private Material effectMaterial;

    void Start()
    {
        if (nightVisionShader == null)
            nightVisionShader = Shader.Find("Custom/NightVision");

        if (nightVisionShader != null)
            effectMaterial = new Material(nightVisionShader);
        else
            Debug.LogError("CCTV Shader not found!");
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (effectMaterial == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        effectMaterial.SetFloat("_Brightness", brightness);
        effectMaterial.SetFloat("_Noise", noise);

        Graphics.Blit(source, destination, effectMaterial);
    }

    void OnDestroy()
    {
        if (effectMaterial != null)
            Destroy(effectMaterial);
    }
}
