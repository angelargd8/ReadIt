using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// ======================================================
// ReadIt - Evaluation
// Administrador principal de la evaluación.
// ======================================================

[DisallowMultipleComponent]
public class EvaluationManager : MonoBehaviour
{
    // ==================================================
    // INSPECTOR REFERENCES
    // ==================================================

    [Header("Components")]

    [SerializeField]
    private SupabaseEvaluationService evaluationService;

    [SerializeField]
    private EvaluationBookUI bookUI;


    [Header("Evaluation Configuration")]

    [SerializeField]
    private string evaluationCode = "frankenstein_cap20";

    // Enable during Phase 7.
    [SerializeField]
    private bool loadOnStart = false;


    [Header("Navigation")]

    // Connect to ReadIt navigation during Phase 8.
    [SerializeField]
    private UnityEvent onReturnToStudentHub =
        new UnityEvent();


    // ==================================================
    // INTERNAL STATE
    // ==================================================

    private bool initialized;

    private bool operationInProgress;

    private bool returningToHub;

    private bool retryAllowed;

    private bool submissionUncertain;

    private string studentId;

    private EvaluationState currentState =
        EvaluationState.Loading;

    private EvaluationErrorContext errorContext =
        EvaluationErrorContext.None;


    // ==================================================
    // EVALUATION DATA
    // ==================================================

    private GetEvaluationResponse evaluation;

    private EvaluationQuestionData[] questions;

    private int currentView;

    private int totalViews;

    private readonly Dictionary<int, string> answers =
        new Dictionary<int, string>();


    // ==================================================
    // PENDING SUBMISSION
    // ==================================================

    // This request must remain unchanged during retries.
    private SubmitEvaluationRequest pendingSubmission;


    // ==================================================
    // PUBLIC PROPERTIES
    // ==================================================

    public EvaluationState CurrentState =>
        currentState;

    public EvaluationErrorContext ErrorContext =>
        errorContext;

    public bool IsOperationInProgress =>
        operationInProgress;

    public bool HasUnconfirmedSubmission =>
        submissionUncertain;

    public int AnsweredQuestions =>
        answers.Count;

    public int CurrentView =>
        currentView;

    public int TotalViews =>
        totalViews;


    // ==================================================
    // UNITY LIFECYCLE
    // ==================================================

    private void Start()
    {
        if (!Initialize())
            return;

        if (loadOnStart)
        {
            BeginLoad();
        }
        else
        {
            bookUI.SetLoadingMessage(
                "Consultando información de la evaluación.");
        }
    }

    private void OnDisable()
    {
        if (!initialized || !operationInProgress)
            return;

        // A stopped submission cannot be assumed
        // to have failed on the server.
        bool wasSubmitting =
            currentState == EvaluationState.Submitting;

        if (wasSubmitting && pendingSubmission != null)
            submissionUncertain = true;

        StopAllCoroutines();

        operationInProgress = false;

        ShowError(
            wasSubmitting
                ? EvaluationErrorContext.Submitting
                : EvaluationErrorContext.Loading,
            wasSubmitting
                ? "El envío fue interrumpido y no se pudo " +
                  "confirmar su resultado."
                : "La consulta de la evaluación fue interrumpida.",
            true);
    }


    // ==================================================
    // INITIALIZATION
    // ==================================================

    private bool Initialize()
    {
        if (initialized)
            return true;

        if (evaluationService == null ||
            bookUI == null)
        {
            Debug.LogError(
                "[EvaluationManager] " +
                "Faltan referencias de los componentes.",
                this);

            return false;
        }

        if (!bookUI.Initialize())
        {
            Debug.LogError(
                "[EvaluationManager] " +
                "No se pudo inicializar EvaluationBookUI.",
                this);

            return false;
        }

        SubscribeToUIEvents();

        initialized = true;

        if (!ChangeState(EvaluationState.Loading))
            return false;

        return true;
    }

    private void SubscribeToUIEvents()
    {
        bookUI.StartRequested += HandleStartRequested;
        bookUI.PreviousRequested += HandlePreviousRequested;
        bookUI.NextRequested += HandleNextRequested;
        bookUI.FinishRequested += HandleFinishRequested;
        bookUI.ExitRequested += HandleExitRequested;
        bookUI.ReturnRequested += HandleReturnRequested;
        bookUI.RetryRequested += HandleRetryRequested;
        bookUI.CancelExitRequested += HandleCancelExitRequested;
        bookUI.ConfirmExitRequested += HandleConfirmExitRequested;
        bookUI.AnswerChanged += HandleAnswerChanged;
    }

