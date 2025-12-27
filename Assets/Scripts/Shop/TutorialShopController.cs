using Tutorial;
using UnityEngine;

namespace Shop
{
    public class TutorialShopController:MonoBehaviour
    {
        [SerializeField] private DoorButton button;

        [SerializeField]
        private Transform startingRoomSpawn;
        void Start()
        {
            button.OnPushedBtn+=OnPushedBtn;
        }

        void OnDestroy()
        {
            button.OnPushedBtn -= OnPushedBtn;
        }

        private void OnPushedBtn()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogWarning("Player not found!");
                return;
            }

            player.transform.position = startingRoomSpawn.position;
            Debug.Log($"[Tutorial] Player moved to Room Starting Room at {player.transform.position}");
        }
    }
}