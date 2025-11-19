using UnityEngine;
using System.Collections.Generic;

public class EndlessTerrain : MonoBehaviour
{
    [System.Serializable]
    public class FloraObject
    {
        public GameObject prefab;
        [Range(0, 1)]
        public float density;
        public float minScale = 0.8f;
        public float maxScale = 1.2f;
    }

    public static EndlessTerrain instance;

    // --- CORREÇÃO AQUI ---
    [Header("Configurações da Flora (Terra)")]
    [Tooltip("Controla a performance. Um valor maior significa menos pontos verificados.")]
    public int floraPlacementStep = 5; // <-- ADICIONE ESTA LINHA DE VOLTA
    [Tooltip("Plantas que aparecem na terra normal (X negativo)")]
    public FloraObject[] landFloraSettings;
    // --- FIM DA CORREÇÃO ---

    [Header("Configurações da Flora (Praia/Foz)")]
    [Tooltip("Plantas que aparecem na área da praia/foz (X positivo)")]
    public FloraObject[] beachFloraSettings;

    [Header("Configurações das Argolas")]
    [Tooltip("Lista de prefabs de argolas para instanciar.")]
    public List<GameObject> ringPrefabs;
    [Tooltip("A distância fixa no eixo Z entre cada argola.")]
    public float ringSpawnIntervalZ = 30f;
    [Tooltip("A largura da 'estrada' de argolas. O X será gerado entre -largura/2 e +largura/2.")]
    public float ringPathWidthX = 400f; // Corresponde a -200 e 200
    [Tooltip("A frequência com que o caminho muda de direção em X. Menor = curvas mais longas.")]
    public float ringPathXFrequency = 0.01f;
    [Tooltip("A frequência com que o caminho muda de altura em Y. Menor = subidas/descidas mais suaves.")]
    public float ringPathYFrequency = 0.02f;
    [Tooltip("Altura mínima para uma argola aparecer.")]
    public float ringMinHeight = 60f;
    [Tooltip("Altura máxima para uma argola aparecer.")]
    public float ringMaxHeight = 150f;

    [Header("Configurações de Geração")]
    public const float maxViewDst = 300;
    public Transform viewer;
    [Header("Materiais")]
    public Material mapMaterial;
    public Material waterMaterial;
    [Header("Geração Manual")]
    public bool generateOnClick = false;
    [Header("Parâmetros do Terreno")]
    public int seed = 1;
    public float noiseScale = 100f;
    public int octaves = 6;
    [Range(0, 1)]
    public float persistance = 0.5f;
    public float lacunarity = 2f;
    public float meshHeightMultiplier = 50f;
    [Header("Domain Warping (Dunas)")]
    public bool enableDomainWarping = true;
    public float warpAmplitude = 20f;
    public float warpFrequency = 0.5f;
    [Header("Configurações da Água e Biomas")]
    public float waterLevel = 0f;
    public float fozWidth = 500f;
    public float oceanFloorHeight = -10f;
    [Header("Configurações dos Rios (Baseado em Ruído)")]
    public bool generateRivers = true;
    public float riverNoiseScale = 250f;
    [Range(0, 1)]
    public float riverThreshold = 0.35f;
    public float riverCarveDepth = -0.5f;
    [Range(0, 360)]
    public float riverFlowAngle = 45f;

    public static Vector2 viewerPosition;
    private int chunkSize;
    private int chunksVisibleInViewDst;
    private Dictionary<Vector2, TerrainChunk> terrainChunkDictionary = new Dictionary<Vector2, TerrainChunk>();
    private List<TerrainChunk> terrainChunksVisibleLastUpdate = new List<TerrainChunk>();
    private bool isGeneratingAfterClick = false;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        chunkSize = MapData.chunkSize;
        chunksVisibleInViewDst = Mathf.RoundToInt(maxViewDst / (chunkSize - 1));
    }

    void Update()
    {
        viewerPosition = new Vector2(viewer.position.x, viewer.position.z);
        if (generateOnClick) { /* ... */ }
        else { UpdateVisibleChunks(); }
    }

    public void RegenerateWorld()
    {
        // ... (seu código existente)
    }

    void UpdateVisibleChunks()
    {
        for (int i = 0; i < terrainChunksVisibleLastUpdate.Count; i++)
        {
            terrainChunksVisibleLastUpdate[i].SetVisible(false);
        }
        terrainChunksVisibleLastUpdate.Clear();

        int currentChunkCoordX = Mathf.RoundToInt(viewerPosition.x / (chunkSize - 1));
        int currentChunkCoordY = Mathf.RoundToInt(viewerPosition.y / (chunkSize - 1));

        for (int yOffset = -chunksVisibleInViewDst; yOffset <= chunksVisibleInViewDst; yOffset++)
        {
            for (int xOffset = -chunksVisibleInViewDst; xOffset <= chunksVisibleInViewDst; xOffset++)
            {
                Vector2 viewedChunkCoord = new Vector2(currentChunkCoordX + xOffset, currentChunkCoordY + yOffset);
                if (terrainChunkDictionary.ContainsKey(viewedChunkCoord))
                {
                    terrainChunkDictionary[viewedChunkCoord].UpdateTerrainChunk();
                }
                else
                {
                    TerrainChunk newChunk = new TerrainChunk(viewedChunkCoord, chunkSize, transform, mapMaterial, waterMaterial, ringPrefabs);
                    terrainChunkDictionary.Add(viewedChunkCoord, newChunk);
                }
            }
        }
    }

    public void AddToVisibleList(TerrainChunk chunk)
    {
        terrainChunksVisibleLastUpdate.Add(chunk);
    }
}