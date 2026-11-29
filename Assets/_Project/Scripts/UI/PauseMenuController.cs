using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rangabhoomi.UI
{
    /// <summary>
    /// Controls the in-game Pause Menu overlay, time scale, cursor state, and gameplay script pausing.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string startScreenSceneName = "StartScreen";

        [Header("UI")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip clickClip;

        private readonly List<MonoBehaviour> pausedBehaviours = new List<MonoBehaviour>();

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (resumeButton != null)
                resumeButton.onClick.AddListener(Resume);

            if (restartButton != null)
                restartButton.onClick.AddListener(RestartLevel);

            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(ReturnToStartScreen);

            if (quitButton != null)
                quitButton.onClick.AddListener(QuitGame);

            if (pausePanel != null)
                pausePanel.SetActive(false);

            IsPaused = false;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;

            if (resumeButton != null)
                resumeButton.onClick.RemoveListener(Resume);

            if (restartButton != null)
                restartButton.onClick.RemoveListener(RestartLevel);

            if (mainMenuButton != null)
                mainMenuButton.onClick.RemoveListener(ReturnToStartScreen);

            if (quitButton != null)
                quitButton.onClick.RemoveListener(QuitGame);
        }

        public void TogglePause()
        {
            if (IsPaused)
                Resume();
            else
                Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;

            IsPaused = true;
            Time.timeScale = 0f;
            SetGameplayBehavioursEnabled(false);

            if (pausePanel != null)
                pausePanel.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            if (!IsPaused) return;

            PlayClickSound();
            IsPaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
                pausePanel.SetActive(false);

            SetGameplayBehavioursEnabled(true);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void RestartLevel()
        {
            PlayClickSound();
            IsPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToStartScreen()
        {
            PlayClickSound();
            IsPaused = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (!string.IsNullOrEmpty(startScreenSceneName))
                SceneManager.LoadScene(startScreenSceneName);
        }

        public void QuitGame()
        {
            PlayClickSound();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetGameplayBehavioursEnabled(bool enabled)
        {
            if (!enabled)
            {
                pausedBehaviours.Clear();
                DisableAllOfType<CameraLook>();
                DisableAllOfType<PlayerMovement>();
                DisableAllOfType<WeaponController>();
                DisableAllOfType<BaseWeapon>();
            }
            else
            {
                for (int i = 0; i < pausedBehaviours.Count; i++)
                {
                    if (pausedBehaviours[i] != null)
                        pausedBehaviours[i].enabled = true;
                }
                pausedBehaviours.Clear();
            }
        }

        private void DisableAllOfType<T>() where T : MonoBehaviour
        {
            var found = FindObjectsByType<T>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].enabled)
                {
                    found[i].enabled = false;
                    pausedBehaviours.Add(found[i]);
                }
            }
        }

        private void PlayClickSound()
        {
            if (uiAudioSource != null && clickClip != null)
                uiAudioSource.PlayOneShot(clickClip);
        }
    }
}
