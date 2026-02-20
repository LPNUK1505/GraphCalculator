using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

public static class WeightedGraphCsvLoader
{
    public static WeightedGraph LoadFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Edge-list file not found.", filePath);

        var graph = new WeightedGraph();

        int lineNumber = 0;
        int edgeCount = 0;

        const int ProgressInterval = 100_000;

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

            if (parts.Length >= 1 &&
                parts[0].Equals("node1", StringComparison.OrdinalIgnoreCase))
                continue;

            if (parts.Length != 3)
                throw new FormatException(
                    $"Invalid edge format on line {lineNumber}: '{rawLine}'. Expected 3 values: node1 node2 weight.");

            string u = parts[0].Trim();
            string v = parts[1].Trim();

            if (!double.TryParse(parts[2],
                                 NumberStyles.Float,
                                 CultureInfo.InvariantCulture,
                                 out double w))
                throw new FormatException(
                    $"Invalid weight on line {lineNumber}: '{parts[2]}'. Expected a numeric weight.");

            graph.AddUndirectedEdge(u, v, w);
            edgeCount++;

            if (edgeCount % ProgressInterval == 0)
            {
                Console.WriteLine(
                    $"Parsed {edgeCount:N0} edges, {graph.NodeCount:N0} nodes...");
            }
        }

        Console.WriteLine(
            $"Finished parsing: {edgeCount:N0} edges, {graph.NodeCount:N0} nodes.");

        return graph;
    }
}


public sealed class WeightedGraph
{
    private readonly Dictionary<string, List<(string To, double Weight)>> _adj =
        new(StringComparer.Ordinal);

    public IEnumerable<string> Nodes => _adj.Keys;

    public int NodeCount => _adj.Count;

    public void AddNode(string node)
    {
        if (string.IsNullOrWhiteSpace(node))
            throw new ArgumentException("Node id cannot be null/empty.", nameof(node));

        if (!_adj.ContainsKey(node))
            _adj[node] = new List<(string To, double Weight)>();
    }

    public void AddUndirectedEdge(string u, string v, double weight)
    {
        if (string.IsNullOrWhiteSpace(u))
            throw new ArgumentException("u cannot be null/empty.", nameof(u));
        if (string.IsNullOrWhiteSpace(v))
            throw new ArgumentException("v cannot be null/empty.", nameof(v));
        if (u == v)
            return;

        if (weight < 0)
            throw new ArgumentException("Edge weight must be non-negative for Dijkstra.", nameof(weight));

        AddNode(u);
        AddNode(v);

        if (!ContainsNeighbour(u, v)) _adj[u].Add((v, weight));
        if (!ContainsNeighbour(v, u)) _adj[v].Add((u, weight));
    }

    public IReadOnlyList<(string To, double Weight)> GetNeighbours(string node)
    {
        if (string.IsNullOrWhiteSpace(node))
            throw new ArgumentException("Node id cannot be null/empty.", nameof(node));

        if (!_adj.TryGetValue(node, out var neighbours))
            throw new KeyNotFoundException($"Node '{node}' not found in graph.");

        return neighbours;
    }

    public bool ContainsNode(string node) => _adj.ContainsKey(node);

    private bool ContainsNeighbour(string from, string to)
    {
        foreach (var e in _adj[from])
            if (e.To == to) return true;

        return false;
    }
}

public static class WeightedShortestPaths
{
    public static (Dictionary<string, double> dist, HashSet<string> visited)
        DijkstraDistances(WeightedGraph graph, string source)
    {
        if (graph is null) throw new ArgumentNullException(nameof(graph));
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Source cannot be null/empty.", nameof(source));
        if (!graph.ContainsNode(source))
            throw new ArgumentException($"Source node '{source}' is not in the graph.", nameof(source));

        var visited = new HashSet<string>(StringComparer.Ordinal);
        var dist = new Dictionary<string, double>(StringComparer.Ordinal);

        dist[source] = 0.0;

        while (true)
        {
            string? x = null;
            double best = 0.0;
            bool found = false;

            foreach (var node in graph.Nodes)
            {
                if (visited.Contains(node)) continue;
                if (!dist.TryGetValue(node, out var d)) continue;

                if (!found || d < best)
                {
                    best = d;
                    x = node;
                    found = true;
                }
            }

            if (!found || x is null)
                break;

            visited.Add(x);

            foreach (var edge in graph.GetNeighbours(x))
            {
                var y = edge.To;
                var w = edge.Weight;

                if (visited.Contains(y))
                    continue;

                double candidate = dist[x] + w;

                if (!dist.TryGetValue(y, out var current) || candidate < current)
                    dist[y] = candidate;
            }
        }

        return (dist, visited);
    }
}

public static class WeightedInfluence
{
    public static Dictionary<string, double> ComputeInfluenceScores(WeightedGraph graph)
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
            var (dist, visited) = WeightedShortestPaths.DijkstraDistances(graph, u);

            double sumDistances = 0.0;
            int reachableCount = 0;

            foreach (var v in nodes)
            {
                if (v == u) continue;

                if (dist.TryGetValue(v, out var dv))
                {
                    sumDistances += dv;
                    reachableCount++;
                }
            }

            if (reachableCount < n - 1 || sumDistances == 0.0)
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

class ProgramWeighted
{
    static void Main()
    {
        try
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "weighted_network.csv");
            WeightedGraph graph = WeightedGraphCsvLoader.LoadFromFile(filePath);

            Dictionary<string, double> scores = WeightedInfluence.ComputeInfluenceScores(graph);

            Console.WriteLine("Influence scores (weighted network):");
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
