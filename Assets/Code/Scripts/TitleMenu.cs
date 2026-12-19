using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class TitleMenu : MonoBehaviour
{
    [SerializeField] private Button firstButton;
    [SerializeField] private string prologueScene = "Prologue";
    [SerializeField] private GameObject settingsPanel; //설정창

    private GameObject lastSelected;

    private void Start()
    {
        EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    private void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf) return;

        GameObject current = EventSystem.current.currentSelectedGameObject;

        if (current != null)
            lastSelected = current;
        else if (lastSelected != null)
            EventSystem.current.SetSelectedGameObject(lastSelected);
    }

    public void StartGame()
    {
        SceneManager.LoadScene(prologueScene);
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("[Title] 게임 종료");//확인용이라 빌드때 지워야해요
        Application.Quit();
    }
}