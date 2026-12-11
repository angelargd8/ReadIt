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
        events.RequestLogin(UserRole.Student);
    }

    public void LoginAsTeacher()
    {
        events.RequestLogin(UserRole.Teacher);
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
        events.RequestStudentHub();
    }
}
