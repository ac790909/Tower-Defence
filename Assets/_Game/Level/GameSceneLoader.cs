using UnityEngine;
using UnityEngine.SceneManagement;
using TowerDefense.Core;

namespace TowerDefense.Level
{
    public class GameSceneLoader : MonoBehaviour
    {
        public static GameSceneLoader Instance { get; private set; }

        [SerializeField] private GameObject loadingScreen;
        [SerializeField] private float minLoadTime = 0.5f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (loadingScreen != null)
                loadingScreen.transform.SetParent(transform);
        }

        public void LoadGameScene(string sceneName)
        {
            StartCoroutine(LoadSceneAsync(sceneName));
        }

        private System.Collections.IEnumerator LoadSceneAsync(string sceneName)
        {
            if (loadingScreen != null)
                loadingScreen.SetActive(true);

            float startTime = Time.time;
            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName);
            asyncOp.allowSceneActivation = true;

            while (!asyncOp.isDone)
            {
                yield return null;
            }

            float elapsed = Time.time - startTime;
            if (elapsed < minLoadTime)
            {
                yield return new WaitForSeconds(minLoadTime - elapsed);
            }

            if (loadingScreen != null)
                loadingScreen.SetActive(false);

            // GameBootstrap.StartGame() handles the state transition
            // GameManager.Instance?.ChangeState(GameState.Playing);
        }

        public void LoadMainMenu()
        {
            SceneManager.LoadScene("MainMenu");
            GameManager.Instance?.ChangeState(GameState.Menu);
        }

        public void LoadLevelSelect()
        {
            SceneManager.LoadScene("LevelSelect");
            GameManager.Instance?.ChangeState(GameState.Menu);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
