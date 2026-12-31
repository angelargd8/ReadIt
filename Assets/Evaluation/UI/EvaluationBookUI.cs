using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ======================================================
// ReadIt - Evaluation
// Administración de la interfaz visual de la evaluación.
// ======================================================

[DisallowMultipleComponent]
public class EvaluationBookUI : MonoBehaviour
{
    private static readonly Dictionary<string, string> EnglishStaticLabels =
        new Dictionary<string, string>
        {
            { "Instrucciones", "Instructions" },
            { "Evaluación finalizada", "Assessment complete" },
            { "Regresar", "Back" },
            { "Regresar menu principal", "Return to main menu" },
            { "Intentar Nuevamente", "Try again" },
            { "Finalizar evaluación", "Submit assessment" },
            { "¿Salir de la evaluación?", "Leave the assessment?" },
            {
                "Debes responder todas las preguntas antes de finalizar la evaluación.",
                "Answer all questions before submitting the assessment."
            },
            {
                "Evaluación registrada correctamente.",
                "Assessment submitted successfully."
            }
        };

    // ==================================================
    // PANELS
    // ==================================================

    [Header("Main Panels")]
    [SerializeField] private GameObject panelLoading;
    [SerializeField] private GameObject panelIntroduction;
    [SerializeField] private GameObject panelEvaluation;
    [SerializeField] private GameObject panelSubmitting;
    [SerializeField] private GameObject panelResult;
    [SerializeField] private GameObject panelUnavailable;
    [SerializeField] private GameObject panelError;
    [SerializeField] private GameObject panelExitConfirmation;


    // ==================================================
    // LOADING AND SUBMITTING
    // ==================================================

    [Header("Loading")]
    [SerializeField] private TMP_Text txtLoadingMessage;

    [Header("Submitting")]
    [SerializeField] private TMP_Text txtSubmittingMessage;


    // ==================================================
    // INTRODUCTION
    // ==================================================

    [Header("Introduction")]
    [SerializeField] private TMP_Text txtTitle;
    [SerializeField] private TMP_Text txtDescription;
    [SerializeField] private TMP_Text txtInstructions;
    [SerializeField] private TMP_Text txtTotalQuestions;
    [SerializeField] private TMP_Text txtAttempts;

    [SerializeField] private Button btnStartEvaluation;
    [SerializeField] private Button btnReturn;


    // ==================================================
    // QUESTION PAGES
    // ==================================================

    [Header("Question Pages")]
    [SerializeField] private EvaluationQuestionUI leftQuestionPage;
    [SerializeField] private EvaluationQuestionUI rightQuestionPage;


    // ==================================================
    // NAVIGATION
    // ==================================================

    [Header("Navigation")]
    [SerializeField] private Button btnPrevious;
    [SerializeField] private Button btnNext;
    [SerializeField] private Button btnExit;
    [SerializeField] private TMP_Text txtProgress;


    // ==================================================
    // FINISH
    // ==================================================

    [Header("Finish")]
    [SerializeField] private GameObject panelFinish;
    [SerializeField] private TMP_Text txtFinishProgress;
    [SerializeField] private TMP_Text txtFinishMessage;
    [SerializeField] private Button btnFinish;


    // ==================================================
    // RESULT
    // ==================================================

    [Header("Result")]
    [SerializeField] private TMP_Text txtResultEvaluation;
    [SerializeField] private TMP_Text txtScore;
    [SerializeField] private TMP_Text txtPercentage;
    [SerializeField] private TMP_Text txtAttemptNumber;
    [SerializeField] private TMP_Text txtSavedConfirmation;

    [SerializeField] private Button btnReturnToHub;


    // ==================================================
    // UNAVAILABLE
    // ==================================================

    [Header("Unavailable")]
    [SerializeField] private TMP_Text txtUnavailableMessage;
    [SerializeField] private TMP_Text txtUnavailableAttempts;

    [SerializeField] private Button btnUnavailableReturn;


    // ==================================================
    // ERROR
    // ==================================================

    [Header("Error")]
    [SerializeField] private TMP_Text txtErrorMessage;

