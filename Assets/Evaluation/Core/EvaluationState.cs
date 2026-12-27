// ======================================================
// ReadIt - Evaluation
// Estados y contextos de error de la evaluación.
// ======================================================


/// <summary>
/// Representa los estados principales del ciclo de vida
/// de una evaluación.
/// </summary>
public enum EvaluationState
{
    // Recuperando la información desde Supabase.
    Loading = 0,

    // Evaluación disponible y preparada para comenzar.
    Ready = 1,

    // El estudiante está respondiendo las preguntas.
    InProgress = 2,

    // Enviando las respuestas a Supabase.
    Submitting = 3,

    // El almacenamiento del intento ha sido confirmado.
    Completed = 4,

    // Evaluación deshabilitada o intentos agotados.
    Unavailable = 5,

    // Se produjo un error durante una operación.
    Error = 6
}


/// <summary>
/// Identifica la operación durante la cual ocurrió
/// un error en la evaluación.
/// </summary>
public enum EvaluationErrorContext
{
    // No existe un contexto de error activo.
    None = 0,

    // Error durante la recuperación de la evaluación.
    Loading = 1,

    // Error durante el envío de las respuestas.
    Submitting = 2
}
