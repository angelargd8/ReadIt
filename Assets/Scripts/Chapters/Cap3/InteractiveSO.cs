using UnityEngine;

[CreateAssetMenu(
    fileName = "Interactive",
    menuName = "ReadIt/Interactive"
)]
public class InteractiveSO : ScriptableObject
{
    [Header("Informacion general")]
    [SerializeField] private string narratorName;
    [SerializeField] private string englishObjectName;

    [Tooltip("Sonido opcional al tocar el objeto durante la exploración.")]
    [SerializeField] private AudioClip touchSound;

    [Header("Observar")]
    [SerializeField] private bool canObserve;

    [SerializeField, TextArea(3, 10)]
    private string observeText;

    [SerializeField, TextArea(3, 10)]
    private string englishObserveText;

    [SerializeField]
    private InteractionAction observeAction;

    [SerializeField]
    private DialogueSO observeDialogue;

    [Header("Usar")]
    [SerializeField] private bool canUse;

    [SerializeField]
    private string useLabel = "Usar";

    [SerializeField]
    private string englishUseLabel = "Use";

    [SerializeField, TextArea(3, 10)]
    private string useText;

    [SerializeField, TextArea(3, 10)]
    private string englishUseText;

    [SerializeField]
    private InteractionAction useAction;

    [SerializeField]
    private DialogueSO useDialogue;

    // Informacion general
    public string ObjectName =>
        GameLanguage.IsEnglish && !string.IsNullOrWhiteSpace(englishObjectName)
            ? englishObjectName
            : narratorName;

    public void PlayTouchSound(GameObject sceneRoot)
    {
        if (touchSound == null) return;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(touchSound);
            return;
        }

        // Al probar la escena directamente, Bootstrap no aporta su AudioManager.
        if (!sceneRoot.TryGetComponent<AudioSource>(out var source))
            source = sceneRoot.AddComponent<AudioSource>();
        source.PlayOneShot(touchSound);
    }

    // Observar
    public bool CanObserve => canObserve;
    public string ObserveText =>
        GameLanguage.IsEnglish && !string.IsNullOrWhiteSpace(englishObserveText)
            ? englishObserveText
            : observeText;
    public InteractionAction ObserveAction => observeAction;
    public DialogueSO ObserveDialogue => observeDialogue;

    // Usar
    public bool CanUse => canUse;
    public string UseText =>
        GameLanguage.IsEnglish && !string.IsNullOrWhiteSpace(englishUseText)
            ? englishUseText
            : useText;
    public InteractionAction UseAction => useAction;
    public DialogueSO UseDialogue => useDialogue;

    [Tooltip("Escena que se abre al terminar el diálogo. Vacío vuelve a la escena de origen.")]
    [SerializeField] private string sceneAfterDialogue;

    public string SceneAfterDialogue => sceneAfterDialogue;

    public string UseLabel =>
        GameLanguage.IsEnglish
            ? string.IsNullOrWhiteSpace(englishUseLabel) ? "Use" : englishUseLabel
            : string.IsNullOrWhiteSpace(useLabel) ? "Usar" : useLabel;

    // Validaciones
    public bool HasObservation =>
        canObserve && IsValidInteraction(
            observeText,
            observeAction,
            observeDialogue
        );

    public bool HasUse =>
        canUse && IsValidInteraction(
            useText,
            useAction,
            useDialogue
        );

    private bool IsValidInteraction(
        string text,
        InteractionAction action,
        DialogueSO dialogue)
    {
        switch (action)
        {
            case InteractionAction.ShowText:
                return !string.IsNullOrWhiteSpace(text);

            case InteractionAction.StartDialogue:
                return dialogue != null && dialogue.HasPages;

            case InteractionAction.OpenBook:
            case InteractionAction.AdvanceStory:
                return true;

            default:
                return false;
        }
    }
}
