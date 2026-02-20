using System;
using System.Collections.Generic;

public static class UnweightedGraphCsvLoader
{
    public static UnweightedGraph LoadFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Edge-list file not found.", filePath);

        var graph = new UnweightedGraph();

        int lineNumber = 0;
        foreach (var rawLine in File.ReadLines(filePath))
        {
            lineNumber++;
            var line = rawLine.Trim();

            if (line.Length == 0)
                continue;

            var parts = line.Split(
                new[] { ',', '\t', ' ' },
                StringSplitOptions.RemoveEmptyEntries
            );

            if (parts.Length != 2)
                throw new FormatException(
                    $"Invalid edge format on line {lineNumber}: '{rawLine}'. Expected exactly 2 node ids.");

            string u = parts[0].Trim();
            string v = parts[1].Trim();

            graph.AddUndirectedEdge(u, v);
        }

        return graph;
    }
}

public sealed class UnweightedGraph
{
    private readonly Dictionary<string, List<string>> _adj =
        new(StringComparer.Ordinal);

    public IEnumerable<string> Nodes => _adj.Keys;

    public int NodeCount => _adj.Count;

    public void AddNode(string node)
    {
        if (string.IsNullOrWhiteSpace(node))
            throw new ArgumentException("Node id cannot be null/empty.", nameof(node));

        if (!_adj.ContainsKey(node))
            _adj[node] = new List<string>();
    }

    public void AddUndirectedEdge(string u, string v)
    {
        if (string.IsNullOrWhiteSpace(u))
            throw new ArgumentException("u cannot be null/empty.", nameof(u));
        if (string.IsNullOrWhiteSpace(v))
            throw new ArgumentException("v cannot be null/empty.", nameof(v));
        if (u == v)
            return;

        AddNode(u);
        AddNode(v);

        if (!_adj[u].Contains(v)) _adj[u].Add(v);
        if (!_adj[v].Contains(u)) _adj[v].Add(u);
    }

    public IReadOnlyList<string> GetNeighbours(string node)
    {
        if (string.IsNullOrWhiteSpace(node))
            throw new ArgumentException("Node id cannot be null/empty.", nameof(node));

        if (!_adj.TryGetValue(node, out var neighbours))
            throw new KeyNotFoundException($"Node '{node}' not found in graph.");

        return neighbours;
    }

    public bool ContainsNode(string node) => _adj.ContainsKey(node);
}

public static class UnweightedShortestPaths
{
    public static (Dictionary<string, int> dist, HashSet<string> visited)
        BreadthFirstSearchDistances(UnweightedGraph graph, string source)
    {
        if (graph is null) throw new ArgumentNullException(nameof(graph));
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Source cannot be null/empty.", nameof(source));
        if (!graph.ContainsNode(source))
            throw new ArgumentException($"Source node '{source}' is not in the graph.", nameof(source));

        var visited = new HashSet<string>(StringComparer.Ordinal);
        var dist = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var x in graph.Nodes)
        {
            dist[x] = 0;
        }

        var q = new Queue<string>();

        visited.Add(source);
        dist[source] = 0;
        q.Enqueue(source);

        while (q.Count > 0)
        {
            var x = q.Dequeue();

            foreach (var y in graph.GetNeighbours(x))
            {
                if (!visited.Contains(y))
                {
                    visited.Add(y);
                    dist[y] = dist[x] + 1;
                    q.Enqueue(y);
                }
            }
        }

        return (dist, visited);
    }
}

public static class UnweightedInfluence
{
    public static Dictionary<string, double> ComputeInfluenceScores(UnweightedGraph graph)
    {
        if (graph is null) throw new ArgumentNullException(nameof(graph));

        var nodes = new List<string>(graph.Nodes);
        int n = nodes.Count;

        var scores = new Dictionary<string, double>(StringComparer.Ordinal);

        if (n == 0) return scores;
        if (n == 1)
        {
            scores[nodes[0]] = 0.0;
            return scores;
        }

        foreach (var u in nodes)
        {
            var (dist, visited) = UnweightedShortestPaths.BreadthFirstSearchDistances(graph, u);

            int sumDistances = 0;
            int reachableCount = 0;

            foreach (var v in nodes)
            {
                if (v == u) continue;

                if (visited.Contains(v))
                {
                    sumDistances += dist[v];
                    reachableCount++;
                }
            }

            if (reachableCount < n - 1 || sumDistances == 0)
            {
                scores[u] = 0.0;
            }
            else
            {
                scores[u] = (double)(n - 1) / sumDistances;
            }
        }

        return scores;
    }
}

class Program
{
    static void Main()
    {
        try
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "unweighted_network.csv");
            UnweightedGraph graph = UnweightedGraphCsvLoader.LoadFromFile(filePath);

            Dictionary<string, double> scores = UnweightedInfluence.ComputeInfluenceScores(graph);

            Console.WriteLine("Influence scores (unweighted network):");
            foreach (var entry in scores)
            {
                Console.WriteLine($"{entry.Key}: {entry.Value:F4}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("An error occurred while running the program:");
            Console.WriteLine(ex.Message);
        }
    }
}