using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CombatOverlayButton2D : MonoBehaviour
{
    // Mientras haya una pantalla (por ejemplo los creditos) que deba bloquear
    // la interaccion, los botones del HUD dejan de responder.
    public static bool suspended;

    public bool ignoreSuspension;

    private RectTransform buttonRect;
    private Image buttonImage;
    private Action onClick;
    private Color normalColor;
    private bool wasHovered;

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

        if (suspended && !ignoreSuspension)
        {
            buttonImage.color = normalColor;
            wasHovered = false;
            return;
        }

        bool isHovered = RectTransformUtility.RectangleContainsScreenPoint(
            buttonRect,
            mouse.position.ReadValue(),
            null);
        buttonImage.color = isHovered
            ? new Color(0.06f, 0.27f, 0.11f, 1f)
            : normalColor;

        if (isHovered && !wasHovered)
        {
            GameAudio.PlayUiSfx(GameAudio.UiHover, 0.55f);
        }

        wasHovered = isHovered;

        if (isHovered && mouse.leftButton.wasPressedThisFrame)
        {
            if (onClick == null)
            {
                Debug.LogError("El botón del resultado no tiene una acción asignada.", this);
                return;
            }

            GameAudio.PlayUiSfx(GameAudio.UiClick, 0.8f);
            onClick();
        }
    }
}
