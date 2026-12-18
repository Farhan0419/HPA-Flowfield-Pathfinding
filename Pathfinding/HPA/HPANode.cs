using System.Collections.Generic;

public class HPANode
{
    public int ID { get; private set; }

    public NavigationCell Cell { get; private set; }
    public HPACluster Cluster { get; private set; }

    public List<HPAEdge> Edges { get; private set; }

    public HPANode(int id, NavigationCell cell, HPACluster cluster)
    {
        ID = id;
        Cell = cell;
        Cluster = cluster;

        Edges = new List<HPAEdge>();
    }
}