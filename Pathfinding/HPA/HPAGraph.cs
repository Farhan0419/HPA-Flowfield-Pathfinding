using System.Collections.Generic;
using UnityEngine;

public class HPAGraph
{
    private readonly NavigationGrid navigationGrid;
    private readonly HPAGrid hpaGrid;
    private readonly HPALowLevelAStar lowLevelAStar;

    private readonly List<HPANode> nodes = new List<HPANode>();

    private readonly Dictionary<HPACluster, List<HPANode>> clusterNodes = new Dictionary<HPACluster, List<HPANode>>();

    public IReadOnlyList<HPANode> Nodes => nodes;

    public HPAGraph(NavigationGrid grid, HPAGrid hpaGrid)
    {
        navigationGrid = grid;
        this.hpaGrid = hpaGrid;

        lowLevelAStar = new HPALowLevelAStar(grid);
    }

    public void BuildGraph()
    {
        nodes.Clear();
        clusterNodes.Clear();

        foreach (HPACluster cluster in hpaGrid.Clusters)
        {
            clusterNodes.Add(cluster, new List<HPANode>());
        }

        // Step 1: Create nodes and inter-cluster edges.
        foreach (HPAEntrance entrance in hpaGrid.Entrances)
        {
            HPANode nodeA = CreateNode(entrance.CellA, entrance.ClusterA);

            HPANode nodeB = CreateNode(entrance.CellB, entrance.ClusterB);

            // The two entrance cells are cardinally adjacent.
            ConnectNodes(nodeA, nodeB, 10, 
                new List<NavigationCell>
                {
                    entrance.CellA,
                    entrance.CellB
                },
                true
            );
        }

        // Step 2: Create intra-cluster edges.
        foreach (HPACluster cluster in hpaGrid.Clusters)
        {
            List<HPANode> localNodes = clusterNodes[cluster];

            for (int i = 0; i < localNodes.Count; i++)
            {
                for (int j = i + 1; j < localNodes.Count; j++)
                {
                    HPANode nodeA = localNodes[i];
                    HPANode nodeB = localNodes[j];

                    List<NavigationCell> path = lowLevelAStar.FindPath(nodeA.Cell, nodeB.Cell, cluster);

                    if (path == null) continue;

                    int cost = CalculatePathCost(path);

                    ConnectNodes(nodeA, nodeB, cost, path, false);
                }
            }
        }

        Debug.Log($"HPA Graph generated: {nodes.Count} nodes, " + $"{CountEdges()} connections.");
    }

    private HPANode CreateNode(NavigationCell cell, HPACluster cluster)
    {
        HPANode node = new HPANode(nodes.Count, cell, cluster);

        nodes.Add(node);
        clusterNodes[cluster].Add(node);

        return node;
    }

    private void ConnectNodes(HPANode nodeA, HPANode nodeB, int cost, List<NavigationCell> path, bool isInterCluster)
    {
        // Forward connection.
        nodeA.Edges.Add(new HPAEdge(nodeA, nodeB, cost, path, isInterCluster));

        // Reverse the stored path for the opposite direction.
        List<NavigationCell> reversedPath = new List<NavigationCell>(path);

        reversedPath.Reverse();

        // Backward connection.
        nodeB.Edges.Add(new HPAEdge(nodeB, nodeA, cost, reversedPath, isInterCluster));
    }

    private int CalculatePathCost(List<NavigationCell> path)
    {
        int totalCost = 0;

        for (int i = 1; i < path.Count; i++)
        {
            Vector2Int previous = path[i - 1].GridPosition;
            Vector2Int current = path[i].GridPosition;

            bool diagonal = previous.x != current.x && previous.y != current.y;

            totalCost += diagonal ? 14 : 10;
        }

        return totalCost;
    }

    private int CountEdges()
    {
        int count = 0;

        foreach (HPANode node in nodes)
        {
            count += node.Edges.Count;
        }

        // Every connection is stored in both directions.
        return count / 2;
    }

    public IReadOnlyList<HPANode> GetNodesInCluster(HPACluster cluster)
    {
        if (clusterNodes.TryGetValue(cluster, out List<HPANode> localNodes))
        {
            return localNodes;
        }

        return null;
    }
}
