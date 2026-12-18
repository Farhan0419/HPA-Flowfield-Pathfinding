
using System.Collections.Generic;
using UnityEngine;

public class HPALowLevelAStar
{
    private readonly NavigationGrid navigationGrid;

    private static readonly Vector2Int[] Directions =
    {
        // cardinal 
        new Vector2Int( 0,  1),
        new Vector2Int( 1,  0),
        new Vector2Int( 0, -1),
        new Vector2Int(-1,  0),

        // diagonal
        new Vector2Int( 1,  1),
        new Vector2Int( 1, -1),
        new Vector2Int(-1, -1),
        new Vector2Int(-1,  1)
    };

    // Reusable buffers for unrestricted searches.
    private readonly SearchBuffer fullGridBuffer = new SearchBuffer();

    // Reusable buffers for cluster-restricted searches.
    private readonly SearchBuffer clusterBuffer = new SearchBuffer();

    // Reused priority queue.
    private readonly MinPriorityQueue<int> openSet = new MinPriorityQueue<int>();

    private sealed class SearchBuffer
    {
        public int Width;
        public int Height;

        public int[] GCost;
        public int[] Parent;
        public int[] VisitedGeneration;
        public int[] ClosedGeneration;

        public int Generation;

        public void EnsureSize(int width, int height)
        {
            if (GCost != null && Width == width && Height == height)
            {
                return;
            }

            Width = width;
            Height = height;

            int count = width * height;

            GCost = new int[count];
            Parent = new int[count];
            VisitedGeneration = new int[count];
            ClosedGeneration = new int[count];

            Generation = 0;
        }

        public void BeginSearch()
        {
            // Handle eventual integer overflow safely.
            if (Generation == int.MaxValue)
            {
                System.Array.Clear(VisitedGeneration, 0, VisitedGeneration.Length);

                System.Array.Clear(ClosedGeneration, 0, ClosedGeneration.Length);

                Generation = 0;
            }

            Generation++;
        }

        public int GetIndex(int x, int y)
        {
            return y * Width + x;
        }

        public bool IsVisited(int index)
        {
            return VisitedGeneration[index] == Generation;
        }

        public bool IsClosed(int index)
        {
            return ClosedGeneration[index] == Generation;
        }

        public int GetGCost(int index)
        {
            return IsVisited(index) ? GCost[index] : int.MaxValue;
        }

        public void SetNode(int index, int cost, int parent)
        {
            VisitedGeneration[index] = Generation;
            GCost[index] = cost;
            Parent[index] = parent;
        }

        public void Close(int index)
        {
            ClosedGeneration[index] = Generation;
        }
    }

    public HPALowLevelAStar(NavigationGrid grid)
    {
        navigationGrid = grid;
    }

