using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class HPAPathRequestManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NavigationGrid navigationGrid;
    [SerializeField] private HPAGrid hpaGrid;

    [Header("Scheduler")]
    [SerializeField, Min(1)]
    private int maxRequestsPerFrame = 100;

    [SerializeField, Min(0.1f)]
    private float maxMillisecondsPerFrame = 2f;

    [SerializeField, Range(1, 20)]
    private int urgentRequestsBeforeNormal = 4;

    [Header("Debug")]
    [SerializeField] private bool showDebugStats = false;

    private HPAPathfinder pathfinder;

    private sealed class PathRequest
    {
        public HPAAgent Agent;
        public GameObject Target;
        public bool Urgent;
        public float QueuedAt;
        public LinkedListNode<PathRequest> QueueNode;
    }

    private readonly LinkedList<PathRequest> urgentQueue = new LinkedList<PathRequest>();

    private readonly LinkedList<PathRequest> normalQueue = new LinkedList<PathRequest>();

    private readonly Dictionary<HPAAgent, PathRequest> pending = new Dictionary<HPAAgent, PathRequest>();

    private readonly Stopwatch stopwatch = new Stopwatch();

    private int urgentStreak;

    private double latencySum;
    private double latencyMax;
    private int latencySamples;

    public int PendingRequestCount => pending.Count;
    public int UrgentRequestCount => urgentQueue.Count;
    public int NormalRequestCount => normalQueue.Count;

    private void Awake()
    {
        if (navigationGrid == null) navigationGrid = FindAnyObjectByType<NavigationGrid>();

        if (hpaGrid == null) hpaGrid = FindAnyObjectByType<HPAGrid>();
    }

    private void Start()
    {
        if (navigationGrid == null || hpaGrid == null)
        {
            UnityEngine.Debug.LogError("HPA Request Manager: Missing grid references.");

            enabled = false;
            return;
        }

        pathfinder = new HPAPathfinder(navigationGrid, hpaGrid);
    }

    public void RequestPath(HPAAgent agent, GameObject target, bool urgent)
    {
        if (agent == null || target == null) return;

        // Already queued: update target and optionally promote the request without duplicating it.
        if (pending.TryGetValue(agent, out PathRequest existing))
        {
            existing.Target = target;

            if (urgent && !existing.Urgent)
            {
                normalQueue.Remove(existing.QueueNode);

                existing.Urgent = true;
                existing.QueueNode = urgentQueue.AddLast(existing);
            }

            return;
        }

        PathRequest request = new PathRequest
        {
            Agent = agent,
            Target = target,
            Urgent = urgent,
            QueuedAt = Time.time
        };

        request.QueueNode = urgent ? urgentQueue.AddLast(request) : normalQueue.AddLast(request);

        pending.Add(agent, request);
    }

    public void CancelRequest(HPAAgent agent)
    {
        if (ReferenceEquals(agent, null)) return;

        if (!pending.TryGetValue(agent, out PathRequest request)) return;

        if (request.Urgent) urgentQueue.Remove(request.QueueNode);

        else normalQueue.Remove(request.QueueNode);

        pending.Remove(agent);
    }

    private PathRequest DequeueNext()
    {
        bool chooseUrgent = urgentQueue.Count > 0 && (normalQueue.Count == 0 || urgentStreak < urgentRequestsBeforeNormal);

        LinkedList<PathRequest> queue = chooseUrgent ? urgentQueue : normalQueue;

        if (queue.Count == 0) return null;

        PathRequest request = queue.First.Value;
        queue.RemoveFirst();

        pending.Remove(request.Agent);

        if (chooseUrgent) urgentStreak++;
        else urgentStreak = 0;

        return request;
    }

    private void Update()
    {
        if (pathfinder == null) return;

        stopwatch.Restart();

        int processed = 0;

        while (pending.Count > 0 && processed < maxRequestsPerFrame)
        {
            // Soft budget: never start another request once the allotted time is exhausted.
            if (processed > 0 && stopwatch.Elapsed.TotalMilliseconds >= maxMillisecondsPerFrame)
            {
                break;
            }

            PathRequest request = DequeueNext();

            if (request == null) break;

            if (request.Agent == null || request.Target == null || !request.Agent.IsActiveAgent)
            {
                continue;
            }

            NavigationCell startCell = navigationGrid.GetCellFromWorld(request.Agent.transform.position);

            // IMPORTANT: Resolve the target's CURRENT position.
            NavigationCell goalCell = navigationGrid.GetCellFromWorld(request.Target.transform.position);

            List<NavigationCell> path = null;

            if (startCell != null && goalCell != null)
            {
                path = pathfinder.FindPath(startCell, goalCell );
            }

            request.Agent.ReceivePath(path, goalCell);

            double latency = Time.time - request.QueuedAt;

            latencySum += latency;
            latencyMax = System.Math.Max(latencyMax, latency);

            latencySamples++;
            processed++;
        }

        stopwatch.Stop();

        if (showDebugStats && Time.frameCount % 60 == 0)
        {
            double averageLatency = latencySamples > 0 ? latencySum / latencySamples : 0;

            int totalCacheRequests = pathfinder.CacheHits + pathfinder.CacheMisses;

            float hitRate = totalCacheRequests > 0 ? pathfinder.CacheHits * 100f / totalCacheRequests : 0f;

            UnityEngine.Debug.Log
            (
                $"HPA Queue: {PendingRequestCount} pending " +
                $"(Urgent: {UrgentRequestCount}, " +
                $"Normal: {NormalRequestCount}) | " +
                $"Processed: {processed} | " +
                $"Search: {stopwatch.Elapsed.TotalMilliseconds:F2} ms | " +
                $"Avg Wait: {averageLatency:F2}s | " +
                $"Max Wait: {latencyMax:F2}s | " +
                $"Goal Cache: {hitRate:F1}%"
            );

            // Reset latency measurements for the next reporting window.
            latencySum = 0;
            latencyMax = 0;
            latencySamples = 0;
        }
    }
}
