
using System.Collections.Generic;
using UnityEngine;

public class HPAAgent : AgentBase
{
    [Header("Path Following")]
    [SerializeField, Min(0.1f)]
    private float repathInterval = 0.5f;

    [SerializeField, Min(0.01f)]
    private float waypointReachedDistance = 0.1f;

    [SerializeField, Min(0.1f)]
    private float failedPathRetryInterval = 1f;

    private NavigationGrid navigationGrid;
    private HPAPathRequestManager requestManager;

    private GameObject targetObject;

    private List<NavigationCell> currentPath;
    private int waypointIndex;

    private NavigationCell lastTargetCell;

    private float repathTimer;
    private float retryTimer;

    private bool isActive;
    private bool requestPending;
    private bool pendingRequestIsUrgent;
    public bool IsActiveAgent => isActive;

    [SerializeField, Min(1)]
    private int minimumTargetCellDisplacement = 3;

    public override void ActivateAgent(GameObject target)
    {
        targetObject = target;

        navigationGrid = FindAnyObjectByType<NavigationGrid>();

        requestManager = FindAnyObjectByType<HPAPathRequestManager>();

        if (navigationGrid == null || requestManager == null || targetObject == null)
        {
            Debug.LogError("HPAAgent: Missing required references.");

            isActive = false;
            return;
        }

        currentPath = null;
        waypointIndex = 0;

        lastTargetCell = null;

        repathTimer = 0f;
        retryTimer = 0f;

        requestPending = false;
        pendingRequestIsUrgent = false;
        isActive = true;

        RequestNewPath(true);
    }

    protected override void Update()
    {
        if (!isActive || targetObject == null) return;

        repathTimer += Time.deltaTime;
        retryTimer += Time.deltaTime;

        // Follow the current path even if another request is waiting in the manager.
        FollowPath();

        bool hasUsablePath = currentPath != null && waypointIndex < currentPath.Count;

        // No path left: urgent request.
        if (!hasUsablePath)
        {
            if (retryTimer >= failedPathRetryInterval)
            {
                RequestNewPath(true);
            }

            return;
        }

        NavigationCell targetCell = navigationGrid.GetCellFromWorld(targetObject.transform.position);

        if (targetCell == null) return;

        // Refresh only when the target has moved to another cell and our interval has elapsed.
        if (lastTargetCell != null && repathTimer >= repathInterval)
        {
            Vector2Int oldGoal = lastTargetCell.GridPosition;

            Vector2Int newGoal = targetCell.GridPosition;

            int dx = Mathf.Abs(newGoal.x - oldGoal.x);
            int dy = Mathf.Abs(newGoal.y - oldGoal.y);

            int cellDisplacement = Mathf.Max(dx, dy);

            if (cellDisplacement >= minimumTargetCellDisplacement)
            {
                RequestNewPath(false);
            }
        }
    }


    private void RequestNewPath(bool urgent)
    {
        if (requestManager == null || targetObject == null)
        {
            return;
        }

        if (requestPending)
        {
            // Promote an existing normal request to urgent if the agent runs out of its current path.
            if (urgent && !pendingRequestIsUrgent)
            {
                requestManager.RequestPath(this, targetObject, true);

                pendingRequestIsUrgent = true;
            }

            return;
        }

        requestManager.RequestPath(this, targetObject, urgent);

        requestPending = true;
        pendingRequestIsUrgent = urgent;

        repathTimer = 0f;
        retryTimer = 0f;
    }


    public void ReceivePath(List<NavigationCell> newPath, NavigationCell goalCell)
    {
        if (!isActive)
            return;

        requestPending = false;
        pendingRequestIsUrgent = false;

        if (goalCell != null)
            lastTargetCell = goalCell;

        if (newPath != null && newPath.Count > 0)
        {
            currentPath = newPath;

            // First cell represents the start position.
            waypointIndex = newPath.Count > 1 ? 1 : 0;

            retryTimer = 0f;
            repathTimer = 0f;
        }
        else
        {
            // Keep an existing usable path if the refresh fails.
            bool hasUsablePath = currentPath != null && waypointIndex < currentPath.Count;

            if (!hasUsablePath)
            {
                currentPath = null;
                waypointIndex = 0;
            }

            // Avoid immediately retrying a failed path.
            retryTimer = 0f;
            repathTimer = 0f;
        }
    }

    private void FollowPath()
    {
        if (currentPath == null || waypointIndex >= currentPath.Count)
        {
            return;
        }
        /*
        A single MoveTowards call can leave unused
        movement when a waypoint is very close.
        Consume remaining movement across waypoints.
        */
        float remainingMovement = movementSpeed * Time.deltaTime;

        while (remainingMovement > 0f && waypointIndex < currentPath.Count)
        {
            NavigationCell cell = currentPath[waypointIndex];

            Vector2Int position = cell.GridPosition;

            Vector3 waypoint = navigationGrid.GetWorldPosition(position.x, position.y);

            waypoint.y = transform.position.y;

            float distance = Vector3.Distance(transform.position, waypoint);

            if (distance <= waypointReachedDistance)
            {
                waypointIndex++;
                continue;
            }

            float movement = Mathf.Min(remainingMovement, distance);

            transform.position = Vector3.MoveTowards(transform.position, waypoint, movement);

            remainingMovement -= movement;

            if (movement >= distance - waypointReachedDistance)
            {
                waypointIndex++;
            }
        }
    }

    private void OnDisable()
    {
        if (requestManager != null) requestManager.CancelRequest(this);

        isActive = false;
        requestPending = false;
        pendingRequestIsUrgent = false;
    }
}
