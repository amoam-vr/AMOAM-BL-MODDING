using UnityEditor;
using UnityEngine;

public class GridTiler : MonoBehaviour
{
    public Object tile;
    public int gridSize;
    public float unitSize;
    public bool groupMode;
    public Vector2 centerOffset;
    public bool doLocalRound = false;
    public float yPosition;

    [NaughtyAttributes.Button("Build Grid")]
    private void BuildGrid()
    {
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                GameObject newTile = (GameObject)PrefabUtility.InstantiatePrefab(tile);
                newTile.transform.position = transform.position + new Vector3(
                    x * unitSize - (gridSize * unitSize) / 2 + unitSize / 2 + centerOffset.x,
                    yPosition,
                    y * unitSize - (gridSize * unitSize) / 2 + unitSize / 2 + centerOffset.y);
                newTile.transform.rotation = Quaternion.identity;
                newTile.transform.parent = transform;
                newTile.transform.localScale = Vector3.one;

                if (doLocalRound)
                {
                    newTile.transform.localPosition = new Vector3(Mathf.Round(newTile.transform.localPosition.x), yPosition, Mathf.Round(newTile.transform.localPosition.z));
                }

                if (groupMode)
                {
                    int x2 = x * 2;
                    int y2 = y * 2;
                    newTile.transform.Find("TileCode_00").gameObject.name = "Tile" + (x2 + 1) + "_" + (y2 + 1);
                    newTile.transform.Find("TileCode_10").gameObject.name = "Tile" + (x2 + 1) + "_" + y2;
                    newTile.transform.Find("TileCode_01").gameObject.name = "Tile" + x2 + "_" + (y2 + 1);
                    newTile.transform.Find("TileCode_11").gameObject.name = "Tile" + x2 + "_" + y2;
                }
                else
                {
                    newTile.gameObject.name = "Tile" + x + "_" + y;
                }
            }
        }
    }
}
