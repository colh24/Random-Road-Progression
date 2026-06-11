using UnityEngine;
using System.Collections.Generic;

public static class RoadMeshGenerator
{
    public static RoadMeshData GenerateRoadMesh(float[,] heightMapValues, RoadSettings roadSettings, Vector2 position, Vector2 parentRoadNode, RoadNode currentNode, GameObject obj, MeshSettings meshSettings)
    {
        float width = roadSettings.roadWidth / 2;

        RoadMeshData meshData = new RoadMeshData(4, 6);

        Vector2 parentPos = parentRoadNode + position;
        Vector2 currentPos = currentNode.position + position;

        Vector2 direction = (currentPos - parentPos).normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        // Parrent height and position should be unchanged when I implement it.
        Vector2 parentLeft = parentPos - perpendicular * width;
        Vector2 parentRight = parentPos + perpendicular * width;
        Vector2 currentLeft = currentPos - perpendicular * width;
        Vector2 currentRight = currentPos + perpendicular * width;
        float parentHeight;
        if (currentNode.parent != null)
        {
            parentHeight = currentNode.parent.endHeight;
        }
        else
        {
            parentHeight = Mathf.Max(
                MeshGenerator.GetHeightAtPosition(parentLeft.x, parentLeft.y, heightMapValues, meshSettings),
                MeshGenerator.GetHeightAtPosition(parentRight.x, parentRight.y, heightMapValues, meshSettings));
        }
        float currentNodeHeight = Mathf.Max(MeshGenerator.GetHeightAtPosition(currentRight.x, currentRight.y, heightMapValues, meshSettings), 
        MeshGenerator.GetHeightAtPosition(currentLeft.x, currentLeft.y, heightMapValues, meshSettings));
        currentNode.endHeight = currentNodeHeight;
        currentNode.endRight = new Vector3(currentRight.x, 2 + currentNodeHeight, currentRight.y);
        currentNode.endLeft = new Vector3(currentLeft.x, 2 + currentNodeHeight, currentLeft.y);
        if (currentNode.parent != null && currentNode.parent.endLeft != Vector3.zero)
        {
            meshData.vertices[0] = currentNode.parent.endLeft;
            meshData.vertices[1] = currentNode.parent.endRight;
        }
        else
        {
            meshData.vertices[0] = new Vector3(parentLeft.x, 2 +parentHeight, parentLeft.y);
            meshData.vertices[1] = new Vector3(parentRight.x,2 + parentHeight, parentRight.y);
        }
        meshData.vertices[2] = currentNode.endRight;
        meshData.vertices[3] = currentNode.endLeft;

        meshData.uvs[0] = new Vector2(0, 0);
        meshData.uvs[1] = new Vector2(1, 0);
        meshData.uvs[2] = new Vector2(1, 1);
        meshData.uvs[3] = new Vector2(0, 1);

        meshData.triangles[0] = 0;
        meshData.triangles[1] = 1;
        meshData.triangles[2] = 2;
        meshData.triangles[3] = 0;
        meshData.triangles[4] = 2;
        meshData.triangles[5] = 3;

        meshData.CalculateNormals();

        return meshData;
    }
}

public class RoadMeshData
{
    public Vector3[] vertices;
    public int[] triangles;
    public Vector2[] uvs;
    Vector3[] bakedNormals;

    public RoadMeshData(int numVertices, int numTriangleIndices)
    {
        vertices = new Vector3[numVertices];
        triangles = new int[numTriangleIndices];
        uvs = new Vector2[numVertices];
    }

    public void CalculateNormals()
    {
        Vector3[] vertexNormals = new Vector3[vertices.Length];
        int triangleCount = triangles.Length / 3;

        for (int i = 0; i < triangleCount; i++)
        {
            int idx = i * 3;
            int vertexIndexA = triangles[idx];
            int vertexIndexB = triangles[idx + 1];
            int vertexIndexC = triangles[idx + 2];

            Vector3 triangleNormal = SurfaceNormalFromIndices(vertexIndexA, vertexIndexB, vertexIndexC);
            vertexNormals[vertexIndexA] += triangleNormal;
            vertexNormals[vertexIndexB] += triangleNormal;
            vertexNormals[vertexIndexC] += triangleNormal;
        }

        for (int i = 0; i < vertexNormals.Length; i++)
        {
            vertexNormals[i].Normalize();
        }

        bakedNormals = vertexNormals;
    }

    Vector3 SurfaceNormalFromIndices(int indexA, int indexB, int indexC)
    {
        Vector3 pointA = vertices[indexA];
        Vector3 pointB = vertices[indexB];
        Vector3 pointC = vertices[indexC];

        Vector3 sideAB = pointB - pointA;
        Vector3 sideAC = pointC - pointA;
        return Vector3.Cross(sideAB, sideAC).normalized;
    }

    public Mesh CreateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.normals = bakedNormals;
        return mesh;
    }
}