using System.Collections;
using UnityEngine;

namespace CombatPrototype.Core
{
    public class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float slowTimeScale = 0.05f;

        private Coroutine routine;

        public void Trigger(float duration)
        {
            if (duration <= 0f || !isActiveAndEnabled)
            {
                return;
            }

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(Routine(duration));
        }

        private IEnumerator Routine(float duration)
        {
            Time.timeScale = slowTimeScale;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            routine = null;
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            routine = null;
        }
    }
}
