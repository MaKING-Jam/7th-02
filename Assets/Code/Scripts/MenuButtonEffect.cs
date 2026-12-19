using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Outline))]
public class MenuButtonEffect : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private AudioSource hoverSound;   //클릭음

    private Outline outline;                            //테두리
    private static MenuButtonEffect lastSelected;

    private void Awake()
    {
        outline = GetComponent<Outline>();
        outline.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        outline.enabled = true;

        // 다른 버튼에서 넘어왔을 때만 소리
        if (lastSelected != null && lastSelected != this && hoverSound != null)
            hoverSound.Play();

        lastSelected = this;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        outline.enabled = false;
    }
}