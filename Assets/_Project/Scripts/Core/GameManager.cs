using System.Collections;
using System.Collections.Generic;
using CombatPrototype.Enemies;
using CombatPrototype.HealthSystem;
using CombatPrototype.Player;
using CombatPrototype.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CombatPrototype.Core
{
    public enum GameState
    {
        Playing,
        PlayerDead,
        Victory
    }

    public class GameManager : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerInputHandler playerInput;
        [SerializeField] private GameHUD hud;
        [SerializeField] private float messageDelay = 1f;

        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private int aliveEnemies;

        public GameState State { get; private set; } = GameState.Playing;

        private void Start()
        {
            enemies.AddRange(FindObjectsByType<EnemyController>(FindObjectsSortMode.None));
            foreach (EnemyController enemy in enemies)
            {
                enemy.Died += OnEnemyDied;
            }

            aliveEnemies = enemies.Count;
            hud?.SetEnemiesRemaining(aliveEnemies, enemies.Count);

            if (playerHealth != null)
            {
                playerHealth.Died += OnPlayerDied;
            }

            if (playerInput != null)
            {
                playerInput.RestartPressed += OnRestartPressed;
            }
        }

        private void OnDestroy()
        {
            foreach (EnemyController enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.Died -= OnEnemyDied;
                }
            }

            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDied;
            }

            if (playerInput != null)
            {
                playerInput.RestartPressed -= OnRestartPressed;
            }
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnEnemyDied(EnemyController enemy)
        {
            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            hud?.SetEnemiesRemaining(aliveEnemies, enemies.Count);

            if (aliveEnemies == 0 && State == GameState.Playing)
            {
                EndGame(GameState.Victory, "ARENA CLEARED\nPress R to restart");
            }
        }

        private void OnPlayerDied()
        {
            if (State == GameState.Playing)
            {
                EndGame(GameState.PlayerDead, "YOU DIED\nPress R to restart");
            }
        }

        private void EndGame(GameState state, string message)
        {
            State = state;
            StartCoroutine(ShowMessageDelayed(message));
        }

        private IEnumerator ShowMessageDelayed(string message)
        {
            yield return new WaitForSeconds(messageDelay);
            hud?.ShowMessage(message);
        }

        private void OnRestartPressed()
        {
            if (State != GameState.Playing)
            {
                RestartLevel();
            }
        }
    }
}
