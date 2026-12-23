using Il2CppSLZ.Bonelab;
using MelonLoader;
using UnityEngine;
using UtilityPanel.Utility;

namespace UtilityPanel
{
    [RegisterTypeInIl2Cpp]
    internal class MenuAttacher : MonoBehaviour
    {
        private PageItemView westButton;

        internal void OnEnable()
        {
            Il2CppSystem.Action onSelect = (Action)(() =>
            {
                transform.parent.GetComponent<PageView>().Deactivate();
                MelonLogger.Msg("SELECTED");
            });

            PageItem test = new("Utility", PageItem.Directions.WEST, onSelect);

            Scheduler.Schedule(() =>
            {
                westButton = transform.Find("button_Region_W").GetComponent<PageItemView>();
                westButton.gameObject.SetActive(true);
                westButton.Render(test, PageItemView.SegmentType.QUATER);
            }, 0.01f);
        }
    }
}
