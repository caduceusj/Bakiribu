using UnityEngine;

public static class MeshGenerator
{

    // --- CORREÇÃO AQUI (ERRO 1) ---
    // A assinatura do método foi simplificada para não exigir mais os parâmetros obsoletos.
    public static MeshData GenerateTerrainMesh(float[,] heightMap, int levelOfDetail, float heightMultiplier)
    {
        int borderedWidth = heightMap.GetLength(0);
        int visibleWidth = borderedWidth - 2;

        float topLeftX = (visibleWidth - 1) / -2f;
        float topLeftZ = (visibleWidth - 1) / 2f;

        int meshSimplificationIncrement = (levelOfDetail == 0) ? 1 : levelOfDetail * 2;
        int verticesPerLine = (visibleWidth - 1) / meshSimplificationIncrement + 1;

        MeshData meshData = new MeshData(verticesPerLine, verticesPerLine);
        int vertexIndex = 0;

        for (int y = 0; y < visibleWidth; y += meshSimplificationIncrement)
        {
            for (int x = 0; x < visibleWidth; x += meshSimplificationIncrement)
            {

                float currentHeight = heightMap[x + 1, y + 1] * heightMultiplier;

                meshData.vertices[vertexIndex] = new Vector3(topLeftX + x, currentHeight, topLeftZ - y);
                meshData.uvs[vertexIndex] = new Vector2(x / (float)visibleWidth, y / (float)visibleWidth);

                if (x < visibleWidth - 1 && y < visibleWidth - 1)
                {
                    meshData.AddTriangle(vertexIndex, vertexIndex + verticesPerLine + 1, vertexIndex + verticesPerLine);
                    meshData.AddTriangle(vertexIndex + verticesPerLine + 1, vertexIndex, vertexIndex + 1);
                }

                vertexIndex++;
            }
        }

        meshData.CalculateNormals(heightMap, heightMultiplier, meshSimplificationIncrement);

        return meshData;
    }
}

public class MeshData
{
    public Vector3[] vertices;
    public int[] triangles;
    public Vector2[] uvs;
    public Vector3[] normals;

    int triangleIndex;

    public MeshData(int meshWidth, int meshHeight)
    {
        vertices = new Vector3[meshWidth * meshHeight];
        uvs = new Vector2[meshWidth * meshHeight];
        normals = new Vector3[meshWidth * meshHeight];
        triangles = new int[(meshWidth - 1) * (meshHeight - 1) * 6];
    }

    public void AddTriangle(int a, int b, int c)
    {
        triangles[triangleIndex] = a;
        triangles[triangleIndex + 1] = b;
        triangles[triangleIndex + 2] = c;
        triangleIndex += 3;
    }

    public void CalculateNormals(float[,] heightMap, float heightMultiplier, int meshSimplificationIncrement)
    {
        int borderedWidth = heightMap.GetLength(0);
        int visibleWidth = borderedWidth - 2;
        int vertexIndex = 0;

        for (int y = 0; y < visibleWidth; y += meshSimplificationIncrement)
        {
            for (int x = 0; x < visibleWidth; x += meshSimplificationIncrement)
            {

                float heightL = heightMap[x, y + 1] * heightMultiplier;
                float heightR = heightMap[x + 2, y + 1] * heightMultiplier;
                float heightD = heightMap[x + 1, y + 2] * heightMultiplier;
                float heightU = heightMap[x + 1, y] * heightMultiplier;

                Vector3 normal = new Vector3(heightL - heightR, 2f, heightD - heightU);
                normals[vertexIndex] = Vector3.Normalize(normal);
                vertexIndex++;
            }
        }
    }

    public Mesh CreateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.normals = normals;
        return mesh;
    }
}

