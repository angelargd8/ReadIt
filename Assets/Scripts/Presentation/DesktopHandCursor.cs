using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public interface IHandCursorTarget
{
    bool CanUseHandCursor { get; }
}

[DefaultExecutionOrder(-50)]
public sealed class DesktopHandCursor : MonoBehaviour
{
    [SerializeField] private Sprite hoverHand;
    [SerializeField] private Sprite pressedHand;
    [SerializeField, Min(1f)] private float heightPixels = 56f;

    private Image hand;
    private bool hidSystemCursor;
    private bool inContentScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
#if UNITY_STANDALONE || UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
        if (FindFirstObjectByType<DesktopHandCursor>() != null) return;

        var settings = Resources.Load<DesktopCursorSettings>(nameof(DesktopCursorSettings));
        if (settings == null || settings.Prefab == null)
        {
            Debug.LogError("Assign the hand cursor prefab in Resources/DesktopCursorSettings.");
            return;
        }
        DontDestroyOnLoad(Instantiate(settings.Prefab).gameObject);
#endif
    }

    private void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        hand = new GameObject("Hand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        hand.rectTransform.SetParent(canvas.transform, false);
        hand.rectTransform.pivot = new Vector2(0.4f, 0.99f);
        hand.raycastTarget = false;
        hand.enabled = false;
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += OnSceneChanged;
        OnSceneChanged(default, SceneManager.GetActiveScene());
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;
        RestorePointer();
    }

    private void OnSceneChanged(Scene previous, Scene next)
    {
        inContentScene = next.name != SceneFlowManager.LoadingScene && next.name != nameof(AppState.Bootstrap);
        RestorePointer();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) RestorePointer();
    }

    private void Update()
    {
        var current = EventSystem.current;
        if (!inContentScene || current == null || !current.isActiveAndEnabled || !Application.isFocused ||
            Cursor.lockState == CursorLockMode.Locked)
        {
            RestorePointer();
            return;
        }

        var touchscreen = Touchscreen.current;
        var touch = touchscreen?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasPressedThisFrame))
        {
            Show(pressedHand, touch.position.ReadValue());
            return;
        }

        var mouse = Mouse.current;
        if (Application.isMobilePlatform || mouse == null ||
            (touchscreen != null && Pointer.current == touchscreen))
        {
            RestorePointer();
            return;
        }

        Vector2 position = mouse.position.ReadValue();
        if (position.x < 0 || position.y < 0 || position.x >= Screen.width || position.y >= Screen.height)
        {
            RestorePointer();
            return;
        }
        Show(mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame ? pressedHand : hoverHand, position);
    }

    private void Show(Sprite sprite, Vector2 position)
    {
        if (hand.sprite != sprite)
        {
            hand.sprite = sprite;
            hand.rectTransform.sizeDelta = new Vector2(heightPixels * sprite.rect.width / sprite.rect.height, heightPixels);
        }
        hand.rectTransform.position = position;
        hand.enabled = true;
        if (!Application.isMobilePlatform && Cursor.visible)
        {
            Cursor.visible = false;
            hidSystemCursor = true;
        }
    }

    private void RestorePointer()
    {
        if (hand != null) hand.enabled = false;
        if (!hidSystemCursor) return;
        hidSystemCursor = false;
        Cursor.visible = true;
    }
}
