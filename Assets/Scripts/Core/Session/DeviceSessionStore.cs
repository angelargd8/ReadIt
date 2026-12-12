using System;
using System.Runtime.InteropServices;
using UnityEngine;

internal static class DeviceSessionStore
{
    [Serializable]
    internal class SavedSession
    {
        public string project;
        public AccessMode mode;
        public string refreshToken;
    }

    public static SavedSession Read(string project)
    {
        try
        {
            string json = ReadProtected();
            if (string.IsNullOrEmpty(json))
                return null;

            var saved = JsonUtility.FromJson<SavedSession>(json);
            if (saved != null && saved.project == project && !string.IsNullOrEmpty(saved.refreshToken)
                && (saved.mode == AccessMode.Student || saved.mode == AccessMode.Teacher))
                return saved;
        }
        catch (Exception)
        {
            Debug.LogWarning("[Session] No se pudo recuperar la sesión guardada.");
        }
        return null;
    }

    public static void Save(string project, AccessMode mode, string refreshToken)
    {
        var saved = new SavedSession { project = project, mode = mode, refreshToken = refreshToken };
        try
        {
            WriteProtected(JsonUtility.ToJson(saved));
        }
        catch (Exception)
        {
            Clear();
            Debug.LogWarning("[Session] No se pudo guardar la sesión en este dispositivo.");
        }
    }

    public static void Clear()
    {
        try
        {
            WriteProtected(null);
        }
        catch (Exception)
        {
            Debug.LogWarning("[Session] No se pudo borrar la sesión del almacén seguro.");
        }
    }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private const string Target = "ReadIt/Supabase/Session";
    private const uint Generic = 1;
    private const uint LocalMachine = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public uint flags, type;
        public string target, comment;
        public long lastWritten;
        public uint size;
        public IntPtr data;
        public uint persist, attributeCount;
        public IntPtr attributes, alias;
        public string userName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredReadW(string name, uint type, uint flags, out IntPtr result);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWriteW(ref Credential value, uint flags);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDeleteW(string name, uint type, uint flags);
    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr result);

    private static string ReadProtected()
    {
        if (!CredReadW(Target, Generic, 0, out IntPtr result))
            return null;
        try
        {
            var value = Marshal.PtrToStructure<Credential>(result);
            return Marshal.PtrToStringUni(value.data, (int)value.size / 2);
        }
        finally
        {
            CredFree(result);
        }
    }

    private static void WriteProtected(string json)
    {
        if (json == null)
        {
            const int notFound = 1168;
            if (!CredDeleteW(Target, Generic, 0) && Marshal.GetLastWin32Error() != notFound)
                throw new InvalidOperationException();
            return;
        }

        var value = new Credential
        {
            type = Generic, target = Target, persist = LocalMachine, userName = "ReadIt",
            size = (uint)json.Length * 2, data = Marshal.StringToCoTaskMemUni(json)
        };
        try
        {
            if (!CredWriteW(ref value, 0))
                throw new InvalidOperationException();
        }
        finally
        {
            Marshal.ZeroFreeCoTaskMemUnicode(value.data);
        }
    }
#elif UNITY_ANDROID && !UNITY_EDITOR
    private static string ReadProtected()
    {
        using var store = new AndroidJavaClass("com.readit.auth.DeviceSession");
        var activity = UnityEngine.Android.AndroidApplication.currentActivity;
        return store.CallStatic<string>("read", activity);
    }

    private static void WriteProtected(string json)
    {
        using var store = new AndroidJavaClass("com.readit.auth.DeviceSession");
        var activity = UnityEngine.Android.AndroidApplication.currentActivity;
        store.CallStatic("write", activity, json ?? string.Empty);
    }
#else
    private static string ReadProtected() => null;
    private static void WriteProtected(string json) { }
#endif
}
