using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// ======================================================
// ReadIt - Evaluation
// Servicio de comunicación con Supabase.
// ======================================================

public class SupabaseEvaluationService : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField]
    private SupabaseConfigSO config;

    [SerializeField, Min(1)]
    private int timeoutSeconds = 20;


    // ==================================================
    // RPC RESULT
    // ==================================================

    public enum RpcFailure
    {
        None = 0,
        Configuration = 1,
        Session = 2,
        InvalidRequest = 3,
        Transport = 4,
        Http = 5,
        InvalidResponse = 6,
        SessionChanged = 7
    }

    public sealed class RpcResult<T> where T : class
    {
        public T Response { get; }

        public RpcFailure Failure { get; }

        public long HttpStatus { get; }

        public bool RequestStarted { get; }

        public string Message { get; }

        public bool HasRpcResponse =>
            Failure == RpcFailure.None &&
            Response != null;

        internal RpcResult(
            T response,
            RpcFailure failure,
            long httpStatus,
            bool requestStarted,
            string message)
        {
            Response = response;
            Failure = failure;
            HttpStatus = httpStatus;
            RequestStarted = requestStarted;
            Message = message;
        }
    }


    // ==================================================
    // SESSION
    // ==================================================

    /// <summary>
    /// Obtiene el identificador del estudiante autenticado.
    /// No realiza solicitudes HTTP.
    /// </summary>
    public bool TryGetStudentId(out string userId)
    {
        userId = null;

        if (!TryResolveSession(out SessionService session))
            return false;

        userId = session.UserId;

        return true;
    }

    private static bool TryResolveSession(
        out SessionService session)
    {
        session = null;

        SessionService[] sessions =
            UnityEngine.Object.FindObjectsByType<SessionService>(
                FindObjectsSortMode.None);

        // ReadIt debe tener una única sesión activa.
        if (sessions.Length != 1)
            return false;

        SessionService candidate = sessions[0];

        if (!IsStudentSession(candidate))
            return false;

        session = candidate;

        return true;
    }

    private static bool IsStudentSession(
        SessionService session)
    {
        return session != null &&
               session.isActiveAndEnabled &&
               session.IsAuthenticated &&
               !string.IsNullOrWhiteSpace(session.UserId) &&
               !string.IsNullOrWhiteSpace(session.AccessToken) &&
               session.CurrentMode == AccessMode.Student &&
               RolePermissions.CanAccess(
                   session.CurrentRole,
                   AccessMode.Student);
    }

    private static bool IsExpectedSession(
        SessionService session,
        string expectedUserId)
    {
        return IsStudentSession(session) &&
               string.Equals(
                   session.UserId,
                   expectedUserId,
                   StringComparison.Ordinal);
    }


    // ==================================================
    // GET EVALUATION
    // ==================================================

    /// <summary>
    /// Recupera una evaluación utilizando la sesión actual.
    /// </summary>
    public IEnumerator GetEvaluation(
        string evaluationCode,
        string expectedUserId,
        Action<RpcResult<GetEvaluationResponse>> onCompleted)
    {
        if (onCompleted == null)
            yield break;

        if (string.IsNullOrWhiteSpace(evaluationCode))
        {
            onCompleted(Fail<GetEvaluationResponse>(
                RpcFailure.InvalidRequest,
                "El código de la evaluación no es válido."));

            yield break;
        }

        var payload = new GetEvaluationRequest
        {
            p_evaluation_code = evaluationCode.Trim()
        };

        string expectedCode = payload.p_evaluation_code;

        yield return SendRpc<
            GetEvaluationRequest,
            GetEvaluationResponse>(
                "get_evaluation",
                payload,
                expectedUserId,
                json => ReadGetResponse(json, expectedCode),
                onCompleted);
    }


    // ==================================================
    // SUBMIT EVALUATION
    // ==================================================

    /// <summary>
    /// Envía las respuestas seleccionadas.
    ///
    /// El Request ID debe ser generado y conservado
    /// por EvaluationManager.
    ///
    /// Este servicio no modifica las respuestas recibidas.
    /// </summary>
    public IEnumerator SubmitEvaluation(
        SubmitEvaluationRequest payload,
        string expectedUserId,
        Action<RpcResult<SubmitEvaluationResponse>> onCompleted)
    {
        if (onCompleted == null)
            yield break;

        if (!IsValidSubmitRequest(payload))
        {
            onCompleted(Fail<SubmitEvaluationResponse>(
                RpcFailure.InvalidRequest,
                "La solicitud de envío no es válida."));

            yield break;
        }

        // Conservar los valores esperados antes del envío.
        string evaluationId = payload.p_evaluation_id;
        string requestId = payload.p_request_id;
        int version = payload.p_evaluation_version;
        int totalQuestions = payload.p_answers.Length;

        yield return SendRpc<
            SubmitEvaluationRequest,
            SubmitEvaluationResponse>(
                "submit_evaluation",
                payload,
                expectedUserId,
                json => ReadSubmitResponse(
                    json,
                    evaluationId,
                    requestId,
                    version,
                    totalQuestions),
                onCompleted);
    }

    private static bool IsValidSubmitRequest(
        SubmitEvaluationRequest payload)
    {
        if (payload == null ||
            !IsValidUuid(payload.p_evaluation_id) ||
            !IsValidUuid(payload.p_request_id) ||
            payload.p_evaluation_version < 1 ||
            payload.p_answers == null ||
            payload.p_answers.Length == 0)
        {
            return false;
        }

        var questionNumbers = new HashSet<int>();

        foreach (EvaluationAnswerData answer in payload.p_answers)
        {
            if (answer == null ||
                answer.question_number < 1 ||
                !IsValidOption(answer.selected_option))
            {
                return false;
            }

            // No permitir respuestas duplicadas
            // para una misma pregunta.
            if (!questionNumbers.Add(answer.question_number))
                return false;
        }

        return true;
    }

    private static bool IsValidOption(string option)
    {
        return option == "A" ||
               option == "B" ||
               option == "C" ||
               option == "D";
    }


    // ==================================================
    // GENERIC RPC COMMUNICATION
    // ==================================================

    private IEnumerator SendRpc<TRequest, TResponse>(
        string functionName,
        TRequest payload,
        string expectedUserId,
        Func<string, TResponse> readResponse,
        Action<RpcResult<TResponse>> onCompleted)
        where TRequest : class
        where TResponse : class
    {
        // 1. Validate configuration.
        if (!IsConfigured())
        {
            onCompleted(Fail<TResponse>(
                RpcFailure.Configuration,
                "Supabase no está configurado correctamente."));

            yield break;
        }

        // 2. Validate the current session.
        if (string.IsNullOrWhiteSpace(expectedUserId) ||
            !TryResolveSession(out SessionService session) ||
            !IsExpectedSession(session, expectedUserId))
        {
            onCompleted(Fail<TResponse>(
                RpcFailure.Session,
                "No existe una sesión de estudiante válida."));

            yield break;
        }

        // Read the current access token for every operation.
        string accessToken = session.AccessToken;

        // 3. Build the endpoint.
        string url = config.ProjectUrl +
                     "/rest/v1/rpc/" +
                     functionName;

        // 4. Create and configure the request.
        if (!TryCreateRequest(
                url,
                payload,
                accessToken,
                out UnityWebRequest request))
        {
            onCompleted(Fail<TResponse>(
                RpcFailure.InvalidRequest,
                "No se pudo preparar la solicitud."));

            yield break;
        }

        using (request)
        {
            // 5. Send the request.
            if (!TryStartRequest(
                    request,
                    out UnityWebRequestAsyncOperation operation))
            {
                onCompleted(Fail<TResponse>(
                    RpcFailure.Transport,
                    "No se pudo completar la comunicación.",
                    requestStarted: true));

                yield break;
            }

            yield return operation;

            long httpStatus = request.responseCode;

            // 6. Confirm that the expected session is still active.
            if (!TryResolveSession(out SessionService currentSession) ||
                currentSession != session ||
                !IsExpectedSession(currentSession, expectedUserId))
            {
                onCompleted(Fail<TResponse>(
                    RpcFailure.SessionChanged,
                    "La sesión cambió durante la operación.",
                    httpStatus,
                    true));

                yield break;
            }

            // 7. Handle connection errors.
            if (request.result ==
                UnityWebRequest.Result.ConnectionError)
            {
                onCompleted(Fail<TResponse>(
                    RpcFailure.Transport,
                    "Comprueba tu conexión a internet e inténtalo nuevamente.",
                    httpStatus,
                    true));

                yield break;
            }

            // 8. Handle HTTP errors.
            if (request.result ==
                UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogWarning(
                    $"[SupabaseEvaluation] HTTP {httpStatus}");

                onCompleted(Fail<TResponse>(
                    RpcFailure.Http,
                    GetHttpError(httpStatus),
                    httpStatus,
                    true));

                yield break;
            }

            // 9. Handle unexpected processing errors.
            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                onCompleted(Fail<TResponse>(
                    RpcFailure.InvalidResponse,
                    "No se pudo procesar la respuesta del servidor.",
                    httpStatus,
                    true));

                yield break;
            }

            // 10. Parse the JSON response.
            TResponse response = null;

            try
            {
                string json = request.downloadHandler?.text;

                response = readResponse(json);
            }
            catch (Exception)
            {
                // Do not log tokens or raw response bodies.
                response = null;
            }

            if (response == null)
            {
                onCompleted(Fail<TResponse>(
                    RpcFailure.InvalidResponse,
                    "No se pudo interpretar la respuesta de Supabase.",
                    httpStatus,
                    true));

                yield break;
            }

            // 11. Return the RPC response.
            onCompleted(new RpcResult<TResponse>(
                response,
                RpcFailure.None,
                httpStatus,
                true,
                null));
        }
    }


    // ==================================================
    // REQUEST HELPERS
    // ==================================================

    private bool IsConfigured()
    {
        if (config == null ||
            string.IsNullOrWhiteSpace(config.ProjectUrl) ||
            string.IsNullOrWhiteSpace(config.PublishableKey))
        {
            return false;
        }

        if (!Uri.TryCreate(
                config.ProjectUrl,
                UriKind.Absolute,
                out Uri uri))
        {
            return false;
        }

        // Only allow secure HTTP communication.
        return uri.Scheme == Uri.UriSchemeHttps &&
               string.IsNullOrEmpty(uri.UserInfo) &&
               string.IsNullOrEmpty(uri.Query) &&
               string.IsNullOrEmpty(uri.Fragment);
    }

    private bool TryCreateRequest<TRequest>(
        string url,
        TRequest payload,
        string accessToken,
        out UnityWebRequest request)
        where TRequest : class
    {
        request = null;

        try
        {
            string json = JsonUtility.ToJson(payload);

            request = new UnityWebRequest(url, "POST");

            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(json));

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json");

            request.SetRequestHeader(
                "Accept",
                "application/json");

            request.SetRequestHeader(
                "apikey",
                config.PublishableKey);

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken);

            request.timeout = Mathf.Max(1, timeoutSeconds);

            // Avoid forwarding credentials through redirects.
            request.redirectLimit = 0;

            return true;
        }
        catch (Exception)
        {
            request?.Dispose();

            request = null;

            return false;
        }
    }

    private static bool TryStartRequest(
        UnityWebRequest request,
        out UnityWebRequestAsyncOperation operation)
    {
        operation = null;

        try
        {
            operation = request.SendWebRequest();

            return operation != null;
        }
        catch (Exception)
        {
            return false;
        }
    }


    // ==================================================
    // GET RESPONSE VALIDATION
    // ==================================================

    private static GetEvaluationResponse ReadGetResponse(
        string json,
        string expectedCode)
    {
        // Sentinel values help distinguish missing fields
        // from valid numerical values such as zero.
        var response = new GetEvaluationResponse
        {
            version = -1,
            total_questions = -1,
            max_attempts = -1,
            completed_attempts = -1,
            remaining_attempts = -1
        };

        if (!TryReadJson(json, response))
            return null;

        if (string.IsNullOrWhiteSpace(response.code))
            return null;

        // RPC rejected the operation.
        if (!response.success)
        {
            return !response.available &&
                   IsKnownGetRejection(response.code)
                ? response
                : null;
        }

        if (!string.Equals(
                response.evaluation_code,
                expectedCode,
                StringComparison.Ordinal))
        {
            return null;
        }

        // A disabled evaluation may not return metadata.
        if (response.code == "EVALUATION_DISABLED")
        {
            return !response.available
                ? response
                : null;
        }

        // Validate common evaluation metadata.
        if (!IsValidUuid(response.evaluation_id) ||
            response.version < 1 ||
            response.total_questions < 1 ||
            response.max_attempts < 1 ||
            response.completed_attempts < 0 ||
            response.remaining_attempts < 0)
        {
            return null;
        }

        int expectedRemaining = Math.Max(
            0,
            response.max_attempts -
            response.completed_attempts);

        if (response.remaining_attempts != expectedRemaining)
            return null;

        if (response.code == "ATTEMPTS_EXHAUSTED")
        {
            return !response.available &&
                   response.remaining_attempts == 0
                ? response
                : null;
        }

        // A successful and available evaluation.
        if (response.code != "OK" ||
            !response.available ||
            response.remaining_attempts == 0 ||
            string.IsNullOrWhiteSpace(response.title) ||
            string.IsNullOrWhiteSpace(response.instructions) ||
            response.questions == null ||
            response.questions.Length != response.total_questions)
        {
            return null;
        }

        // EvaluationManager will validate the complete
        // content and numbering of each question.
        return response;
    }

    private static bool IsKnownGetRejection(string code)
    {
        switch (code)
        {
            case "UNAUTHENTICATED":
            case "PROFILE_NOT_FOUND":
            case "FORBIDDEN":
            case "INVALID_CODE":
            case "EVALUATION_NOT_FOUND":
            case "INVALID_CONFIGURATION":
                return true;

            default:
                return false;
        }
    }


    // ==================================================
    // SUBMIT RESPONSE VALIDATION
    // ==================================================

    private static SubmitEvaluationResponse ReadSubmitResponse(
        string json,
        string expectedEvaluationId,
        string expectedRequestId,
        int expectedVersion,
        int expectedTotalQuestions)
    {
        var response = new SubmitEvaluationResponse
        {
            version = -1,
            attempt_number = -1,
            score = -1,
            total_questions = -1
        };

        if (!TryReadJson(json, response))
            return null;

        if (string.IsNullOrWhiteSpace(response.code))
            return null;

        // RPC rejected the operation.
        if (!response.success && !response.saved)
        {
            return IsKnownSubmitRejection(response.code)
                ? response
                : null;
        }

        // Both flags must confirm the operation.
        if (!response.success || !response.saved)
            return null;

        // Validate the success code and replay indicator.
        bool validSuccess =
            response.code == "OK" &&
            !response.replayed;

        bool validReplay =
            response.code == "ALREADY_SUBMITTED" &&
            response.replayed;

        if (!validSuccess && !validReplay)
            return null;

        // Confirm that the result matches the request.
        if (!SameUuid(
                response.evaluation_id,
                expectedEvaluationId) ||
            !SameUuid(
                response.request_id,
                expectedRequestId) ||
            response.version != expectedVersion ||
            response.total_questions != expectedTotalQuestions)
        {
            return null;
        }

        // Validate the registered attempt and score.
        if (!IsValidUuid(response.attempt_id) ||
            string.IsNullOrWhiteSpace(response.evaluation_code) ||
            response.attempt_number < 1 ||
            response.score < 0 ||
            response.score > response.total_questions ||
            string.IsNullOrWhiteSpace(response.submitted_at))
        {
            return null;
        }

        return response;
    }

    private static bool IsKnownSubmitRejection(string code)
    {
        switch (code)
        {
            case "UNAUTHENTICATED":
            case "PROFILE_NOT_FOUND":
            case "FORBIDDEN":
            case "INVALID_REQUEST":
            case "INVALID_ANSWERS":
            case "REQUEST_CONFLICT":
            case "EVALUATION_NOT_FOUND":
            case "VERSION_MISMATCH":
            case "EVALUATION_DISABLED":
            case "ATTEMPTS_EXHAUSTED":
            case "INVALID_CONFIGURATION":
                return true;

            default:
                return false;
        }
    }


    // ==================================================
    // JSON AND UUID HELPERS
    // ==================================================

    private static bool TryReadJson<T>(
        string json,
        T target)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(json) ||
            target == null)
        {
            return false;
        }

        string trimmed = json.Trim();

        if (!trimmed.StartsWith("{") ||
            !trimmed.EndsWith("}"))
        {
            return false;
        }

        try
        {
            JsonUtility.FromJsonOverwrite(
                trimmed,
                target);

            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IsValidUuid(string value)
    {
        return Guid.TryParse(value, out Guid id) &&
               id != Guid.Empty;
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
    // ERROR HELPERS
    // ==================================================

    private static RpcResult<T> Fail<T>(
        RpcFailure failure,
        string message,
        long httpStatus = 0,
        bool requestStarted = false)
        where T : class
    {
        return new RpcResult<T>(
            null,
            failure,
            httpStatus,
            requestStarted,
            message);
    }

    private static string GetHttpError(long httpStatus)
    {
        switch (httpStatus)
        {
            case 400:
                return "El servidor no pudo procesar la solicitud.";

            case 401:
                return "No se pudo validar tu sesión actual.";

            case 403:
                return "No tienes permisos para realizar esta operación.";

            case 404:
                return "El servicio de evaluación no está disponible.";

            case 408:
                return "La solicitud superó el tiempo de espera.";

            case 429:
                return "Demasiadas solicitudes. Inténtalo más adelante.";

            case 500:
            case 502:
            case 503:
            case 504:
                return "El servidor presenta un problema temporal.";

            default:
                return "No se pudo completar la comunicación con Supabase.";
        }
    }
}
