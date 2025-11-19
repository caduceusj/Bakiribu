using UnityEngine;
using System.Collections.Generic;

// Classe auxiliar para representar um ponto no nosso grid de busca.
public class PathNode
{
    public Vector2Int position;
    public float gCost; // Custo do início até este nó.
    public float hCost; // Heurística: custo estimado deste nó até o fim.
    public float FCost { get { return gCost + hCost; } } // Custo total.
    public PathNode parent; // Nó pai, para reconstruir o caminho.

    public PathNode(Vector2Int position)
    {
        this.position = position;
    }
}

public static class AStarPathfinding
{
    /// <summary>
    /// Encontra o caminho de menor custo em um mapa de altura usando o algoritmo A*.
    /// </summary>
    /// <param name="heightMap">O mapa de altura do terreno.</param>
    /// <param name="startPos">A posição inicial do caminho.</param>
    /// <param name="endPos">A posição final do caminho.</param>
    /// <param name="uphillPenalty">Multiplicador de custo para movimentos de subida.</param>
    /// <returns>Uma lista de nós representando o caminho.</returns>
    public static List<PathNode> FindPath(float[,] heightMap, Vector2Int startPos, Vector2Int endPos, float uphillPenalty)
    {
        int width = heightMap.GetLength(0);
        int height = heightMap.GetLength(1);

        PathNode startNode = new PathNode(startPos);
        PathNode endNode = new PathNode(endPos);

        List<PathNode> openSet = new List<PathNode>();
        HashSet<PathNode> closedSet = new HashSet<PathNode>();
        openSet.Add(startNode);

        Dictionary<Vector2Int, PathNode> nodeGrid = new Dictionary<Vector2Int, PathNode>();
        nodeGrid.Add(startPos, startNode);

        while (openSet.Count > 0)
        {
            PathNode currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].FCost < currentNode.FCost || (openSet[i].FCost == currentNode.FCost && openSet[i].hCost < currentNode.hCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (currentNode.position == endNode.position)
            {
                return RetracePath(startNode, currentNode);
            }

            foreach (PathNode neighbour in GetNeighbours(currentNode, width, height, nodeGrid))
            {
                if (closedSet.Contains(neighbour))
                {
                    continue;
                }

                float currentHeight = heightMap[currentNode.position.x, currentNode.position.y];
                float neighbourHeight = heightMap[neighbour.position.x, neighbour.position.y];
                float heightDifference = neighbourHeight - currentHeight;

                // A "mágica" está aqui: penalizamos fortemente a subida.
                float movementPenalty = heightDifference > 0 ? heightDifference * uphillPenalty : 0;

                float newMovementCostToNeighbour = currentNode.gCost + GetDistance(currentNode, neighbour) + movementPenalty;

                if (newMovementCostToNeighbour < neighbour.gCost || !openSet.Contains(neighbour))
                {
                    neighbour.gCost = newMovementCostToNeighbour;
                    neighbour.hCost = GetDistance(neighbour, endNode);
                    neighbour.parent = currentNode;

                    if (!openSet.Contains(neighbour))
                    {
                        openSet.Add(neighbour);
                    }
                }
            }
        }
        return null; // Caminho não encontrado
    }

    private static List<PathNode> RetracePath(PathNode startNode, PathNode endNode)
    {
        List<PathNode> path = new List<PathNode>();
        PathNode currentNode = endNode;
        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.parent;
        }
        path.Reverse();
        return path;
    }

    private static List<PathNode> GetNeighbours(PathNode node, int width, int height, Dictionary<Vector2Int, PathNode> nodeGrid)
    {
        List<PathNode> neighbours = new List<PathNode>();
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;

                int checkX = node.position.x + x;
                int checkY = node.position.y + y;

                if (checkX >= 0 && checkX < width && checkY >= 0 && checkY < height)
                {
                    Vector2Int neighbourPos = new Vector2Int(checkX, checkY);
                    if (!nodeGrid.ContainsKey(neighbourPos))
                    {
                        nodeGrid.Add(neighbourPos, new PathNode(neighbourPos));
                    }
                    neighbours.Add(nodeGrid[neighbourPos]);
                }
            }
        }
        return neighbours;
    }

    private static float GetDistance(PathNode nodeA, PathNode nodeB)
    {
        int dstX = Mathf.Abs(nodeA.position.x - nodeB.position.x);
        int dstY = Mathf.Abs(nodeA.position.y - nodeB.position.y);
        return dstX > dstY ? 14 * dstY + 10 * (dstX - dstY) : 14 * dstX + 10 * (dstY - dstX);
    }
}
