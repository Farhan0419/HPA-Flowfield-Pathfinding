using UnityEngine;
using UnityEngine.UI;

public class HPAVisualizer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HPAGrid hpaGrid;

    [Header("Visualization")]
    [SerializeField] private bool showClusters = true;
    [SerializeField] private bool showEntrances = true;
    [SerializeField] private bool showGraph = true;

    [Header("Appearance")]
    [SerializeField] private float visualizationHeight = 0.5f;
    [SerializeField] private float lineWidth = 0.08f;
    [SerializeField] private float entranceSize = 0.35f;

    [SerializeField] private Color clusterColor = Color.yellow;
    [SerializeField] private Color entranceColor = Color.cyan;
    [SerializeField] private Color graphColor = Color.magenta;

    [Header("Buttons")]
    [SerializeField] private Button borderToggle;
    [SerializeField] private Button entranceToggle;
    [SerializeField] private Button graphToggle;

    private GameObject clusterRoot;
    private GameObject entranceRoot;
    private GameObject graphRoot;

    private Material lineMaterial;

    private void Awake()
    {
        if (hpaGrid == null) hpaGrid = FindAnyObjectByType<HPAGrid>();
    }

    private void OnEnable()
    {
        if (hpaGrid != null) hpaGrid.OnGraphGenerated += BuildVisualization;

        borderToggle.onClick.AddListener(ToggleClusters);
        entranceToggle.onClick.AddListener(ToggleEntrances);
        graphToggle.onClick.AddListener(ToggleGraph);
    }

    private void Start()
    {
        // Handles the case where HPAGrid has already finished initialization.
        if (hpaGrid != null && hpaGrid.Graph != null) BuildVisualization();
    }

    private void OnDisable()
    {
        if (hpaGrid != null) hpaGrid.OnGraphGenerated -= BuildVisualization;

        borderToggle.onClick.RemoveAllListeners();
        entranceToggle.onClick.RemoveAllListeners();
        graphToggle.onClick.RemoveAllListeners();
    }

    private void BuildVisualization()
    {
        if (hpaGrid == null || hpaGrid.Graph == null) return;

        ClearVisualization();

        NavigationGrid grid = hpaGrid.NavigationGrid;

        if (grid == null) return;

        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            Debug.LogError("HPAVisualizer: Sprites/Default shader not found.");
            return;
        }

        lineMaterial = new Material(shader);

        clusterRoot = new GameObject("Cluster Borders");
        clusterRoot.transform.SetParent(transform, false);

        entranceRoot = new GameObject("Entrances");
        entranceRoot.transform.SetParent(transform, false);

        graphRoot = new GameObject("Abstract Graph");
        graphRoot.transform.SetParent(transform, false);

        BuildClusters(grid);
        BuildEntrances(grid);
        BuildGraph(grid);

        ApplyVisibility();

        Debug.Log("HPA runtime visualization generated.");
    }

    private void BuildClusters(NavigationGrid grid)
    {
        float halfCell = grid.CellSize * 0.5f;

        foreach (HPACluster cluster in hpaGrid.Clusters)
        {
            Vector3 bottomLeft = grid.GetWorldPosition(cluster.StartX, cluster.StartY);

            Vector3 topRight = grid.GetWorldPosition(cluster.EndX - 1, cluster.EndY - 1);

            // GetWorldPosition returns cell centers, so extend the rectangle by half a cell.
            Vector3 a = new Vector3(bottomLeft.x - halfCell, bottomLeft.y + visualizationHeight, bottomLeft.z - halfCell);

            Vector3 b = new Vector3(topRight.x + halfCell, bottomLeft.y + visualizationHeight, bottomLeft.z - halfCell);

            Vector3 c = new Vector3(topRight.x + halfCell, bottomLeft.y + visualizationHeight, topRight.z + halfCell);

            Vector3 d = new Vector3(bottomLeft.x - halfCell, bottomLeft.y + visualizationHeight, topRight.z + halfCell);

            CreateLine(clusterRoot.transform, $"Cluster {cluster.ID}", new Vector3[] { a, b, c, d, a }, clusterColor);
        }
    }

    private void BuildEntrances(NavigationGrid grid)
    {
        foreach (HPAEntrance entrance in hpaGrid.Entrances)
        {
            Vector2Int posA = entrance.CellA.GridPosition;
            Vector2Int posB = entrance.CellB.GridPosition;

            Vector3 worldA = grid.GetWorldPosition(posA.x, posA.y);

            Vector3 worldB = grid.GetWorldPosition(posB.x, posB.y);

            worldA.y += visualizationHeight + 0.3f;
            worldB.y += visualizationHeight + 0.3f;

            CreateMarker(entranceRoot.transform, $"Entrance {entrance.ID} A", worldA, entranceColor);
            CreateMarker(entranceRoot.transform, $"Entrance {entrance.ID} B", worldB, entranceColor);
            CreateLine(entranceRoot.transform, $"Entrance {entrance.ID} Connection", new Vector3[] { worldA, worldB }, entranceColor);
        }
    }

    private void BuildGraph(NavigationGrid grid)
    {
        foreach (HPANode node in hpaGrid.Graph.Nodes)
        {
            foreach (HPAEdge edge in node.Edges)
            {
                if (edge.IsInterCluster) continue;

                // Draw bidirectional connections once.
                if (edge.From.ID > edge.To.ID) continue;

                Vector2Int from = edge.From.Cell.GridPosition;
                Vector2Int to = edge.To.Cell.GridPosition;

                Vector3 worldFrom = grid.GetWorldPosition(from.x, from.y );

                Vector3 worldTo = grid.GetWorldPosition(
                    to.x, to.y
                );

                worldFrom.y += visualizationHeight + 0.5f;
                worldTo.y += visualizationHeight + 0.5f;

                CreateLine(graphRoot.transform, $"Edge {edge.From.ID}-{edge.To.ID}", new Vector3[] { worldFrom, worldTo }, graphColor);
            }
        }
    }

    private void CreateLine(Transform parent, string objectName, Vector3[] points, Color color)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(parent, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.sharedMaterial = lineMaterial;

        line.startColor = color;
        line.endColor = color;

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.positionCount = points.Length;
        line.SetPositions(points);

        line.numCornerVertices = 2;
        line.numCapVertices = 2;

        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        line.receiveShadows = false;
    }

    private void CreateMarker(Transform parent, string objectName, Vector3 position, Color color)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        marker.name = objectName;
        marker.transform.SetParent(parent, false);

        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * entranceSize * 2f;

        Collider collider = marker.GetComponent<Collider>();

        if (collider != null) Destroy(collider);

        Renderer renderer = marker.GetComponent<Renderer>();

        Material markerMaterial = new Material(lineMaterial);
        markerMaterial.color = color;

        renderer.sharedMaterial = markerMaterial;
    }

    private void ApplyVisibility()
    {
        if (clusterRoot != null) clusterRoot.SetActive(showClusters);

        if (entranceRoot != null) entranceRoot.SetActive(showEntrances);

        if (graphRoot != null) graphRoot.SetActive(showGraph);
    }

    public void SetClustersVisible(bool visible)
    {
        showClusters = visible;
        ApplyVisibility();
    }

    public void SetEntrancesVisible(bool visible)
    {
        showEntrances = visible;
        ApplyVisibility();
    }

    public void SetGraphVisible(bool visible)
    {
        showGraph = visible;
        ApplyVisibility();
    }

    public void ToggleClusters()
    {
        SetClustersVisible(!showClusters);
    }

    public void ToggleEntrances()
    {
        SetEntrancesVisible(!showEntrances);
    }

    public void ToggleGraph()
    {
        SetGraphVisible(!showGraph);
    }

    private void ClearVisualization()
    {
        if (clusterRoot != null) Destroy(clusterRoot);

        if (entranceRoot != null) Destroy(entranceRoot);

        if (graphRoot != null) Destroy(graphRoot);

        if (lineMaterial != null) Destroy(lineMaterial);
    }

    private void OnDestroy()
    {
        ClearVisualization();
    }
}
