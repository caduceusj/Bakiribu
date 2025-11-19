using UnityEngine;
using Unity.Mathematics;

// Classe estática utilitária para gerar mapas de ruído.
// Segue as recomendações da Seção 2, usando ruído Simplex (noise.snoise)
// da biblioteca Unity.Mathematics para melhor qualidade e desempenho com Burst.
public static class Noise
{

    // Gera um mapa de ruído usando a técnica de Fractal Brownian Motion (fBM).
    public static float[,] GenerateNoiseMap(int mapWidth, int mapHeight, int seed, float scale, int octaves, float persistance, float lacunarity, Vector2 offset)
    {
        float[,] noiseMap = new float[mapWidth, mapHeight];

        // System.Random é usado para gerar offsets pseudo-aleatórios para cada oitava.
        // É inicializado com a semente para garantir o determinismo (Seção 1.3).
        // Em um ambiente multithread real, cada job teria sua própria instância de System.Random.
        System.Random prng = new System.Random(seed);
        float2[] octaveOffsets = new float2[octaves];
        for (int i = 0; i < octaves; i++)
        {
            float offsetX = prng.Next(-100000, 100000) + offset.x;
            float offsetY = prng.Next(-100000, 100000) + offset.y;
            octaveOffsets[i] = new float2(offsetX, offsetY);
        }

        if (scale <= 0)
        {
            scale = 0.0001f;
        }

        float maxNoiseHeight = float.MinValue;
        float minNoiseHeight = float.MaxValue;

        // Itera sobre cada ponto do mapa.
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {

                float amplitude = 1;
                float frequency = 1;
                float noiseHeight = 0;

                // Loop das oitavas: soma múltiplas camadas de ruído.
                for (int i = 0; i < octaves; i++)
                {
                    // Amostra o ruído usando coordenadas do espaço do mundo para evitar costuras (Seção 4.1).
                    float sampleX = (x + octaveOffsets[i].x) / scale * frequency;
                    float sampleY = (y + octaveOffsets[i].y) / scale * frequency;

                    // Usa snoise (Simplex) para resultados de maior qualidade.
                    float perlinValue = noise.snoise(new float2(sampleX, sampleY));
                    noiseHeight += perlinValue * amplitude;

                    // A amplitude diminui a cada oitava (persistência).
                    amplitude *= persistance;
                    // A frequência aumenta a cada oitava (lacunaridade).
                    frequency *= lacunarity;
                }

                // Acompanha os valores min/max para normalização posterior.
                if (noiseHeight > maxNoiseHeight)
                {
                    maxNoiseHeight = noiseHeight;
                }
                else if (noiseHeight < minNoiseHeight)
                {
                    minNoiseHeight = noiseHeight;
                }
                noiseMap[x, y] = noiseHeight;
            }
        }

        // Normaliza o mapa de ruído para que todos os valores fiquem entre 0 e 1.
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                noiseMap[x, y] = Mathf.InverseLerp(minNoiseHeight, maxNoiseHeight, noiseMap[x, y]);
            }
        }

        return noiseMap;
    }
}
