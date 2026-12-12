
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class AnswerButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    public Image buttonImage;

    public Sprite normalSprite;
    public Sprite hoverSprite;
    public Sprite correctSprite;
    public Sprite incorrectSprite;

    private bool feedbackShown = false;

    void Awake()
    {
        if (buttonImage == null)
            buttonImage = GetComponent<Image>();

        Button button = GetComponent<Button>();
        if (button != null)
            button.transition = Selectable.Transition.None;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!feedbackShown)
            buttonImage.sprite = hoverSprite;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!feedbackShown)
            buttonImage.sprite = normalSprite;
    }

    public void ShowCorrect()
    {
        feedbackShown = true;
        buttonImage.sprite = correctSprite;
    }

    public void ShowIncorrect()
    {
        feedbackShown = true;
        buttonImage.sprite = incorrectSprite;
    }

    public void ResetButton()
    {
        feedbackShown = false;
        if (buttonImage != null)
        {
            buttonImage.sprite = normalSprite;
            buttonImage.color = Color.white;
        }
    }
}