    [SerializeField] private Button btnRetry;
    [SerializeField] private Button btnErrorReturn;


    // ==================================================
    // EXIT CONFIRMATION
    // ==================================================

    [Header("Exit Confirmation")]
    [SerializeField] private TMP_Text txtExitMessage;
    [SerializeField] private TMP_Text txtCancelExitLabel;

    [SerializeField] private Button btnCancelExit;
    [SerializeField] private Button btnConfirmExit;


    // ==================================================
    // INTERNAL STATE
    // ==================================================

    private bool initialized;

    private bool interactionEnabled;

    private bool exitConfirmationOpen;

    private bool retryAllowed;

    private bool spreadReady;

    private bool introductionReady;

    private bool resultReady;

    private int currentView;

    private int totalViews;

    private int totalQuestions;

    private int answeredQuestions;

    private EvaluationState currentState =
        EvaluationState.Loading;

    private GameObject[] mainPanels;

    private Button[] controlButtons;

    private readonly List<ButtonBinding> buttonBindings =
        new List<ButtonBinding>();

    private sealed class ButtonBinding
    {
        public Button Button;
        public UnityAction Listener;
    }


    // ==================================================
    // PUBLIC PROPERTIES
    // ==================================================

    public bool IsInitialized => initialized;

    public bool IsExitConfirmationOpen =>
        exitConfirmationOpen;

    public EvaluationState CurrentState =>
        currentState;


    // ==================================================
    // PUBLIC EVENTS
    // ==================================================

    public event Action StartRequested;

    public event Action PreviousRequested;

    public event Action NextRequested;

    public event Action FinishRequested;

    public event Action ExitRequested;

    public event Action ReturnRequested;

    public event Action RetryRequested;

    public event Action CancelExitRequested;

    public event Action ConfirmExitRequested;

    public event Action<int, string> AnswerChanged;


    // ==================================================
    // INITIALIZATION
    // ==================================================

    /// <summary>
    /// Validates references and initializes the UI.
    /// Must be called explicitly by EvaluationManager.
    /// </summary>
    public bool Initialize()
    {
        if (initialized)
            return true;

        if (!ValidateReferences())
            return false;

        if (!leftQuestionPage.Initialize() ||
            !rightQuestionPage.Initialize())
        {
            Debug.LogError(
                "[EvaluationBookUI] " +
                "No se pudieron inicializar las páginas.",
                this);

            return false;
        }

        RegisterButtonEvents();
        ApplyButtonLabels();

        leftQuestionPage.AnswerChanged +=
            HandleAnswerChanged;

        rightQuestionPage.AnswerChanged +=
            HandleAnswerChanged;

        initialized = true;

        retryAllowed = false;
        introductionReady = false;
        resultReady = false;

        leftQuestionPage.ClearQuestion();
        rightQuestionPage.ClearQuestion();

        panelFinish.SetActive(false);
        panelExitConfirmation.SetActive(false);

        txtSavedConfirmation.gameObject.SetActive(false);

        // Ensure the modal is above all main panels.
        panelExitConfirmation.transform.SetAsLastSibling();

        return ShowState(EvaluationState.Loading);
    }


    // ==================================================
    // REFERENCE VALIDATION
    // ==================================================

