using System;

namespace cursova.logik;

public class GraphManager
{
    private Random _random = new Random();

    // Тепер метод приймає мінімальну та максимальну вагу
    public int[,] GenerateRandomGraph(int nodesCount, int minWeight, int maxWeight)
    {
        int[,] graph = new int[nodesCount, nodesCount];

        for (int i = 0; i < nodesCount; i++)
        {
            for (int j = i + 1; j < nodesCount; j++)
            {
                // Генеруємо відстань у заданому користувачем діапазоні
                int distance = _random.Next(minWeight, maxWeight + 1);
                graph[i, j] = distance;
                graph[j, i] = distance;
            }
        }

        return graph;
    }
}