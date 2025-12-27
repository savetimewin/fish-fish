using System;
using TMPro;
using UnityEngine;

namespace Tutorial
{
    public class DoorButton : MonoBehaviour
    {
        [SerializeField] private GameObject doorButton;

        public event Action OnPushedBtn;
        
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.gameObject.CompareTag("Player")) return;
            
            if(doorButton) doorButton.SetActive(false);
            OnPushedBtn?.Invoke();
        }

    }
}