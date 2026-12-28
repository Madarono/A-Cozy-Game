using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Chunk : MonoBehaviour
{
    public float baseHeight;
    public float amplitude;
    public float frequency;
    public float boostMultiplier = 1.5f;
    public float boostExponent = 1.35f; // >1 exaggerates peaks/valleys
    public float seedY;

    [Header("Dimensions")]
    public int chunkIndexX;
    public int startX;
    public int endX;
    public int endY;

    [Header("Water")]
    public int waterLevel;
    public TileBase waterSurface;
    public TileBase waterDepth;
    public TileBase waterSea;

    private BoundsInt bounds;
    private TileBase[] batch;
    private BoundsInt waterBounds;
    private TileBase[] waterBatch;
    private bool hasWater;
    public bool hasGenerated;

    [Header("Dirt")]
    private readonly Dictionary<Vector3Int, TileType> groundInfo = new Dictionary<Vector3Int, TileType>();

    public bool TryGetGroundType(Vector3Int pos, out TileType type)
    {
        return groundInfo.TryGetValue(pos, out type);
    }

    public void Generate()
    {
        int width = endX - startX;
        if (width <= 0) return;

        int[] columnTops = new int[width];

        for (int x = startX; x < endX; x++)
        {
            float noise = Mathf.PerlinNoise(x * frequency, seedY);
            float centered = (noise - 0.5f) * 2f;
            float shaped = Mathf.Sign(centered) * Mathf.Pow(Mathf.Abs(centered), boostExponent);
            float terrainHeight = baseHeight + shaped * amplitude * boostMultiplier;

            columnTops[x - startX] = Mathf.RoundToInt(terrainHeight); // Highest top of each column
        }

        int maxHeight = columnTops[0];
        for (int i = 1; i < width; i++)
        {
            if (columnTops[i] > maxHeight) maxHeight = columnTops[i];
        }

        int height = Mathf.Max(1, maxHeight - endY + 1);

        bounds = new BoundsInt(startX, endY, 0, width, height, 1);
        batch = new TileBase[width * height];

        for (int y = 0; y < height; y++)
        {
            int worldY = endY + y;
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (worldY <= columnTops[x])
                {
                    batch[index] = ChunkManager.instance.placeholderSquare;
                }
            }
        }

        ChunkManager.instance.ground.SetTilesBlock(bounds, batch);
        GenerateWater(columnTops, maxHeight);
        hasGenerated = true;

        UpdateTiles();
    }

    private void GenerateWater(int[] columnTops, int maxGroundHeight)
    {
        Tilemap waterMap = ChunkManager.instance.water;
        if (waterMap == null || waterSurface == null || waterDepth == null)
        {
            hasWater = false;
            return;
        }

        int width = endX - startX;
        int minWaterY = endY;
        int maxWaterY = Mathf.Max(maxGroundHeight, waterLevel);
        int waterHeight = maxWaterY - minWaterY + 1;

        if (waterHeight <= 0 || waterLevel < minWaterY)
        {
            hasWater = false;
            return;
        }

        waterBounds = new BoundsInt(startX, minWaterY, 0, width, waterHeight, 1);
        waterBatch = new TileBase[width * waterHeight];

        bool anyWater = false;

        for (int x = 0; x < width; x++)
        {
            int topY = columnTops[x];
            if (topY >= waterLevel) continue; // Dry land column

            int startFillY = Mathf.Max(minWaterY, topY + 1);
            for (int worldY = startFillY; worldY <= waterLevel; worldY++)
            {
                int localX = x;
                int localY = worldY - minWaterY;
                int index = localY * width + localX;

                // waterBatch[index] = (worldY == waterLevel) ? waterSurface : waterDepth;
                if(worldY == waterLevel)
                {
                    waterBatch[index] = waterSurface;
                }
                else if(worldY == waterLevel - 1)
                {
                    waterBatch[index] = waterDepth;
                }
                else
                {
                    waterBatch[index] = waterSea;
                }
                anyWater = true;
            }
        }

        hasWater = anyWater;
        if (hasWater)
        {
            waterMap.SetTilesBlock(waterBounds, waterBatch);
        }
    }

    public void UpdateTiles()
    {
        if (!hasGenerated) return;

        AssignTiles(false);
        AssignTiles(true); 
    }

    public void Unload()
    {
        if (!hasGenerated) return;

        int count = bounds.size.x * bounds.size.y;
        if (count > 0)
        {
            TileBase[] emptyTiles = new TileBase[count];
            ChunkManager.instance.ground.SetTilesBlock(bounds, emptyTiles);
        }

        if (hasWater)
        {
            int waterCount = waterBounds.size.x * waterBounds.size.y;
            if (waterCount > 0)
            {
                ChunkManager.instance.water.SetTilesBlock(waterBounds, new TileBase[waterCount]);
            }
        }

        groundInfo.Clear();
        hasGenerated = false;
    }

    public void Load()
    {
        if(hasGenerated) return;

        ChunkManager.instance.ground.SetTilesBlock(bounds, batch);   

        if(hasWater)
        {
            ChunkManager.instance.water.SetTilesBlock(waterBounds, waterBatch);
        }
    }

    public void AssignTiles(bool dirtTypes)
    {
        if (!hasGenerated) return;

        if (!dirtTypes) groundInfo.Clear();

        TileBase[] tiles = ChunkManager.instance.ground.GetTilesBlock(bounds);

        for (int y = 0; y < bounds.size.y; y++)
        {
            for (int x = 0; x < bounds.size.x; x++)
            {
                int index = y * bounds.size.x + x;
                TileBase tile = tiles[index];
                if (tile == null || tile == waterDepth || tile == waterSurface) continue;

                Vector3Int position = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);

                TileType type = !dirtTypes ? GetTileType(tile, position) : GetDirtType(tile, position);

                if (type != TileType.Placeholder)
                {
                    tiles[index] = ChunkManager.instance.GetTile(type);
                }
            }
        }

        ChunkManager.instance.ground.SetTilesBlock(bounds, tiles);

        batch = tiles;
    }

    private bool TryLookupGroundType(Vector3Int pos, out TileType type)
    {
        if (groundInfo.TryGetValue(pos, out type)) return true;

        if (ChunkManager.instance != null && ChunkManager.instance.TryGetWorldGroundType(pos, out type))
        {
            return true;
        }

        type = TileType.Placeholder;
        return false;
    }

    public TileType GetTileType(TileBase tile, Vector3Int pos)
    {
        TileType type = TileType.Placeholder;

        Vector3Int left = new Vector3Int(pos.x - 1, pos.y, pos.z);
        Vector3Int right = new Vector3Int(pos.x + 1, pos.y, pos.z);
        Vector3Int up = new Vector3Int(pos.x, pos.y + 1, pos.z);
        Vector3Int down = new Vector3Int(pos.x, pos.y - 1, pos.z);

        bool hasLeft = ChunkManager.instance.ground.HasTile(left) || left.x < ChunkManager.instance.xBorders.x;
        bool hasRight = ChunkManager.instance.ground.HasTile(right) || right.x >= ChunkManager.instance.xBorders.y;
        bool hasDown = ChunkManager.instance.ground.HasTile(down) || down.y < endY;
        bool hasUp = ChunkManager.instance.ground.HasTile(up);

        // Dirt
        if (hasLeft && hasRight && hasDown && hasUp) type = TileType.Dirt;
        if (!hasLeft && !hasRight && !hasDown && !hasUp) type = TileType.Isolated;

        // Straight & Variations
        if (hasLeft && hasRight && hasDown && !hasUp) type = TileType.Straight;
        if (hasLeft && !hasRight && hasDown && !hasUp) type = TileType.TopRightCorner;
        if (!hasLeft && hasRight && hasDown && !hasUp) type = TileType.TopLeftCorner;
        if (!hasLeft && hasRight && hasDown && hasUp) type = TileType.LeftSide;
        if (hasLeft && !hasRight && hasDown && hasUp) type = TileType.RightSide;
        if (!hasLeft && !hasRight && hasDown && hasUp) type = TileType.BothDown;
        if (hasLeft && hasRight && !hasDown && !hasUp) type = TileType.BothSide;

        // Top & Variations
        if (!hasLeft && !hasRight && hasDown && !hasUp) type = TileType.Top;
        if (!hasLeft && hasRight && !hasDown && !hasUp) type = TileType.TopLeft;
        if (hasLeft && !hasRight && !hasDown && !hasUp) type = TileType.TopRight;

        groundInfo[pos] = type;
        return type;
    }

    public TileType GetDirtType(TileBase tile, Vector3Int pos)
    {
        TileType type = TileType.Placeholder;

        if (!TryLookupGroundType(pos, out TileType selfType)) return type;
        if (selfType != TileType.Dirt && selfType != TileType.RightSide && selfType != TileType.LeftSide)
        {
            return TileType.Placeholder;
        }

        Vector3Int left = new Vector3Int(pos.x - 1, pos.y, pos.z);
        Vector3Int right = new Vector3Int(pos.x + 1, pos.y, pos.z);
        Vector3Int up = new Vector3Int(pos.x, pos.y + 1, pos.z);

        TryLookupGroundType(left, out TileType leftType);
        TryLookupGroundType(right, out TileType rightType);
        TryLookupGroundType(up, out TileType upType);

        // BothUp
        if ((leftType == TileType.Straight || leftType == TileType.TopLeftCorner)
        && (rightType == TileType.Straight || rightType == TileType.TopRightCorner)
        && (upType == TileType.BothDown || upType == TileType.Top))
        {
            type = TileType.BothUpDirt;
        }

        // CornerDirt
        if ((leftType == TileType.Straight || leftType == TileType.TopLeftCorner)
        && (upType == TileType.LeftSide || upType == TileType.TopLeftCorner))
        {
            type = TileType.TopLeftDirt;
        }

        if ((rightType == TileType.Straight || rightType == TileType.TopRightCorner)
        && (upType == TileType.RightSide || upType == TileType.TopRightCorner))
        {
            type = TileType.TopRightDirt;
        }

        return type;
    }
}