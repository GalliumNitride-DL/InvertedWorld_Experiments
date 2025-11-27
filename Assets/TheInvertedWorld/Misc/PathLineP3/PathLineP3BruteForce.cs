using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//Brute force implementation of PathLineP3 entirely on CPU, with DrawMeshInstanced
// will be converted to use compute shader later
public class PathLineP3BruteForce : MonoBehaviour
{
    [SerializeField] private MeshRenderer pathMeshRenderer;
    [SerializeField] private Material pathLineMaterial;
    [SerializeField] private Mesh instanceMesh;
    [SerializeField] private Transform referenceTransform;
    [SerializeField] private float baseOffset = 0f;
    [SerializeField] private float mapRangeMin = 0f;
    [SerializeField] private float mapRangeMax = 0f;
    [SerializeField][Range(0f, 1f)] private float instanceDensity = 1f;

    [SerializeField] private Vector3 randomOffsetRangeMin = new Vector3(0f, 0f, -2.5f);
    [SerializeField] private Vector3 randomOffsetRangeMax = new Vector3(0.01f, 0f, 2.5f);

    private struct InstanceData
    {
        public Vector3 vertexPosition; // vertex local position, relative to gameobject
        public Vector3 randomOffset;
        public float scaleFactor;
        //public Matrix4x4 transformMatrix; // 4x4 matrix as array of 4 float4
    }

    private List<InstanceData> instanceDataList = new();
    private List<Matrix4x4> instanceMatrices = new();

    private RenderParams rp;

    // private int lIdx, rIdx; // double-pointer for efficient pruning

    private Vector3 CalculatePoint(Vector3 objectPos, Vector3 circle)
    {
        var deltaTimesTwo = (objectPos.x + objectPos.z) - (circle.x + circle.z);
        return new Vector3(circle.x + deltaTimesTwo * 0.5f, 0f, circle.z + deltaTimesTwo * 0.5f);
    }

    private float MapRange(float value, float inMin, float inMax, float outMin, float outMax, bool clamp = false)
    {
        if (clamp)
        {
            if (value < inMin) value = inMin;
            if (value > inMax) value = inMax;
        }
        return (value - inMin) / Mathf.Max((inMax - inMin), 0.0001f) * (outMax - outMin) + outMin;
    }

    private Vector3 Project(Vector3 vector, Vector3 normal) // project vector onto plane defined by normal
    {
        return vector - Vector3.Dot(vector, normal) / normal.sqrMagnitude * normal;
    }

    private void Init()
    {
        instanceDataList.Clear();
        instanceMatrices.Clear();

        // init instance data and instantiate instances
        Mesh pathMesh = pathMeshRenderer.GetComponent<MeshFilter>().sharedMesh;
        var vertices = pathMesh.vertices.ToList();

        // sort vertices by their world X + Z absolute
        // vertices.Sort((a, b) =>
        // {
        //     var worldA = pathMeshRenderer.transform.TransformPoint(a);
        //     var worldB = pathMeshRenderer.transform.TransformPoint(b);
        //     float aValue = Mathf.Abs(worldA.x) + Mathf.Abs(worldA.z);
        //     float bValue = Mathf.Abs(worldB.x) + Mathf.Abs(worldB.z);
        //     return aValue.CompareTo(bValue);
        // });


        int vertexCount = vertices.Count;
        for (int i = 0; i < vertexCount; i++)
        {
            // density filter
            if (Random.value > instanceDensity) continue;

            var vertexLocalPos = vertices[i]; // local space
            // calculate vertex position relative to this gameobject
            var vertexPos = transform.InverseTransformPoint(pathMeshRenderer.transform.TransformPoint(vertexLocalPos));

            // random offset
            var randomOffset = new Vector3(
                Random.Range(randomOffsetRangeMin.x, randomOffsetRangeMax.x),
                Random.Range(randomOffsetRangeMin.y, randomOffsetRangeMax.y),
                Random.Range(randomOffsetRangeMin.z, randomOffsetRangeMax.z)
            );
            // random scale factor, logarithmic of base 0.5
            var scaleFactor = Mathf.Log(Random.Range(0.05f, 0.4f), 0.5f);

            instanceDataList.Add(new InstanceData
            {
                vertexPosition = vertexPos,
                randomOffset = randomOffset,
                scaleFactor = scaleFactor
            });

            //Debug.Log($"Instance {instanceDataList.Count - 1}: vertexPos {vertexPos}, randomOffset {randomOffset}, scaleFactor {scaleFactor}");

            // add dummy matrix for now
            instanceMatrices.Add(Matrix4x4.identity);
        }



        rp = new RenderParams(pathLineMaterial);
        rp.receiveShadows = true;
        rp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        rp.worldBounds = new Bounds(transform.position, Vector3.one * 3000f);

        // lIdx = 0;
        // rIdx = instanceDataList.Count - 1;
    }

    private void Start()
    {
        Init();
    }

    private void Update()
    {
        //if (Application.isEditor) { lIdx = rIdx = -1; }
        // X-Z distance only
        var refRelativePos = transform.InverseTransformPoint(referenceTransform.position);
        var refRelativeWorldPos = referenceTransform.position - transform.position;
        //Debug.Log($"Reference relative pos: {refRelativePos}, ref world pos: {referenceTransform.position}, obj world pos: {transform.position}");
        // update instance matrices
        for (int i = 0; i < instanceDataList.Count; i++)
        {
            var instanceData = instanceDataList[i];

            // X-Z distance only
            var distanceToRef = Vector2.Distance(new Vector2(instanceData.vertexPosition.x, instanceData.vertexPosition.z),
                                                          new Vector2(refRelativePos.x, refRelativePos.z));

            var dynamicCoeff = MapRange(distanceToRef, mapRangeMin, mapRangeMax, 0f, 1f, true);
            //Debug.Log($"Distance to ref: {distanceToRef}, dynamicCoeff: {dynamicCoeff}");
            if (Mathf.Approximately(dynamicCoeff, 1f))
            {
                continue; // too far, skip rendering
            }
            else
            {
                // if (lIdx == -1) lIdx = i; // first visible index
                // rIdx = i; // last visible index
            }

            var finalScale = instanceData.scaleFactor * (1 - dynamicCoeff) * new Vector3(1f, 1f, 0.1f); // original scale defined in geometry node
            var alignVector = referenceTransform.position - transform.TransformPoint(instanceData.vertexPosition);
            alignVector = Project(alignVector, new Vector3(1f, 0f, 1f));
            //var alignVector = instanceData.vertexPosition - CalculatePoint(instanceData.vertexPosition, refRelativeWorldPos); // Y direction should align to this vector, X / Z should align horizontally
            var rotation = Quaternion.LookRotation(alignVector.normalized, new Vector3(1f, 0f, 1f).normalized);

            var deltaPos = instanceData.randomOffset + Vector3.left * (baseOffset * dynamicCoeff); // should go in the direction of alignVector
            var finalPosition = instanceData.vertexPosition + rotation * deltaPos;
            var finalWorldPos = transform.TransformPoint(finalPosition);

            var transformMatrix = Matrix4x4.TRS(finalWorldPos, rotation, finalScale);
            instanceMatrices[i] = transformMatrix;
        }

        // draw instances
        Graphics.RenderMeshInstanced(rp, instanceMesh, 0, instanceMatrices);


    }

    [ContextMenu("Reinitialize Instances")]
    private void ReinitializeInstances()
    {
        Init();
    }
}
