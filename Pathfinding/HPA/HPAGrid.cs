using System.Collections.Generic;
using UnityEngine;

public class HPAGrid : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NavigationGrid navigationGrid;

    [Header("Cluster Settings")]
    [SerializeField, Min(1)]
    private int clusterSize = 10;

    [Header("Debug")]
    [SerializeField] private bool showClusters = true;
    [SerializeField] private float debugHeight = 0.5f;
    [SerializeField] private Color clusterColor = Color.yellow;

    [Header("Entrance Debug")]
    [SerializeField] private bool showEntrances = true;
    [SerializeField] private Color entranceColor = Color.cyan;
    [SerializeField] private float entranceMarkerSize = 0.35f;

    private readonly List<HPACluster> clusters = new List<HPACluster>();

    private readonly List<HPAEntrance> entrances = new List<HPAEntrance>();

    public IReadOnlyList<HPAEntrance> Entrances => entrances;

    private HPACluster[,] clusterMap;

    public IReadOnlyList<HPACluster> Clusters => clusters;

    public int ClusterSize => clusterSize;

    private HPAGraph graph;
    public HPAGraph Graph => graph;

    public NavigationGrid NavigationGrid => navigationGrid;
    public event System.Action OnGraphGenerated;

    [Header("Graph Debug")]
    [SerializeField] private bool showGraph = true;
    [SerializeField] private Color graphColor = Color.magenta;

    private void Start()
    {
        GenerateClusters();
        GenerateEntrances();

        graph = new HPAGraph(navigationGrid, this);
        graph.BuildGraph();

        OnGraphGenerated?.Invoke();
    }

    public void GenerateClusters()
    {
        if (navigationGrid == null)
        {
            Debug.LogError("HPAGrid: NavigationGrid is missing!");
            return;
        }

        clusters.Clear();

        int clusterCountX = Mathf.CeilToInt((float)navigationGrid.Width / clusterSize);
        int clusterCountY = Mathf.CeilToInt((float)navigationGrid.Height / clusterSize);

        clusterMap = new HPACluster[clusterCountX, clusterCountY];

        int clusterID = 0;

        for (int y = 0; y < clusterCountY; y++)
        {
            for (int x = 0; x < clusterCountX; x++)
            {
                int startX = x * clusterSize;
                int startY = y * clusterSize;

                int width = Mathf.Min(clusterSize, navigationGrid.Width - startX);

                int height = Mathf.Min(clusterSize, navigationGrid.Height - startY);

                HPACluster cluster = new HPACluster(clusterID, startX, startY, width, height);

                clusters.Add(cluster);
                clusterMap[x, y] = cluster;

                clusterID++;
            }
        }

        Debug.Log($"HPA Grid generated: {clusters.Count} clusters " + $"({clusterCountX} x {clusterCountY})");
    }

    public void GenerateEntrances()
    {
        entrances.Clear();

        if (clusterMap == null)
        {
            Debug.LogError("HPA: Generate clusters before entrances!");
            return;
        }

        int countX = clusterMap.GetLength(0);
        int countY = clusterMap.GetLength(1);

        for (int y = 0; y < countY; y++)
        {
            for (int x = 0; x < countX; x++)
            {
                HPACluster current = clusterMap[x, y];

                // Check neighboring cluster to the right.
                if (x + 1 < countX)
                {
                    HPACluster right = clusterMap[x + 1, y];
                    ScanVerticalBoundary(current, right);
                }

                // Check neighboring cluster above.
                if (y + 1 < countY)
                {
                    HPACluster above = clusterMap[x, y + 1];
                    ScanHorizontalBoundary(current, above);
                }
            }
        }

        Debug.Log($"HPA: Generated {entrances.Count} entrances.");
    }

    public HPACluster GetClusterFromCell(int x, int y)
    {
        if (clusterMap == null) return null;

        if (x < 0 || y < 0 || x >= navigationGrid.Width || y >= navigationGrid.Height)
        {
            return null;
        }

        int clusterX = x / clusterSize;
        int clusterY = y / clusterSize;

        return clusterMap[clusterX, clusterY];
    }

    public HPACluster GetClusterFromWorld(Vector3 worldPosition)
    {
        NavigationCell cell = navigationGrid.GetCellFromWorld(worldPosition);

        if (cell == null) return null;

        return GetClusterFromCell(cell.GridPosition.x, cell.GridPosition.y);
    }

    private void CreateEntrance(HPACluster clusterA, HPACluster clusterB,int ax, int ay ,int bx, int by)
    {
        NavigationCell cellA = navigationGrid.GetCell(ax, ay);
        NavigationCell cellB = navigationGrid.GetCell(bx, by);

        if (cellA == null || cellB == null) return;

        HPAEntrance entrance = new HPAEntrance(entrances.Count, clusterA, clusterB, cellA, cellB);

        entrances.Add(entrance);
    }

    private void ScanVerticalBoundary(HPACluster left, HPACluster right)
    {
        int leftX = left.EndX - 1;
        int rightX = right.StartX;

        int startY = Mathf.Max(left.StartY, right.StartY);
        int endY = Mathf.Min(left.EndY, right.EndY);

        int passageStart = -1;

        for (int y = startY; y <= endY; y++)
        {
            bool walkable = false;

            if (y < endY)
            {
                NavigationCell cellA = navigationGrid.GetCell(leftX, y);
                NavigationCell cellB = navigationGrid.GetCell(rightX, y);

                walkable = cellA != null && cellB != null && cellA.IsWalkable && cellB.IsWalkable;
            }

            if (walkable && passageStart == -1)
            {
                passageStart = y;
            }

            else if (!walkable && passageStart != -1)
            {
                int passageEnd = y - 1;
                int entranceY = (passageStart + passageEnd) / 2;

                CreateEntrance(left, right, leftX, entranceY, rightX, entranceY);

                passageStart = -1;
            }
        }
    }

    private void ScanHorizontalBoundary(HPACluster bottom, HPACluster top)
    {
        int bottomY = bottom.EndY - 1;
        int topY = top.StartY;

        int startX = Mathf.Max(bottom.StartX, top.StartX);
        int endX = Mathf.Min(bottom.EndX, top.EndX);

        int passageStart = -1;

        for (int x = startX; x <= endX; x++)
        {
            bool walkable = false;

            if (x < endX)
            {
                NavigationCell cellA = navigationGrid.GetCell(x, bottomY);

                NavigationCell cellB = navigationGrid.GetCell(x, topY);

                walkable = cellA != null && cellB != null && cellA.IsWalkable && cellB.IsWalkable;
            }

            if (walkable && passageStart == -1)
            {
                passageStart = x;
            }

            else if (!walkable && passageStart != -1)
            {
                int passageEnd = x - 1;
                int entranceX = (passageStart + passageEnd) / 2;

                CreateEntrance(bottom, top, entranceX, bottomY, entranceX, topY);

                passageStart = -1;
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (navigationGrid == null || clusterMap == null) return;

        if (showEntrances)
        {
            Gizmos.color = entranceColor;

            foreach (HPAEntrance entrance in entrances)
            {
                Vector2Int posA = entrance.CellA.GridPosition;
                Vector2Int posB = entrance.CellB.GridPosition;

                Vector3 worldA = navigationGrid.GetWorldPosition(posA.x, posA.y);

                Vector3 worldB = navigationGrid.GetWorldPosition(posB.x, posB.y);

                worldA.y += debugHeight + 0.3f;
                worldB.y += debugHeight + 0.3f;

                Gizmos.DrawSphere(worldA, entranceMarkerSize);
                Gizmos.DrawSphere(worldB, entranceMarkerSize);

                Gizmos.DrawLine(worldA, worldB);
            }
        }

        if (showClusters)
        {
            Gizmos.color = clusterColor;

            foreach (HPACluster cluster in clusters)
            {
                Vector3 bottomLeft = navigationGrid.GetWorldPosition(cluster.StartX, cluster.StartY);

                Vector3 topRight = navigationGrid.GetWorldPosition(cluster.EndX - 1, cluster.EndY - 1);

                Vector3 center = (bottomLeft + topRight) * 0.5f;
                center.y += debugHeight;

                Vector3 size = new Vector3(cluster.Width * navigationGrid.CellSize, 0.1f, cluster.Height * navigationGrid.CellSize);

                Gizmos.DrawWireCube(center, size);

    #if UNITY_EDITOR
                UnityEditor.Handles.Label(center, $"Cluster {cluster.ID}");
    #endif
            }

        }

        if (showGraph && graph != null)
        {
            Gizmos.color = graphColor;

            foreach (HPANode node in graph.Nodes)
            {
                foreach (HPAEdge edge in node.Edges)
                {
                    if (edge.IsInterCluster) continue;

                    if (edge.From.ID > edge.To.ID) continue;

                    Vector2Int from = edge.From.Cell.GridPosition;
                    Vector2Int to = edge.To.Cell.GridPosition;

                    Vector3 worldFrom = navigationGrid.GetWorldPosition(from.x, from.y);

                    Vector3 worldTo = navigationGrid.GetWorldPosition(to.x, to.y);

                    worldFrom.y += debugHeight + 0.5f;
                    worldTo.y += debugHeight + 0.5f;

                    Gizmos.DrawLine(worldFrom, worldTo);
                }
            }
        }
    }
}