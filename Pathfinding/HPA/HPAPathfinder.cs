using System.Collections.Generic;
using UnityEngine;

public class HPAPathfinder
{
    private readonly NavigationGrid navigationGrid;
    private readonly HPAGrid hpaGrid;
    private readonly HPALowLevelAStar lowLevelAStar;

    private const int MaxCachedGoalCells = 16;

    private sealed class GoalRoute
    {
        public NavigationCell GoalCell;

        // Best remaining cost from each permanent graph node.
        public readonly Dictionary<HPANode, int> CostToGoal = new Dictionary<HPANode, int>();

        // The edge to follow next toward the goal.
        public readonly Dictionary<HPANode, HPAEdge> NextEdge = new Dictionary<HPANode, HPAEdge>();

        // Final local path from an entrance to the goal.
        public readonly Dictionary<HPANode, List<NavigationCell>> FinalPaths = new Dictionary<HPANode, List<NavigationCell>>();
    }

    private readonly Dictionary<NavigationCell, GoalRoute> goalRouteCache = new Dictionary<NavigationCell, GoalRoute>();

    private readonly Queue<NavigationCell> cacheOrder = new Queue<NavigationCell>();

    private int cacheHits;
    private int cacheMisses;

    public int CacheHits => cacheHits;
    public int CacheMisses => cacheMisses;
    public int CachedGoalCount => goalRouteCache.Count;

    public HPAPathfinder(NavigationGrid grid, HPAGrid hpaGrid)
    {
        navigationGrid = grid;
        this.hpaGrid = hpaGrid;

        lowLevelAStar = new HPALowLevelAStar(grid);
    }

    public List<NavigationCell> FindPath(NavigationCell startCell, NavigationCell goalCell)
    {
        if (startCell == null || goalCell == null) return null;

        if (!startCell.IsWalkable || !goalCell.IsWalkable) return null;

        if (startCell == goalCell) return new List<NavigationCell> { startCell };

        HPAGraph graph = hpaGrid.Graph;

        if (graph == null) return null;

        HPACluster startCluster = hpaGrid.GetClusterFromCell(startCell.GridPosition.x, startCell.GridPosition.y);
        HPACluster goalCluster = hpaGrid.GetClusterFromCell(goalCell.GridPosition.x, goalCell.GridPosition.y);

        if (startCluster == null || goalCluster == null) return null;

        GoalRoute route = GetOrBuildGoalRoute(goalCell, goalCluster, graph);

        List<NavigationCell> bestStartPath = null;
        HPANode bestEntrance = null;

        int bestCost = int.MaxValue;

        // Same-cluster direct route is still a candidate.
        if (startCluster == goalCluster)
        {
            List<NavigationCell> directPath = lowLevelAStar.FindPath(startCell, goalCell, startCluster);

            if (directPath != null)
            {
                bestCost = CalculatePathCost(directPath);
                bestStartPath = directPath;
            }
        }

        IReadOnlyList<HPANode> startEntrances = graph.GetNodesInCluster(startCluster);

        if (startEntrances != null)
        {
            foreach (HPANode entrance in startEntrances)
            {
                if (!route.CostToGoal.TryGetValue(entrance, out int remainingCost))
                {
                    continue;
                }

                List<NavigationCell> localPath = lowLevelAStar.FindPath(startCell, entrance.Cell, startCluster);

                if (localPath == null) continue;

                int totalCost = CalculatePathCost(localPath) + remainingCost;

                if (totalCost >= bestCost) continue;

                bestCost = totalCost;
                bestEntrance = entrance;
                bestStartPath = localPath;
            }
        }

        if (bestStartPath == null) return null;

        // The direct same-cluster route won.
        if (bestEntrance == null) return bestStartPath;

        List<NavigationCell> fullPath = new List<NavigationCell>(bestStartPath);

        HPANode current = bestEntrance;

        // Protect against accidentally cyclic routing data.
        int safetyLimit = graph.Nodes.Count + 1;

        for (int i = 0; i < safetyLimit; i++)
        {
            // Reached an entrance that connects directly to the destination cell.
            if (route.FinalPaths.TryGetValue(current, out List<NavigationCell> finalPath))
            {
                AppendPath(fullPath, finalPath);
                return fullPath;
            }

            if (!route.NextEdge.TryGetValue(current, out HPAEdge edge))
            {
                return null;
            }

            AppendPath(fullPath, edge.Path);
            current = edge.To;
        }

        Debug.LogWarning("HPAPathfinder: Routing tree cycle detected.");

        return null;
    }