    private void UnsubscribeFromUIEvents()
    {
        if (bookUI == null)
            return;

        bookUI.StartRequested -= HandleStartRequested;
        bookUI.PreviousRequested -= HandlePreviousRequested;
        bookUI.NextRequested -= HandleNextRequested;
        bookUI.FinishRequested -= HandleFinishRequested;
        bookUI.ExitRequested -= HandleExitRequested;
        bookUI.ReturnRequested -= HandleReturnRequested;
        bookUI.RetryRequested -= HandleRetryRequested;
        bookUI.CancelExitRequested -= HandleCancelExitRequested;
        bookUI.ConfirmExitRequested -= HandleConfirmExitRequested;
        bookUI.AnswerChanged -= HandleAnswerChanged;
    }


    // ==================================================
    // STATE MANAGEMENT
    // ==================================================

    private bool ChangeState(EvaluationState newState)
    {
        if (!bookUI.ShowState(newState))
        {
            Debug.LogError(
                $"[EvaluationManager] " +
                $"No se pudo mostrar el estado {newState}.",
                this);

            return false;
        }

        currentState = newState;

        if (newState != EvaluationState.Error)
        {
            errorContext =
                EvaluationErrorContext.None;

            retryAllowed = false;
        }

        return true;
    }

    private bool CanInteract(EvaluationState requiredState)
    {
        return initialized &&
               isActiveAndEnabled &&
               !operationInProgress &&
               !returningToHub &&
               !bookUI.IsExitConfirmationOpen &&
               currentState == requiredState;
    }


    // ==================================================
    // SESSION VALIDATION
    // ==================================================

    private bool TryCaptureStudent()
    {
        if (!evaluationService.TryGetStudentId(
                out string currentStudentId))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(studentId))
        {
            studentId = currentStudentId;

            return true;
        }

