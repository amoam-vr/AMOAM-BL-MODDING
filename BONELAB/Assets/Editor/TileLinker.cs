using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UltEvents;
using static UnityEngine.JsonUtility;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

public class TileLinker : MonoBehaviour
{
    public Transform arenaLink;
    public Transform[] presetFolders;
    public int count;

    [ContextMenu("Link")]
    private void LinkEvents()
    {
        for (int e = 0; e < count; e++)
        {
            string tile = presetFolders[0].GetChild(e).name;
            Transform arenaTile = arenaLink.Find("Tile2x2/" + tile);
            int id = arenaTile.GetComponent<LifeCycleEvents>().GetInstanceID();

            foreach (Transform preset in presetFolders)
            {
                int thislifecycle = preset.GetChild(e).GetComponent<LifeCycleEvents>().GetInstanceID();
                DelayedUltEventHolder devent = preset.GetChild(e).GetComponent<DelayedUltEventHolder>();

                string djson = JsonUtility.ToJson(devent);
                string rjson = Regex.Replace(djson, thislifecycle + "", id + "");

                JsonUtility.FromJsonOverwrite(rjson, devent);
            }
        }
    }
}
