using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class SampleEditor : MonoBehaviour
{
    [Header("References")]
    public Tilemap sampleMap;
    public Camera cam;
    public MCTranslateToMap mCTranslate;

    [Header("Parameters")]
    public int sampleWidth;
    public TileBase selectedTile;
    public bool canEdit = true;
    public int mapHeight;

    [Header("Visuals")]
    public Tilemap bg;
    public Tilemap cursor;
    public TileBase areaTile;
    public TileBase cursorTile;
    public Vector3Int lastCell;

    void Start() { 
        mapHeight = mCTranslate.GetMapHeight(); 
        for (int x = 0; x < sampleWidth; ++x) {
            for (int y = 0; y < mapHeight; ++y) {
                bg.SetTile(new Vector3Int(x, y, 0), areaTile);
            }
        }
    }

    public void SelectTile(string idx) => selectedTile = mCTranslate.charToTile[idx[0]];

    void Update()
    {
        if (!canEdit || Mouse.current == null || EventSystem.current.IsPointerOverGameObject()){
            HideCursor();
            return;
        }

        var mousePos = Mouse.current.position.ReadValue();
        var worldPos = cam.ScreenToWorldPoint(mousePos);
        worldPos.z = 0;
        var cell = sampleMap.WorldToCell(worldPos);

        if (cell.x < 0 || cell.x >= sampleWidth || 
            cell.y < 0 || cell.y >= mapHeight)
        {
            HideCursor();
            return;
        }

        if (cell != lastCell) {
            cursor.SetTile(lastCell, null);
            cursor.SetTile(cell, cursorTile);
            lastCell = cell;
            
        }
        if (Mouse.current.leftButton.isPressed) sampleMap.SetTile(cell, selectedTile);
        if (Mouse.current.rightButton.isPressed) sampleMap.SetTile(cell, null);
    }

    void HideCursor()
    {
        cursor.SetTile(lastCell, null);
        lastCell = new Vector3Int(-1, -1, 0);
    }


}
