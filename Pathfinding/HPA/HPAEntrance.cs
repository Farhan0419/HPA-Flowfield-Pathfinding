public class HPAEntrance
{
    public int ID { get; private set; }

    public HPACluster ClusterA { get; private set; }
    public HPACluster ClusterB { get; private set; }

    public NavigationCell CellA { get; private set; }
    public NavigationCell CellB { get; private set; }

    public HPAEntrance(int id, HPACluster clusterA, HPACluster clusterB, NavigationCell cellA, NavigationCell cellB)
    {
        ID = id;

        ClusterA = clusterA;
        ClusterB = clusterB;

        CellA = cellA;
        CellB = cellB;
    }
}