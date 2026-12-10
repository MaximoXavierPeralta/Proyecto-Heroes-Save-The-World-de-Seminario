using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Reproduce el sonido de interfaz al pasar por encima y al pulsar un botón.
/// </summary>
public class UiButtonSound2D : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        GameAudio.PlayUiSfx(GameAudio.UiHover, 0.55f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        GameAudio.PlayUiSfx(GameAudio.UiClick, 0.8f);
    }
}
