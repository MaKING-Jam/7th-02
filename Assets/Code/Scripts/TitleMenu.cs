using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class TitleMenu : MonoBehaviour
{
    [SerializeField] private Button firstButton;
    [SerializeField] private string prologueScene = "Prologue";
    [SerializeField] private SettingsWindow settings; //설정창 (SettingsCanvas 프리팹)

    private GameObject lastSelected;
    private CanvasGroup menuGroup; //타이틀 버튼 전체

    private void Start()
    {
        menuGroup = firstButton.GetComponentInParent<Canvas>().gameObject.AddComponent<CanvasGroup>();
        EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    private void Update()
    {
        // 설정창이 열린 동안 방향키로 뒤에 가려진 타이틀 버튼까지 이동하지 않게 함
        menuGroup.interactable = !SettingsWindow.IsOpen;
        if (SettingsWindow.IsOpen) return;

        GameObject current = EventSystem.current.currentSelectedGameObject;

        if (current != null)
            lastSelected = current;
        else if (lastSelected != null)
            EventSystem.current.SetSelectedGameObject(lastSelected);
    }

    public void StartGame()
    {
        if (GameManager.I != null) GameManager.I.ResetAllLetters();   //새 게임이므로 편지 기록 지우기
        FirstEnemyDialogue.ResetShown(); //첫 유령 대사도 다시 나오게 함
        SceneManager.LoadScene(prologueScene);
    }

    public void OpenSettings()
    {
        settings.Open();
    }

    public void QuitGame()
    {
        Debug.Log("[Title] 게임 종료");//확인용이라 빌드때 지워야해요
        Application.Quit();
    }
}