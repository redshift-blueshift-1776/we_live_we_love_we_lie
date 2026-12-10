using UnityEngine;
using UnityEngine.EventSystems;

public class HoldButton : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler
{
    public enum ButtonType
    {
        Left,
        Right,
        Forward,
        Backward,
        Jump,
        Sprint,
        Interact
    }

    public ButtonType buttonType;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (MobileSuperCheat.Instance == null)
        {
            return;
        }
        switch (buttonType)
        {
            case ButtonType.Left:
                MobileSuperCheat.Instance.horizontal = -1;
                break;

            case ButtonType.Right:
                MobileSuperCheat.Instance.horizontal = 1;
                break;

            case ButtonType.Forward:
                MobileSuperCheat.Instance.vertical = 1;
                break;

            case ButtonType.Backward:
                MobileSuperCheat.Instance.vertical = -1;
                break;

            case ButtonType.Jump:
                MobileSuperCheat.Instance.jumpPressed = true;
                break;

            case ButtonType.Sprint:
                MobileSuperCheat.Instance.sprintHeld = true;
                break;

            case ButtonType.Interact:
                MobileSuperCheat.Instance.interactPressed = true;
                break;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ReleaseButton();
    }

    void OnDisable()
    {
        ReleaseButton();
    }

    private void ReleaseButton()
    {
        if (MobileSuperCheat.Instance == null)
        {
            return;
        }
        switch (buttonType)
        {
            case ButtonType.Left:
                if (MobileSuperCheat.Instance.horizontal < 0)
                {
                    MobileSuperCheat.Instance.horizontal = 0;
                }
                break;

            case ButtonType.Right:
                if (MobileSuperCheat.Instance.horizontal > 0)
                {
                    MobileSuperCheat.Instance.horizontal = 0;
                }
                break;

            case ButtonType.Forward:
                if (MobileSuperCheat.Instance.vertical > 0)
                {
                    MobileSuperCheat.Instance.vertical = 0;
                }
                break;

            case ButtonType.Backward:
                if (MobileSuperCheat.Instance.vertical < 0)
                {
                    MobileSuperCheat.Instance.vertical = 0;
                }
                break;

            case ButtonType.Sprint:
                MobileSuperCheat.Instance.sprintHeld = false;
                break;
        }
    }
}
