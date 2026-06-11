using UnityEngine;
using System.Collections.Generic;
using Vector2 = UnityEngine.Vector2;

public class RoadChunk
{
    List<RoadEdge> edges = new List<RoadEdge>();
    HeightMap heightMap;
    RoadSettings roadSettings;
    MeshSettings meshSettings;
    GameObject parent;
    int seed;
    TerrainChunk terrain;

    public RoadChunk(HeightMap heightMap, RoadSettings roadSettings, MeshSettings meshSettings, GameObject parent, int seed, TerrainChunk terrain)
    {
        this.heightMap = heightMap;
        this.roadSettings = roadSettings;
        this.meshSettings = meshSettings;
        this.parent = parent;
        this.seed = seed;
        this.terrain = terrain;

        if (RoadNetworkManager.IsEmpty())
        {
            RoadNetworkManager.AddChunk(parent);
            Vector2[] roots = RoadNetworkManager.TryAddBranch(null, null, roadSettings, parent, seed);
            Vector2[] nodes = RoadNetworkManager.TryAddBranch(roots[0], 0f, roadSettings, parent, seed);
            if (nodes != null)
            {
                foreach (Vector2 node in nodes)
                {
                    if (terrain.ContainsPosition(node))
                    {
                        RoadEdge edge = new RoadEdge(heightMap, roadSettings, meshSettings, parent, seed, terrain, OnEdgeComplete, roots[0], node, null);
                        edges.Add(edge);
                    }
                }
            }
        }
        else
        {
            RoadNetworkManager.AddChunk(parent);
        }
    }

    void OnEdgeComplete(Vector2 endPos, float angle, RoadNode previousNode)
    {
        Vector2[] nodes = RoadNetworkManager.TryAddBranch(endPos, angle, roadSettings, parent, seed);
        if (nodes == null) return;

        foreach (Vector2 node in nodes)
        {
            if (terrain.ContainsPosition(node))
            {
                RoadEdge newEdge = new RoadEdge(heightMap, roadSettings, meshSettings, parent, seed, terrain, OnEdgeComplete, endPos, node, previousNode);
                edges.Add(newEdge);
            }
        }
    }
}

public class RoadEdge
{
    GameObject roadObject;
    MeshFilter meshFilter;
    MeshCollider meshCollider;

    System.Action<Vector2, float, RoadNode> onComplete;

    public RoadEdge(HeightMap heightMap, RoadSettings roadSettings, MeshSettings meshSettings, GameObject parent, int seed, TerrainChunk terrain, System.Action<Vector2, float, RoadNode> onComplete, Vector2 startPos, Vector2 endPos, RoadNode parentNode)
    {
        this.onComplete = onComplete;

        roadObject = new GameObject("Road");
        roadObject.transform.parent = parent.transform;
        meshFilter = roadObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = roadObject.AddComponent<MeshRenderer>();
        meshCollider = roadObject.AddComponent<MeshCollider>();
        meshRenderer.material = roadSettings.roadMaterial;

        RoadNode childNode = new RoadNode(heightMap, roadSettings, this, roadObject, meshSettings, startPos, endPos);
        childNode.parent = parentNode;
    }

    public void OnRoadMeshUpdated(Mesh mesh)
    {
        meshFilter.mesh = mesh;
        meshCollider.sharedMesh = mesh;
    }

    public void NotifyComplete(Vector2 endPos, float angle, RoadNode node)
    {
        onComplete?.Invoke(endPos, angle, node);
    }
}

public class RoadNode
{
    public Vector2 position;
    public float endHeight;
    public RoadNode parent;
    public Vector3 endLeft;
    public Vector3 endRight;
    public RoadNode() { }

    public RoadNode(HeightMap heightMap, RoadSettings roadSettings, RoadEdge parentEdge, GameObject obj, MeshSettings meshSettings, Vector2 parentPos, Vector2 nodePos)
    {
        this.position = nodePos;

        LODRoad lodRoad = new LODRoad(1);
        lodRoad.updateCallback += () =>
        {
            parentEdge.OnRoadMeshUpdated(lodRoad.mesh);

            Vector2 dir = nodePos - parentPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            parentEdge.NotifyComplete(nodePos, angle, this);
        };
        lodRoad.RequestMesh(heightMap, roadSettings, this, parentPos, obj, meshSettings);
    }
}

public class LODRoad
{
    public Mesh mesh;
    public bool hasRequestedMesh;
    public bool hasMesh;
    public bool hasHeightMap;
    public Vector2 position;
    int lod;
    public event System.Action updateCallback;

    public LODRoad(int lod)
    {
        this.lod = lod;
        position = new Vector2(0, 0);
    }

    void OnMeshDataReceived(object meshDataObject)
    {
        mesh = ((RoadMeshData)meshDataObject).CreateMesh();
        hasMesh = true;
        updateCallback();
    }

    public void RequestMesh(HeightMap heightMap, RoadSettings roadSettings, RoadNode currentNode, Vector2 parentRoadNode, GameObject obj, MeshSettings meshSettings)
    {
        hasRequestedMesh = true;
        ThreadedDataRequester.RequestData(() => RoadMeshGenerator.GenerateRoadMesh(heightMap.values, roadSettings, position, parentRoadNode, currentNode, obj, meshSettings), OnMeshDataReceived);
    }
}