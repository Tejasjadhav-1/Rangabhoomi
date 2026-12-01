using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace Rangabhoomi.UI
{
    /// <summary>
    /// Controls the in-game Pause Menu overlay, sensitivity sliders, time scale, and cursor state.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string startScreenSceneName = "StartScreen";

        [Header("UI")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        [Header("Sensitivity Controls")]
        [SerializeField] private Slider fpsSensSlider;
        [SerializeField] private TextMeshProUGUI fpsSensValueText;
        [SerializeField] private Slider tpsSensSlider;
        [SerializeField] private TextMeshProUGUI tpsSensValueText;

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

            InitSensitivitySliders();

            if (pausePanel != null)
                pausePanel.SetActive(false);

            IsPaused = false;
            Time.timeScale = 1f;
        }

        private void InitSensitivitySliders()
        {
            if (fpsSensSlider != null)
            {
                fpsSensSlider.minValue = 0.5f;
                fpsSensSlider.maxValue = 15f;
                fpsSensSlider.value = GameSettings.FpsSensitivity;
                UpdateFpsSensText(fpsSensSlider.value);

                fpsSensSlider.onValueChanged.AddListener((val) =>
                {
                    GameSettings.FpsSensitivity = val;
                    UpdateFpsSensText(val);
                });
            }

            if (tpsSensSlider != null)
            {
                tpsSensSlider.minValue = 1f;
                tpsSensSlider.maxValue = 30f;
                tpsSensSlider.value = GameSettings.TpsSensitivity;
                UpdateTpsSensText(tpsSensSlider.value);

                tpsSensSlider.onValueChanged.AddListener((val) =>
                {
                    GameSettings.TpsSensitivity = val;
                    UpdateTpsSensText(val);
                });
            }
        }

        private void UpdateFpsSensText(float val)
        {
            if (fpsSensValueText != null)
                fpsSensValueText.text = val.ToString("F1");
        }

        private void UpdateTpsSensText(float val)
        {
            if (tpsSensValueText != null)
                tpsSensValueText.text = val.ToString("F1");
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

            // Refresh slider values in case they changed
            if (fpsSensSlider != null)
            {
                fpsSensSlider.value = GameSettings.FpsSensitivity;
                UpdateFpsSensText(fpsSensSlider.value);
            }
            if (tpsSensSlider != null)
            {
                tpsSensSlider.value = GameSettings.TpsSensitivity;
                UpdateTpsSensText(tpsSensSlider.value);
            }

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
                DisableAllOfType<TPSCameraController>();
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
