using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(Renderer))]
public class TwistMaterialController : MonoBehaviour
{
    public enum Axis { X, Y, Z }
    public Axis axis = Axis.Z;
    public float angle = 45f;
    [Range(0f,1f)] public float lowerLimit = 0f;
    [Range(0f,1f)] public float upperLimit = 1f;
    public bool updateEveryFrame = true;
    public float span = 5f;

    // Material property names used by the shader
    static readonly int k_Angle = Shader.PropertyToID("_Angle");
    static readonly int k_WorldAxis = Shader.PropertyToID("_WorldAxis");
    static readonly int k_WorldOrigin = Shader.PropertyToID("_WorldOrigin");
    static readonly int k_MinCoord = Shader.PropertyToID("_MinCoord");
    static readonly int k_MaxCoord = Shader.PropertyToID("_MaxCoord");
    static readonly int k_MaxAbs = Shader.PropertyToID("_MaxAbs");
    static readonly int k_Lower = Shader.PropertyToID("_LowerLimit");
    static readonly int k_Upper = Shader.PropertyToID("_UpperLimit");

    MeshFilter mf;
    Renderer rend;
    Mesh mesh;

    void Awake()
    {
        mf = GetComponent<MeshFilter>();
        rend = GetComponent<Renderer>();
        if (mf != null) mesh = mf.sharedMesh;
        UpdateMaterialProperties();
    }

    void OnValidate()
    {
        lowerLimit = Mathf.Clamp01(lowerLimit);
        upperLimit = Mathf.Clamp01(upperLimit);
        if (upperLimit < lowerLimit) upperLimit = lowerLimit;

        mf = GetComponent<MeshFilter>();
        rend = GetComponent<Renderer>();
        if (mf != null) mesh = mf.sharedMesh;
        UpdateMaterialProperties();
    }

    void Update()
    {
        if (updateEveryFrame)
            UpdateMaterialProperties();
    }

    void UpdateMaterialProperties()
    {
        if (mf == null || rend == null || mesh == null) return;

        Vector3 worldAxis = (axis == Axis.X) ? Vector3.right : (axis == Axis.Y) ? Vector3.up : Vector3.forward;
        worldAxis.Normalize();

        // Compute span along axis in WORLD space
        var lossyScale = transform.lossyScale.magnitude;
        float minCoord = -span * 0.5f * lossyScale;
        float maxCoord =  span * 0.5f * lossyScale;
        float maxAbs = maxCoord;

        // var verts = mesh.vertices;
        // for (int i = 0; i < verts.Length; ++i)
        // {
        //     Vector3 wp = localToWorld.MultiplyPoint3x4(verts[i]);
        //     float coord = Vector3.Dot(wp - transform.position, worldAxis);
        //     if (coord < minCoord) minCoord = coord;
        //     if (coord > maxCoord) maxCoord = coord;
        //     float a = Mathf.Abs(coord);
        //     if (a > maxAbs) maxAbs = a;
        // }

        // If degenerate, give small default to avoid div-by-zero
        if (maxAbs < 1e-6f) maxAbs = 1e-6f;
        if (maxCoord - minCoord < 1e-6f) { maxCoord = minCoord + 1e-6f; }

        // Push to material (use MaterialPropertyBlock to avoid creating material instances)
        var mpb = new MaterialPropertyBlock();
        rend.GetPropertyBlock(mpb);
        mpb.SetFloat(k_Angle, angle);
        mpb.SetVector(k_WorldAxis, worldAxis);
        mpb.SetVector(k_WorldOrigin, transform.position);
        mpb.SetFloat(k_MinCoord, minCoord);
        mpb.SetFloat(k_MaxCoord, maxCoord);
        mpb.SetFloat(k_MaxAbs, maxAbs);
        mpb.SetFloat(k_Lower, lowerLimit);
        mpb.SetFloat(k_Upper, upperLimit);
        rend.SetPropertyBlock(mpb);
    }
}
