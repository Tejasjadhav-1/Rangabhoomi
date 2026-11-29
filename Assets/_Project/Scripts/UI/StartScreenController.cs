using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

namespace Rangabhoomi.UI
{
    /// <summary>
    /// Controls the Start Screen menu, scene transition into gameplay, and Controls overlay.
    /// </summary>
    public class StartScreenController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string gameplaySceneName = "SampleScene";

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject controlsPanel;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button controlsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private UnityEngine.UI.Button closeControlsButton;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip clickClip;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (playButton != null)
                playButton.onClick.AddListener(OnPlayClicked);

            if (controlsButton != null)
                controlsButton.onClick.AddListener(OpenControls);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);

            if (closeControlsButton != null)
                closeControlsButton.onClick.AddListener(CloseControls);

            CloseControls();
        }

        private void OnDestroy()
        {
            if (playButton != null)
                playButton.onClick.RemoveListener(OnPlayClicked);

            if (controlsButton != null)
                controlsButton.onClick.RemoveListener(OpenControls);

            if (quitButton != null)
                quitButton.onClick.RemoveListener(OnQuitClicked);

            if (closeControlsButton != null)
                closeControlsButton.onClick.RemoveListener(CloseControls);
        }

        /// <summary>
        /// Loads the gameplay scene.
        /// </summary>
        public void OnPlayClicked()
        {
            PlayClickSound();
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }

        /// <summary>
        /// Shows the Controls overlay and selects its close button for keyboard/gamepad navigation.
        /// </summary>
        public void OpenControls()
        {
            PlayClickSound();
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
            SelectGameObject(closeControlsButton != null ? closeControlsButton.gameObject : null);
        }

        /// <summary>
        /// Returns to the main menu panel and selects the Play button.
        /// </summary>
        public void CloseControls()
        {
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            SelectGameObject(playButton != null ? playButton.gameObject : null);
        }

        /// <summary>
        /// Quits the application (or exits Play Mode in the Unity Editor).
        /// </summary>
        public void OnQuitClicked()
        {
            PlayClickSound();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PlayClickSound()
        {
            if (uiAudioSource != null && clickClip != null)
            {
                uiAudioSource.PlayOneShot(clickClip);
            }
        }

        private static void SelectGameObject(GameObject target)
        {
            if (target != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }
    }
}