        return string.Equals(
            studentId,
            currentStudentId,
            StringComparison.Ordinal);
    }

    private bool HasExpectedStudent()
    {
        if (string.IsNullOrWhiteSpace(studentId))
            return false;

        return evaluationService.TryGetStudentId(
                   out string currentStudentId) &&
               string.Equals(
                   studentId,
                   currentStudentId,
                   StringComparison.Ordinal);
    }

    private bool EnsureStudentForInteraction()
    {
        if (HasExpectedStudent())
            return true;

        ShowError(
            pendingSubmission != null
                ? EvaluationErrorContext.Submitting
                : EvaluationErrorContext.Loading,
            "No se pudo validar la sesión original del estudiante. " +
            "No puedes continuar con una cuenta diferente.",
            false);

        return false;
    }


    // ==================================================
    // LOAD EVALUATION
    // ==================================================

    /// <summary>
    /// Starts the initial query or a permitted load retry.
    /// </summary>
    public void BeginLoad()
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            operationInProgress ||
            returningToHub ||
            bookUI.IsExitConfirmationOpen ||
            pendingSubmission != null ||
            answers.Count > 0)
        {
            return;
        }

        bool initialLoad =
            currentState == EvaluationState.Loading;

        bool loadRetry =
            currentState == EvaluationState.Error &&
            errorContext ==
                EvaluationErrorContext.Loading &&
            retryAllowed;

        if (!initialLoad && !loadRetry)
            return;

        if (string.IsNullOrWhiteSpace(evaluationCode))
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No se ha configurado el código de la evaluación.",
                false);

            return;
        }

        if (!TryCaptureStudent())
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No existe una sesión válida del estudiante. " +
                "Comprueba que has iniciado sesión con " +
                "la cuenta correspondiente.",
                true);

            return;
        }

        ResetEvaluationData();

        bookUI.SetLoadingMessage(
            "Consultando información de la evaluación.");

        if (!ChangeState(EvaluationState.Loading))
            return;

        operationInProgress = true;

        StartCoroutine(LoadEvaluationRoutine());
    }

    private IEnumerator LoadEvaluationRoutine()
    {
        SupabaseEvaluationService
            .RpcResult<GetEvaluationResponse> result = null;

        yield return evaluationService.GetEvaluation(
            evaluationCode.Trim(),
            studentId,
            response => result = response);

        operationInProgress = false;

        if (!HasExpectedStudent())
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "La sesión cambió durante la consulta.",
                true);

            yield break;
        }

        if (result == null)
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No se recibió una respuesta de la evaluación.",
                true);

            yield break;
        }

        if (!result.HasRpcResponse)
        {
            HandleLoadCommunicationError(result);

            yield break;
        }

        HandleLoadResponse(result.Response);
    }


    // ==================================================
    // LOAD RESPONSE
    // ==================================================

    private void HandleLoadResponse(
        GetEvaluationResponse response)
    {
        if (response == null)
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "La respuesta recibida no es válida.",
                true);

            return;
        }

        if (!response.success)
        {
            HandleLoadRejection(response.code);

            return;
        }

        if (!response.available)
        {
            ShowUnavailable(response);

            return;
        }

        if (!ValidateEvaluation(
                response,
                out EvaluationQuestionData[] orderedQuestions))
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "La configuración del cuestionario no es válida. " +
                "No se puede iniciar la evaluación.",
                false);

            return;
        }

        evaluation = response;

        questions = orderedQuestions;

        currentView = 1;

        totalViews = questions.Length / 2 + 1;

        if (!bookUI.SetIntroduction(evaluation))
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No se pudo preparar la introducción.",
                false);

            return;
        }

        if (!ChangeState(EvaluationState.Ready))
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No se pudo mostrar la evaluación.",
                false);
        }
    }

    private void ShowUnavailable(
        GetEvaluationResponse response)
    {
        switch (response.code)
        {
            case "EVALUATION_DISABLED":

                bookUI.SetUnavailable(
                    "Esta evaluación no está disponible actualmente.");

                break;

            case "ATTEMPTS_EXHAUSTED":

                bookUI.SetUnavailable(
                    "Has utilizado todos los intentos " +
                    "disponibles para esta evaluación.",
                    response.remaining_attempts,
                    response.max_attempts);

                break;

            default:

                ShowError(
                    EvaluationErrorContext.Loading,
                    "No se pudo determinar la disponibilidad " +
                    "de la evaluación.",
                    false);

                return;
        }

        ChangeState(EvaluationState.Unavailable);
    }


    // ==================================================
    // QUESTIONNAIRE VALIDATION
    // ==================================================

    private bool ValidateEvaluation(
        GetEvaluationResponse response,
        out EvaluationQuestionData[] orderedQuestions)
    {
        orderedQuestions = null;

        if (response == null ||
            !response.success ||
            !response.available ||
            response.code != "OK" ||
            !Guid.TryParse(
                response.evaluation_id,
                out Guid evaluationId) ||
            evaluationId == Guid.Empty ||
            !string.Equals(
                response.evaluation_code,
                evaluationCode.Trim(),
                StringComparison.Ordinal) ||
            response.version < 1 ||
            string.IsNullOrWhiteSpace(response.title) ||
            string.IsNullOrWhiteSpace(response.instructions) ||
            response.total_questions < 1 ||
            response.total_questions % 2 == 0 ||
            response.max_attempts < 1 ||
            response.completed_attempts < 0 ||
            response.remaining_attempts < 1 ||
            response.remaining_attempts >
                response.max_attempts ||
            response.questions == null ||
            response.questions.Length !=
                response.total_questions)
        {
            return false;
        }

        int questionCount =
            response.total_questions;

        var ordered =
            new EvaluationQuestionData[questionCount];

        foreach (EvaluationQuestionData question
                 in response.questions)
        {
            if (!ValidateQuestion(question))
                return false;

            int index =
                question.question_number - 1;

            if (index < 0 ||
                index >= questionCount ||
                ordered[index] != null)
            {
                return false;
            }

            ordered[index] = question;
        }

        for (int i = 0; i < ordered.Length; i++)
        {
            if (ordered[i] == null)
                return false;
        }

        orderedQuestions = ordered;

        return true;
    }

    private static bool ValidateQuestion(
        EvaluationQuestionData question)
    {
        if (question == null ||
            question.question_number < 1 ||
            question.level < 1 ||
            question.level > 3 ||
            string.IsNullOrWhiteSpace(
                question.question_text) ||
            question.options == null ||
            question.options.Length != 4)
        {
            return false;
        }

        var optionIds =
            new HashSet<string>(
                StringComparer.Ordinal);

        var optionTexts =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (EvaluationOptionData option
                 in question.options)
        {
            if (option == null ||
                !IsValidOption(option.id) ||
                string.IsNullOrWhiteSpace(option.text) ||
                !optionIds.Add(option.id) ||
                !optionTexts.Add(option.text.Trim()))
            {
                return false;
            }
        }

        return optionIds.Count == 4;
    }

    private static bool IsValidOption(string option)
    {
        return option == "A" ||
               option == "B" ||
               option == "C" ||
               option == "D";
    }


    // ==================================================
    // START EVALUATION
    // ==================================================

    private void HandleStartRequested()
    {
        if (!CanInteract(EvaluationState.Ready))
            return;

        if (!EnsureStudentForInteraction())
            return;

        if (evaluation == null ||
            questions == null ||
            questions.Length == 0)
        {
            ShowError(
                EvaluationErrorContext.Loading,
                "No hay preguntas disponibles.",
                false);

            return;
        }

        currentView = 1;

        if (!ChangeState(EvaluationState.InProgress))
            return;

        RenderCurrentView();
    }


    // ==================================================
    // BOOK NAVIGATION
    // ==================================================

    private void HandlePreviousRequested()
    {
        if (!CanInteract(EvaluationState.InProgress) ||
            currentView <= 1)
        {
            return;
        }

        if (!EnsureStudentForInteraction())
            return;

        currentView--;

        RenderCurrentView();
    }

    private void HandleNextRequested()
    {
        if (!CanInteract(EvaluationState.InProgress) ||
            currentView >= totalViews)
        {
            return;
        }

        if (!EnsureStudentForInteraction())
            return;

        currentView++;

        RenderCurrentView();
    }

    private void RenderCurrentView()
    {
        if (questions == null ||
            currentView < 1 ||
            currentView > totalViews)
        {
            ShowQuestionDisplayError();

            return;
        }

        int leftIndex =
            (currentView - 1) * 2;

        int rightIndex =
            leftIndex + 1;

        if (leftIndex < 0 ||
            leftIndex >= questions.Length)
        {
            ShowQuestionDisplayError();

            return;
        }

        EvaluationQuestionData leftQuestion =
            questions[leftIndex];

        EvaluationQuestionData rightQuestion =
            rightIndex < questions.Length
                ? questions[rightIndex]
                : null;

        string leftAnswer =
            GetSavedAnswer(
                leftQuestion.question_number);

        string rightAnswer =
            rightQuestion != null
                ? GetSavedAnswer(
                    rightQuestion.question_number)
                : null;

        bool displayed = bookUI.ShowSpread(
            leftQuestion,
            leftAnswer,
            rightQuestion,
            rightAnswer,
            currentView,
            questions.Length,
            answers.Count);

        if (!displayed)
            ShowQuestionDisplayError();
    }

    private void ShowQuestionDisplayError()
    {
        ShowError(
            EvaluationErrorContext.Loading,
            "No se pudo mostrar correctamente " +
            "una página de la evaluación.",
            false);
    }


    // ==================================================
    // ANSWER MANAGEMENT
    // ==================================================

    private string GetSavedAnswer(
        int questionNumber)
    {
        return answers.TryGetValue(
            questionNumber,
            out string answer)
            ? answer
            : null;
    }

    private void HandleAnswerChanged(
        int questionNumber,
        string selectedOption)
    {
        if (!CanInteract(EvaluationState.InProgress) ||
            pendingSubmission != null ||
            questions == null)
        {
            return;
        }

        if (!EnsureStudentForInteraction())
            return;

        if (questionNumber < 1 ||
            questionNumber > questions.Length)
        {
            return;
        }

        // Accept changes only from the current spread.
        int leftQuestionNumber =
            (currentView - 1) * 2 + 1;

        int rightQuestionNumber =
            leftQuestionNumber + 1;

        if (questionNumber != leftQuestionNumber &&
            questionNumber != rightQuestionNumber)
        {
            return;
        }

        if (selectedOption == null)
        {
            answers.Remove(questionNumber);
        }
        else
        {
            if (!IsValidOption(selectedOption))
                return;

            answers[questionNumber] =
                selectedOption;
        }

        if (!bookUI.UpdateProgress(answers.Count))
            ShowQuestionDisplayError();
    }

    private bool AllQuestionsAnswered()
    {
        if (questions == null ||
            questions.Length == 0 ||
            answers.Count != questions.Length)
        {
            return false;
        }

        foreach (EvaluationQuestionData question
                 in questions)
        {
            if (!answers.TryGetValue(
                    question.question_number,
                    out string selectedOption) ||
                !IsValidOption(selectedOption))
            {
                return false;
            }
        }

        return true;
    }


    // ==================================================
    // PREPARE SUBMISSION
    // ==================================================

    private void HandleFinishRequested()
    {
        if (!CanInteract(EvaluationState.InProgress) ||
            currentView != totalViews ||
            pendingSubmission != null)
        {
            return;
        }

        if (!EnsureStudentForInteraction())
            return;

        if (!AllQuestionsAnswered())
        {
            bookUI.UpdateProgress(answers.Count);

            return;
        }

        if (!PrepareSubmission())
        {
            ShowError(
                EvaluationErrorContext.Submitting,
                "No se pudieron preparar las respuestas.",
                false);

            return;
        }

        BeginSubmit();
    }

    private bool PrepareSubmission()
    {
        if (evaluation == null ||
            pendingSubmission != null ||
            !AllQuestionsAnswered())
        {
            return false;
        }

        // Create an independent snapshot of the answers.
        var submittedAnswers =
            new EvaluationAnswerData[questions.Length];

        for (int i = 0; i < questions.Length; i++)
        {
            int questionNumber =
                questions[i].question_number;

            submittedAnswers[i] =
                new EvaluationAnswerData
                {
                    question_number = questionNumber,

                    selected_option =
                        answers[questionNumber]
                };
        }

        pendingSubmission =
            new SubmitEvaluationRequest
            {
                p_evaluation_id =
                    evaluation.evaluation_id,

                p_evaluation_version =
                    evaluation.version,

                p_request_id =
                    Guid.NewGuid().ToString("D"),

                p_answers =
                    submittedAnswers
            };

        submissionUncertain = false;

        return true;
    }


    // ==================================================
    // SUBMIT EVALUATION
    // ==================================================

    private void BeginSubmit()
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            operationInProgress ||
            returningToHub ||
            bookUI.IsExitConfirmationOpen ||
            pendingSubmission == null)
        {
            return;
        }

        bool initialSubmission =
            currentState == EvaluationState.InProgress;

        bool submissionRetry =
            currentState == EvaluationState.Error &&
            errorContext ==
                EvaluationErrorContext.Submitting &&
            retryAllowed;

        if (!initialSubmission && !submissionRetry)
            return;

        if (!HasExpectedStudent())
        {
            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "No se pudo validar la sesión original. " +
                    "Para reintentar debes utilizar " +
                    "la misma cuenta del estudiante."),
                true);

            return;
        }

        bookUI.SetSubmittingMessage(
            "Estamos registrando tus respuestas.\n\n" +
            "No cierres la evaluación durante este proceso.");

        if (!ChangeState(EvaluationState.Submitting))
        {
            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "No se pudo preparar la pantalla de envío."),
                false);

            return;
        }

        operationInProgress = true;

        StartCoroutine(SubmitEvaluationRoutine());
    }

    private IEnumerator SubmitEvaluationRoutine()
    {
        SupabaseEvaluationService
            .RpcResult<SubmitEvaluationResponse> result = null;

        // Keep the same payload and Request ID.
        yield return evaluationService.SubmitEvaluation(
            pendingSubmission,
            studentId,
            response => result = response);

        operationInProgress = false;

        if (result == null)
        {
            submissionUncertain = true;

            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "No se recibió la confirmación del envío."),
                true);

            yield break;
        }

        if (!result.HasRpcResponse &&
            result.RequestStarted)
        {
            // Preserve uncertainty across future retries.
            submissionUncertain = true;
        }

        if (!HasExpectedStudent())
        {
            if (result.RequestStarted)
                submissionUncertain = true;

            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "La sesión cambió durante el envío. " +
                    "No se mostrará el resultado a otra cuenta."),
                true);

            yield break;
        }

        if (!result.HasRpcResponse)
        {
            HandleSubmitCommunicationError(result);

            yield break;
        }

        HandleSubmitResponse(result.Response);
    }


    // ==================================================
    // SUBMIT RESPONSE
    // ==================================================

    private void HandleSubmitResponse(
        SubmitEvaluationResponse response)
    {
        if (response == null)
        {
            submissionUncertain = true;

            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "La respuesta del envío no es válida."),
                true);

            return;
        }

        if (!response.success && !response.saved)
        {
            HandleSubmitRejection(response.code);

            return;
        }

        if (!ValidateConfirmedResult(response))
        {
            submissionUncertain = true;

            ShowError(
                EvaluationErrorContext.Submitting,
                WithSubmissionStatus(
                    "No se pudo comprobar que el resultado " +
                    "corresponda a la solicitud enviada."),
                true);

            return;
        }

        // The server has confirmed the attempt.
        submissionUncertain = false;

        pendingSubmission = null;

        answers.Clear();

        if (!bookUI.SetResult(
                response,
                evaluation.title))
        {
            ShowError(
                EvaluationErrorContext.Submitting,
                "La evaluación fue registrada correctamente, " +
                "pero no se pudo mostrar su resultado.\n\n" +
                "No es necesario volver a enviarla.",
                false);

            return;
        }

        if (!ChangeState(EvaluationState.Completed))
        {
            ShowError(
                EvaluationErrorContext.Submitting,
                "El intento fue registrado, pero no fue " +
                "posible mostrar la pantalla de resultados.",
                false);
        }
    }

    private bool ValidateConfirmedResult(
        SubmitEvaluationResponse response)
    {
        if (response == null ||
            evaluation == null ||
            pendingSubmission == null ||
            !response.success ||
            !response.saved)
        {
            return false;
        }

        bool validCode =
            (response.code == "OK" &&
             !response.replayed) ||
            (response.code == "ALREADY_SUBMITTED" &&
             response.replayed);

        if (!validCode)
            return false;

        return SameUuid(
                   response.evaluation_id,
                   pendingSubmission.p_evaluation_id) &&

               SameUuid(
                   response.request_id,
                   pendingSubmission.p_request_id) &&

               string.Equals(
                   response.evaluation_code,
                   evaluation.evaluation_code,
                   StringComparison.Ordinal) &&

               response.version ==
                   pendingSubmission.p_evaluation_version &&

               response.total_questions ==
                   pendingSubmission.p_answers.Length &&

               response.total_questions ==
                   evaluation.total_questions &&

               response.attempt_number > 0 &&

               response.score >= 0 &&

               response.score <=
                   response.total_questions &&

               Guid.TryParse(
                   response.attempt_id,
                   out Guid attemptId) &&

               attemptId != Guid.Empty &&

               !string.IsNullOrWhiteSpace(
                   response.submitted_at);
    }

    private static bool SameUuid(
        string first,
        string second)
    {
        return Guid.TryParse(first, out Guid firstId) &&
               Guid.TryParse(second, out Guid secondId) &&
               firstId != Guid.Empty &&
               firstId == secondId;
    }


    // ==================================================
    // COMMUNICATION ERRORS
    // ==================================================

    private void HandleLoadCommunicationError(
        SupabaseEvaluationService
            .RpcResult<GetEvaluationResponse> result)
    {
        bool canRetry = CanRetryCommunication(
            result.Failure,
            result.HttpStatus);

        ShowError(
            EvaluationErrorContext.Loading,
            result.Message,
            canRetry);
    }

    private void HandleSubmitCommunicationError(
        SupabaseEvaluationService
            .RpcResult<SubmitEvaluationResponse> result)
    {
        bool canRetry = CanRetryCommunication(
            result.Failure,
            result.HttpStatus);

        ShowError(
            EvaluationErrorContext.Submitting,
            WithSubmissionStatus(result.Message),
            canRetry);
    }

    private static bool CanRetryCommunication(
        SupabaseEvaluationService.RpcFailure failure,
        long httpStatus)
    {
        switch (failure)
        {
            case SupabaseEvaluationService
                .RpcFailure.Transport:

            case SupabaseEvaluationService
                .RpcFailure.Session:

            case SupabaseEvaluationService
                .RpcFailure.SessionChanged:

            case SupabaseEvaluationService
                .RpcFailure.InvalidResponse:

                return true;

            case SupabaseEvaluationService
                .RpcFailure.Http:

                return httpStatus == 401 ||
                       httpStatus == 408 ||
                       httpStatus == 429 ||
                       (httpStatus >= 500 &&
                        httpStatus <= 599);

            default:

                return false;
        }
    }


    // ==================================================
    // RPC REJECTIONS
    // ==================================================

    private void HandleLoadRejection(string code)
    {
        string message;

        bool canRetry = false;

        switch (code)
        {
            case "UNAUTHENTICATED":

                message =
                    "No se pudo validar tu sesión actual.";

                canRetry = true;

                break;

            case "PROFILE_NOT_FOUND":

                message =
                    "No se encontró el perfil del estudiante.";

                break;

            case "FORBIDDEN":

                message =
                    "No tienes permisos para realizar " +
                    "esta evaluación.";

                break;

            case "EVALUATION_NOT_FOUND":

                message =
                    "No se encontró la evaluación solicitada.";

                break;

            case "INVALID_CODE":

                message =
                    "El código de la evaluación no es válido.";

                break;

            case "INVALID_CONFIGURATION":

                message =
                    "La evaluación presenta un problema " +
                    "de configuración.";

                break;

            default:

                message =
                    "No se pudo recuperar la evaluación.";

                break;
        }

        ShowError(
            EvaluationErrorContext.Loading,
            message,
            canRetry);
    }

    private void HandleSubmitRejection(string code)
    {
        string message;

        bool canRetry = false;

        switch (code)
        {
            case "UNAUTHENTICATED":

                message =
                    "No se pudo validar tu sesión actual.";

                canRetry = true;

                break;

            case "PROFILE_NOT_FOUND":

                message =
                    "No se encontró el perfil del estudiante.";

                break;

            case "FORBIDDEN":

                message =
                    "No tienes permisos para registrar " +
                    "esta evaluación.";

                break;

            case "ATTEMPTS_EXHAUSTED":

                message =
                    "Ya no tienes intentos disponibles " +
                    "para registrar esta evaluación.";

                break;

            case "EVALUATION_DISABLED":

                message =
                    "La evaluación fue deshabilitada " +
                    "antes de completar el envío.";

                break;

            case "VERSION_MISMATCH":

                message =
                    "La versión de la evaluación cambió. " +
                    "No se pueden registrar estas respuestas.";

                break;

            case "EVALUATION_NOT_FOUND":

                message =
                    "No se encontró la evaluación enviada.";

                break;

            case "INVALID_CONFIGURATION":

                message =
                    "La configuración de la evaluación " +
                    "no permite completar el registro.";

                break;

            case "INVALID_REQUEST":

            case "INVALID_ANSWERS":

                message =
                    "Supabase rechazó los datos enviados.";

                break;

            case "REQUEST_CONFLICT":

                message =
                    "Se detectó un conflicto en el identificador " +
                    "de la solicitud. No se generará " +
                    "automáticamente otro envío.";

                break;

            default:

                message =
                    "No se pudo registrar la evaluación.";

                break;
        }

        // A rejection during a retry does not automatically
        // resolve uncertainty from a previous submission.
        ShowError(
            EvaluationErrorContext.Submitting,
            WithSubmissionStatus(message),
            canRetry);
    }


    // ==================================================
    // ERROR PRESENTATION
    // ==================================================

    private void ShowError(
        EvaluationErrorContext context,
        string message,
        bool allowRetry)
    {
        operationInProgress = false;

        errorContext = context;

        retryAllowed = allowRetry;

        bookUI.SetError(
            message,
            allowRetry);

        if (!ChangeState(EvaluationState.Error))
        {
            bookUI.SetInteractionEnabled(false);

            Debug.LogError(
                "[EvaluationManager] " +
                "No se pudo mostrar PanelError.",
                this);
        }
    }

    private string WithSubmissionStatus(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            message = "No se pudo completar el envío.";

        if (submissionUncertain)
        {
            return message +
                   "\n\nNo hemos podido confirmar si el " +
                   "intento fue registrado. Tus respuestas " +
                   "y la solicitud se conservarán mientras " +
                   "permanezcas en esta evaluación.";
        }

        if (pendingSubmission != null)
        {
            return message +
                   "\n\nTus respuestas se conservarán " +
                   "mientras permanezcas en esta evaluación.";
        }

        return message;
    }


    // ==================================================
    // RETRY
    // ==================================================

    private void HandleRetryRequested()
    {
        if (!CanInteract(EvaluationState.Error) ||
            !retryAllowed)
        {
            return;
        }

        switch (errorContext)
        {
            case EvaluationErrorContext.Loading:

                if (answers.Count == 0 &&
                    pendingSubmission == null)
                {
                    BeginLoad();
                }

                break;

            case EvaluationErrorContext.Submitting:

                if (pendingSubmission != null)
                    BeginSubmit();

                break;
        }
    }


    // ==================================================
    // EXIT CONFIRMATION
    // ==================================================

    private void HandleExitRequested()
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            operationInProgress ||
            returningToHub ||
            bookUI.IsExitConfirmationOpen)
        {
            return;
        }

        if (currentState != EvaluationState.InProgress &&
            currentState != EvaluationState.Error)
        {
            return;
        }

        if (submissionUncertain)
        {
            bookUI.ShowExitConfirmation(
                GameLanguage.Choose(
                    "No hemos podido confirmar si Supabase " +
                    "registró tu evaluación.\n\n" +
                    "Es posible que el intento ya se haya " +
                    "almacenado. Si sales, perderás la " +
                    "información local necesaria para " +
                    "recuperar directamente este resultado.",
                    "We could not confirm whether Supabase " +
                    "recorded your assessment.\n\n" +
                    "The attempt may already be stored. If you leave, " +
                    "you will lose the local information needed to " +
                    "recover this result directly."),
                GameLanguage.Choose(
                    "Volver al error",
                    "Return to error"));

            return;
        }

        if (answers.Count > 0 ||
            pendingSubmission != null)
        {
            string message =
                pendingSubmission == null
                    ? GameLanguage.Choose(
                        "Si abandonas la evaluación antes " +
                        "de enviarla, perderás las respuestas " +
                        "seleccionadas.\n\nNo se consumirá " +
                        "un intento si todavía no has enviado " +
                        "la evaluación.",
                        "If you leave before submitting the assessment, " +
                        "you will lose your selected answers.\n\nAn attempt " +
                        "will not be used if you have not submitted yet.")
                    : GameLanguage.Choose(
                        "Si abandonas ahora, perderás las " +
                        "respuestas conservadas y la solicitud " +
                        "de envío pendiente.",
                        "If you leave now, you will lose your saved answers " +
                        "and the pending submission request.");

            bookUI.ShowExitConfirmation(
                message,
                GameLanguage.Choose(
                    "Volver al error",
                    "Return to error"));

            return;
        }

        ReturnToStudentHub();
    }

    private void HandleCancelExitRequested()
    {
        if (!initialized ||
            operationInProgress ||
            returningToHub ||
            !bookUI.IsExitConfirmationOpen)
        {
            return;
        }

        bookUI.HideExitConfirmation();
    }

    private void HandleConfirmExitRequested()
    {
        if (!initialized ||
            operationInProgress ||
            returningToHub ||
            !bookUI.IsExitConfirmationOpen)
        {
            return;
        }

        ReturnToStudentHub();
    }


    // ==================================================
    // RETURN TO STUDENT HUB
    // ==================================================

    private void HandleReturnRequested()
    {
        if (!initialized ||
            operationInProgress ||
            returningToHub ||
            bookUI.IsExitConfirmationOpen ||
            submissionUncertain ||
            pendingSubmission != null ||
            answers.Count > 0)
        {
            return;
        }

        if (currentState != EvaluationState.Ready &&
            currentState != EvaluationState.Completed &&
            currentState != EvaluationState.Unavailable)
        {
            return;
        }

        ReturnToStudentHub();
    }

    private void ReturnToStudentHub()
    {
        if (operationInProgress ||
            returningToHub ||
            currentState == EvaluationState.Submitting)
        {
            return;
        }

        // Navigation will be connected during Phase 8.
        // Do not discard data if navigation is unavailable.
        if (!HasConfiguredReturnEvent())
        {
            Debug.LogWarning(
                "[EvaluationManager] " +
                "La navegación hacia StudentHub todavía " +
                "no está configurada.",
                this);

            return;
        }

        returningToHub = true;

        bookUI.SetInteractionEnabled(false);

        try
        {
            onReturnToStudentHub.Invoke();

            // Data remains in memory until the scene
            // is actually destroyed.
        }
        catch (Exception)
        {
            returningToHub = false;

            bookUI.SetInteractionEnabled(true);

            Debug.LogError(
                "[EvaluationManager] " +
                "No se pudo regresar a StudentHub.",
                this);
        }
    }

    private bool HasConfiguredReturnEvent()
    {
        if (onReturnToStudentHub == null)
            return false;

        for (int i = 0;
             i < onReturnToStudentHub.GetPersistentEventCount();
             i++)
        {
            if (onReturnToStudentHub.GetPersistentTarget(i) != null &&
                !string.IsNullOrWhiteSpace(
                    onReturnToStudentHub.GetPersistentMethodName(i)) &&
                onReturnToStudentHub.GetPersistentListenerState(i) !=
                    UnityEventCallState.Off)
            {
                return true;
            }
        }

        return false;
    }

    // Can be used by the navigation integration if
    // a requested scene transition cannot be completed.
    public void CancelReturn()
    {
        if (!initialized ||
            !returningToHub)
        {
            return;
        }

        returningToHub = false;

        bookUI.SetInteractionEnabled(true);
    }


    // ==================================================
    // DATA CLEANUP
    // ==================================================

    private void ResetEvaluationData()
    {
        evaluation = null;

        questions = null;

        answers.Clear();

        pendingSubmission = null;

        submissionUncertain = false;

        currentView = 0;

        totalViews = 0;
    }

    private void OnDestroy()
    {
        UnsubscribeFromUIEvents();

        StopAllCoroutines();

        ResetEvaluationData();

        studentId = null;

        operationInProgress = false;

        returningToHub = false;

        retryAllowed = false;

        errorContext =
            EvaluationErrorContext.None;

        initialized = false;
    }
}
