using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le carré de nombres de la Sagrada Familia : la solution.
/// </summary>
[CreateAssetMenu(fileName = "MagicSquareData", menuName = "MiniGames/MagicSquare")]
public class MagicSquareData : ScriptableObject
{
    [Tooltip("La solution, ligne par ligne, de gauche à droite et de haut en bas.")]
    [SerializeField] private int[] solution = new int[16];

    public IReadOnlyList<int> Solution => solution;
}
