
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene")]
    public string gameSceneName = "World";
    public Button continueButton;

    private void Start()
    {
        RefreshContinueButton();
    }

    private void OnEnable()
    {
        RefreshContinueButton();
    }

    public void NewGame()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.StartNewGame();

        SceneManager.LoadScene(gameSceneName);
    }

    public void ContinueGame()
    {
        if (SaveManager.Instance == null || !SaveManager.Instance.HasValidSave)
        {
            RefreshContinueButton();
            Debug.LogWarning("MainMenuManager: Continue is unavailable because no valid save exists.");
            return;
        }

        SaveManager.Instance.LoadGame();
    }

    public void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.interactable =
                SaveManager.Instance != null &&
                SaveManager.Instance.HasValidSave;
        }
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit Game");
    }
}
