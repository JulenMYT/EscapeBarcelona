using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Sur la fenêtre d'une molette : on la tourne avec la molette de la souris ou en glissant.</summary>
public class LetterWheelDrag : MonoBehaviour, IScrollHandler, IInitializePotentialDragHandler, IDragHandler
{
    [SerializeField] private LetterWheel wheel;

    // Distance glissée pas encore convertie en lettres.
    private float pending;

    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y > 0f)
            wheel.PreviousLetter();
        else if (eventData.scrollDelta.y < 0f)
            wheel.NextLetter();
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
        pending = 0f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        RectTransform rect = (RectTransform)transform;
        Camera cam = eventData.pressEventCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, cam, out Vector2 current) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position - eventData.delta, cam, out Vector2 previous))
            return;

        pending += (current.y - previous.y) / wheel.LetterSpacing;

        // Vers le haut : la lettre suivante arrive par le bas.
        for (; pending >= 1f; pending -= 1f)
            wheel.NextLetter();

        for (; pending <= -1f; pending += 1f)
            wheel.PreviousLetter();
    }
}
