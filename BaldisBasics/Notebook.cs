using System.Text.RegularExpressions;
using UnityEngine;
using MelonLoader;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    internal class NotebookController : MonoBehaviour
    {
        public bool completed = false;
        private GameObject fail;
        private GameObject succeed;
        private GameObject complete;

        internal void OnEnable()
        {
            fail = transform.Find("Math/FAIL").gameObject;
            succeed = transform.Find("Math/SUCCEED").gameObject;
            complete = transform.Find("Math/COMPLETE").gameObject;

            if (BBCore.IsBaldi) BBM.Broadcast("REGISTER_NOTEBOOK");

            Differencer.Track(() => fail.activeSelf, () =>
            {
                if (fail.activeSelf) BBM.Broadcast("NOTEBOOK_FAILED");
            });

            Differencer.Track(() => succeed.activeSelf, () =>
            {

            });

            Differencer.Track(() => complete.activeSelf, () =>
            {
                if (complete.activeSelf) BBM.Broadcast("NOTEBOOK_COMPLETED:" + Regex.Replace(gameObject.name, "\\s.*", ""));
            });
        }
    }
}
