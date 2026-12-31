using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MenuLocalization : MonoBehaviour
{
    private static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        { "Selecciona tu perfil para comenzar", "Choose your profile to get started" },
        { "Estudiante", "Student" },
        { "Maestro", "Teacher" },
        { "Explora historias y aprende", "Explore stories and learn" },
        { "Gestiona tus clases", "Manage your classes" },
        { "Ingresar", "Continue" },
        { "Regresar", "Back" },
        { "Mi perfil", "My profile" },
        { "Evaluación", "Evaluation" },
        { "Nombre", "Name" },
        { "Configuración adicional", "Additional settings" },
        { "Cambiar Idioma", "Change language" },
        { "Cambiar tipografía", "Change font" },
        { "Cerrar sesión", "Sign out" },
        { "Cambia el idioma", "Choose a language" },
        { "Cambiar a Español", "Switch to Spanish" },
        { "Cambiar a Inglés", "Switch to English" },
        { "Cambia la tipografía", "Choose a font" },
        { "Cambiar a fuentes predeterminadas", "Use default fonts" },
        { "Cambiar a LDF Comic Sans", "Use LDF Comic Sans" },
        { "Cambiar a Mercy Christole SDF", "Use Mercy Christole SDF" },
        { "Cambiar a Avigea SDF", "Use Avigea SDF" },
        { "Cambiar a Liberation Sans", "Use Liberation Sans" },
        {
            "Le arrebataron a su madre al nacer, y la sociedad intentó silenciar su voz. " +
            "Pero en la oscuridad de su duelo, Mary Shelley cosió cada una de sus pérdidas para dar vida a Frankenstein.",
            "Her mother was taken from her at birth, and society tried to silence her voice. " +
            "But in the darkness of her grief, Mary Shelley stitched her losses together to bring Frankenstein to life."
        },
        { "Entrar en la historia", "Enter the story" },
        { "Ingresa tus datos para iniciar sesión", "Enter your details to sign in" },
        { "Correo electrónico:", "Email:" },
        { "Correo Electrónico", "Email address" },
        { "Contraseña:", "Password:" },
        { "Contraseña", "Password" },
        { "Iniciar Sesión", "Sign in" }
    };

    private readonly List<(TMP_Text label, string spanish, string english)> labels =
        new List<(TMP_Text, string, string)>();

    private void Awake()
    {
        foreach (var label in GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.TryGetComponent<ProfileNameView>(out _)) continue;
            var input = label.GetComponentInParent<TMP_InputField>(true);
            if (input != null && input.textComponent == label) continue;

            if (TryGetEnglish(label.text, out string english))
                labels.Add((label, label.text, english));
        }
    }

    internal static bool TryGetEnglish(string source, out string english)
    {
        string key = source?.Trim() ?? "";
        const string classPrefix = "Clase - ";
        if (key.StartsWith(classPrefix, StringComparison.Ordinal))
        {
            english = "Class - " + key.Substring(classPrefix.Length);
            return true;
        }

        return English.TryGetValue(key, out english);
    }

    private void OnEnable()
    {
        GameLanguage.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => GameLanguage.Changed -= Refresh;

    private void Refresh()
    {
        bool english = GameLanguage.IsEnglish;
        foreach (var item in labels)
            item.label.text = english ? item.english : item.spanish;
    }
}
