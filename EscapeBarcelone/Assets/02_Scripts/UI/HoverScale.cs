using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Montre qu'on peut cliquer sur un élément d'interface : il pulse doucement tant que le
/// joueur ne l'a jamais ouvert, et grossit au survol. Rien ne bouge si le bouton est grisé.
/// </summary>
[RequireComponent(typeof(Button))]
public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Taille au survol (1 = pas d'effet).")]
    [SerializeField] private float hoverScale = 1.05f;
    [Tooltip("Vitesse de l'agrandissement. Plus grand = plus rapide.")]
    [SerializeField] private float speed = 12f;

    [Header("Avant le premier clic")]
    [Tooltip("Taille maximale de la pulsation (1 = pas de pulsation).")]
    [SerializeField] private float pulseScale = 1.025f;
    [Tooltip("Durée d'une pulsation (secondes). Plus grand = plus lent.")]
    [SerializeField] private float pulseDuration = 1.8f;

    private Button button;
    private Vector3 baseScale;
    private bool isHovered;
    private bool wasClicked;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        button.onClick.AddListener(() => wasClicked = true);
    }

    // Le carnet se cache dès le clic, sans prévenir que la souris est sortie.
    private void OnDisable()
    {
        isHovered = false;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        Vector3 target = baseScale * TargetScale();
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }

    private float TargetScale()
    {
        if (!button.interactable)
            return 1f;

        if (isHovered)
            return hoverScale;

        if (wasClicked)
            return 1f;

        float wave = (1f - Mathf.Cos(Time.unscaledTime / pulseDuration * Mathf.PI * 2f)) * 0.5f;
        return Mathf.Lerp(1f, pulseScale, wave);
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;
}
