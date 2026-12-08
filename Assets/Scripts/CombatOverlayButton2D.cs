using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CombatOverlayButton2D : MonoBehaviour
{
    private RectTransform buttonRect;
    private Image buttonImage;
    private Action onClick;
    private Color normalColor;

    public void Initialize(Action clickAction, Image image)
    {
        onClick = clickAction;
        buttonImage = image;
        buttonRect = GetComponent<RectTransform>();
        normalColor = buttonImage.color;
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || buttonRect == null || buttonImage == null)
        {
            return;
        }

        bool isHovered = RectTransformUtility.RectangleContainsScreenPoint(
            buttonRect,
            mouse.position.ReadValue(),
            null);
        buttonImage.color = isHovered
            ? new Color(0.06f, 0.27f, 0.11f, 1f)
            : normalColor;

        if (isHovered && mouse.leftButton.wasPressedThisFrame)
        {
            if (onClick == null)
            {
                Debug.LogError("El botón del resultado no tiene una acción asignada.", this);
                return;
            }

            onClick();
        }
    }
}
