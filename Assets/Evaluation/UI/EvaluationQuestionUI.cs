using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// ======================================================
// ReadIt - Evaluation
// Presentación y selección de respuestas de una pregunta.
// ======================================================

[DisallowMultipleComponent]
public class EvaluationQuestionUI : MonoBehaviour
{
    // ==================================================
    // INSPECTOR REFERENCES
    // ==================================================

    [Header("Question Texts")]

    [SerializeField]
    private TMP_Text txtQuestionNumber;

    [SerializeField]
    private TMP_Text txtLevel;

    [SerializeField]
    private TMP_Text txtQuestion;


    [Header("Option Texts - A, B, C, D")]

    [SerializeField]
    private TMP_Text[] optionTexts = new TMP_Text[4];


    [Header("Option Toggles - A, B, C, D")]

    [SerializeField]
    private Toggle[] optionToggles = new Toggle[4];


    [Header("Toggle Group")]

    [SerializeField]
    private ToggleGroup toggleGroup;


    // ==================================================
    // CONSTANTS
    // ==================================================

    private const int OptionCount = 4;

    private static readonly string[] OptionIds =
    {
        "A",
        "B",
        "C",
        "D"
    };


    // ==================================================
    // INTERNAL STATE
    // ==================================================

    private bool initialized;

    private bool suppressEvents;

    private bool interactionEnabled;

    private int questionNumber;

    private string selectedOption;

    private UnityAction<bool>[] toggleListeners;


    // ==================================================
    // PUBLIC PROPERTIES
    // ==================================================

    public bool IsInitialized => initialized;

    public int QuestionNumber => questionNumber;

    public string SelectedOption => selectedOption;

    public bool HasQuestion => questionNumber > 0;


    // ==================================================
    // EVENTS
    // ==================================================

    /// <summary>
    /// Notifica un cambio en la respuesta seleccionada.
    ///
    /// int: número de pregunta.
    /// string: opción A, B, C, D o null.
    /// </summary>
    public event Action<int, string> AnswerChanged;


    // ==================================================
    // INITIALIZATION
    // ==================================================

    /// <summary>
    /// Valida las referencias y registra los eventos.
    /// Puede ejecutarse aunque la página esté inactiva.
    /// </summary>
    public bool Initialize()
    {
        if (initialized)
            return true;

        if (!ValidateReferences())
            return false;

        toggleGroup.allowSwitchOff = true;

        // Evitar interpretar los valores iniciales
        // del Inspector como respuestas del estudiante.
        suppressEvents = true;

        toggleGroup.SetAllTogglesOff(false);

        for (int i = 0; i < OptionCount; i++)
        {
            optionToggles[i].SetIsOnWithoutNotify(false);
            optionToggles[i].interactable = false;
        }

        suppressEvents = false;

        // Registrar una única vez los eventos.
        toggleListeners =
            new UnityAction<bool>[OptionCount];

        for (int i = 0; i < OptionCount; i++)
        {
            int optionIndex = i;

            toggleListeners[i] = isOn =>
                HandleToggleChanged(optionIndex, isOn);

            optionToggles[i].onValueChanged.AddListener(
                toggleListeners[i]);
        }

        initialized = true;

        ClearQuestion();

        return true;
    }


    // ==================================================
    // REFERENCE VALIDATION
    // ==================================================

    private bool ValidateReferences()
    {
        if (txtQuestionNumber == null ||
            txtLevel == null ||
            txtQuestion == null ||
            toggleGroup == null)
        {
            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "Faltan referencias principales.",
                this);

            return false;
        }

        if (optionTexts == null ||
            optionTexts.Length != OptionCount ||
            optionToggles == null ||
            optionToggles.Length != OptionCount)
        {
            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "Se necesitan exactamente cuatro textos " +
                "y cuatro Toggles.",
                this);

