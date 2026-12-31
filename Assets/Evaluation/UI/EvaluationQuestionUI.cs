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

    private static readonly string[] EnglishQuestionTexts =
    {
        "Victor fears the female creature \"might become ten thousand times more ____________ than her mate.\"",
        "Victor worries she \"might refuse to comply with a ____________ made before her creation.\"",
        "Looking at the whole passage, which fear does Victor return to again and again?",
        "Victor fears that \"a race of ____________ would be propagated upon the earth.\"",
        "What changes in Victor's thinking in this passage?",
        "Between 1814 and 1817 Mary was pregnant several times, lost her first baby, " +
            "and was pregnant again when she married Percy. Which statement best connects " +
            "this context to the passage?",
        "Where does Victor see the creature watching him?",
        "Victor calls the female \"the creature on whose future existence he depended " +
            "for happiness.\" This phrase measures her worth mainly by",
        "Victor answers the creature, \"The hour of my ____________ is past.\"",
        "The creature says, \"You are my creator, but I am your master; obey!\" " +
            "This line most clearly shows",
        "The creature says his \"feelings of affection\" were answered with ____________ and scorn.",
        "Before leaving, the creature warns, \"I shall be with you on your ____________.\"",
        "The creature cries, \"Shall each man find a wife for his bosom, and each beast " +
            "have his mate, and I be alone?\" He imagines a female companion mainly as",
        "Victor decides he will die on his wedding night. Which reading is best supported?",
        "How is Elizabeth present in this passage?",
        "Both females so far, the unfinished creature and Elizabeth, are defined by what men " +
            "decide or imagine about them. Which statement best evaluates this pattern?",
        "Clerval asks Victor to meet him at ____________ so they can travel south together.",
        "Victor says he felt \"as if a film had been taken from before my eyes.\" " +
            "The image suggests",
        "In 1815 Mary's first baby, Clara, was born premature and died after a few days, " +
            "and Mary later recorded a dream in which the baby came back to life when warmed " +
            "by the fire. How does this experience deepen Victor's feeling that he \"had " +
            "mangled the living flesh of a human being\"?",
        "Mary's mother, the feminist writer Mary Wollstonecraft, died ten days after Mary " +
            "was born. Which reading of the female creature's destruction is most thoughtful " +
            "in light of this?",
        "Victor sinks the basket in darkness, and says he felt \"as if I was about the " +
            "commission of a dreadful ____________.\"",
        "\"How mutable are our feelings, and how strange is that clinging love we have of life " +
            "even in the excess of misery!\" This line shows that",
        "A classmate argues that Victor's near-death at sea reflects Percy Shelley's drowning. " +
            "What is the main weakness in this argument?",
        "Victor is taken to Mr. ____________, a magistrate, to account for a gentleman found " +
            "murdered the night before.",
        "In what country does Victor come ashore?",
        "The townspeople judge Victor by his appearance and surround him with suspicion before " +
            "he can explain himself. Which earlier part of the novel does this scene most " +
            "clearly echo?",
        "Frankenstein was first published in 1818 without Mary's name, and some readers assumed " +
            "Percy had written it. Which interpretation draws on this fact most responsibly?",
        "Mary began Frankenstein in June 1816 during a ghost story contest suggested by " +
            "____________, and she was only ____________ years old when it was published.",
        "The 1831 third edition, the text most schools use, was revised by Mary herself, and " +
            "critics still debate whether her changes made the novel less ____________."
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
                GameLanguage.Choose(
                    $"Pregunta {question.question_number}",
                    $"Question {question.question_number}");

            txtLevel.text =
                GameLanguage.Choose(
                    $"Nivel {question.level}",
                    $"Level {question.level}");

            int localizedIndex = question.question_number - 1;
            txtQuestion.text =
                GameLanguage.IsEnglish &&
                localizedIndex < EnglishQuestionTexts.Length
                    ? EnglishQuestionTexts[localizedIndex]
                    : question.question_text;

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