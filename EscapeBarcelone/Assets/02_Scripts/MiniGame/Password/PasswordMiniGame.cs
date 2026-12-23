using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PasswordMiniGame : MiniGame
{
    [SerializeField] private Transform layoutGroup;
    [SerializeField] private LetterWheel prefab;
    [SerializeField] private string password = "ZELDA";

    [Header("Réussite")]
    [Tooltip("Lueur du coffre ouvert (éteinte au départ).")]
    [SerializeField] private Light2D openGlow;
    [SerializeField] private float glowIntensity = 1.6f;
    [SerializeField] private float shakeDistance = 0.05f;

    private LetterWheel[] wheels;
    private Vector3 restPosition;

#if UNITY_EDITOR
    // Prévient dans l'inspecteur si le mot de passe contient un caractère absent des roues
    // (espace, accent, chiffre…) : le mini-jeu serait alors impossible à résoudre.
    private void OnValidate()
    {
        foreach (char c in password)
        {
            if (LetterWheel.Alphabet.IndexOf(char.ToUpperInvariant(c)) < 0)
            {
                UnityEngine.Debug.LogWarning($"PasswordMiniGame : le caractère « {c} » du mot de passe « {password} » n'existe pas sur les roues, le mini-jeu est impossible.", this);
                return;
            }
        }
    }
#endif

    private void Awake()
    {
        restPosition = transform.localPosition;
        SetGlow(0f);
        CreateWheels();
    }

    private void OnDestroy()
    {
        if (wheels == null)
            return;

        foreach (LetterWheel wheel in wheels)
        {
            if (wheel != null)
                wheel.OnLetterChanged -= CheckCompletion;
        }
    }

    private void CreateWheels()
    {
        wheels = new LetterWheel[password.Length];

        for (int i = 0; i < password.Length; i++)
        {
            wheels[i] = Instantiate(prefab, layoutGroup);
            wheels[i].OnLetterChanged += CheckCompletion;
        }
    }

    private void CheckCompletion()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i].Letter != char.ToUpperInvariant(password[i]))
                return;
        }

        CompleteGame();
    }

    private void CompleteGame()
    {
        ApplyCompletedState();
        TriggerGameCompleted();
    }

    protected override void SolveMiniGame()
    {
        for (int i = 0; i < wheels.Length; i++)
            wheels[i].SetLetter(password[i]);

        ApplyCompletedState();
        ShowSolved();
    }

    private void ApplyCompletedState()
    {
        foreach (LetterWheel wheel in wheels)
            wheel.SetInteractable(false);
    }

    /// <summary>Molettes illuminées une à une, puis le coffre tremble. L'ouverture vient juste après.</summary>
    public IEnumerator PlaySuccess()
    {
        // La dernière molette finit de rouler.
        yield return new WaitForSecondsRealtime(0.3f);

        foreach (LetterWheel wheel in wheels)
        {
            StartCoroutine(wheel.PlaySolved(0.25f));
            yield return new WaitForSecondsRealtime(0.08f);
        }

        yield return new WaitForSecondsRealtime(0.3f);

        const float shakeDuration = 0.45f;

        for (float time = 0f; time < shakeDuration; time += Time.unscaledDeltaTime)
        {
            float strength = shakeDistance * (1f - time / shakeDuration);
            transform.localPosition = restPosition + new Vector3(Mathf.Sin(time * 70f), Mathf.Sin(time * 53f) * 0.4f) * strength;
            yield return null;
        }

        transform.localPosition = restPosition;
        StartCoroutine(FadeInGlow(1.5f));
    }

    private IEnumerator FadeInGlow(float duration)
    {
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            SetGlow(glowIntensity * time / duration);
            yield return null;
        }

        SetGlow(glowIntensity);
    }

    /// <summary>État final, sans animation.</summary>
    public void ShowSolved()
    {
        transform.localPosition = restPosition;
        SetGlow(glowIntensity);

        foreach (LetterWheel wheel in wheels)
            wheel.ShowSolved();
    }

    private void SetGlow(float intensity)
    {
        if (openGlow != null)
            openGlow.intensity = intensity;
    }
}
