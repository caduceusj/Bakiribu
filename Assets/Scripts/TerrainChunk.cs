using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static EndlessTerrain;

public class TerrainChunk
{
    private const int borderSize = 10;
    private GameObject meshObject;
    private GameObject waterObject;
    private Vector2 position;
    private Bounds bounds;
    private bool floraPlaced = false;
    private MeshFilter meshFilter;

    private MapData mapData;
    private bool mapDataReceived;

    private JobHandle mapDataJobHandle;
    private GenerateMapDataJob mapDataJob;
    private Material waterMaterial;

    private readonly Vector2 coord;
    private readonly List<GameObject> flyingPrefabs;
    private bool ringsPlaced = false;

    public TerrainChunk(Vector2 coord, int size, Transform parent, Material terrainMaterial, Material waterMaterial, List<GameObject> flyingPrefabs)
    {
        this.coord = coord;
        this.waterMaterial = waterMaterial;
        this.flyingPrefabs = flyingPrefabs;

        position = coord * (size - 1);
        bounds = new Bounds(position, Vector2.one * size);
        Vector3 positionV3 = new Vector3(position.x, 0, position.y);

        meshObject = new GameObject("Terrain Chunk");
        meshObject.AddComponent<MeshRenderer>().material = terrainMaterial;
        meshFilter = meshObject.AddComponent<MeshFilter>();

        meshObject.transform.position = positionV3;
        meshObject.transform.parent = parent;

        SetVisible(false);
        RequestMapData();
    }

    void RequestMapData()
    {
        int borderedChunkSize = MapData.chunkSize + borderSize * 2;
        NativeArray<float> heightMap = new NativeArray<float>(borderedChunkSize * borderedChunkSize, Allocator.Persistent);
        int currentSeed = EndlessTerrain.instance.seed;
        if (currentSeed == 0) { currentSeed = 1; }

        mapDataJob = new GenerateMapDataJob
        {
            chunkSize = borderedChunkSize,
            offsetX = (int)position.x - borderSize,
            offsetY = (int)position.y - borderSize,
            seed = currentSeed,
            scale = EndlessTerrain.instance.noiseScale,
            octaves = EndlessTerrain.instance.octaves,
            persistance = EndlessTerrain.instance.persistance,
            lacunarity = EndlessTerrain.instance.lacunarity,
            enableDomainWarping = EndlessTerrain.instance.enableDomainWarping,
            warpAmplitude = EndlessTerrain.instance.warpAmplitude,
            warpFrequency = EndlessTerrain.instance.warpFrequency,
            result = heightMap
        };

        mapDataJobHandle = mapDataJob.Schedule();
    }

    public void UpdateTerrainChunk()
    {
        if (!mapDataReceived && mapDataJobHandle.IsCompleted)
        {
            mapDataJobHandle.Complete();
            int borderedChunkSize = MapData.chunkSize + borderSize * 2;
            float[,] heightMapArray = new float[borderedChunkSize, borderedChunkSize];
            for (int y = 0; y < borderedChunkSize; y++) { for (int x = 0; x < borderedChunkSize; x++) { heightMapArray[x, y] = mapDataJob.result[y * borderedChunkSize + x]; } }
            mapDataJob.result.Dispose();

            if (EndlessTerrain.instance.generateRivers) CarveRiversWithNoise(heightMapArray);
            ApplyBiomeModification(heightMapArray);
            this.mapData = new MapData(heightMapArray);
            mapDataReceived = true;

            PlaceRingPath();

            MeshData meshData = MeshGenerator.GenerateTerrainMesh(mapData.heightMap, 0, EndlessTerrain.instance.meshHeightMultiplier);
            ApplyMeshData(meshData);
            CheckForWater();
        }

        if (mapDataReceived)
        {
            float viewerDstFromNearestEdge = Mathf.Sqrt(bounds.SqrDistance(EndlessTerrain.viewerPosition));
            bool visible = viewerDstFromNearestEdge <= EndlessTerrain.maxViewDst;
            if (visible)
            {
                if (!floraPlaced) PlaceFlora(); // <- A CHAMADA CONTINUA AQUI
                EndlessTerrain.instance.AddToVisibleList(this);
            }
            SetVisible(visible);
        }
    }