    public List<NavigationCell> FindPath(NavigationCell startCell, NavigationCell goalCell, HPACluster restrictedCluster = null)
    {
        if (navigationGrid == null || startCell == null || goalCell == null)
        {
            return null;
        }

        if (!startCell.IsWalkable || !goalCell.IsWalkable)
        {
            return null;
        }

        Vector2Int start = startCell.GridPosition;
        Vector2Int goal = goalCell.GridPosition;

        int originX;
        int originY;
        int width;
        int height;

        SearchBuffer buffer;

        if (restrictedCluster != null)
        {
            if (!restrictedCluster.ContainsCell(start.x, start.y) || !restrictedCluster.ContainsCell(goal.x, goal.y))
            {
                return null;
            }

            originX = restrictedCluster.StartX;
            originY = restrictedCluster.StartY;

            width = restrictedCluster.Width;
            height = restrictedCluster.Height;

            buffer = clusterBuffer;
        }
        else
        {
            originX = 0;
            originY = 0;

            width = navigationGrid.Width;
            height = navigationGrid.Height;

            buffer = fullGridBuffer;
        }

        if (width <= 0 || height <= 0) return null;

        if (!IsInsideSearchArea(start.x, start.y, originX, originY, width, height) || !IsInsideSearchArea(goal.x, goal.y, originX, originY, width, height))
        {
            return null;
        }

        if (start == goal)
        {
            return new List<NavigationCell> { startCell };
        }

        // Reuse existing arrays if their dimensions match.
        buffer.EnsureSize(width, height);

        // Increment generation instead of clearing arrays.
        buffer.BeginSearch();

        openSet.Clear();

        int startIndex = buffer.GetIndex(start.x - originX, start.y - originY);

        int goalIndex = buffer.GetIndex(goal.x - originX, goal.y - originY);

        buffer.SetNode(startIndex, 0, -1);

        openSet.Enqueue(startIndex, CalculateHeuristic(start, goal));

        while (openSet.Count > 0)
        {
            if (!openSet.TryDequeue(out int currentIndex, out int priority))
            {
                break;
            }

            if (buffer.IsClosed(currentIndex)) continue;

            if (currentIndex == goalIndex)
            {
                return ReconstructPath(buffer, startIndex, goalIndex, originX, originY);
            }

            buffer.Close(currentIndex);

            int localX = currentIndex % width;
            int localY = currentIndex / width;

            int currentX = originX + localX;
            int currentY = originY + localY;

            int currentG = buffer.GCost[currentIndex];

            foreach (Vector2Int direction in Directions)
            {
                int nextX = currentX + direction.x;
                int nextY = currentY + direction.y;

                if (!IsInsideSearchArea(nextX, nextY, originX, originY, width, height))
                {
                    continue;
                }

                NavigationCell nextCell = navigationGrid.GetCell(nextX, nextY);

                if (nextCell == null || !nextCell.IsWalkable)
                {
                    continue;
                }

                bool diagonal = direction.x != 0 && direction.y != 0;

                if (diagonal)
                {
                    // Prevent cutting diagonally through blocked corners.
                    NavigationCell horizontal = navigationGrid.GetCell(currentX + direction.x, currentY );

                    NavigationCell vertical = navigationGrid.GetCell(currentX, currentY + direction.y);

                    if (horizontal == null || vertical == null || !horizontal.IsWalkable || !vertical.IsWalkable)
                    {
                        continue;
                    }
                }

                int nextIndex = buffer.GetIndex(nextX - originX, nextY - originY);

                if (buffer.IsClosed(nextIndex)) continue;

                int movementCost = diagonal ? 14 : 10;

                int tentativeG = currentG + movementCost;

                if (tentativeG >= buffer.GetGCost(nextIndex))
                {
                    continue;
                }

                buffer.SetNode(nextIndex, tentativeG, currentIndex);

                Vector2Int nextPosition = new Vector2Int(nextX, nextY);

                int fCost = tentativeG + CalculateHeuristic(nextPosition, goal);

                openSet.Enqueue(nextIndex, fCost);
            }
        }

        return null;
    }

    private List<NavigationCell> ReconstructPath(SearchBuffer buffer, int startIndex, int goalIndex, int originX, int originY)
    {
        List<NavigationCell> path = new List<NavigationCell>();

        int currentIndex = goalIndex;

        while (currentIndex != -1)
        {
            int localX = currentIndex % buffer.Width;
            int localY = currentIndex / buffer.Width;

            NavigationCell cell = navigationGrid.GetCell(originX + localX, originY + localY);

            if (cell == null) return null;

            path.Add(cell);

            if (currentIndex == startIndex) break;

            currentIndex = buffer.Parent[currentIndex];
        }

        path.Reverse();

        return path;
    }

    private bool IsInsideSearchArea(int x, int y, int originX, int originY, int width, int height)
    {
        return x >= originX && y >= originY && x < originX + width && y < originY + height;
    }

    private int CalculateHeuristic(Vector2Int from, Vector2Int to)
    {
        int dx = Mathf.Abs(from.x - to.x);
        int dy = Mathf.Abs(from.y - to.y);

        int diagonal = Mathf.Min(dx, dy);
        int straight = Mathf.Max(dx, dy) - diagonal;

        return diagonal * 14 + straight * 10;
    }
}
