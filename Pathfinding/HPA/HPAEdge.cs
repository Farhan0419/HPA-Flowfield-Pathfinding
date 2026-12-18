using System.Collections.Generic;

public class HPAEdge
{
    public HPANode From { get; private set; }
    public HPANode To { get; private set; }

    public int Cost { get; private set; }

    public List<NavigationCell> Path { get; private set; }

    public bool IsInterCluster { get; private set; }

    public HPAEdge(HPANode from, HPANode to, int cost, List<NavigationCell> path, bool isInterCluster)
    {
        From = from;
        To = to;
        Cost = cost;
        Path = path;
        IsInterCluster = isInterCluster;
    }
}