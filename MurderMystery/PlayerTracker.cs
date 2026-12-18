using MurderMystery.Utility;
using UnityEngine;
using MelonLoader;
using Il2CppSLZ.Marrow;

namespace MurderMystery
{
    [RegisterTypeInIl2Cpp]
    internal class PlayerTracker : MonoBehaviour
    {
        public static PlayerTracker Instance;
        public static bool dead = false;
        public static Player_Health health => Instance.GetComponent<Player_Health>();

        internal void Awake()
        {
            Instance = this;
        }

        internal void Update()
        {
            if (health.curr_Health <= 0 && !dead)
            {
                dead = true;

                MMM.Broadcast("PLAYER_DIED:" + MMPlayer.Me.id);
                
                Scheduler.Schedule(() =>
                {
                    Instance.transform.Find("PhysicsRig").GetComponent<PhysicsRig>().UnRagdollRig();
                    
                    MMPlayer.Me.Teleport(MMCore.specRoom.transform.position);
                    MMCore.inLobby = true;
                }, 3);
            }
        }
    }
}
