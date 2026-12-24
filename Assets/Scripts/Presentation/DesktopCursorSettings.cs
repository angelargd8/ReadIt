using UnityEngine;

public sealed class DesktopCursorSettings : ScriptableObject
{
    [SerializeField] private DesktopHandCursor prefab;
    public DesktopHandCursor Prefab => prefab;
}
