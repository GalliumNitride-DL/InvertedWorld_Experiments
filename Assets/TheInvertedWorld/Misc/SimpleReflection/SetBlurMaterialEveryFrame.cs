using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class SetBlurMaterialEveryFrame : MonoBehaviour
{
    public float alphaRangeMin = 0.0f, alphaRangeMax = 0.2f;
    //public float angleFactorRangeMin = 0.0f, angleFactorRangeMax = 0.2f;
    public float reflectionStrength = 0.5f;
    //public float blurStrength = 0.5f;
    public float maxBlur = 0.1f;

    [SerializeField] private Material sharedMaterial;

    // void Start()
    // {
    //     sharedMaterial = GetComponent<Renderer>().sharedMaterial;
    // }

    void Update()
    {
        if (!sharedMaterial)
            return;

        sharedMaterial.SetFloat("_ReflectionStrength", reflectionStrength);
        //sharedMaterial.SetFloat("_BlurStrength", blurStrength);
        sharedMaterial.SetVector("_AlphaMapRange", new Vector4(alphaRangeMin, alphaRangeMax, 0, 1));
        //sharedMaterial.SetVector("_AngleFactorMapRange", new Vector4(angleFactorRangeMin, angleFactorRangeMax, 0, 1));
        sharedMaterial.SetFloat("_MaxBlur", maxBlur);
    }
}
