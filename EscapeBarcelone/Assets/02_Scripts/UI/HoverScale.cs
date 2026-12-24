using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Agrandit doucement un bouton d'interface au survol, pour montrer qu'on peut cliquer.
/// Rien ne bouge si le bouton est grisé.
/// </summary>
[RequireComponent(typeof(Button))]
public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Taille au survol (1 = pas d'effet).")]
    [SerializeField] private float hoverScale = 1.04f;
    [Tooltip("Vitesse de l'agrandissement. Plus grand = plus rapide.")]
    [SerializeField] private float speed = 12f;

    private Button button;
    private Vector3 baseScale;
    private bool isHovered;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
    }

    // Le carnet se cache dès le clic, sans prévenir que la souris est sortie.
    private void OnDisable()
    {
        isHovered = false;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        Vector3 target = isHovered && button.interactable ? baseScale * hoverScale : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;
}