            return false;
        }

        if (toggleGroup.gameObject != gameObject ||
            !BelongsToPage(txtQuestionNumber) ||
            !BelongsToPage(txtLevel) ||
            !BelongsToPage(txtQuestion))
        {
            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "Las referencias deben pertenecer " +
                "a la página actual.",
                this);

            return false;
        }

        if (txtQuestionNumber == txtLevel ||
            txtQuestionNumber == txtQuestion ||
            txtLevel == txtQuestion)
        {
            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "Los textos principales están duplicados.",
                this);

            return false;
        }

        for (int i = 0; i < OptionCount; i++)
        {
            if (optionTexts[i] == null ||
                optionToggles[i] == null)
            {
                Debug.LogError(
                    $"[EvaluationQuestionUI] " +
                    $"Faltan referencias de la opción " +
                    $"{OptionIds[i]}.",
                    this);

                return false;
            }

            if (!BelongsToPage(optionTexts[i]) ||
                !BelongsToPage(optionToggles[i]) ||
                optionToggles[i].group != toggleGroup)
            {
                Debug.LogError(
                    $"[EvaluationQuestionUI] " +
                    $"La opción {OptionIds[i]} pertenece " +
                    $"a un grupo o página incorrectos.",
                    this);

                return false;
            }

            if (!optionTexts[i].transform.IsChildOf(
                    optionToggles[i].transform))
            {
                Debug.LogError(
                    $"[EvaluationQuestionUI] " +
                    $"El texto de la opción {OptionIds[i]} " +
                    $"no pertenece a su Toggle.",
                    this);

                return false;
            }

            if (optionTexts[i] == txtQuestionNumber ||
                optionTexts[i] == txtLevel ||
                optionTexts[i] == txtQuestion)
            {
                Debug.LogError(
                    "[EvaluationQuestionUI] " +
                    "Una opción utiliza un texto principal.",
                    this);

                return false;
            }

            for (int j = 0; j < i; j++)
            {
                if (optionToggles[i] == optionToggles[j] ||
                    optionTexts[i] == optionTexts[j])
                {
                    Debug.LogError(
                        "[EvaluationQuestionUI] " +
                        "Existen referencias duplicadas.",
                        this);

                    return false;
                }
            }
        }

        return true;
    }

    private bool BelongsToPage(Component component)
    {
        return component != null &&
               component.transform.IsChildOf(transform);
    }


    // ==================================================
    // SHOW QUESTION
    // ==================================================

    /// <summary>
    /// Muestra una pregunta y restaura su respuesta.
    /// No genera notificaciones de AnswerChanged.
    /// </summary>
    public bool ShowQuestion(
        EvaluationQuestionData question,
        string savedOption)
    {
        if (!Initialize())
            return false;

        // Validate the complete question before rendering.
        if (!TryPrepareOptions(
                question,
                out string[] preparedOptions))
        {
            ClearQuestion();

            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "Los datos de la pregunta no son válidos.",
                this);

            return false;
        }

        if (savedOption != null &&
            GetOptionIndex(savedOption) < 0)
        {
            ClearQuestion();

            Debug.LogError(
                "[EvaluationQuestionUI] " +
                "La respuesta guardada no es válida.",
                this);

            return false;
        }

        suppressEvents = true;

        try
        {
            interactionEnabled = false;

            ApplyInteractable(false);

            // Clear the previous selection.
            ResetToggleSelection();

            // Store only the currently displayed question.
            questionNumber = question.question_number;

            selectedOption = savedOption;

            // Display question texts.
            txtQuestionNumber.text =
                $"Pregunta {question.question_number}";

            txtLevel.text =
                $"Nivel {question.level}";

            txtQuestion.text =
                question.question_text;

            // Display options in fixed A-D order.
            for (int i = 0; i < OptionCount; i++)
            {
                optionTexts[i].text =
                    $"{OptionIds[i]}. {preparedOptions[i]}";
            }

            // Restore the saved answer without callbacks.
            int selectedIndex =
                GetOptionIndex(savedOption);

            if (selectedIndex >= 0)
            {
                optionToggles[selectedIndex]
                    .SetIsOnWithoutNotify(true);
            }

            // The parent controller decides whether
            // interaction should be enabled.
        }
        finally
        {
            suppressEvents = false;
        }

        return true;
    }


    // ==================================================
    // QUESTION VALIDATION
    // ==================================================

    private static bool TryPrepareOptions(
        EvaluationQuestionData question,
        out string[] preparedOptions)
    {
        preparedOptions = null;

        if (question == null ||
            question.question_number < 1 ||
            question.level < 1 ||
            question.level > 3 ||
            string.IsNullOrWhiteSpace(
                question.question_text) ||
            question.options == null ||
            question.options.Length != OptionCount)
        {
            return false;
        }

        var orderedOptions = new string[OptionCount];

        foreach (EvaluationOptionData option
                 in question.options)
        {
            if (option == null ||
                string.IsNullOrWhiteSpace(option.text))
            {
                return false;
            }

            int index = GetOptionIndex(option.id);

            if (index < 0 ||
                orderedOptions[index] != null)
            {
                return false;
            }

            orderedOptions[index] = option.text;
        }

        for (int i = 0; i < OptionCount; i++)
        {
            if (orderedOptions[i] == null)
                return false;
        }

        preparedOptions = orderedOptions;

        return true;
    }

    private static int GetOptionIndex(string optionId)
    {
        switch (optionId)
        {
            case "A":
                return 0;

            case "B":
                return 1;

            case "C":
                return 2;

            case "D":
                return 3;

            default:
                return -1;
        }
    }


    // ==================================================
    // TOGGLE EVENTS
    // ==================================================

    private void HandleToggleChanged(
        int optionIndex,
        bool isOn)
    {
        if (!initialized ||
            suppressEvents ||
            !interactionEnabled ||
            !HasQuestion ||
            !isActiveAndEnabled)
        {
            return;
        }

        if (optionIndex < 0 ||
            optionIndex >= OptionCount)
        {
            return;
        }

        // When a new Toggle is selected, Unity may first
        // notify that the previous Toggle was deselected.
        //
        // Read the complete group instead of treating
        // every false event as an unanswered question.
        int activeIndex = -1;

        for (int i = 0; i < OptionCount; i++)
        {
            if (!optionToggles[i].isOn)
                continue;

            if (activeIndex >= 0)
            {
                // Defensive recovery for an invalid
                // multiple-selection state.
                RestoreCurrentSelection();

                return;
            }

            activeIndex = i;
        }

        string newSelection = activeIndex >= 0
            ? OptionIds[activeIndex]
            : null;

        // Ignore repeated notifications.
        if (string.Equals(
                selectedOption,
                newSelection,
                StringComparison.Ordinal))
        {
            return;
        }

        selectedOption = newSelection;

        AnswerChanged?.Invoke(
            questionNumber,
            selectedOption);
    }


    // ==================================================
    // SELECTION HELPERS
    // ==================================================

    private void ResetToggleSelection()
    {
        toggleGroup.SetAllTogglesOff(false);

        for (int i = 0; i < OptionCount; i++)
        {
            optionToggles[i]
                .SetIsOnWithoutNotify(false);
        }
    }

    private void RestoreCurrentSelection()
    {
        suppressEvents = true;

        try
        {
            ResetToggleSelection();

            int index = GetOptionIndex(selectedOption);

            if (index >= 0)
            {
                optionToggles[index]
                    .SetIsOnWithoutNotify(true);
            }
        }
        finally
        {
            suppressEvents = false;
        }
    }


    // ==================================================
    // INTERACTION
    // ==================================================

    /// <summary>
    /// Enables or disables the answer controls.
    /// </summary>
    public void SetInteractable(bool value)
    {
        if (!Initialize())
            return;

        interactionEnabled =
            value && HasQuestion;

        ApplyInteractable(interactionEnabled);
    }

    private void ApplyInteractable(bool value)
    {
        for (int i = 0; i < OptionCount; i++)
        {
            optionToggles[i].interactable = value;
        }
    }


    // ==================================================
    // CLEAR QUESTION
    // ==================================================

    /// <summary>
    /// Clears the displayed question without
    /// notifying changes to the stored answers.
    /// </summary>
    public void ClearQuestion()
    {
        if (!initialized)
            return;

        suppressEvents = true;

        try
        {
            interactionEnabled = false;

            questionNumber = 0;

            selectedOption = null;

            ApplyInteractable(false);

            ResetToggleSelection();

            txtQuestionNumber.text = string.Empty;
            txtLevel.text = string.Empty;
            txtQuestion.text = string.Empty;

            for (int i = 0; i < OptionCount; i++)
            {
                optionTexts[i].text = string.Empty;
            }
        }
        finally
        {
            suppressEvents = false;
        }
    }


    // ==================================================
    // CLEANUP
    // ==================================================

    private void OnDestroy()
    {
        if (toggleListeners != null &&
            optionToggles != null)
        {
            int count = Mathf.Min(
                toggleListeners.Length,
                optionToggles.Length);

            for (int i = 0; i < count; i++)
            {
                if (optionToggles[i] != null &&
                    toggleListeners[i] != null)
                {
                    optionToggles[i]
                        .onValueChanged.RemoveListener(
                            toggleListeners[i]);
                }
            }
        }

        AnswerChanged = null;

        initialized = false;
    }
}