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
        if (openingBook)
            return;

        if (openBookSound != null && AudioManager.Instance != null)
        {
            StartCoroutine(OpenAfterBookSound());
            return;
        }

        events.RequestGameplay();
    }

    private IEnumerator OpenAfterBookSound()
    {
        openingBook = true;
        AudioManager.Instance.PlaySFX(openBookSound);
        yield return new WaitForSecondsRealtime(openBookSound.length);
        openingBook = false;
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
