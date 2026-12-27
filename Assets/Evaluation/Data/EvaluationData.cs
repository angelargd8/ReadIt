
using System;

// ======================================================
// QUESTION DATA
// ======================================================

/// <summary>
/// Representa una opción de respuesta de una pregunta.
/// </summary>
[Serializable]
public class EvaluationOptionData
{
    public string id;
    public string text;
}


/// <summary>
/// Representa una pregunta recibida desde Supabase.
/// No contiene la respuesta correcta.
/// </summary>
[Serializable]
public class EvaluationQuestionData
{
    public int question_number;
    public int level;
    public string question_text;
    public EvaluationOptionData[] options;
}


// ======================================================
// ANSWER DATA
// ======================================================

/// <summary>
/// Representa una respuesta seleccionada por el estudiante.
/// </summary>
[Serializable]
public class EvaluationAnswerData
{
    public int question_number;
    public string selected_option;
}


// ======================================================
// GET EVALUATION
// ======================================================

/// <summary>
/// Solicitud para recuperar una evaluación mediante
/// la función RPC get_evaluation.
/// </summary>
[Serializable]
public class GetEvaluationRequest
{
    public string p_evaluation_code;
}


/// <summary>
/// Respuesta de la función RPC get_evaluation.
/// Contiene la disponibilidad, configuración y preguntas.
/// </summary>
[Serializable]
public class GetEvaluationResponse
{
    // Estado de la operación
    public bool success;
    public bool available;
    public string code;
    public string message;

    // Identificación de la evaluación
    public string evaluation_id;
    public string evaluation_code;
    public int version;

    // Información general
    public string title;
    public string description;
    public string instructions;
    public int total_questions;

    // Control de intentos
    public int max_attempts;
    public int completed_attempts;
    public int remaining_attempts;

    // Preguntas
    public EvaluationQuestionData[] questions;
}


// ======================================================
// SUBMIT EVALUATION
// ======================================================

/// <summary>
/// Solicitud para registrar una evaluación mediante
/// la función RPC submit_evaluation.
/// </summary>
[Serializable]
public class SubmitEvaluationRequest
{
    public string p_evaluation_id;
    public int p_evaluation_version;
    public string p_request_id;
    public EvaluationAnswerData[] p_answers;
}


/// <summary>
/// Respuesta de la función RPC submit_evaluation.
/// Contiene la confirmación de almacenamiento y
/// la calificación calculada por Supabase.
/// </summary>
[Serializable]
public class SubmitEvaluationResponse
{
    // Estado de la operación
    public bool success;
    public bool saved;
    public bool replayed;
    public string code;
    public string message;

    // Identificación del registro
    public string attempt_id;
    public string evaluation_id;
    public string evaluation_code;
    public int version;
    public string request_id;

    // Resultado de la evaluación
    public int attempt_number;
    public int score;
    public int total_questions;
    public string submitted_at;
}
