using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

// Compute shader implementation of PathLineP3
public class PathLineP3Compute : MonoBehaviour
{
    [SerializeField] private MeshRenderer[] pathMeshRenderers;
    [SerializeField] private Material pathLineMaterial;
    [SerializeField] private Mesh instanceMesh;
    [SerializeField] private Transform referenceTransform;
    [SerializeField] private float baseOffset = 0f;
    [SerializeField] private float mapRangeMin = 0f;
    [SerializeField] private float mapRangeMax = 0f;
    [SerializeField][Range(0f, 1f)] private float instanceDensity = 1f;

    [SerializeField] private Vector3 randomOffsetRangeMin = new Vector3(0f, 0f, -2.5f);
    [SerializeField] private Vector3 randomOffsetRangeMax = new Vector3(0.01f, 0f, 2.5f);

    [SerializeField] private ComputeShader computeShader;

    private struct InstanceData
    {
        public Vector3 vertexPosition; // vertex local position, relative to gameobject
        public Vector3 randomOffset;
        public float scaleFactor;
    }

    private ComputeBuffer instanceDataBuffer;
    private ComputeBuffer instanceMatricesBuffer;
    private ComputeBuffer argsBuffer;
    private uint[] args = new uint[5] { 0, 0, 0, 0, 0 };

    private List<InstanceData> instanceDataList = new();
    private int kernelHandle;
    private int instanceCount;

    private RenderParams rp;
    private GraphicsBuffer graphicsBuffer;

    private void Init()
    {
        instanceDataList.Clear();

        foreach (var pathMeshRenderer in pathMeshRenderers)
        {
            Mesh pathMesh = pathMeshRenderer.GetComponent<MeshFilter>().sharedMesh;
            var vertices = pathMesh.vertices;

            int vertexCount = vertices.Length;
            for (int i = 0; i < vertexCount; i++)
            {
                if (Random.value > instanceDensity) continue;

                var vertexLocalPos = vertices[i];
                var vertexPos = transform.InverseTransformPoint(pathMeshRenderer.transform.TransformPoint(vertexLocalPos));

                var randomOffset = new Vector3(
                    Random.Range(randomOffsetRangeMin.x, randomOffsetRangeMax.x),
                    Random.Range(randomOffsetRangeMin.y, randomOffsetRangeMax.y),
                    Random.Range(randomOffsetRangeMin.z, randomOffsetRangeMax.z)
                );
                var scaleFactor = Mathf.Log(Random.Range(0.05f, 0.4f), 0.5f);

                instanceDataList.Add(new InstanceData
                {
                    vertexPosition = vertexPos,
                    randomOffset = randomOffset,
                    scaleFactor = scaleFactor
                });
            }
        }

        instanceCount = instanceDataList.Count;
        if (instanceCount == 0) return;

        // Release old buffers if they exist
        instanceDataBuffer?.Release();
        instanceMatricesBuffer?.Release();
        argsBuffer?.Release();

        instanceDataBuffer = new ComputeBuffer(instanceCount, Marshal.SizeOf(typeof(InstanceData)));
        instanceDataBuffer.SetData(instanceDataList);

        instanceMatricesBuffer = new ComputeBuffer(instanceCount, Marshal.SizeOf(typeof(Matrix4x4)));

        kernelHandle = computeShader.FindKernel("CSMain");
        computeShader.SetBuffer(kernelHandle, "instanceDataBuffer", instanceDataBuffer);
        computeShader.SetBuffer(kernelHandle, "instanceMatricesBuffer", instanceMatricesBuffer);

        pathLineMaterial.enableInstancing = true;
        pathLineMaterial.SetBuffer("instanceMatricesBuffer", instanceMatricesBuffer);

        args[0] = instanceMesh.GetIndexCount(0);
        args[1] = (uint)instanceCount;
        args[2] = instanceMesh.GetIndexStart(0);
        args[3] = instanceMesh.GetBaseVertex(0);
        argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        argsBuffer.SetData(args);

        rp = new RenderParams(pathLineMaterial);
        rp.receiveShadows = true;
        rp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        rp.worldBounds = new Bounds(transform.position, Vector3.one * 3000f);

        graphicsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, args.Length * sizeof(uint));
        graphicsBuffer.SetData(args);
    }

    private void OnEnable()
    {
        Init();
    }

    private void Update()
    {
        if (instanceCount == 0) return;

        computeShader.SetVector("_ReferencePosition", referenceTransform.position);
        computeShader.SetVector("_ObjectPosition", transform.position);
        computeShader.SetMatrix("_ObjectToWorld", transform.localToWorldMatrix);
        computeShader.SetMatrix("_WorldToObject", transform.worldToLocalMatrix);
        computeShader.SetFloat("_MapRangeMin", mapRangeMin);
        computeShader.SetFloat("_MapRangeMax", mapRangeMax);
        computeShader.SetFloat("_BaseOffset", baseOffset);
        computeShader.SetInt("_InstanceCount", instanceCount);

        int threadGroups = Mathf.CeilToInt(instanceCount / 64f);
        computeShader.Dispatch(kernelHandle, threadGroups, 1, 1);

        //pathLineMaterial.SetBuffer("instanceMatricesBuffer", instanceMatricesBuffer);

        Debug.Log("Drawing Mesh Instanced Indirect on # instances: " + instanceCount);

        //Graphics.RenderMeshIndirect(rp, instanceMesh, graphicsBuffer);
        Graphics.DrawMeshInstancedIndirect(instanceMesh, 0, pathLineMaterial, rp.worldBounds, argsBuffer);
    }

    private void OnDisable()
    {
        instanceDataBuffer?.Release();
        instanceDataBuffer = null;

        instanceMatricesBuffer?.Release();
        instanceMatricesBuffer = null;

        argsBuffer?.Release();
        argsBuffer = null;

        graphicsBuffer?.Release();
        graphicsBuffer = null;
    }

    [ContextMenu("Reinitialize Instances")]
    private void ReinitializeInstances()
    {
        Init();
    }
}
