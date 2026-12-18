using UnityEngine;

public class FlowFieldAgent : AgentBase
{
    private NavigationGrid navigationGrid;

    private Vector2Int currentCellPosition;
    private Vector3 nextWaypoint;

    private bool hasWaypoint = false;

    private FlowField flowField;
    private int lastFieldVersion = -1;

    protected override void Start()
    {
        base.Start();

        movementSpeed = movementSpeed + (Random.Range(-3.0f, 3.0f));
    }

    public override void ActivateAgent(GameObject inTarget)
    {
        base.ActivateAgent(inTarget);

        navigationGrid = FindAnyObjectByType<NavigationGrid>();
        flowField = FindAnyObjectByType<FlowField>();

        hasWaypoint = false;
    }

    protected override void Update()
    {
        if (target == null || navigationGrid == null) return;

        if (flowField != null && lastFieldVersion != flowField.FieldVersion)
        {
            hasWaypoint = false;
            lastFieldVersion = flowField.FieldVersion;
        }

        if (!hasWaypoint)
        {
            if (!FindNextWaypoint()) return;
        }

        Vector3 destination = nextWaypoint;
        destination.y = transform.position.y;

        transform.position = Vector3.MoveTowards(transform.position, destination, movementSpeed * Time.deltaTime);

        // Reached waypoint
        if ((transform.position - destination).sqrMagnitude < 0.0001f)
        {
            hasWaypoint = false;
        }
    }

    private bool FindNextWaypoint()
    {
        NavigationCell currentCell = navigationGrid.GetCellFromWorld(transform.position);

        if (currentCell == null || !currentCell.IsWalkable) return false;

        Vector2 direction = currentCell.FlowDirection;

        if (direction == Vector2.zero) return false;

        currentCellPosition = currentCell.GridPosition;

        int nextX = currentCellPosition.x + Mathf.RoundToInt(direction.x);
        int nextY = currentCellPosition.y + Mathf.RoundToInt(direction.y);

        NavigationCell nextCell = navigationGrid.GetCell(nextX, nextY);

        if (nextCell == null || !nextCell.IsWalkable) return false;

        nextWaypoint = navigationGrid.GetWorldPosition(nextX, nextY);

        hasWaypoint = true;
        return true;
    }
}