    private bool ValidateReferences()
    {
        mainPanels = new GameObject[]
        {
            panelLoading,
            panelIntroduction,
            panelEvaluation,
            panelSubmitting,
            panelResult,
            panelUnavailable,
            panelError
        };

        controlButtons = new Button[]
        {
            btnStartEvaluation,
            btnReturn,
            btnPrevious,
            btnNext,
            btnExit,
            btnFinish,
            btnReturnToHub,
            btnUnavailableReturn,
            btnRetry,
            btnErrorReturn,
            btnCancelExit,
            btnConfirmExit
        };

        var panelSet = new HashSet<GameObject>();

        foreach (GameObject panel in mainPanels)
        {
            if (panel == null ||
                panel.transform.parent != transform ||
                !panelSet.Add(panel))
            {
                return ReferenceError(
                    "Los paneles principales deben ser " +
                    "hijos diferentes del Canvas.");
            }
        }

        if (panelExitConfirmation == null ||
            panelExitConfirmation.transform.parent != transform ||
            !panelSet.Add(panelExitConfirmation))
        {
            return ReferenceError(
                "PanelExitConfirmation no es válido.");
        }

        if (panelFinish == null ||
            panelFinish.transform.parent !=
                panelEvaluation.transform)
        {
            return ReferenceError(
                "PanelFinish no está correctamente asignado.");
        }

        var buttonSet = new HashSet<Button>();

        foreach (Button button in controlButtons)
        {
            if (button == null ||
                !buttonSet.Add(button))
            {
                return ReferenceError(
                    "Existen botones ausentes o duplicados.");
            }
        }

        if (leftQuestionPage == null ||
            rightQuestionPage == null ||
            leftQuestionPage == rightQuestionPage ||
            leftQuestionPage.transform.parent !=
                panelEvaluation.transform ||
            rightQuestionPage.transform.parent !=
                panelEvaluation.transform ||
            leftQuestionPage.gameObject == panelFinish ||
            rightQuestionPage.gameObject == panelFinish)
        {
            return ReferenceError(
                "Las páginas de preguntas no son válidas.");
        }

        // Verify that the references belong
        // to their corresponding panels.

        if (!ValidateGroup(
                panelLoading,
                txtLoadingMessage) ||

            !ValidateGroup(
                panelSubmitting,
                txtSubmittingMessage) ||

            !ValidateGroup(
                panelIntroduction,
                txtTitle,
                txtDescription,
                txtInstructions,
                txtTotalQuestions,
                txtAttempts,
                btnStartEvaluation,
                btnReturn) ||

            !ValidateGroup(
                panelEvaluation,
                btnPrevious,
                btnNext,
                btnExit,
                txtProgress) ||

            !ValidateGroup(
                panelFinish,
                txtFinishProgress,
                txtFinishMessage,
                btnFinish) ||

            !ValidateGroup(
                panelResult,
                txtResultEvaluation,
                txtScore,
                txtPercentage,
                txtAttemptNumber,
                txtSavedConfirmation,
                btnReturnToHub) ||

            !ValidateGroup(
                panelUnavailable,
                txtUnavailableMessage,
                txtUnavailableAttempts,
                btnUnavailableReturn) ||

            !ValidateGroup(
                panelError,
                txtErrorMessage,
                btnRetry,
                btnErrorReturn) ||

            !ValidateGroup(
                panelExitConfirmation,
                txtExitMessage,
                btnCancelExit,
                btnConfirmExit) ||

            !ValidateGroup(
                btnCancelExit.gameObject,
                txtCancelExitLabel))
        {
            return ReferenceError(
                "Faltan referencias visuales o existen " +
                "referencias asignadas al panel incorrecto.");
        }

        return true;
    }

    private static bool ValidateGroup(
        GameObject root,
        params Component[] components)
    {
        if (root == null)
            return false;

        var references = new HashSet<Component>();

        foreach (Component component in components)
        {
            if (component == null ||
                !component.transform.IsChildOf(
                    root.transform) ||
                !references.Add(component))
            {
                return false;
            }
        }

        return true;
    }

    private bool ReferenceError(string message)
    {
        Debug.LogError(
            "[EvaluationBookUI] " + message,
            this);

        return false;
    }


    // ==================================================
    // BUTTON EVENTS
    // ==================================================

    private void ApplyButtonLabels()
    {
        if (!GameLanguage.IsEnglish)
            return;

        SetButtonLabel(btnStartEvaluation, "Start assessment");
        SetButtonLabel(btnReturn, "Return to main menu");
        SetButtonLabel(btnPrevious, "Previous");
        SetButtonLabel(btnNext, "Next");
        SetButtonLabel(btnFinish, "Submit assessment");
        SetButtonLabel(btnReturnToHub, "Return to main menu");
        SetButtonLabel(btnUnavailableReturn, "Return to main menu");
        SetButtonLabel(btnRetry, "Try again");
        SetButtonLabel(btnErrorReturn, "Return to main menu");
        SetButtonLabel(btnConfirmExit, "Leave assessment");
        txtCancelExitLabel.text = "Continue assessment";

        foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
        {
            if (EnglishStaticLabels.TryGetValue(label.text, out string english))
                label.text = english;
        }
    }

