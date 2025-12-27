using UnityEngine;
using UnityEngine.UI;

namespace Player
{
    public class PlayerUIController : MonoBehaviour
    {
        public Slider chargeSlider;
        public Slider fishingSlider;
        public PlayerController playerController;

        private void OnEnable()
        {
            playerController.OnChargeStart += HandleChargeStart;
            playerController.OnChargeUpdate += HandleChargeUpdate;
            playerController.OnChargeEnd += HandleChargeEnd;
            playerController.OnReelStart += HandleReelStart;
            playerController.OnReelUpdate += HandleReelUpdate;
            playerController.OnReelEnd += HandleReelEnd;
        }

        private void OnDisable()
        {
            playerController.OnChargeStart -= HandleChargeStart;
            playerController.OnChargeUpdate -= HandleChargeUpdate;
            playerController.OnChargeEnd -= HandleChargeEnd;
            playerController.OnReelStart -= HandleReelStart;
            playerController.OnReelUpdate -= HandleReelUpdate;
            playerController.OnReelEnd -= HandleReelEnd;
        }

        private void Start()
        {
            chargeSlider.gameObject.SetActive(false);
            chargeSlider.value = 0;

            fishingSlider.gameObject.SetActive(false);
            fishingSlider.value = 0;
        }

        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
        }

        private void HandleChargeStart()
        {
            chargeSlider.gameObject.SetActive(true);
            chargeSlider.value = 0;
        }

        private void HandleChargeUpdate(float chargeRatio)
        {
            chargeSlider.value = chargeRatio;
        }

        private void HandleChargeEnd()
        {
            chargeSlider.gameObject.SetActive(false);
        }

        public void HandleReelStart(float duration)
        {
            fishingSlider.gameObject.SetActive(true);
            fishingSlider.maxValue = duration;
            fishingSlider.value = 0;
        }

        public void HandleReelUpdate(float value)
        {
            fishingSlider.value = value;
        }

        public void HandleReelEnd()
        {
            fishingSlider.gameObject.SetActive(false);
        }
    }
}