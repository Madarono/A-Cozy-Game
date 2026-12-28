using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkModifier : MonoBehaviour
{
    public static ChunkModifier instance {get; private set;}
    public List<Vector3Int> modifiedPos = new List<Vector3Int>();
    public List<TileBase> modifiedTile = new List<TileBase>();

    void Awake()
    {
        instance = this;
    }

    void Update()
    {
        // if(Input.GetMouseButtonDown(0))
        // {
        //     Vector3 screenPos = Input.mousePosition;
        //     Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos);
        //     Vector3Int cellPos = ChunkManager.instance.ground.WorldToCell(worldPos);

        //     Destroy(cellPos);
        // }

        // if(Input.GetMouseButtonDown(1))
        // {
        //     Vector3 screenPos = Input.mousePosition;
        //     Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos);
        //     Vector3Int cellPos = ChunkManager.instance.ground.WorldToCell(worldPos);

        //     Build(cellPos);
        // }
    }

    public void Destroy(Vector3Int pos)
    {
        modifiedPos.Add(pos);
        modifiedTile.Add(null);

        UpdateModifiedTiles();
    }

    public void Build(Vector3Int pos)
    {
        modifiedPos.Add(pos);
        modifiedTile.Add(ChunkManager.instance.placeholderSquare);

        UpdateModifiedTiles();
    }

    public void UpdateModifiedTiles()
    {
        if(modifiedPos.Count == 0) return; 

        Vector3Int[] positions = modifiedPos.ToArray();
        TileBase[] tiles = modifiedTile.ToArray();

        ChunkManager.instance.ground.SetTiles(positions, tiles);
        ChunkManager.instance.UpdateAllChunks();
    }
}