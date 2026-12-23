using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Une pierre numérotée du carré. Le joueur la glisse du sol vers une case ;
/// lâchée ailleurs, elle retourne à sa place au sol.
/// Tout est en positions locales : le gros plan peut encore être en train de zoomer.
/// </summary>
public class MagicStone : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    private const int DragOrderOffset = 4;

    [SerializeField] private int number;

    [Tooltip("Pierre encore au mur : elle ne bouge pas.")]
    [SerializeField] private bool isFixed;

    [SerializeField] private MagicSquareGame game;

    [Tooltip("La face de la pierre, celle qui change de couleur.")]
    [SerializeField] private SpriteRenderer face;

    [SerializeField] private float moveDuration = 0.15f;

    private Vector3 homePosition;
    private Quaternion homeRotation;
    private Color baseColor;
    private Vector3 dragOffset;
    private Renderer[] renderers;
    private Coroutine moveRoutine;
    private bool isDragging;

    public int Number => number;
    public bool IsFixed => isFixed;

    private void Awake()
    {
        homePosition = transform.localPosition;
        homeRotation = transform.localRotation;
        baseColor = face.color;
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    // Gros plan fermé pendant qu'on tient la pierre : elle retourne au sol.
    private void OnDisable()
    {
        moveRoutine = null;

        if (isDragging)
        {
            StopDragging();
            game.ReleaseStone(this, homePosition, false);
        }

        SnapToTarget();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || isFixed || !game.CanPlay(gameObject))
            return;

        isDragging = true;
        StopMoving();
        OffsetOrder(DragOrderOffset);
        transform.localRotation = Quaternion.identity;
        dragOffset = transform.localPosition - ToLocal(eventData);
        game.TakeStone(this);
    }

    // Le glissement commence tout de suite, sans le petit seuil de l'EventSystem.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
            transform.localPosition = ToLocal(eventData) + dragOffset;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        StopDragging();
        game.ReleaseStone(this, transform.localPosition, true);
    }

    private void StopDragging()
    {
        isDragging = false;
        OffsetOrder(-DragOrderOffset);
    }

    // ───────────────────────── Déplacements ─────────────────────────

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private bool hasTarget;

    public void MoveHome() => MoveTo(homePosition, homeRotation);

    public void MoveToSlot(Vector3 localPosition) => MoveTo(localPosition, Quaternion.identity);

    private void MoveTo(Vector3 position, Quaternion rotation)
    {
        targetPosition = position;
        targetRotation = rotation;
        hasTarget = true;
        StopMoving();

        if (isActiveAndEnabled)
            moveRoutine = StartCoroutine(MoveRoutine());
        else
            SnapToTarget();
    }

    private IEnumerator MoveRoutine()
    {
        Vector3 startPosition = transform.localPosition;
        Quaternion startRotation = transform.localRotation;

        for (float time = 0f; time < moveDuration; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / moveDuration);
            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
            transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
            yield return null;
        }

        moveRoutine = null;
        SnapToTarget();
    }

    private void StopMoving()
    {
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        moveRoutine = null;
    }

    private void SnapToTarget()
    {
        if (!hasTarget)
            return;

        transform.localPosition = targetPosition;
        transform.localRotation = targetRotation;
    }

    // ───────────────────────── Affichage ─────────────────────────

    public void Tint(Color color, float amount)
    {
        face.color = Color.Lerp(baseColor, color, amount);
    }

    private void OffsetOrder(int offset)
    {
        foreach (Renderer r in renderers)
            r.sortingOrder += offset;
    }

    private Vector3 ToLocal(PointerEventData eventData)
    {
        Camera cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;

        Vector3 local = transform.parent.InverseTransformPoint(cam.ScreenToWorldPoint(eventData.position));
        local.z = transform.localPosition.z;

        return local;
    }
}
