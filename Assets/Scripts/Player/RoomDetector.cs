using UnityEngine;
using Manager;
using StartingRoom; // ProceduralRoomDoorButton이 Manager 네임스페이스에 있다면 필요

namespace Player
{
    public class RoomDetector : MonoBehaviour
    {
        // public GameObject CurrentRoom { get; private set; } = null;
        //
        // public GameObject ExitDoor { get; private set; } = null; 
        //
        // public GameObject FindExitDoorButton()
        // {
        //     
        //     Debug.Log($"Entering FindExitDoorButton");
        //     if (!CurrentRoom) return null;
        //
        //     Debug.Log($"{CurrentRoom.gameObject.name}");
        //
        //     var doorButton = CurrentRoom.GetComponentInChildren<ProceduralRoomDoorButton>(); 
        //
        //     if (doorButton)
        //     {
        //         Debug.Log($"[RoomDetector] {doorButton.gameObject.name}");
        //             
        //         ExitDoor = doorButton.gameObject;
        //         return ExitDoor;
        //     }
        //     
        //     Debug.Log($"[RoomDetector] No? {CurrentRoom.gameObject.name}");
        //
        //     ExitDoor = null;
        //     return null;
        // }
        //
        // private void OnTriggerEnter2D(Collider2D other)
        // {
        //     Debug.Log(other.gameObject.name);
        //     if (other.gameObject.CompareTag("Room"))
        //     {
        //         GameObject newRoom = other.transform.parent?.gameObject;
        //
        //         if (!newRoom || newRoom == CurrentRoom) return;
        //         CurrentRoom = newRoom;
        //         ExitDoor = null; 
        //         Debug.Log($"[RoomDetector] Entered new Room via Door Tag: {CurrentRoom.name}");
        //         return;
        //     }
        //
        //     GameObject rootObject = other.transform.root.gameObject;
        //     if (rootObject.name.IndexOf("room", System.StringComparison.OrdinalIgnoreCase) >= 0)
        //     {
        //         if (rootObject != CurrentRoom)
        //         {
        //             CurrentRoom = rootObject;
        //             ExitDoor = null;
        //             Debug.Log($"[RoomDetector] Entered new Room via Boundary: {CurrentRoom.name}");
        //         }
        //     }
        // }
        //
        // private void OnTriggerExit2D(Collider2D other)
        // {
        //     //
        // }
    }
}