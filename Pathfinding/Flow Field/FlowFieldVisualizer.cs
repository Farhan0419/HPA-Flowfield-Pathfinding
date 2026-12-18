using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class FlowFieldVisualizer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NavigationGrid navigationGrid;
    [SerializeField] private Material gridMaterial;

    [Header("Visualization")]
    [SerializeField] private bool showGrid = true;
    [SerializeField] private float gridHeight = 0.15f;
    [SerializeField, Range(0.1f, 1f)]
    private float cellFill = 0.9f;

    [Header("Colors")]
    [SerializeField]
    private Color walkableColor = new Color(0f, 1f, 0f, 0.25f);

    [SerializeField]
    private Color blockedColor = new Color(1f, 0f, 0f, 0.4f);

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh gridMesh;

    [Header("Direction Arrows")]
    [SerializeField] private bool showArrows = true;
    [SerializeField] private Material arrowMaterial;
    [SerializeField] private Color arrowColor = Color.cyan;

    [SerializeField, Range(0.1f, 0.8f)]
    private float arrowLength = 0.55f;

    [SerializeField, Range(0.01f, 0.2f)]
    private float arrowWidth = 0.06f;

    [SerializeField] private float arrowHeight = 0.25f;

    private GameObject arrowObject;
    private MeshFilter arrowMeshFilter;
    private MeshRenderer arrowMeshRenderer;
    private Mesh arrowMesh;
    [SerializeField] private FlowField flowField;

    private int lastFieldVersion = -1;

    [Header("Control Button")]
    [SerializeField] private Button arrowToggleButton;
    [SerializeField] private Button gridToggleButton;

    private void OnEnable()
    {
        arrowToggleButton.onClick.AddListener(ToggleArrows);
        gridToggleButton.onClick.AddListener(ToggleGrid);
    }
    private void OnDisable()
    {
        arrowToggleButton.onClick.RemoveAllListeners();
        gridToggleButton.onClick.RemoveAllListeners();
    }
    private void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        if (navigationGrid == null)
        {
            Debug.LogError("FlowFieldVisualizer: NavigationGrid is missing!");
            enabled = false;
            return;
        }

        if (gridMaterial == null)
        {
            Debug.LogError("FlowFieldVisualizer: Grid material is missing!");
            enabled = false;
            return;
        }

        meshRenderer.sharedMaterial = gridMaterial;

        GenerateGridMesh();

        if (arrowMaterial != null)
        {
            CreateArrowRenderer();
            GenerateArrowMesh();

            arrowMeshRenderer.enabled = showArrows;
        }
        else
        {
            Debug.LogWarning("FlowFieldVisualizer: Arrow material not assigned!");
        }
    }

    private void GenerateGridMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Color> colors = new List<Color>();

        float size = navigationGrid.CellSize * cellFill;
        float halfSize = size * 0.5f;

        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell cell = navigationGrid.GetCell(x, y);

                if (cell == null) continue;

                Vector3 center = navigationGrid.GetWorldPosition(x, y);
                center.y += gridHeight;

                center = transform.InverseTransformPoint(center);

                int vertexIndex = vertices.Count;

                vertices.Add(center + new Vector3(-halfSize, 0f, -halfSize));
                vertices.Add(center + new Vector3(-halfSize, 0f, halfSize));
                vertices.Add(center + new Vector3(halfSize, 0f, halfSize));
                vertices.Add(center + new Vector3(halfSize, 0f, -halfSize));

                triangles.Add(vertexIndex);
                triangles.Add(vertexIndex + 1);
                triangles.Add(vertexIndex + 2);

                triangles.Add(vertexIndex);
                triangles.Add(vertexIndex + 2);
                triangles.Add(vertexIndex + 3);

                Color cellColor = cell.IsWalkable ? walkableColor : blockedColor;

                for (int i = 0; i < 4; i++) colors.Add(cellColor);
            }
        }

        gridMesh = new Mesh();
        gridMesh.name = "Flow Field Grid Mesh";

        gridMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        gridMesh.SetVertices(vertices);
        gridMesh.SetTriangles(triangles, 0);
        gridMesh.SetColors(colors);
        gridMesh.RecalculateBounds();

        meshFilter.sharedMesh = gridMesh;

        Debug.Log("Flow Field visualization mesh generated!");
    }

    public void SetGridVisible(bool visible)
    {
        showGrid = visible;

        if (meshRenderer != null) meshRenderer.enabled = visible;
    }

    public void ToggleGrid()
    {
        SetGridVisible(!showGrid);
    }

    public void SetArrowsVisible(bool visible)
    {
        showArrows = visible;

        if (arrowMeshRenderer != null) arrowMeshRenderer.enabled = visible;

        if (visible) lastFieldVersion = -1;
    }

    public void ToggleArrows()
    {
        SetArrowsVisible(!showArrows);
    }

    private void OnDestroy()
    {
        if (gridMesh != null) Destroy(gridMesh);

        if (arrowMesh != null) Destroy(arrowMesh);
    }

    private void CreateArrowRenderer()
    {
        arrowObject = new GameObject("Flow Field Arrows");
        arrowObject.transform.SetParent(transform, false);

        arrowMeshFilter = arrowObject.AddComponent<MeshFilter>();
        arrowMeshRenderer = arrowObject.AddComponent<MeshRenderer>();

        arrowMeshRenderer.sharedMaterial = arrowMaterial;

        arrowMesh = new Mesh();
        arrowMesh.name = "Flow Field Arrow Mesh";
        arrowMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        arrowMeshFilter.sharedMesh = arrowMesh;
    }

    private void GenerateArrowMesh()
    {
        if (arrowMesh == null) return;

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Color> colors = new List<Color>();

        float length = navigationGrid.CellSize * arrowLength;
        float width = navigationGrid.CellSize * arrowWidth;

        for (int x = 0; x < navigationGrid.Width; x++)
        {
            for (int y = 0; y < navigationGrid.Height; y++)
            {
                NavigationCell cell = navigationGrid.GetCell(x, y);

                if (cell == null || !cell.IsWalkable) continue;

                Vector2 flow = cell.FlowDirection;

                if (flow == Vector2.zero) continue;

                Vector3 forward = new Vector3(flow.x, 0f, flow.y).normalized;

                Vector3 right = new Vector3(forward.z, 0f, -forward.x);

                Vector3 center = navigationGrid.GetWorldPosition(x, y);

                center.y += arrowHeight;

                center = arrowObject.transform.InverseTransformPoint(center);

                float shaftLength = length * 0.6f;
                float headLength = length * 0.4f;
                float headWidth = width * 2.5f;

                Vector3 start = center - forward * length * 0.5f;
                Vector3 shaftEnd = start + forward * shaftLength;
                Vector3 tip = shaftEnd + forward * headLength;

                // Shaft (quad)
                int index = vertices.Count;

                vertices.Add(start - right * width * 0.5f);
                vertices.Add(start + right * width * 0.5f);
                vertices.Add(shaftEnd + right * width * 0.5f);
                vertices.Add(shaftEnd - right * width * 0.5f);

                triangles.Add(index);
                triangles.Add(index + 1);
                triangles.Add(index + 2);

                triangles.Add(index);
                triangles.Add(index + 2);
                triangles.Add(index + 3);

                // Arrowhead (triangle)
                index = vertices.Count;

                vertices.Add(shaftEnd - right * headWidth * 0.5f);
                vertices.Add(shaftEnd + right * headWidth * 0.5f);
                vertices.Add(tip);

                triangles.Add(index);
                triangles.Add(index + 1);
                triangles.Add(index + 2);

                for (int i = 0; i < 7; i++) colors.Add(arrowColor);
            }
        }

        arrowMesh.Clear();
        arrowMesh.SetVertices(vertices);
        arrowMesh.SetTriangles(triangles, 0);
        arrowMesh.SetColors(colors);
        arrowMesh.RecalculateBounds();
    }

    private void LateUpdate()
    {
        if (flowField == null || arrowMesh == null || !showArrows) return;

        if (flowField.FieldVersion != lastFieldVersion)
        {
            GenerateArrowMesh();
            lastFieldVersion = flowField.FieldVersion;
        }
    }
}