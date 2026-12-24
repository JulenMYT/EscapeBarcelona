using UnityEngine;

public class CSE_Wait : CutsceneElementBase
{
    public override string Summary => $"Attendre {duration:0.##} s";

    public override void Execute()
    {
        StartCoroutine(WaitAndAdvance());
    }
}
