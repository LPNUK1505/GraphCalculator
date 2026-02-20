# Graph Calculator — Influencer Network Analyser

A C# tool for computing **closeness centrality** across social network graphs, available in both unweighted and weighted variants. Given a network of nodes and edges loaded from a CSV file, it identifies which nodes are most "central" — i.e. which can reach all others most efficiently.

## What is Closeness Centrality?

Closeness centrality is a measure of how close a node is to every other node in the network. A node with a high score can reach all others in few steps, making it an effective "influencer" in the network. It is calculated as:

```
closeness(u) = (n - 1) / sum of shortest distances from u to all other nodes
```

A higher score means shorter average distance to the rest of the network.

## Two Variants

### Unweighted (`InfluencerGraph`)
All edges are treated as equal. Shortest paths are found using **Breadth-First Search (BFS)**, where distance is measured in number of hops.

Input CSV format (two columns, no header):
```
node1,node2
Alice,Bob
Bob,Carol
Alice,Carol
```

### Weighted (`InfluencerGraphWeighted`)
Edges carry numeric weights (e.g. interaction frequency or connection strength). Shortest paths are found using **Dijkstra's algorithm**, where distance is the sum of edge weights along the path. Only non-negative weights are supported.

Input CSV format (three columns, optional `node1,node2,weight` header):
```
node1,node2,weight
Alice,Bob,0.8
Bob,Carol,0.3
Alice,Carol,1.2
```

Both variants accept comma, tab, or space-delimited files.

## How to Run

Place your CSV file in the same directory as the compiled executable, named `unweighted_network.csv` or `weighted_network.csv` respectively, then run the program.

```bash
# Unweighted
dotnet run --project InfluencerGraph

# Weighted
dotnet run --project InfluencerGraphWeighted
```

### Example Output

```
Influence scores (unweighted network):
Alice: 1.0000
Bob: 0.6667
Carol: 0.6667
```

## Implementation Notes

- Graphs are stored as adjacency lists using `Dictionary<string, List<...>>`, supporting string node IDs of any format
- Both variants build undirected graphs and skip self-loops
- The weighted variant includes a progress indicator for large files (logs every 100,000 edges parsed)
- Nodes unreachable from a given source are given a centrality score of `0.0`
- The unweighted BFS runs in O(V + E) per source node; the weighted Dijkstra runs in O(V²) per source node (no priority queue — suitable for moderate-sized graphs)
