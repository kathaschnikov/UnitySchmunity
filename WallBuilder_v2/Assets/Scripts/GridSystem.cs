using UnityEngine;

public class GridSystem : MonoBehaviour
{
    [Header("Grid Settings")]
    public int width = 10;
    public int height = 10;
    public float cellSize = 1f;

    [Header("Visual Settings")]
    public Color gridColor = Color.gray;

    private Vector3 Offset
    {
        get { return new Vector3(-width * cellSize / 2f, 0, -height * cellSize / 2f); }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gridColor;
        Vector3 offset = Offset;

        // Draw vertical lines
        for (int x = 0; x <= width; x++)
        {
            Vector3 start = offset + new Vector3(x * cellSize, 0, 0);
            Vector3 end = offset + new Vector3(x * cellSize, 0, height * cellSize);
            Gizmos.DrawLine(start, end);
        }

        // Draw horizontal lines
        for (int z = 0; z <= height; z++)
        {
            Vector3 start = offset + new Vector3(0, 0, z * cellSize);
            Vector3 end = offset + new Vector3(width * cellSize, 0, z * cellSize);
            Gizmos.DrawLine(start, end);
        }

        // Optional: draw grid center marker
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(Vector3.zero, 0.1f);
    }

    /// <summary>
    /// Converts grid coordinates to world position.
    /// </summary>
    public Vector3 GetWorldPosition(int x, int z)
    {
        return Offset + new Vector3(x * cellSize, 0, z * cellSize);
    }

    /// <summary>
    /// Converts world position to grid coordinates.
    /// </summary>
    public Vector2Int GetGridPosition(Vector3 worldPosition)
    {
        Vector3 localPos = worldPosition - Offset;
        int x = Mathf.FloorToInt(localPos.x / cellSize);
        int z = Mathf.FloorToInt(localPos.z / cellSize);
        return new Vector2Int(x, z);
    }

    /// <summary>
    /// Returns true if a grid coordinate is within the grid bounds.
    /// </summary>
    public bool IsWithinGrid(int x, int z)
    {
        return x >= 0 && z >= 0 && x < width && z < height;
    }
}
