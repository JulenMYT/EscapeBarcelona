using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Bouton maintenu : répète son clic jusqu'au relâchement.</summary>
[RequireComponent(typeof(Button))]
public class HoldToRepeat : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float delay = 0.35f;
    [SerializeField] private float interval = 0.09f;

    private Button button;
    private PointerEventData press;
    private float nextTime;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnDisable()
    {
        press = null;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        press = eventData;
        nextTime = Time.unscaledTime + delay;
    }

    public void OnPointerUp(PointerEventData eventData) => press = null;

    public void OnPointerExit(PointerEventData eventData) => press = null;

    private void Update()
    {
        if (press == null || Time.unscaledTime < nextTime)
            return;

        // Le relâchement ne doit pas compter comme un clic de plus.
        press.eligibleForClick = false;
        nextTime = Time.unscaledTime + interval;
        button.onClick.Invoke();
    }
}
