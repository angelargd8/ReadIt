using UnityEngine;

public class AppNavigationUI : MonoBehaviour
{
    [SerializeField]
    private AppEventChannelsSO events;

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
        events.RequestGameplay();
    }

    public void ReturnToStudentHub()
    {
        events.RequestStudentHub();
    }
}
