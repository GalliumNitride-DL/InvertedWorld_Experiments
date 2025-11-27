using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class InvWorldGlitch : MonoBehaviour
{
    private const string shaderPath = "Hidden/InvWorldGlitch";
    public Material _material;

    public float propertyX = 0.5f;
    public float propertyY = 0.5f;

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        //Camera.main.depthTextureMode = DepthTextureMode.None;

        if (_material != null)
        {
            _material.SetFloat("_propertyX", propertyX);
            _material.SetFloat("_propertyY", propertyY);
            Graphics.Blit(source, destination, _material);
        }
        else
        {
            Graphics.Blit(source, destination);
        }
    }
}
