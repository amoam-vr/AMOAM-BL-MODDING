using UnityEngine;
using MelonLoader;
using Il2CppSLZ.Marrow;

namespace BaldisBasics
{
    internal class HiddenPlayer
    {
        public RigManager rig;
        public List<Renderer> renderers;
    }

    [RegisterTypeInIl2Cpp]
    public class BlueLocker : MonoBehaviour
    {
        List<HiddenPlayer> hiddenPlayers = new();

        internal void OnTriggerEnter(Collider hit)
        {
            if (!hit.gameObject.name.Equals("Chest") || !BBCore.gameActive) return;

            RigManager? rig = hit.transform.root.GetComponent<RigManager>();

            if (rig != null)
            {
                foreach (HiddenPlayer hiddenPlayer in hiddenPlayers)
                {
                    if (hiddenPlayer.rig == rig) return;
                }

                List<Renderer> renderers = new();

                foreach (Renderer renderer in rig.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    {
                        renderers.Add(renderer);

                        renderer.enabled = false;
                    }
                }

                hiddenPlayers.Add(new()
                {
                    rig = rig,
                    renderers = renderers
                });

                BBPlayer.FromRig(rig.transform).hidden = true;
            }
        }

        internal void OnTriggerExit(Collider hit)
        {
            if (!hit.gameObject.name.Equals("Chest")) return;

            for (int hiddenPlr = hiddenPlayers.Count - 1; hiddenPlr >= 0; hiddenPlr--)
            {
                if (hiddenPlayers[hiddenPlr].rig == hit.transform.root.GetComponent<RigManager>())
                {
                    foreach (Renderer r in hiddenPlayers[hiddenPlr].renderers)
                    {
                        r.enabled = true;
                    }

                    BBPlayer.FromRig(hiddenPlayers[hiddenPlr].rig.transform).hidden = false;

                    hiddenPlayers.RemoveAt(hiddenPlr);

                    return;
                }
            }
        }
    }
}