    void PlaceRingPath()
    {
        if (ringsPlaced || flyingPrefabs == null || flyingPrefabs.Count == 0) return;
        ringsPlaced = true;
        var settings = EndlessTerrain.instance;
        float halfWidth = settings.ringPathWidthX / 2f;

        for (float z_local = 0; z_local < MapData.chunkSize; z_local += settings.ringSpawnIntervalZ)
        {
            float worldZ = position.y + z_local;
            float perlinX = Mathf.PerlinNoise(worldZ * settings.ringPathXFrequency, settings.seed);
            float perlinY = Mathf.PerlinNoise(worldZ * settings.ringPathYFrequency, settings.seed + 1);
            float worldX = (perlinX - 0.5f) * settings.ringPathWidthX;
            float worldY = Mathf.Lerp(settings.ringMinHeight, settings.ringMaxHeight, perlinY);

            if (worldX >= position.x && worldX < position.x + MapData.chunkSize)
            {
                Vector3 spawnPosition = new Vector3(worldX, worldY, worldZ);
                GameObject prefab = flyingPrefabs[Random.Range(0, flyingPrefabs.Count)];
                Object.Instantiate(prefab, spawnPosition, Quaternion.identity, meshObject.transform);
            }
        }
    }

    // --- MÉTODO PLACEFLORA ATUALIZADO ---
    void PlaceFlora()
    {
        if (floraPlaced) return;
        floraPlaced = true;

        Mesh mesh = meshFilter.mesh;
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;

        // Pega as configurações do Singleton
        var settings = EndlessTerrain.instance;
        float waterLevel = settings.waterLevel;
        float fozWidth = settings.fozWidth;
        int step = settings.floraPlacementStep;
        int width = MapData.chunkSize;

        // Pega as duas listas de flora
        FloraObject[] landFlora = settings.landFloraSettings;
        FloraObject[] beachFlora = settings.beachFloraSettings;

        for (int z = 0; z < width; z += step)
        {
            for (int x = 0; x < width; x += step)
            {
                int i = z * width + x;

                // Pega a posição do vértice no mundo
                Vector3 worldPos = meshObject.transform.TransformPoint(vertices[i]);

                // 1. Verifica se está acima da água
                if (worldPos.y > waterLevel)
                {
                    // 2. Decide qual lista de flora usar
                    //    Replicamos a lógica do ApplyBiomeModification:
                    //    A "praia/foz" é definida pela influência do oceano, que se baseia no X global.

                    float oceanInfluence = Mathf.Clamp01(worldPos.x / (fozWidth / 2f));

                    FloraObject[] floraToUse;

                    if (oceanInfluence > 0)
                    {
                        // Estamos na área da praia/foz (X > 0)
                        floraToUse = beachFlora;
                    }
                    else
                    {
                        // Estamos na área de terra normal (X <= 0)
                        floraToUse = landFlora;
                    }

                    // Se a lista escolhida for nula ou vazia, pula para o próximo
                    if (floraToUse == null || floraToUse.Length == 0) continue;

                    // 3. Roda a lógica de spawn usando a lista correta
                    foreach (var flora in floraToUse)
                    {
                        if (Random.Range(0f, 1f) < flora.density)
                        {
                            GameObject instance = Object.Instantiate(flora.prefab, worldPos, Quaternion.identity, meshObject.transform);
                            Quaternion slopeRotation = Quaternion.FromToRotation(Vector3.up, normals[i]);
                            Quaternion randomYaw = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                            instance.transform.rotation = slopeRotation * randomYaw;
                            instance.transform.localScale = Vector3.one * Random.Range(flora.minScale, flora.maxScale);
                            break;
                        }
                    }
                }
            }
        }
    }
    // --- FIM DA ATUALIZAÇÃO ---

