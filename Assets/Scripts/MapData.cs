using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using static Unity.Mathematics.noise;

/// <summary>
/// Contêiner para os dados do mapa de altura após a conclusão do Job.
/// </summary>
public class MapData
{
    public readonly float[,] heightMap;
    // Define o tamanho base dos chunks. O valor 241 é comumente usado pois (240) é divisível por 2, 4, 6, 8, 10, 12, etc.,
    // o que é excelente para sistemas de Nível de Detalhe (LOD).
    public const int chunkSize = 241;

    public MapData(float[,] heightMap)
    {
        this.heightMap = heightMap;
    }
}

[BurstCompile]
public struct GenerateMapDataJob : IJob
{
    public int chunkSize;
    public int offsetX;
    public int offsetY;
    public int seed;
    public float scale;
    public int octaves;
    public float persistance;
    public float lacunarity;

    // Novos parâmetros para Domain Warping
    public bool enableDomainWarping;
    public float warpAmplitude;
    public float warpFrequency;

    public NativeArray<float> result;

    public void Execute()
    {
        // CORREÇÃO: Especificamos o namespace completo para resolver a ambiguidade.
        Unity.Mathematics.Random prng = new Unity.Mathematics.Random((uint)seed);

        NativeArray<float2> octaveOffsets = new NativeArray<float2>(octaves, Allocator.Temp);
        for (int i = 0; i < octaves; i++)
        {
            float2 offset = prng.NextFloat2(-100000, 100000);
            octaveOffsets[i] = offset;
        }

        if (scale <= 0) scale = 0.0001f;

        for (int y = 0; y < chunkSize; y++)
        {
            for (int x = 0; x < chunkSize; x++)
            {
                float sampleX = (offsetX + x);
                float sampleY = (offsetY + y);

                // --- DOMAIN WARPING ---
                if (enableDomainWarping)
                {
                    float warpSampleX = (offsetX + x) * warpFrequency * 0.1f;
                    float warpSampleY = (offsetY + y) * warpFrequency * 0.1f;

                    // snoise retorna um float (valor único), não um float2 (vetor).
                    // Para criar um vetor de distorção 2D, precisamos de dois valores de ruído.
                    // Usamos as mesmas coordenadas de base, mas com offsets grandes e diferentes para cada chamada,
                    // garantindo que os resultados para X e Y não sejam correlacionados.
                    float2 warpCoords = new float2(warpSampleX, warpSampleY);
                    float2 offset1 = new float2(13.5f, 54.2f);
                    float2 offset2 = new float2(75.1f, 99.9f);

                    float warpValueX = snoise(warpCoords + offset1);
                    float warpValueY = snoise(warpCoords + offset2);

                    float2 warpVector = new float2(warpValueX, warpValueY);

                    sampleX += warpVector.x * warpAmplitude;
                    sampleY += warpVector.y * warpAmplitude;
                }

                float noiseHeight = 0;
                float frequency = 1;
                float amplitude = 1;

                for (int i = 0; i < octaves; i++)
                {
                    float finalSampleX = sampleX / scale * frequency;
                    float finalSampleY = sampleY / scale * frequency;

                    float perlinValue = snoise(new float2(finalSampleX + octaveOffsets[i].x, finalSampleY + octaveOffsets[i].y));
                    noiseHeight += perlinValue * amplitude;

                    amplitude *= persistance;
                    frequency *= lacunarity;
                }
                result[y * chunkSize + x] = noiseHeight;
            }
        }
        octaveOffsets.Dispose();
    }
}

