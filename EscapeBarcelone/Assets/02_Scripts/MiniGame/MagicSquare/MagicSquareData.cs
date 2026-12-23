using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le carré de nombres de la Sagrada Familia : la solution, et le nom des nombres en espagnol.
/// </summary>
[CreateAssetMenu(fileName = "MagicSquareData", menuName = "MiniGames/MagicSquare")]
public class MagicSquareData : ScriptableObject
{
    [Serializable]
    public class NumberName
    {
        public int number;
        public string spanish;
    }

    [Tooltip("La solution, ligne par ligne, de gauche à droite et de haut en bas.")]
    [SerializeField] private int[] solution = new int[16];

    [Tooltip("Nom affiché quand le joueur prend une pierre (ex. 14 : catorce).")]
    [SerializeField] private List<NumberName> names = new();

    public IReadOnlyList<int> Solution => solution;

    public string GetName(int number)
    {
        NumberName entry = names.Find(n => n.number == number);
        return entry != null ? entry.spanish : string.Empty;
    }
}
