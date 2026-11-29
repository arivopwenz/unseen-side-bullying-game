using UnityEngine;

namespace BullyingGame.Core
{
    // Supports direct level play in the Editor and reuses the Bootstrap manager in builds.
    [DefaultExecutionOrder(-100)]
    public class LevelGameplayEntry : MonoBehaviour
    {
        private void Awake()
        {
            if (GameStateManager.Instance == null)
                new GameObject("GameStateManager").AddComponent<GameStateManager>();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            var states = GameStateManager.Instance;
            if (states != null && states.CurrentState != GameState.Playing)
                states.SetState(GameState.Playing);
        }
    }
}
