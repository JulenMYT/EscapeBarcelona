using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class WordHuntCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler
{
    public event Action<Vector2Int> PointerDown;
    public event Action<Vector2Int> PointerEnter;

    [SerializeField] private TMP_Text letterText;

    public Vector2 Position => transform.position;

    public char Letter { get; private set; }

    public Color LetterColor
    {
        set => letterText.color = value;
    }

    /// <summary>Taille de la lettre seule : la case garde sa zone de clic pendant les animations.</summary>
    public float LetterScale
    {
        set => letterText.transform.localScale = Vector3.one * value;
    }

    private Vector2Int position;

    public void Setup(Vector2Int position, char letter)
    {
        this.position = position;
        Letter = letter;
        letterText.text = letter.ToString();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        PointerDown?.Invoke(position);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        PointerEnter?.Invoke(position);
    }
}