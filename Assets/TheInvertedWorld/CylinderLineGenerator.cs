using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DLFC;
using UnityEngine;

/// <summary>
/// This script generates mesh that follows the trail of a quad, by concatenating its 4 vertices to the mesh.
/// It is specifically designed to work with a quad that is wrapped around a cylinder.
/// 
/// Currently it uses Mesh's ordinary API. We will switch it to Unity's high-performance Mesh API later.
/// </summary>
public class CylinderLineGenerator : MonoBehaviour
{
    [SerializeField] private Line line; // listen for line's movement and TP events
    [SerializeField] private MeshFilter meshFilter; // mesh filter to generate trail for, must be quad (4 vertices)
    [SerializeField] private int maxSegmentCount = 50000; // maximum number of vertices per mesh
    [SerializeField] private int maxMeshCount = 30; // maximum number of meshes to use before reusing old ones
    [HideInInspector] public Material trailMaterial; // material to render the generated trail meshes, set it to have the next trail use this material

    private LinkedList<(Mesh, Material)> meshes = new(); // list of generated meshes and the materials assigned to them, current mesh is always at the end

    private List<Vector3> vertexBuffer = new List<Vector3>(); // buffer to store vertices of the current trail
    private List<int> indexBuffer = new List<int>(); // buffer to store triangle indices of the current trail

    private Vector3[] quadMeshVertices; // temporary storage for quad vertices
    private int[] quadMeshIndices; // temporary storage for quad indices
    private int[] loopOrder; // perimeter vertex order around the quad (CCW/CW)
    private Vector3 previousQuadWorldPos; // previous world position of the quad
    [SerializeField] private float distanceThreshold = 3f; // max distance to generate trail

    private bool engageFlag = false;

    public void Engage()
    {
        engageFlag = true;
        Init();
        CreateNewEmptyMesh(trailMaterial);
    }

    public void DisEngage()
    {
        meshes.Clear();
        engageFlag = false;
    }

    private void Init()
    {
        // cache quad mesh data to avoid repeated duplication, which creates GC
        quadMeshVertices = meshFilter.mesh.vertices;
        quadMeshIndices = meshFilter.mesh.triangles;

        line.Events.OnTurn.AddListener(OnLineTurn, Priority.Monitor);
        GameController.Instance.OnStateChange.AddListener(OnGameStateChange, Priority.Monitor);

        // compute the perimeter order of the quad's vertices so stitching uses neighbors, not diagonal
        loopOrder = ComputePerimeterLoopOrder(quadMeshIndices, quadMeshVertices.Length);
    }

    private void OnDisable()
    {
        line.Events.OnTurn.RemoveListener(OnLineTurn, Priority.Monitor);
        GameController.Instance.OnStateChange.RemoveListener(OnGameStateChange, Priority.Monitor);
    }

    private void Start()
    {
        Init();
    }

