using UnityEngine;
using UnityEngine.UI;

namespace CombatPrototype.UI
{
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private Text enemiesText;
        [SerializeField] private Text messageText;
        [SerializeField] private GameObject messagePanel;

        private void Awake()
        {
            HideMessage();
        }

        public void SetEnemiesRemaining(int remaining, int total)
        {
            if (enemiesText != null)
            {
                enemiesText.text = $"Enemies: {remaining} / {total}";
            }
        }

        public void ShowMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }

            if (messagePanel != null)
            {
                messagePanel.SetActive(true);
            }
        }

        public void HideMessage()
        {
            if (messagePanel != null)
            {
                messagePanel.SetActive(false);
            }
        }
    }
}
