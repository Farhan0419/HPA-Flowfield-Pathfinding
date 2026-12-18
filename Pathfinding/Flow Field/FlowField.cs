using UnityEngine;

public class FlowField : MonoBehaviour
{
    [SerializeField] private NavigationGrid navigationGrid;
    [SerializeField] private Transform target;
    [SerializeField] private bool showIntegrationField = true;
    [SerializeField] private bool showDirectionField = true;
    [SerializeField] private float debugHeight = 0.2f;

    [Header("Dynamic Flow Field")]
    [SerializeField] private float updateInterval = 0.5f;

    private float updateTimer = 0f;
    private Vector2Int lastDestinationCell;
    private bool hasDestinationCell = false;

    public int FieldVersion { get; private set; } = 0;

    private void Start()
    {
        if (target == null) return;

        UpdateFlowField();
    }

    private static readonly Vector2Int[] directions =
    {
        // Cardinal directions
        new Vector2Int(0, 1),
        new Vector2Int(1, 0),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),

        // Diagonal directions
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, -1),
        new Vector2Int(-1, 1)
    };
    private bool CanMoveDiagonally(int x, int y, Vector2Int direction)
    {
        if (direction.x == 0 || direction.y == 0) return true;

        NavigationCell horizontal = navigationGrid.GetCell(x + direction.x, y);

        NavigationCell vertical = navigationGrid.GetCell(x, y + direction.y);

        return horizontal != null && vertical != null && horizontal.IsWalkable && vertical.IsWalkable;
    }

    public void GenerateIntegrationField(Vector3 destination)
    {
        NavigationCell destinationCell = navigationGrid.GetCellFromWorld(destination);

        if (destinationCell == null || !destinationCell.IsWalkable)
        {
            Debug.LogWarning("Invalid Flow Field destination!");
            return;
        }

        ResetIntegrationField();

        MinPriorityQueue<NavigationCell> openCells = new MinPriorityQueue<NavigationCell>();

        destinationCell.IntegrationCost = 0;
        openCells.Enqueue(destinationCell, 0);

        while (openCells.Count > 0)
        {
            openCells.TryDequeue(out NavigationCell currentCell, out int currentCost);

            // Skip outdated queue entries.
            if (currentCost != currentCell.IntegrationCost) continue;

            foreach (Vector2Int direction in directions)
            {
                int neighborX = currentCell.GridPosition.x + direction.x;
                int neighborY = currentCell.GridPosition.y + direction.y;

                NavigationCell neighbor = navigationGrid.GetCell(neighborX, neighborY);

                if (neighbor == null || !neighbor.IsWalkable) continue;

                if (!CanMoveDiagonally(currentCell.GridPosition.x, currentCell.GridPosition.y, direction))
                {
                    continue;
                }

                bool diagonal = direction.x != 0 && direction.y != 0;

                int movementCost = diagonal ? 14 : 10;

                int newCost = currentCost + movementCost;

                if (newCost < neighbor.IntegrationCost)
                {
                    neighbor.IntegrationCost = newCost;
                    openCells.Enqueue(neighbor, newCost);
                }
            }
        }

        Debug.Log("Integration Field generated!");
    }

    private void ResetIntegrationField()
    {
        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell cell = navigationGrid.GetCell(x, y);

                cell.IntegrationCost = int.MaxValue;
                cell.FlowDirection = Vector2.zero;
            }
        }
    }

    public void GenerateDirectionField()
    {
        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell currentCell = navigationGrid.GetCell(x, y);

                if (!currentCell.IsWalkable || currentCell.IntegrationCost == int.MaxValue)
                {
                    currentCell.FlowDirection = Vector2.zero;
                    continue;
                }

                int lowestCost = int.MaxValue;
                Vector2 bestDirection = Vector2.zero;

                foreach (Vector2Int direction in directions)
                {
                    NavigationCell neighbor = navigationGrid.GetCell(x + direction.x, y + direction.y);

                    if (neighbor == null || !neighbor.IsWalkable) continue;

                    if (!CanMoveDiagonally(x, y, direction)) continue;

                    if (neighbor.IntegrationCost == int.MaxValue) continue;

                    bool diagonal = direction.x != 0 && direction.y != 0;
                    int stepCost = diagonal ? 14 : 10;

                    int candidateCost = neighbor.IntegrationCost + stepCost;

                    if (neighbor.IntegrationCost < currentCell.IntegrationCost && candidateCost < lowestCost)
                    {
                        lowestCost = candidateCost;

                        bestDirection = new Vector2(direction.x, direction.y);
                    }
                }

                currentCell.FlowDirection = bestDirection;
            }
        }

        Debug.Log("Direction Field generated!");
    }

    private void UpdateFlowField()
    {
        NavigationCell destinationCell = navigationGrid.GetCellFromWorld(target.position);

        if (destinationCell == null || !destinationCell.IsWalkable) return;

        Vector2Int newDestinationCell = destinationCell.GridPosition;

        // Don't regenerate if the destination is still in the same cell
        if (hasDestinationCell && newDestinationCell == lastDestinationCell) return;

        GenerateIntegrationField(target.position);
        GenerateDirectionField();

        FieldVersion++;

        lastDestinationCell = newDestinationCell;
        hasDestinationCell = true;
    }

    private void Update()
    {
        if (target == null) return;

        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;
            UpdateFlowField();
        }
    }

    private void DrawDirectionFieldGizmos()
    {
        if (!showDirectionField || navigationGrid == null) return;

        Gizmos.color = Color.cyan;

        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell cell = navigationGrid.GetCell(x, y);

                if (cell == null || !cell.IsWalkable) continue;

                Vector2 direction = cell.FlowDirection;

                if (direction == Vector2.zero) continue;

                Vector3 center = navigationGrid.GetWorldPosition(x, y);
                center.y += 0.3f;

                Vector3 worldDirection = new Vector3(direction.x, 0f, direction.y);

                float arrowLength = navigationGrid.CellSize * 0.35f;

                Vector3 tip = center + worldDirection * arrowLength;

                // Arrow shaft
                Gizmos.DrawLine(center, tip);

                // Arrowhead
                Vector3 left = Quaternion.Euler(0f, 150f, 0f) * worldDirection;

                Vector3 right = Quaternion.Euler(0f, -150f, 0f) * worldDirection;

                float headLength = arrowLength * 0.35f;

                Gizmos.DrawLine(tip, tip + left * headLength);
                Gizmos.DrawLine(tip, tip + right * headLength);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        DrawDirectionFieldGizmos();

        if (!showIntegrationField || navigationGrid == null) return;

        GUIStyle style = new GUIStyle();

        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;
        style.fontSize = 12;

        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell cell = navigationGrid.GetCell(x, y);

                if (cell == null || !cell.IsWalkable) continue;

                if (cell.IntegrationCost == int.MaxValue) continue;

                Vector3 position = navigationGrid.GetWorldPosition(x, y);

                position.y += debugHeight;

#if UNITY_EDITOR
                UnityEditor.Handles.Label(
                    position,
                    cell.IntegrationCost.ToString(),
                    style
                );
#endif
            }
        }
    }
}