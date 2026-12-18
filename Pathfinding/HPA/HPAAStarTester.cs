
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HPAAStarTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NavigationGrid navigationGrid;
    [SerializeField] private HPAGrid hpaGrid;
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Header("Pathfinding")]
    [SerializeField] private bool useHPA = true;
    [SerializeField] private bool restrictToCluster = false;

    [Header("Debug")]
    [SerializeField] private float pathHeight = 0.7f;
    [SerializeField] private Color pathColor = Color.magenta;

    private HPALowLevelAStar lowLevelAStar;
    private HPAPathfinder hpaPathfinder;

    private List<NavigationCell> currentPath;

    private IEnumerator Start()
    {
        // Allow HPAGrid.Start() to finish building the graph.
        yield return null;

        lowLevelAStar = new HPALowLevelAStar(navigationGrid);
        hpaPathfinder = new HPAPathfinder(navigationGrid, hpaGrid);

        CalculatePath();
    }

    [ContextMenu("Calculate Path")]
    public void CalculatePath()
    {
        if (navigationGrid == null || hpaGrid == null || startPoint == null || endPoint == null) return;

        if (lowLevelAStar == null) lowLevelAStar = new HPALowLevelAStar(navigationGrid);

        if (hpaPathfinder == null) hpaPathfinder = new HPAPathfinder(navigationGrid, hpaGrid);

        NavigationCell startCell = navigationGrid.GetCellFromWorld(startPoint.position);

        NavigationCell goalCell = navigationGrid.GetCellFromWorld(endPoint.position);

        if (useHPA)
        {
            currentPath = hpaPathfinder.FindPath(startCell, goalCell);
        }
        else
        {
            HPACluster cluster = null;

            if (restrictToCluster)
            {
                cluster = hpaGrid.GetClusterFromWorld( startPoint.position);
            }

            currentPath = lowLevelAStar.FindPath(startCell, goalCell, cluster);
        }

        if (currentPath != null)
        {
            Debug.Log($"{(useHPA ? "HPA*" : "Low-Level A*")} " + $"path found: {currentPath.Count} cells.");
        }
        else
        {
            Debug.LogWarning("No path found.");
        }
    }

    private void OnDrawGizmos()
    {
        if (currentPath == null || navigationGrid == null) return;

        Gizmos.color = pathColor;

        for (int i = 0; i < currentPath.Count; i++)
        {
            Vector2Int position = currentPath[i].GridPosition;

            Vector3 worldPosition = navigationGrid.GetWorldPosition(position.x, position.y);

            worldPosition.y += pathHeight;

            Gizmos.DrawSphere(worldPosition, 0.15f);

            if (i == 0) continue;

            Vector2Int previous = currentPath[i - 1].GridPosition;

            Vector3 previousWorld = navigationGrid.GetWorldPosition(previous.x, previous.y);

            previousWorld.y += pathHeight;

            Gizmos.DrawLine(previousWorld, worldPosition);
        }
    }
}
