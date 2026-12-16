using CombatPrototype.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace CombatPrototype.UI
{
    [RequireComponent(typeof(Text))]
    public class EnemyStateLabel : MonoBehaviour
    {
        [SerializeField] private EnemyController enemy;

        private Text label;

        private void Awake()
        {
            label = GetComponent<Text>();
            if (enemy == null)
            {
                enemy = GetComponentInParent<EnemyController>();
            }
        }

        private void LateUpdate()
        {
            if (enemy != null)
            {
                label.text = enemy.CurrentStateName;
            }
        }
    }
}
