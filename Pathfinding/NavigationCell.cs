using UnityEngine;

public class NavigationCell
{
    public Vector2Int GridPosition { get; private set; }

    public byte MovementCost;
    public int IntegrationCost;
    public Vector2 FlowDirection;

    public bool IsWalkable => MovementCost > 0;

    public NavigationCell(int x, int y, byte movementCost)
    {
        GridPosition = new Vector2Int(x, y);

        MovementCost = movementCost;
        IntegrationCost = int.MaxValue;
        FlowDirection = Vector2.zero;
    }
}