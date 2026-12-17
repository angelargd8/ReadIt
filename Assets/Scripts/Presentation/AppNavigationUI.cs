using System.Collections;
using UnityEngine;

public class AppNavigationUI : MonoBehaviour
{
    [SerializeField]
    private AppEventChannelsSO events;

    [SerializeField] private AudioClip openBookSound;
    private bool openingBook;

    public void LoginAsStudent()
    {
        events.RequestLogin(AccessMode.Student);
    }

    public void LoginAsTeacher()
    {
        events.RequestLogin(AccessMode.Teacher);
    }

    public void Logout()
    {
        events.RequestLogout();
    }

    public void OpenGameplay()
    {
        OpenBookRoute(null);
    }

    public void OpenBookRoute(BookDefinitionSO book)
    {
        if (openingBook)
            return;

        if (openBookSound != null && AudioManager.Instance != null)
        {
            StartCoroutine(OpenAfterBookSound(book));
            return;
        }

        RequestBookRoute(book);
    }

    private IEnumerator OpenAfterBookSound(BookDefinitionSO book)
    {
        openingBook = true;
        AudioManager.Instance.PlaySFX(openBookSound);
        yield return new WaitForSecondsRealtime(openBookSound.length);
        openingBook = false;
        RequestBookRoute(book);
    }

    private void RequestBookRoute(BookDefinitionSO book)
    {
        if (book == null)
        {
            events.RequestGameplay();
            return;
        }

        if (book.introduction != null)
        {
            events.RequestNarrative(
                book.introduction,
                book.destinationScene);
            return;
        }

        if (!string.IsNullOrWhiteSpace(book.destinationScene))
        {
            events.RequestGameplayDestination(book.destinationScene);
            return;
        }

        events.RequestGameplay();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        openingBook = false;
    }

    public void ReturnToStudentHub()
    {
        if (!events.TryRequestStudentHub())
            SceneFlowManager.LoadStandalone("StudentHub");
    }

    public void OpenProfile() => OpenStudentMenu(AppState.Profile);
    public void OpenFontSettings() => OpenStudentMenu(AppState.ConfigTipografias);
    public void OpenLanguageSettings() => OpenStudentMenu(AppState.ConfigIdiomas);

    private void OpenStudentMenu(AppState menu)
    {
        if (!events.TryRequestStudentMenu(menu))
            SceneFlowManager.LoadStandalone(menu.ToString());
    }
}