    /// <summary>
    /// Create a new quad mesh to serve as the starting point of a new trail
    /// </summary>
    private void CreateNewEmptyMesh(Material material)
    {
        Mesh mesh;
        if (meshes.Count >= maxMeshCount)
        {
            // reuse oldest mesh
            mesh = meshes.First.Value.Item1;
            meshes.RemoveFirst();
        }
        else
        {
            mesh = new Mesh();
            mesh.name = "CylinderLineTrailMesh";
        }
        mesh.Clear();
        meshes.AddLast((mesh, material));

        mesh.MarkDynamic();

        // add quad geometry to vertex buffer
        vertexBuffer.Clear();
        indexBuffer.Clear();
        AddQuadVerticesToBuffer();
        
        // Cap logic removed to support hard edges (requires separate vertices)

        mesh.SetVertices(vertexBuffer);
        mesh.SetTriangles(indexBuffer, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
    }

    // Adds vertices for the tube ring (2 per side) to the current vertex buffer and returns the start index
    private int AddQuadVerticesToBuffer()
    {
        int start = vertexBuffer.Count;
        int count = loopOrder.Length;
        for (int i = 0; i < count; i++)
        {
            // For each side (edge), we add 2 vertices to ensure hard edges
            int idx1 = loopOrder[i];
            int idx2 = loopOrder[(i + 1) % count];

            Vector3 v1 = quadMeshVertices[idx1];
            Vector3 v2 = quadMeshVertices[idx2];

            v1 = meshFilter.transform.TransformPoint(v1);
            v2 = meshFilter.transform.TransformPoint(v2);

            vertexBuffer.Add(v1);
            vertexBuffer.Add(v2);
        }
        return start;
    }

    private void OnLineTurn(LineTurnEventArgs e)
    {
        if (e.canceled) { return; }
        // line turn triggers generation of new trail segment
        if (!engageFlag) { return; }

        if ((meshFilter.transform.position - previousQuadWorldPos).sqrMagnitude <= distanceThreshold * distanceThreshold)
        {
            UpdateCurrentMesh();
            // refuse the generation if the quad has moved too far
        }
        
        CreateNewEmptyMesh(trailMaterial);
    }

    private void UpdateCurrentMesh()
    {
        var (mesh, material) = meshes.Last.Value;
        // compute base (start) index for the new quad BEFORE adding the vertices
        int baseVertexIndex = vertexBuffer.Count;
        AddQuadVerticesToBuffer(); 

        // build side quads (two triangles per side) between previous ring and current ring
        int ringVertexCount = 2 * loopOrder.Length;
        
        if (vertexBuffer.Count > ringVertexCount)
        {
            int prevBase = baseVertexIndex - ringVertexCount;
            int count = loopOrder.Length;
            
            for (int i = 0; i < count; i++)
            {
                int offset = 2 * i;
                
                int prev1 = prevBase + offset;     
                int prev2 = prevBase + offset + 1; 
                
                int curr1 = baseVertexIndex + offset;     
                int curr2 = baseVertexIndex + offset + 1; 

                // Triangles for the face connecting these 4 points
                indexBuffer.Add(prev1);
                indexBuffer.Add(curr1);
                indexBuffer.Add(prev2);
                
                indexBuffer.Add(curr1);
                indexBuffer.Add(curr2);
                indexBuffer.Add(prev2);
            }
        }

        // update the mesh with new buffers
        mesh.SetVertices(vertexBuffer);
        mesh.SetTriangles(indexBuffer, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        mesh.MarkModified();
    }

    private async void Update()
    {
        if (!engageFlag) return;

        await UniTask.Yield(PlayerLoopTiming.LastUpdate);

        // update current trail mesh with quad's current position
        if (meshes.Count == 0) { return; } // mesh should never be instantiated here

        if ((meshFilter.transform.position - previousQuadWorldPos).sqrMagnitude > distanceThreshold * distanceThreshold)
        {
            CreateNewEmptyMesh(trailMaterial);
            // refuse the generation if the quad has moved too far
        }

        UpdateCurrentMesh();

        // if we've reached the configured segment limit, start a new mesh
        int currentSegments = vertexBuffer.Count;
        if (currentSegments >= maxSegmentCount)
        {
            CreateNewEmptyMesh(trailMaterial);
        }

        // render all trail meshes using Graphics so they do not require GameObjects
        foreach (var entry in meshes)
        {
            Graphics.DrawMesh(entry.Item1, Matrix4x4.identity, entry.Item2, 0);
        }

        previousQuadWorldPos = meshFilter.transform.position;
    }

    // Compute a perimeter-ordered loop of vertex indices (length == unique vertices count)
    private int[] ComputePerimeterLoopOrder(int[] tris, int vertexCount)
    {
        if (vertexCount <= 0 || tris == null || tris.Length < 6) return BuildDefaultOrder(vertexCount);

        var edgeCount = new Dictionary<(int,int), int>();
        void AddEdge(int u, int v)
        {
            int a = Mathf.Min(u, v);
            int b = Mathf.Max(u, v);
            var key = (a, b);
            if (edgeCount.TryGetValue(key, out int c)) edgeCount[key] = c + 1; else edgeCount[key] = 1;
        }

        for (int i = 0; i < tris.Length; i += 3)
        {
            int i0 = tris[i];
            int i1 = tris[i + 1];
            int i2 = tris[i + 2];
            AddEdge(i0, i1);
            AddEdge(i1, i2);
            AddEdge(i2, i0);
        }

        // perimeter edges appear exactly once; diagonal appears twice
        var adj = new Dictionary<int, List<int>>();
        foreach (var kv in edgeCount)
        {
            if (kv.Value == 1)
            {
                int a = kv.Key.Item1;
                int b = kv.Key.Item2;
                if (!adj.TryGetValue(a, out var la)) { la = new List<int>(2); adj[a] = la; }
                if (!adj.TryGetValue(b, out var lb)) { lb = new List<int>(2); adj[b] = lb; }
                la.Add(b); lb.Add(a);
            }
        }

        if (adj.Count < 3) return BuildDefaultOrder(vertexCount);

        // walk the loop
        int start = -1;
        foreach (var k in adj.Keys) { start = k; break; }
        var order = new List<int>(adj.Count);
        int prev = -1; int curr = start;
        for (int i = 0; i < adj.Count; i++)
        {
            order.Add(curr);
            var neighbors = adj[curr];
            int next;
            if (neighbors.Count == 1)
            {
                next = neighbors[0];
            }
            else
            {
                next = neighbors[0] != prev ? neighbors[0] : neighbors[1];
            }
            prev = curr;
            curr = next;
            if (order.Count > 1 && curr == start) break;
        }

        // If the order length mismatches, fall back
        if (order.Count != vertexCount)
        {
            // Try to continue walking until we reach vertexCount or bail out
            var set = new HashSet<int>(order);
            foreach (var k in adj.Keys)
            {
                if (set.Count >= vertexCount) break;
                if (!set.Contains(k)) set.Add(k);
            }
            if (set.Count != vertexCount) return BuildDefaultOrder(vertexCount);
            order = new List<int>(set);
        }

        return order.ToArray();
    }

    private int[] BuildDefaultOrder(int count)
    {
        var arr = new int[count];
        for (int i = 0; i < count; i++) arr[i] = i;
        return arr;
    }

    private void OnGameStateChange(GameStateChangeEventArgs e)
    {
        if (e.canceled) { return; }
        if (e.newState == GameState.Failed || e.newState == GameState.WaitingContinue)
        {
            DisEngage();
        }
    }
}
