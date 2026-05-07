using System;
using System.Collections.Generic;
using System.Linq;

namespace cursova.logik;

public class TSPSolver
{
    private readonly int[,] _graph;
    private readonly int _n;
    private readonly Random _random = new Random();

    public TSPSolver(int[,] graphData)
    {
        _graph = graphData;
        _n = graphData.GetLength(0);
    }

    public int CalculateDistance(List<int> route)
    {
        int distance = 0;
        for (int i = 0; i < route.Count - 1; i++)
        {
            distance += _graph[route[i], route[i + 1]];
        }
        distance += _graph[route[route.Count - 1], route[0]];
        return distance;
    }

    public List<int> SolveNearestNeighbor(int startNode)
    {
        var route = new List<int>();
        var visited = new bool[_n];
        
        int currNode = startNode;
        route.Add(currNode);
        visited[currNode] = true;

        for (int i = 1; i < _n; i++)
        {
            int nextNode = -1;
            int minEdge = int.MaxValue;

            for (int j = 0; j < _n; j++)
            {
                if (!visited[j] && _graph[currNode, j] > 0 && _graph[currNode, j] < minEdge)
                {
                    minEdge = _graph[currNode, j];
                    nextNode = j;
                }
            }

            if (nextNode != -1)
            {
                currNode = nextNode;
                route.Add(currNode);
                visited[currNode] = true;
            }
        }

        return route;
    }

    public List<int> SolveGreedy()
    {
        var edges = new List<Edge>();
        for (int i = 0; i < _n; i++)
        {
            for (int j = i + 1; j < _n; j++)
            {
                if (_graph[i, j] > 0)
                {
                    edges.Add(new Edge { U = i, V = j, Weight = _graph[i, j] });
                }
            }
        }
        edges = edges.OrderBy(e => e.Weight).ToList();

        var degrees = new int[_n];
        var parent = new int[_n];
        for (int i = 0; i < _n; i++) parent[i] = i;

        int Find(int i)
        {
            if (parent[i] == i) return i;
            return parent[i] = Find(parent[i]);
        }

        void Union(int i, int j)
        {
            int rootI = Find(i);
            int rootJ = Find(j);
            if (rootI != rootJ) parent[rootI] = rootJ;
        }

        var selectedEdges = new List<Edge>();
        foreach (var edge in edges)
        {
            if (degrees[edge.U] < 2 && degrees[edge.V] < 2)
            {
                if (Find(edge.U) != Find(edge.V) || selectedEdges.Count == _n - 1)
                {
                    selectedEdges.Add(edge);
                    degrees[edge.U]++;
                    degrees[edge.V]++;
                    Union(edge.U, edge.V);
                }
            }
            if (selectedEdges.Count == _n) break;
        }

        var route = new List<int>();
        var adj = new List<int>[_n];
        for (int i = 0; i < _n; i++) adj[i] = new List<int>();
        
        foreach (var e in selectedEdges)
        {
            adj[e.U].Add(e.V);
            adj[e.V].Add(e.U);
        }

        int current = 0;
        int prev = -1;
        route.Add(current);
        
        for (int i = 1; i < _n; i++)
        {
            int next = adj[current][0] == prev && adj[current].Count > 1 ? adj[current][1] : adj[current][0];
            route.Add(next);
            prev = current;
            current = next;
        }

        return route;
    }

    public List<int> SolveSimulatedAnnealing(double temp, double alpha)
    {
        var currentRoute = Enumerable.Range(0, _n).ToList();
        for (int i = 0; i < _n; i++)
        {
            int r = _random.Next(i, _n);
            (currentRoute[i], currentRoute[r]) = (currentRoute[r], currentRoute[i]);
        }

        int currentDist = CalculateDistance(currentRoute);
        
        var bestRoute = new List<int>(currentRoute);
        int bestDist = currentDist;

        double tMin = 0.001;

        while (temp > tMin)
        {
            var newRoute = new List<int>(currentRoute);
            int i = _random.Next(_n);
            int j = _random.Next(_n);
            (newRoute[i], newRoute[j]) = (newRoute[j], newRoute[i]);

            int newDist = CalculateDistance(newRoute);
            int delta = newDist - currentDist;

            if (delta < 0 || _random.NextDouble() < Math.Exp(-delta / temp))
            {
                currentRoute = new List<int>(newRoute);
                currentDist = newDist;

                if (currentDist < bestDist)
                {
                    bestRoute = new List<int>(currentRoute);
                    bestDist = currentDist;
                }
            }
            temp *= alpha;
        }

        return bestRoute;
    }
}

public class Edge
{
    public int U { get; set; }
    public int V { get; set; }
    public int Weight { get; set; }
}