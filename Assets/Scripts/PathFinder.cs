using UnityEngine;
using System.Collections.Generic;

// Implementação do A* para encontrar caminhos em uma grade de altura.
public static class Pathfinder
{
    // Nó usado pelo algoritmo A* para armazenar informações sobre cada ponto da grade.
    private class Node
    {
        public Vector2Int position;
        public float gCost; // Custo do início até este nó.
        public float hCost; // Custo estimado deste nó até o fim (heurística).
        public Node parent; // Nó anterior no caminho.

        public float fCost => gCost + hCost; // Custo total.

        public Node(Vector2Int pos)
        {
            position = pos;
        }
    }

    public static List<Vector2Int> FindPath(float[,] grid, Vector2Int startPos, Vector2Int endPos, float uphillPenalty)
    {
        // Dicionário para armazenar todos os nós já criados, evitando duplicatas.
        Dictionary<Vector2Int, Node> allNodes = new Dictionary<Vector2Int, Node>();

        Node startNode = new Node(startPos);
        allNodes[startPos] = startNode;
        Node endNode = new Node(endPos);
        allNodes[endPos] = endNode;

        // A lista 'openSet' armazena os nós a serem avaliados.
        List<Node> openSet = new List<Node>();
        // O 'closedSet' armazena as posições já avaliadas para não repetirmos o trabalho.
        HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            // Encontra o nó com o menor fCost na openSet.
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < currentNode.fCost || (openSet[i].fCost == currentNode.fCost && openSet[i].hCost < currentNode.hCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode.position);

            // Se chegamos ao destino, reconstruímos o caminho.
            if (currentNode.position == endNode.position)
            {
                return RetracePath(startNode, currentNode);
            }

            // Avalia os vizinhos do nó atual.
            foreach (Vector2Int neighbourPos in GetNeighbourPositions(currentNode.position, grid.GetLength(0), grid.GetLength(1)))
            {
                if (closedSet.Contains(neighbourPos))
                {
                    continue;
                }

                // Obtém ou cria o nó do vizinho.
                if (!allNodes.TryGetValue(neighbourPos, out Node neighbourNode))
                {
                    neighbourNode = new Node(neighbourPos);
                    allNodes[neighbourPos] = neighbourNode;
                }

                // Calcula o custo para mover para o vizinho.
                float heightDifference = grid[neighbourPos.x, neighbourPos.y] - grid[currentNode.position.x, currentNode.position.y];
                float movementCost = GetDistance(currentNode.position, neighbourPos);

                // Penaliza fortemente o movimento para cima.
                if (heightDifference > 0)
                {
                    movementCost += heightDifference * uphillPenalty;
                }

                float newMovementCostToNeighbour = currentNode.gCost + movementCost;
                if (newMovementCostToNeighbour < neighbourNode.gCost || !openSet.Contains(neighbourNode))
                {
                    neighbourNode.gCost = newMovementCostToNeighbour;
                    neighbourNode.hCost = GetDistance(neighbourNode.position, endPos);
                    neighbourNode.parent = currentNode;

                    if (!openSet.Contains(neighbourNode))
                        openSet.Add(neighbourNode);
                }
            }
        }
        return null; // Caminho não encontrado.
    }

    private static List<Vector2Int> RetracePath(Node startNode, Node endNode)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Node currentNode = endNode;
        while (currentNode != startNode)
        {
            path.Add(currentNode.position);
            currentNode = currentNode.parent;
        }
        path.Reverse();
        return path;
    }

    private static IEnumerable<Vector2Int> GetNeighbourPositions(Vector2Int pos, int gridWidth, int gridHeight)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;

                int checkX = pos.x + x;
                int checkY = pos.y + y;

                if (checkX >= 0 && checkX < gridWidth && checkY >= 0 && checkY < gridHeight)
                {
                    yield return new Vector2Int(checkX, checkY);
                }
            }
        }
    }

    private static float GetDistance(Vector2Int posA, Vector2Int posB)
    {
        int dstX = Mathf.Abs(posA.x - posB.x);
        int dstY = Mathf.Abs(posA.y - posB.y);
        // Custo do movimento: 14 para diagonal, 10 para reto.
        if (dstX > dstY)
            return 8 * dstY + 10 * (dstX - dstY);
        return 14 * dstX + 10 * (dstY - dstX);
    }
}

