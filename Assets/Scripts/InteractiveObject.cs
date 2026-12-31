using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InteractiveObject : MonoBehaviour, IPointerClickHandler, IHandCursorTarget
{
    [SerializeField] private InteractiveSO data;
    [SerializeField, TextArea] private string returnObservation;
    [SerializeField, TextArea] private string englishReturnObservation;
    [SerializeField] private string sceneAfterReturnObservation;

    public InteractiveSO Data => data;
    public string SceneAfterReturnObservation => sceneAfterReturnObservation;
    public string ObservationText(bool onReturn) =>
        onReturn && !string.IsNullOrWhiteSpace(returnObservation)
            ? GameLanguage.IsEnglish && !string.IsNullOrWhiteSpace(englishReturnObservation)
                ? englishReturnObservation
                : returnObservation
            : data.ObserveText;
    public bool Explored { get; private set; }
    public bool CanUseHandCursor => scene != null && scene.CanInteractWith(this);

    private Coroutine hint;
    private Quaternion restRotation;
    [SerializeField] private InteractiveOutline outline = new InteractiveOutline();
    private Image image;
    private InteractiveScene scene;

    [SerializeField] private InteractiveObject[] requiredObjects = new InteractiveObject[0];

    public bool CanInteract
    {
        get
        {
            foreach (var item in requiredObjects)
            {
                if (item == null || !item.Explored)
                    return false;
            }

            return true;
        }
    }

    private void OnEnable()
    {
        image = GetComponent<Image>();
        scene = GetComponentInParent<InteractiveScene>();
    }

    private void LateUpdate()
    {
        if (scene != null && scene.CanHighlight(this)) outline.Show(image);
        else outline.Hide();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            GetComponentInParent<InteractiveScene>()?.Select(this);
    }

    public void MarkExplored()
    {
        Explored = true;
        StopHint();
    }

    public void ShowHint(AnimationClip clip)
    {
        if (Explored || !isActiveAndEnabled || hint != null || clip == null || clip.length <= 0)
            return;

        restRotation = transform.localRotation;
        hint = StartCoroutine(Shake(clip));
    }

    private IEnumerator Shake(AnimationClip clip)
    {
        for (float time = 0; time < clip.length; time += Time.unscaledDeltaTime)
        {
            clip.SampleAnimation(gameObject, time);
            transform.localRotation = restRotation * transform.localRotation;
            yield return null;
        }
        transform.localRotation = restRotation;
        hint = null;
    }

    private void OnDisable()
    {
        outline.Hide();
        StopHint();
    }

    private void OnDestroy() => outline.Dispose();

    private void StopHint()
    {
        if (hint == null) return;
        StopCoroutine(hint);
        hint = null;
        transform.localRotation = restRotation;
    }
}