    private void ApplyBiomeModification(float[,] heightMap) { int mapSize = heightMap.GetLength(0); float fozWidth = EndlessTerrain.instance.fozWidth; float oceanFloor = EndlessTerrain.instance.oceanFloorHeight / EndlessTerrain.instance.meshHeightMultiplier; for (int y = 0; y < mapSize; y++) { for (int x = 0; x < mapSize; x++) { float globalX = position.x - borderSize + x; float oceanInfluence = Mathf.Clamp01(globalX / (fozWidth / 2f)); if (oceanInfluence > 0) { float currentHeight = heightMap[x, y]; float t = Mathf.SmoothStep(0, 1, oceanInfluence); heightMap[x, y] = Mathf.Lerp(currentHeight, oceanFloor, t); } } } }
    private void CarveRiversWithNoise(float[,] heightMap) { int mapSize = heightMap.GetLength(0); float riverCarveDepth = EndlessTerrain.instance.riverCarveDepth / EndlessTerrain.instance.meshHeightMultiplier; float angleRad = EndlessTerrain.instance.riverFlowAngle * Mathf.Deg2Rad; float cos = Mathf.Cos(angleRad); float sin = Mathf.Sin(angleRad); for (int y = 0; y < mapSize; y++) { for (int x = 0; x < mapSize; x++) { float globalX = position.x - borderSize + x; float globalY = position.y - borderSize + y; float rotatedX = globalX * cos - globalY * sin; float rotatedY = globalX * sin + globalY * cos; float riverNoise = Mathf.PerlinNoise(rotatedX / EndlessTerrain.instance.riverNoiseScale, rotatedY / EndlessTerrain.instance.riverNoiseScale); if (riverNoise < EndlessTerrain.instance.riverThreshold) { float t = riverNoise / EndlessTerrain.instance.riverThreshold; float currentHeight = heightMap[x, y]; float targetHeight = riverCarveDepth; t = t * t * (3f - 2f * t); heightMap[x, y] = Mathf.Lerp(targetHeight, currentHeight, t); } } } }
    private void CheckForWater() { bool shouldHaveWater = false; float waterThreshold = EndlessTerrain.instance.waterLevel; float heightMultiplier = EndlessTerrain.instance.meshHeightMultiplier; for (int y = 0; y < mapData.heightMap.GetLength(1); y++) { for (int x = 0; x < mapData.heightMap.GetLength(0); x++) { if (mapData.heightMap[x, y] * heightMultiplier <= waterThreshold) { shouldHaveWater = true; goto EndLoop; } } } EndLoop:; if (shouldHaveWater && waterMaterial != null) { if (waterObject == null) { waterObject = GameObject.CreatePrimitive(PrimitiveType.Plane); waterObject.name = "Water"; Object.Destroy(waterObject.GetComponent<MeshCollider>()); waterObject.transform.SetParent(meshObject.transform, false); float planeSize = MapData.chunkSize - 1; waterObject.transform.localPosition = new Vector3(0, waterThreshold, 0); waterObject.transform.localScale = new Vector3(planeSize / 10f, 1, planeSize / 10f); waterObject.GetComponent<MeshRenderer>().material = waterMaterial; } waterObject.SetActive(true); } else if (waterObject != null) { waterObject.SetActive(false); } }
    private void ApplyMeshData(MeshData meshData) { meshFilter.mesh = meshData.CreateMesh(); }
    public bool IsMapDataReceived() { return mapDataReceived; }
    public void SetVisible(bool visible) { meshObject.SetActive(visible); }
    public void DestroyGameObject() { if (meshObject != null) { Object.Destroy(meshObject); } }
}