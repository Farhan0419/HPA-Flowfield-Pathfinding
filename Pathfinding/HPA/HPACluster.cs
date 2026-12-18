using UnityEngine;

public class HPACluster
{
    public int ID { get; private set; }

    public int StartX { get; private set; }
    public int StartY { get; private set; }

    public int Width { get; private set; }
    public int Height { get; private set; }

    public int EndX => StartX + Width;
    public int EndY => StartY + Height;

    public HPACluster(int id, int startX, int startY, int width, int height)
    {
        ID = id;

        StartX = startX;
        StartY = startY;

        Width = width;
        Height = height;
    }

    public bool ContainsCell(int x, int y)
    {
        return x >= StartX && x < EndX && y >= StartY && y < EndY;
    }
}