    private GoalRoute GetOrBuildGoalRoute(NavigationCell goalCell, HPACluster goalCluster, HPAGraph graph)
    {
        if (goalRouteCache.TryGetValue(goalCell, out GoalRoute cached))
        {
            cacheHits++;
            return cached;
        }

        cacheMisses++;

        GoalRoute route = BuildGoalRoute(goalCell, goalCluster, graph);

        if (goalRouteCache.Count >= MaxCachedGoalCells)
        {
            NavigationCell oldest = cacheOrder.Dequeue();
            goalRouteCache.Remove(oldest);
        }

        goalRouteCache.Add(goalCell, route);
        cacheOrder.Enqueue(goalCell);

        return route;
    }

    private GoalRoute BuildGoalRoute(NavigationCell goalCell, HPACluster goalCluster, HPAGraph graph)
    {
        GoalRoute route = new GoalRoute();
        route.GoalCell = goalCell;

        MinPriorityQueue<HPANode> openSet = new MinPriorityQueue<HPANode>();

        // Build a reverse adjacency lookup. Each entry contains edges entering that node.
        Dictionary<HPANode, List<HPAEdge>> incoming = new Dictionary<HPANode, List<HPAEdge>>();

        foreach (HPANode node in graph.Nodes)
        {
            incoming[node] = new List<HPAEdge>();
        }

        foreach (HPANode node in graph.Nodes)
        {
            foreach (HPAEdge edge in node.Edges)
            {
                incoming[edge.To].Add(edge);
            }
        }

        // Initialize reverse Dijkstra from all entrances that can reach the destination locally.
        IReadOnlyList<HPANode> goalEntrances = graph.GetNodesInCluster(goalCluster);

        if (goalEntrances != null)
        {
            foreach (HPANode entrance in goalEntrances)
            {
                List<NavigationCell> localPath = lowLevelAStar.FindPath(entrance.Cell, goalCell, goalCluster);

                if (localPath == null) continue;

                int cost = CalculatePathCost(localPath);

                route.FinalPaths[entrance] = localPath;
                route.CostToGoal[entrance] = cost;

                openSet.Enqueue(entrance, cost);
            }
        }

        // Reverse Dijkstra through the permanent graph.
        HashSet<HPANode> closed = new HashSet<HPANode>();

        while (openSet.Count > 0)
        {
            if (!openSet.TryDequeue(out HPANode current, out int priority))
            {
                break;
            }

            if (closed.Contains(current)) continue;

            closed.Add(current);

            int currentCost = route.CostToGoal[current];

            foreach (HPAEdge incomingEdge in incoming[current])
            {
                HPANode previous = incomingEdge.From;

                if (closed.Contains(previous)) continue;

                int candidateCost = currentCost + incomingEdge.Cost;

                if (route.CostToGoal.TryGetValue(previous, out int existingCost) && candidateCost >= existingCost)
                {
                    continue;
                }

                route.CostToGoal[previous] = candidateCost;

                // Following this edge takes us one step closer to the destination.
                route.NextEdge[previous] = incomingEdge;
                // This node's best route now continues through another graph node, not directly to the goal.
                route.FinalPaths.Remove(previous);

                openSet.Enqueue(previous, candidateCost);
            }
        }

        return route;
    }

    private void AppendPath(List<NavigationCell> destination, List<NavigationCell> segment)
    {
        for (int i = 0; i < segment.Count; i++)
        {
            NavigationCell cell = segment[i];

            if (destination.Count > 0 && destination[destination.Count - 1] == cell)
            {
                continue;
            }

            destination.Add(cell);
        }
    }

    private int CalculatePathCost(List<NavigationCell> path)
    {
        int cost = 0;

        for (int i = 1; i < path.Count; i++)
        {
            Vector2Int previous = path[i - 1].GridPosition;

            Vector2Int current = path[i].GridPosition;

            bool diagonal = previous.x != current.x && previous.y != current.y;

            cost += diagonal ? 14 : 10;
        }

        return cost;
    }
}