    private static void SetButtonLabel(Button button, string english)
    {
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            Debug.LogError(
                $"[EvaluationBookUI] No se encontró texto para el botón {button.name}.",
                button);
            return;
        }

        label.text = english;
    }

    private void RegisterButtonEvents()
    {
        BindButton(
            btnStartEvaluation,
            () => StartRequested?.Invoke());

        BindButton(
            btnPrevious,
            () => PreviousRequested?.Invoke());

        BindButton(
            btnNext,
            () => NextRequested?.Invoke());

        BindButton(
            btnFinish,
            () => FinishRequested?.Invoke());

        BindButton(
            btnExit,
            () => ExitRequested?.Invoke());

        BindButton(
            btnErrorReturn,
            () => ExitRequested?.Invoke());

        BindButton(
            btnReturn,
            () => ReturnRequested?.Invoke());

        BindButton(
            btnReturnToHub,
            () => ReturnRequested?.Invoke());

        BindButton(
            btnUnavailableReturn,
            () => ReturnRequested?.Invoke());

        BindButton(
            btnRetry,
            () => RetryRequested?.Invoke());

        BindButton(
            btnCancelExit,
            () => CancelExitRequested?.Invoke());

        BindButton(
            btnConfirmExit,
            () => ConfirmExitRequested?.Invoke());
    }

    private void BindButton(
        Button button,
        Action callback)
    {
        UnityAction listener = () =>
        {
            if (!initialized ||
                !isActiveAndEnabled ||
                !interactionEnabled ||
                button == null ||
                !button.isActiveAndEnabled ||
                !button.IsInteractable())
            {
                return;
            }

            bool isModalButton =
                button == btnCancelExit ||
                button == btnConfirmExit;

            if (exitConfirmationOpen != isModalButton)
                return;

            callback?.Invoke();
        };

        button.onClick.AddListener(listener);

        buttonBindings.Add(new ButtonBinding
        {
            Button = button,
            Listener = listener
        });
    }

    private void HandleAnswerChanged(
        int questionNumber,
        string selectedOption)
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            !interactionEnabled ||
            exitConfirmationOpen ||
            !spreadReady ||
            currentState != EvaluationState.InProgress)
        {
            return;
        }

        AnswerChanged?.Invoke(
            questionNumber,
            selectedOption);
    }


    // ==================================================
    // STATE PRESENTATION
    // ==================================================

    /// <summary>
    /// Shows the panel corresponding to the state
    /// supplied by EvaluationManager.
    /// </summary>
    public bool ShowState(EvaluationState state)
    {
        if (!initialized)
            return false;

        int index = (int)state;

        if (index < 0 || index >= mainPanels.Length)
            return false;

        if (state == EvaluationState.Ready &&
            !introductionReady)
        {
            return false;
        }

        if (state == EvaluationState.Completed &&
            !resultReady)
        {
            return false;
        }

        ClearEventSystemSelection();

        interactionEnabled = false;

        ApplyControls();

        exitConfirmationOpen = false;

        panelExitConfirmation.SetActive(false);

        // Hide the previous panel before showing the next.
        foreach (GameObject panel in mainPanels)
        {
            panel.SetActive(false);
        }

        currentState = state;

        mainPanels[index].SetActive(true);

        interactionEnabled = true;

        ApplyControls();

        return true;
    }


    // ==================================================
    // LOADING AND SUBMITTING
    // ==================================================

    public void SetLoadingMessage(string message)
    {
        if (!initialized)
            return;

        txtLoadingMessage.text = GameLanguage.IsEnglish
            ? "Loading evaluation..."
            : string.IsNullOrWhiteSpace(message)
                ? "Consultando información de la evaluación."
                : message;
    }

    public void SetSubmittingMessage(string message)
    {
        if (!initialized)
            return;

        txtSubmittingMessage.text = GameLanguage.IsEnglish
            ? "Submitting your answers.\n\nDo not close the evaluation during this process."
            : string.IsNullOrWhiteSpace(message)
                ? "Estamos registrando tus respuestas.\n\n" +
                  "No cierres la evaluación durante este proceso."
                : message;
    }


    // ==================================================
    // INTRODUCTION
    // ==================================================

    public bool SetIntroduction(
        GetEvaluationResponse evaluation)
    {
        if (!initialized)
            return false;

        introductionReady = false;

        if (evaluation == null ||
            !evaluation.success ||
            !evaluation.available ||
            evaluation.total_questions < 1 ||
            evaluation.max_attempts < 1 ||
            evaluation.remaining_attempts < 1 ||
            evaluation.remaining_attempts >
                evaluation.max_attempts ||
            string.IsNullOrWhiteSpace(evaluation.title) ||
            string.IsNullOrWhiteSpace(evaluation.instructions))
        {
            ApplyControls();

            return false;
        }

        bool english = GameLanguage.IsEnglish;
        txtTitle.text = english
            ? "Frankenstein, Chapter 20: While You Read"
            : evaluation.title;

        txtDescription.text = english
            ? "Reading comprehension assessment for Chapter 20 of Frankenstein."
            : evaluation.description ?? string.Empty;

        txtDescription.gameObject.SetActive(
            english ||
            !string.IsNullOrWhiteSpace(evaluation.description));

        txtInstructions.text = english
            ? "Read each question carefully.\n\n" +
              "Select one of the four answer options.\n\n" +
              "You can move forward and back through the book pages " +
              "to review or change your answers.\n\n" +
              "You must answer all 29 questions before submitting " +
              "the evaluation.\n\n" +
              "Each correct answer is worth one point.\n\n" +
              "At the end, you can see your score.\n\n" +
              "If you leave the evaluation before submitting it, " +
              "you will lose your selected answers.\n\n" +
              "When you are ready, press the Start Assessment button."
            : evaluation.instructions;

        txtTotalQuestions.text =
            GameLanguage.Choose(
                $"Preguntas: {evaluation.total_questions}",
                $"Questions: {evaluation.total_questions}");

        txtAttempts.text =
            GameLanguage.Choose(
                $"Intentos disponibles: {evaluation.remaining_attempts}/" +
                $"{evaluation.max_attempts}",
                $"Attempts available: {evaluation.remaining_attempts}/" +
                $"{evaluation.max_attempts}");

        // Reset the presentation of any previous attempt.
        ResetSpread();

        resultReady = false;

        txtSavedConfirmation.gameObject.SetActive(false);

        introductionReady = true;

        ApplyControls();

        return true;
    }


    // ==================================================
    // QUESTION SPREAD
    // ==================================================

    /// <summary>
    /// Presents a two-page spread.
    ///
    /// View numbering starts at 1.
    /// The final view contains the last question
    /// on the left and PanelFinish on the right.
    ///
    /// EvaluationManager supplies the questions
    /// and their previously saved answers.
    /// </summary>
    public bool ShowSpread(
        EvaluationQuestionData leftQuestion,
        string leftAnswer,
        EvaluationQuestionData rightQuestion,
        string rightAnswer,
        int viewNumber,
        int questionCount,
        int answeredCount)
    {
        if (!initialized ||
            currentState != EvaluationState.InProgress ||
            exitConfirmationOpen)
        {
            return false;
        }

        spreadReady = false;

        ApplyControls();

        // The approved book design uses an odd number
        // of questions: 29 questions and 15 views.
        if (questionCount < 1 ||
            questionCount % 2 == 0 ||
            answeredCount < 0 ||
            answeredCount > questionCount)
        {
            return SpreadError(
                "La configuración de la vista no es válida.");
        }

        int calculatedViews =
            questionCount / 2 + 1;

        if (viewNumber < 1 ||
            viewNumber > calculatedViews)
        {
            return SpreadError(
                "El número de vista no es válido.");
        }

        int expectedLeftNumber =
            (viewNumber - 1) * 2 + 1;

        bool isLastView =
            viewNumber == calculatedViews;

        if (leftQuestion == null ||
            leftQuestion.question_number !=
                expectedLeftNumber)
        {
            return SpreadError(
                "La pregunta izquierda no corresponde a la vista.");
        }

        if (isLastView)
        {
            if (rightQuestion != null ||
                rightAnswer != null)
            {
                return SpreadError(
                    "La última vista debe mostrar PanelFinish.");
            }
        }
        else
        {
            if (rightQuestion == null ||
                rightQuestion.question_number !=
                    expectedLeftNumber + 1)
            {
                return SpreadError(
                    "La pregunta derecha no corresponde a la vista.");
            }
        }

        leftQuestionPage.gameObject.SetActive(true);

        if (!leftQuestionPage.ShowQuestion(
                leftQuestion,
                leftAnswer))
        {
            return SpreadError(
                "No se pudo mostrar la pregunta izquierda.");
        }

        if (isLastView)
        {
            rightQuestionPage.ClearQuestion();

            rightQuestionPage.gameObject.SetActive(false);

            panelFinish.SetActive(true);
        }
        else
        {
            panelFinish.SetActive(false);

            rightQuestionPage.gameObject.SetActive(true);

            if (!rightQuestionPage.ShowQuestion(
                    rightQuestion,
                    rightAnswer))
            {
                return SpreadError(
                    "No se pudo mostrar la pregunta derecha.");
            }
        }

        currentView = viewNumber;
        totalViews = calculatedViews;
        totalQuestions = questionCount;
        answeredQuestions = answeredCount;

        spreadReady = true;

        RefreshProgressTexts();

        ApplyControls();

        return true;
    }

    private bool SpreadError(string message)
    {
        Debug.LogError(
            "[EvaluationBookUI] " + message,
            this);

        ResetSpread();

        ApplyControls();

        return false;
    }

    private void ResetSpread()
    {
        spreadReady = false;

        currentView = 0;
        totalViews = 0;
        totalQuestions = 0;
        answeredQuestions = 0;

        leftQuestionPage.ClearQuestion();
        rightQuestionPage.ClearQuestion();

        panelFinish.SetActive(false);

        txtProgress.text = string.Empty;
        txtFinishProgress.text = string.Empty;
        txtFinishMessage.text = string.Empty;
    }


    // ==================================================
    // PROGRESS
    // ==================================================

    public bool UpdateProgress(int answeredCount)
    {
        if (!initialized ||
            !spreadReady ||
            answeredCount < 0 ||
            answeredCount > totalQuestions)
        {
            return false;
        }

        answeredQuestions = answeredCount;

        RefreshProgressTexts();

        ApplyControls();

        return true;
    }

    private void RefreshProgressTexts()
    {
        txtProgress.text = GameLanguage.Choose(
            $"Respondidas: {answeredQuestions}/{totalQuestions}\n" +
            $"Vista {currentView} de {totalViews}",
            $"Answered: {answeredQuestions}/{totalQuestions}\n" +
            $"Page {currentView} of {totalViews}");

        txtFinishProgress.text = GameLanguage.Choose(
            $"Preguntas respondidas: {answeredQuestions}/{totalQuestions}",
            $"Questions answered: {answeredQuestions}/{totalQuestions}");

        int remainingQuestions =
            totalQuestions - answeredQuestions;

        if (remainingQuestions == 0)
        {
            txtFinishMessage.text = GameLanguage.Choose(
                "Has respondido todas las preguntas.\n\n" +
                "Puedes revisar tus respuestas antes " +
                "de finalizar la evaluación.",
                "You have answered all the questions.\n\n" +
                "You can review your answers before submitting.");
        }
        else if (remainingQuestions == 1)
        {
            txtFinishMessage.text = GameLanguage.Choose(
                "Todavía falta una pregunta por responder.\n\n" +
                "Puedes regresar a las páginas anteriores " +
                "para completar o revisar tus respuestas.",
                "One question is still unanswered.\n\n" +
                "You can go back to complete or review your answers.");
        }
        else
        {
            txtFinishMessage.text = GameLanguage.Choose(
                $"Todavía faltan {remainingQuestions} " +
                "preguntas por responder.\n\n" +
                "Puedes regresar a las páginas anteriores " +
                "para completar o revisar tus respuestas.",
                $"{remainingQuestions} questions are still unanswered.\n\n" +
                "You can go back to complete or review your answers.");
        }
    }


    // ==================================================
    // RESULT PRESENTATION
    // ==================================================

    /// <summary>
    /// Displays a result previously validated
    /// by the service and EvaluationManager.
    /// </summary>
    public bool SetResult(
        SubmitEvaluationResponse result,
        string evaluationTitle)
    {
        if (!initialized)
            return false;

        resultReady = false;

        txtSavedConfirmation.gameObject.SetActive(false);

        if (result == null ||
            !result.success ||
            !result.saved ||
            result.total_questions < 1 ||
            result.attempt_number < 1 ||
            result.score < 0 ||
            result.score > result.total_questions ||
            string.IsNullOrWhiteSpace(evaluationTitle))
        {
            return false;
        }

        txtResultEvaluation.text =
            GameLanguage.IsEnglish
                ? "Frankenstein, Chapter 20: While You Read"
                : evaluationTitle;

        txtScore.text =
            $"{result.score} / {result.total_questions}";

        // Convert the server-confirmed score
        // into a percentage for display only.
        double percentage =
            result.score * 100.0 /
            result.total_questions;

        txtPercentage.text =
            percentage.ToString(
                "0.0",
                CultureInfo.InvariantCulture) + " %";

        txtAttemptNumber.text =
            GameLanguage.Choose(
                $"Intento {result.attempt_number}",
                $"Attempt {result.attempt_number}");

        txtSavedConfirmation.text =
            GameLanguage.Choose(
                "Evaluación registrada correctamente.",
                "Assessment submitted successfully.");

        txtSavedConfirmation.gameObject.SetActive(true);

        resultReady = true;

        return true;
    }


    // ==================================================
    // UNAVAILABLE
    // ==================================================

    public void SetUnavailable(
        string message,
        int? remainingAttempts = null,
        int? maxAttempts = null)
    {
        if (!initialized)
            return;

        txtUnavailableMessage.text =
            string.IsNullOrWhiteSpace(message)
            ? GameLanguage.Choose(
                "Esta evaluación no está disponible actualmente.",
                "This evaluation is not currently available.")
            : message;

        bool showAttempts =
            remainingAttempts.HasValue &&
            maxAttempts.HasValue &&
            maxAttempts.Value > 0 &&
            remainingAttempts.Value >= 0 &&
            remainingAttempts.Value <= maxAttempts.Value;

        txtUnavailableAttempts.gameObject.SetActive(
            showAttempts);

        if (showAttempts)
        {
            txtUnavailableAttempts.text = GameLanguage.Choose(
                $"Intentos disponibles: {remainingAttempts.Value}/" +
                $"{maxAttempts.Value}",
                $"Attempts available: {remainingAttempts.Value}/" +
                $"{maxAttempts.Value}");
        }
        else
        {
            txtUnavailableAttempts.text = string.Empty;
        }
    }


    // ==================================================
    // ERROR
    // ==================================================

    public void SetError(
        string message,
        bool allowRetry)
    {
        if (!initialized)
            return;

        txtErrorMessage.text =
            string.IsNullOrWhiteSpace(message)
            ? GameLanguage.Choose(
                "No se pudo completar la operación.",
                "The operation could not be completed.")
            : message;

        retryAllowed = allowRetry;

        btnRetry.gameObject.SetActive(allowRetry);

        ApplyControls();
    }


    // ==================================================
    // EXIT CONFIRMATION
    // ==================================================

    /// <summary>
    /// Shows a modal without changing the main state.
    /// EvaluationManager supplies the correct warning.
    /// </summary>
    public bool ShowExitConfirmation(
        string message,
        string cancelLabel = "Continuar evaluación")
    {
        if (!initialized ||
            !interactionEnabled ||
            exitConfirmationOpen ||
            string.IsNullOrWhiteSpace(message) ||
            (currentState != EvaluationState.InProgress &&
             currentState != EvaluationState.Error))
        {
            return false;
        }

        ClearEventSystemSelection();

        txtExitMessage.text = message;

        txtCancelExitLabel.text = GameLanguage.IsEnglish
            ? currentState == EvaluationState.Error
                ? "Return to error"
                : "Continue assessment"
            : string.IsNullOrWhiteSpace(cancelLabel)
                ? "Cancelar"
                : cancelLabel;

        exitConfirmationOpen = true;

        ApplyControls();

        panelExitConfirmation.transform.SetAsLastSibling();

        panelExitConfirmation.SetActive(true);

        ApplyControls();

        // Give keyboard/controller navigation
        // a safe initial selection.
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem != null &&
            !eventSystem.alreadySelecting &&
            btnCancelExit.IsInteractable())
        {
            eventSystem.SetSelectedGameObject(
                btnCancelExit.gameObject);
        }

        return true;
    }

    public void HideExitConfirmation()
    {
        if (!initialized ||
            !exitConfirmationOpen)
        {
            return;
        }

        ClearEventSystemSelection();

        panelExitConfirmation.SetActive(false);

        exitConfirmationOpen = false;

        ApplyControls();
    }


    // ==================================================
    // INTERACTION
    // ==================================================

    public void SetInteractionEnabled(bool value)
    {
        if (!initialized)
            return;

        interactionEnabled = value;

        if (!value)
            ClearEventSystemSelection();

        ApplyControls();
    }

    private void ApplyControls()
    {
        if (!initialized)
            return;

        // Disable every button before enabling
        // only those allowed by the current state.
        foreach (Button button in controlButtons)
        {
            button.interactable = false;
        }

        leftQuestionPage.SetInteractable(false);
        rightQuestionPage.SetInteractable(false);

        if (!interactionEnabled)
            return;

        if (exitConfirmationOpen)
        {
            btnCancelExit.interactable = true;
            btnConfirmExit.interactable = true;

            return;
        }

        switch (currentState)
        {
            case EvaluationState.Loading:
            case EvaluationState.Submitting:
                // No interactive controls.
                break;

            case EvaluationState.Ready:

                btnStartEvaluation.interactable =
                    introductionReady;

                btnReturn.interactable = true;

                break;

            case EvaluationState.InProgress:

                btnExit.interactable = true;

                if (!spreadReady)
                    break;

                leftQuestionPage.SetInteractable(true);

                rightQuestionPage.SetInteractable(
                    currentView < totalViews);

                btnPrevious.interactable =
                    currentView > 1;

                btnNext.interactable =
                    currentView < totalViews;

                btnFinish.interactable =
                    currentView == totalViews &&
                    totalQuestions > 0 &&
                    answeredQuestions == totalQuestions;

                break;

            case EvaluationState.Completed:

                btnReturnToHub.interactable =
                    resultReady;

                break;

            case EvaluationState.Unavailable:

                btnUnavailableReturn.interactable = true;

                break;

            case EvaluationState.Error:

                btnRetry.interactable = retryAllowed;

                btnErrorReturn.interactable = true;

                break;
        }
    }

    private static void ClearEventSystemSelection()
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem != null &&
            !eventSystem.alreadySelecting)
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }


    // ==================================================
    // CLEANUP
    // ==================================================

    private void OnDestroy()
    {
        foreach (ButtonBinding binding in buttonBindings)
        {
            if (binding.Button != null &&
                binding.Listener != null)
            {
                binding.Button.onClick.RemoveListener(
                    binding.Listener);
            }
        }

        buttonBindings.Clear();

        if (leftQuestionPage != null)
        {
            leftQuestionPage.AnswerChanged -=
                HandleAnswerChanged;
        }

        if (rightQuestionPage != null)
        {
            rightQuestionPage.AnswerChanged -=
                HandleAnswerChanged;
        }

        StartRequested = null;
        PreviousRequested = null;
        NextRequested = null;
        FinishRequested = null;
        ExitRequested = null;
        ReturnRequested = null;
        RetryRequested = null;
        CancelExitRequested = null;
        ConfirmExitRequested = null;
        AnswerChanged = null;

        initialized = false;
    }
}