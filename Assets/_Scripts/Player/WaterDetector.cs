using UnityEngine;
using UnityEngine.Tilemaps;

public class WaterDetector : MonoBehaviour
{
    [Header("Water Detection")]
    public bool inWater;
    public Transform bodyCheckPoint;
    public Vector2 checkSize = new Vector2(0.4f, 0.7f);

    [Header("Water attributes")]
    public Rigidbody2D rb;
    public float normalGravity = 2;
    public float waterGravity = 1;

    void FixedUpdate()
    {
        if (ChunkManager.instance.water == null || bodyCheckPoint == null) return;

        Vector3 min = bodyCheckPoint.position - (Vector3)(checkSize * 0.5f);
        Vector3 max = bodyCheckPoint.position + (Vector3)(checkSize * 0.5f);

        Vector3Int minCell = ChunkManager.instance.water.WorldToCell(min);
        Vector3Int maxCell = ChunkManager.instance.water.WorldToCell(max);

        bool foundWater = false;
        for (int x = minCell.x; x <= maxCell.x && !foundWater; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                if (ChunkManager.instance.water.HasTile(new Vector3Int(x, y, 0)))
                {
                    foundWater = true;
                    break;
                }
            }
        }

        inWater = foundWater;

        rb.gravityScale = inWater ? waterGravity : normalGravity;
    }
}