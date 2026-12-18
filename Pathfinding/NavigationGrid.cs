using UnityEngine;

public class NavigationGrid : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int gridWidth = 100;
    [SerializeField] private int gridHeight = 100;
    [SerializeField] private float cellSize = 2f;

    [Header("Obstacle Detection")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float obstacleCheckHeight = 2f;

    private NavigationCell[,] cells;

    public int Width => gridWidth;
    public int Height => gridHeight;
    public float CellSize => cellSize;

    private void Awake()
    {
        GenerateGrid();
    }

    public void GenerateGrid()
    {
        cells = new NavigationCell[gridWidth, gridHeight];

        Vector3 origin = transform.position;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector3 worldPosition = origin + new Vector3((x + 0.5f) * cellSize, 0f, (y + 0.5f) * cellSize);

                Vector3 checkCenter = worldPosition + Vector3.up * (obstacleCheckHeight * 0.5f);

                Vector3 halfExtents = new Vector3(cellSize * 0.45f, obstacleCheckHeight * 0.5f, cellSize * 0.45f);

                bool blocked = Physics.CheckBox(checkCenter, halfExtents, Quaternion.identity, obstacleLayer, QueryTriggerInteraction.Ignore);

                cells[x, y] = new NavigationCell(x, y, blocked ? (byte)0 : (byte)1);
            }
        }

        Debug.Log($"Navigation grid generated: {gridWidth}x{gridHeight}");
    }

    public NavigationCell GetCell(int x, int y)
    {
        if (cells == null) return null;

        if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight) return null;

        return cells[x, y];
    }

    public NavigationCell GetCellFromWorld(Vector3 worldPosition)
    {
        Vector3 localPosition = worldPosition - transform.position;

        int x = Mathf.FloorToInt(localPosition.x / cellSize);
        int y = Mathf.FloorToInt(localPosition.z / cellSize);

        return GetCell(x, y);
    }

    public Vector3 GetWorldPosition(int x, int y)
    {
        return transform.position + new Vector3((x + 0.5f) * cellSize, 0f, (y + 0.5f) * cellSize);
    }

    private void OnDrawGizmosSelected()
    {
        if (cells == null)
            return;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                NavigationCell cell = cells[x, y];

                Gizmos.color = cell.IsWalkable ? new Color(0f, 1f, 0f, 0.12f) : new Color(1f, 0f, 0f, 0.65f);

                Vector3 position = GetWorldPosition(x, y);

                Gizmos.DrawCube(position, new Vector3(cellSize * 0.9f, 0.05f, cellSize * 0.9f));
            }
        }
    }
}