using UnityEngine;

public static class RolePermissions
{
    public static bool CanAccess(
        UserRole role,
        AccessMode mode)
    {
        return mode switch
        {
            AccessMode.Student =>
                role == UserRole.Student ||
                role == UserRole.Admin,

            AccessMode.Teacher =>
                role == UserRole.Teacher ||
                role == UserRole.Admin,

            _ => false
        };
    }
}