using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public enum TileType
{
    Placeholder, //
    Straight, //
    LeftSide, //
    RightSide, //
    BothDown, //
    BothSide, //
    Top, //
    TopLeft, //
    TopRight, //
    TopLeftCorner, //
    TopRightCorner, //
    Dirt, //
    TopLeftDirt, //
    TopRightDirt, //
    BothUpDirt, //
    Isolated, //
}

[System.Serializable]
public class ChunkTile
{
    public TileBase[] tile;
    public TileType type;
}

[System.Serializable]
public class Biome
{
    public string biomeName;
    public ChunkTile[] chunkTiles;
}

public class ChunkManager : MonoBehaviour
{
    public static ChunkManager instance {get; private set;}
    public Tilemap ground;
    public Tilemap water;
    
    [Header("Player")]
    public Transform player;
    public PlayerSprite playerSprite;

    [Header("Ground")]
    public Tile placeholderSquare;
    public ChunkTile[] tiles;
    public Biome[] biomes;
    public int currentBiome;

    [Header("Borders")]
    public Vector2 xBorders; //This will adjust the first axis with the left-side chunk, and the second axis with the right-side chunk to be the borders
    public Vector2 yBorders;

    [Header("Chunk Generation")]
    public int chunkWidth;
    public int chunkHeight;
    public int waterLevel;

    [Header("Chunks")]
    public float loadRadius = 3f;
    public int currentChunkX = 0;
    public Dictionary<Vector2Int, Chunk> chunkInfo = new Dictionary<Vector2Int, Chunk>();
    public GameObject chunkPrefab;
    public List<int> lastChunks = new List<int>();
    public int maxCapacity = 3;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        chunkInfo.Clear();
        currentChunkX = GetCurrentChunkX();
        PlaceChunk();
    }

    void Update()
    {
        currentChunkX = GetCurrentChunkX();

        CheckForChunk();

        if(Input.GetKeyDown(KeyCode.C))
        {
            PlaceChunk();
        }
    }

    public TileBase GetTile(TileType type)
    {
        TileBase tile = placeholderSquare;
        for(int i = 0; i < biomes[currentBiome].chunkTiles.Length; i++)
        {
            if(biomes[currentBiome].chunkTiles[i].type != type) continue;

            tile = biomes[currentBiome].chunkTiles[i].tile[Random.Range(0, biomes[currentBiome].chunkTiles[i].tile.Length)];
            break;
        }

        return tile;
    }

    public void CheckForChunk()
    {
        int chunkX = currentChunkX;
        int startX = chunkX * chunkWidth;
        int endX = startX + chunkWidth;

        float distToLeftEdge = player.position.x - startX;
        float distToRightEdge = endX - player.position.x;

        if (distToLeftEdge <= loadRadius && playerSprite.flipped)
        {
            PlaceChunkAt(chunkX - 1, false);
        }

        if (distToRightEdge <= loadRadius && !playerSprite.flipped)
        {
            PlaceChunkAt(chunkX + 1, true);
        }
    }

    public void PlaceChunk()
    {
        PlaceChunkAt(currentChunkX, false);
    }

    public void PlaceChunkAt(int targetChunkX, bool rightDirection)
    {
        int startX = targetChunkX * chunkWidth;
        int endX = startX + chunkWidth;
        Vector2Int chunkKey = new Vector2Int(targetChunkX, 0);

        if (chunkInfo.ContainsKey(chunkKey))
        {
            chunkInfo[chunkKey].Load();
            RecordLastChunk(targetChunkX);
            UnloadOldestChunk();
            return;
        }

        Vector3 goPos = new Vector3(startX, 0f, 0f);
        GameObject go = Instantiate(chunkPrefab, goPos, Quaternion.identity);

        if (go.TryGetComponent(out Chunk chunk))
        {
            chunk.chunkIndexX = targetChunkX;
            chunk.startX = startX;
            chunk.endX = endX;
            chunk.endY = -chunkHeight;
            chunk.waterLevel = waterLevel;

            chunkInfo[chunkKey] = chunk;
            SyncXBorders(startX, endX);

            chunk.Generate();
            RefreshNeighbors(targetChunkX);
            RecordLastChunk(targetChunkX);
        }

        UnloadOldestChunk();
    }

    public void RecordLastChunk(int targetChunkX)
    {
        lastChunks.Remove(targetChunkX);
        lastChunks.Add(targetChunkX);
    }

    public void UnloadOldestChunk()
    {
        int keepCount = Mathf.Max(1, maxCapacity);
        int checks = lastChunks.Count;

        for (int i = 0; i < checks && lastChunks.Count > keepCount; i++)
        {
            int candidateX = lastChunks[0];
            lastChunks.RemoveAt(0);

            if (Mathf.Abs(candidateX - currentChunkX) <= 1)
            {
                lastChunks.Add(candidateX);
                continue;
            }

            Vector2Int chunkKey = new Vector2Int(candidateX, 0);
            if (chunkInfo.TryGetValue(chunkKey, out Chunk chunk) && chunk != null)
            {
                chunk.Unload();
            }
        }
    }

    public int GetCurrentChunkX()
    {
        return Mathf.FloorToInt(player.position.x / chunkWidth);
    }

    public void RefreshNeighbors(int chunkX)
    {
        if (chunkInfo.TryGetValue(new Vector2Int(chunkX - 1, 0), out Chunk left)) left.UpdateTiles();

        if (chunkInfo.TryGetValue(new Vector2Int(chunkX + 1, 0), out Chunk right)) right.UpdateTiles();
    }

    private void SyncXBorders(int startX, int endX)
    {
        if (chunkInfo.Count == 1)
        {
            xBorders = new Vector2(startX, endX);
            return;
        }

        xBorders.x = Mathf.Min(xBorders.x, startX);
        xBorders.y = Mathf.Max(xBorders.y, endX);
    }

    public bool TryGetWorldGroundType(Vector3Int pos, out TileType type)
    {
        int chunkX = Mathf.FloorToInt((float)pos.x / chunkWidth);
        Vector2Int key = new Vector2Int(chunkX, 0);

        if (chunkInfo.TryGetValue(key, out Chunk chunk) && chunk != null)
        {
            return chunk.TryGetGroundType(pos, out type);
        }

        type = TileType.Placeholder;
        return false;
    }
        
    public void UpdateAllChunks()
    {
        foreach(Chunk chunk in chunkInfo.Values)
        {
            chunk.UpdateTiles();
        }
    }
}