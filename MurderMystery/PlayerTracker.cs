using UnityEngine;
using MelonLoader;
using Il2CppSLZ.Marrow;

namespace MurderMystery
{
    [RegisterTypeInIl2Cpp]
    internal class PlayerTracker : MonoBehaviour
    {
        public static PlayerTracker Instance;
        public static Player_Health health => Instance.GetComponent<Player_Health>();

        internal void Awake()
        {
            Instance = this;
        }

        internal void FixedUpdate()
        {
            if (health.curr_Health <= 0 && MMPlayer.Me.alive)
            {
                MMPlayer.Me.alive = false;

                MMM.Broadcast("PLAYER_DIED:" + MMPlayer.Me.id);
            }
        }
    }
}
