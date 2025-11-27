using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Renderer))]
public class SetMeshBounds : MonoBehaviour
{
    private static readonly int MinZID = Shader.PropertyToID("_MinZ");
    private static readonly int MaxZID = Shader.PropertyToID("_MaxZ");

    private Renderer objectRenderer;
    private MeshFilter meshFilter;

    [SerializeField] // Read-only field in the Inspector
    public Vector3 meshBoundsSize;
    public Vector3 meshBoundsCenter;

    void OnEnable()
    {
        objectRenderer = GetComponent<Renderer>();
        meshFilter = GetComponent<MeshFilter>();
        UpdateBounds();
    }

    void OnValidate()
    {
        // This function is called when the script is loaded or a value is changed in the Inspector.
        // Useful for updating in the editor.
        if (objectRenderer == null || meshFilter == null)
        {
            objectRenderer = GetComponent<Renderer>();
            meshFilter = GetComponent<MeshFilter>();
        }
        UpdateBounds();
    }

    void Update()
    {
        // If the object is scaled, its bounds might change relative to the material properties.
        // We update it every frame in case the object is animated or scaled at runtime.
        // For static objects, you could optimize this by calling it only once in OnEnable.
        if (transform.hasChanged)
        {
            UpdateBounds();
            transform.hasChanged = false;
        }
    }

    void UpdateBounds()
    {
        if (objectRenderer != null && meshFilter != null && meshFilter.sharedMesh != null)
        {
            Bounds meshBounds = meshFilter.sharedMesh.bounds;

            // Update the read-only field for the Inspector
            meshBoundsSize = meshBounds.size;
            meshBoundsCenter = meshBounds.center;

            // Use a MaterialPropertyBlock to set shader properties for this renderer instance only.
            // This is efficient and doesn't create new material instances.
            MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
            objectRenderer.GetPropertyBlock(propBlock);

            propBlock.SetFloat(MinZID, meshBounds.min.z);
            propBlock.SetFloat(MaxZID, meshBounds.max.z);

            objectRenderer.SetPropertyBlock(propBlock);
        }
    }

    [ContextMenu("Force Transform Scale to Match Mesh Bounds")]
    void ForceTransformScaleToMatchMeshBounds()
    {
        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            Vector3 newScale = new Vector3(
                transform.localScale.x * meshBounds.size.x,
                transform.localScale.y * meshBounds.size.y,
                transform.localScale.z * meshBounds.size.z
            );
            transform.localScale = newScale;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(meshFilter.sharedMesh.bounds.center, meshFilter.sharedMesh.bounds.size);
        }
    }
#endif
}