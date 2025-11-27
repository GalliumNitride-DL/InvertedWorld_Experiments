using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class SimpleReflection : MonoBehaviour
{
    [SerializeField] private LayerMask reflectionMask = -1;
    [SerializeField] private LayerMask refractionMask = -1;
    [SerializeField] private int textureSize = 256;
    [SerializeField] private float clipPlaneOffset = 0.07f;
    [SerializeField] private Color albedoColor = Color.white;

    private Camera reflectionCamera;
    private RenderTexture reflectionRT;
    private Camera refractionCamera;
    private RenderTexture refractionRT;
    private Material sharedMaterial;
    private static bool isRendering;

    private void OnEnable()
    {
        sharedMaterial = GetComponent<Renderer>().sharedMaterial;
        reflectionRT = new RenderTexture(textureSize, textureSize, 16);
        reflectionRT.hideFlags = HideFlags.HideAndDontSave;
        reflectionRT.isPowerOfTwo = true;
        reflectionCamera = new GameObject("ReflectionCamera").AddComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.gameObject.hideFlags = HideFlags.HideAndDontSave;

        // refraction RT aspect ratio should match screen aspect ratio for correct results
        //var screenAspect = (float)Screen.width / (float)Screen.height;
        refractionRT = new RenderTexture(textureSize, textureSize, 16);
        refractionRT.hideFlags = HideFlags.HideAndDontSave;
        refractionRT.isPowerOfTwo = true;
        refractionCamera = new GameObject("RefractionCamera").AddComponent<Camera>();
        refractionCamera.enabled = false;
        refractionCamera.gameObject.hideFlags = HideFlags.HideAndDontSave;
    }

    private void OnWillRenderObject()
    {
        if (!sharedMaterial || !reflectionCamera || !reflectionRT)
            return;

        Camera currentCamera = Camera.current;
        if (!currentCamera)
            return;

        refractionCamera.aspect = currentCamera.aspect; // What the fuck is this?

        if (currentCamera == reflectionCamera || currentCamera == refractionCamera)
            return;

        if (isRendering)
            return; // recursion guard
        isRendering = true;

        try
        {
            // sync camera parameters
            reflectionCamera.CopyFrom(currentCamera);
            reflectionCamera.cullingMask = reflectionMask;
            reflectionCamera.targetTexture = reflectionRT;
            reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
            reflectionCamera.backgroundColor = albedoColor;

            Vector3 pos = transform.position;
            Vector3 normal = transform.forward;

            // Reflect camera around reflection plane
            float d = -Vector3.Dot(normal, pos) - clipPlaneOffset;
            Vector4 reflectionPlane = new Vector4(normal.x, normal.y, normal.z, d);
            Matrix4x4 reflectionMatrix = new Matrix4x4();
            CalculateReflectionMatrix(ref reflectionMatrix, reflectionPlane);

            // Correctly calculate reflected position and orientation
            Vector3 reflectedPos = reflectionMatrix.MultiplyPoint(currentCamera.transform.position);

            //Debug.Log("ViewPos: " + currentCamera.transform.position + " ReflectedPos: " + reflectedPos);

            reflectionCamera.transform.position = reflectedPos;

            Vector3 euler = currentCamera.transform.eulerAngles;
            reflectionCamera.transform.eulerAngles = new Vector3(-euler.x, euler.y, euler.z);

            reflectionCamera.worldToCameraMatrix = currentCamera.worldToCameraMatrix * reflectionMatrix;

            // Setup oblique projection matrix so that near plane is our reflection plane
            Vector4 clipPlane = CameraSpacePlane(reflectionCamera, pos, normal, -1.0f);
            reflectionCamera.projectionMatrix = currentCamera.CalculateObliqueMatrix(clipPlane);

            GL.invertCulling = true;
            // builtin render pipeline render function
            reflectionCamera.Render();
            GL.invertCulling = false;

            sharedMaterial.SetTexture("_ReflectionTex", reflectionRT);

            // Refraction pass
            refractionCamera.CopyFrom(currentCamera);
            refractionCamera.aspect = currentCamera.aspect;
            refractionCamera.cullingMask = refractionMask;
            refractionCamera.targetTexture = refractionRT;
            //refractionCamera.clearFlags = CameraClearFlags.Nothing;

            // Setup oblique projection matrix so that near plane is our refraction plane
            clipPlane = CameraSpacePlane(refractionCamera, pos, normal, 1.0f);
            // refractionCamera.worldToCameraMatrix = currentCamera.worldToCameraMatrix;
            // refractionCamera.projectionMatrix = currentCamera.CalculateObliqueMatrix(clipPlane);
            // builtin render pipeline render function
            refractionCamera.Render();
            sharedMaterial.SetTexture("_RefractionTex", refractionRT);
        }
        finally
        {
            isRendering = false;
        }
    }



    private void OnDisable()
    {
        if (reflectionRT)
        {
            DestroyImmediate(reflectionRT);
        }
        if (reflectionCamera)
        {
            DestroyImmediate(reflectionCamera.gameObject);
        }
    }

    private void CalculateReflectionMatrix(ref Matrix4x4 reflectionMatrix, Vector4 plane)
    {
        // plane is in format (A, B, C, D), where Ax + By + Cz + D = 0 and (A, B, C) is the normal (normalized)
        reflectionMatrix.m00 = 1f - 2f * plane[0] * plane[0];
        reflectionMatrix.m01 = -2f * plane[0] * plane[1];
        reflectionMatrix.m02 = -2f * plane[0] * plane[2];
        reflectionMatrix.m03 = -2f * plane[3] * plane[0];

        reflectionMatrix.m10 = -2f * plane[1] * plane[0];
        reflectionMatrix.m11 = 1f - 2f * plane[1] * plane[1];
        reflectionMatrix.m12 = -2f * plane[1] * plane[2];
        reflectionMatrix.m13 = -2f * plane[3] * plane[1];

        reflectionMatrix.m20 = -2f * plane[2] * plane[0];
        reflectionMatrix.m21 = -2f * plane[2] * plane[1];
        reflectionMatrix.m22 = 1f - 2f * plane[2] * plane[2];
        reflectionMatrix.m23 = -2f * plane[3] * plane[2];

        reflectionMatrix.m30 = 0f;
        reflectionMatrix.m31 = 0f;
        reflectionMatrix.m32 = 0f;
        reflectionMatrix.m33 = 1f;
    }

    /// <summary>
    /// Calculates plane in camera space.
    /// </summary>
    /// <param name="sideSign">1 or -1 depending on which side of the plane we are on</param>
    /// <returns>A, B, C, D of the plane equation</returns>
    private Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        Vector3 offsetPos = pos + normal * clipPlaneOffset;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(offsetPos);
        Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;

        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }
}
