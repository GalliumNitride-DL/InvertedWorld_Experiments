using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// sets skybox material parameters every frame
[ExecuteInEditMode]
public class SkyBoxSetEveryFrame : MonoBehaviour
{
    [SerializeField] private Transform starRotationRefTransform;
    public Material skyboxMaterial;

    public float skyBrightness = 1.0f;
    public float voronoiTexZ = 0.0f;
    public float gradientZ = 0.0f;
    public float starTrailIntensity = 1.0f;

    private void Start()
    {
        // if (PlayerPrefs.GetInt("sky", 0) == 0)
        // {
        //     RenderSettings.skybox = null;
        //     Destroy(this);
        //     return;
        // }
    }

    void Update()
    {
        RenderSettings.skybox = skyboxMaterial;
        skyboxMaterial.SetFloat("_SkyBrightness", skyBrightness);
        skyboxMaterial.SetFloat("_VoronoiTexZ", voronoiTexZ);
        skyboxMaterial.SetFloat("_GradientZ", gradientZ);
        skyboxMaterial.SetFloat("_StarTrailIntensity", starTrailIntensity);

        if (starRotationRefTransform != null)
        {
            float starRotationDegrees = starRotationRefTransform.eulerAngles.z;
            skyboxMaterial.SetFloat("_StarRotation", starRotationDegrees);
        }
    }
}
