using TMPro;
using UnityEngine;

namespace Tutorial
{
    public class TutorialUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text tutorialText;


        private int oldTutorialIdx = -1;
        private int tutorialIdx = 0;


        private void Awake()
        {
            ChangeTutorialText();
        }

        private void Update()
        {
            if(oldTutorialIdx != tutorialIdx) ChangeTutorialText();
        }

        public void UpdateTutorialIdx(int num)
        {
            tutorialIdx = num;
            Debug.Log($"Tutorial ID: {tutorialIdx}");
        }
        
        private void ChangeTutorialText()
        {
            if(!panel) return;
            if(!tutorialText) return;
            
            switch (tutorialIdx)
            {
                case 1:
                    tutorialText.text = "Move to the highlighted zone";
                    break;
                case 2:
                    tutorialText.text = "Approach the unaware fish";
                    break;
                case 3:
                    tutorialText.text = "Navigate through the trap-filled corridor";
                    break;
                case 4:
                    tutorialText.text = "Defeat the roaming fish";
                    break;
                case 5:
                    tutorialText.text = "Interact with the shop";
                    break;
                case 6:
                    tutorialText.text = "Defeat all enemies";
                    break;
                default:
                    tutorialText.text = "";
                    break;
            }
            
            oldTutorialIdx = tutorialIdx;
        }

    }
}