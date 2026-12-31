using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using Game.Systems.Dialogue.Data;

namespace Game.Systems.DirectInteractions
{
    public class DirectInteractiveObject :
        MonoBehaviour, IPointerClickHandler, IHandCursorTarget
    {
        [Header("Interaction Data")]
        [SerializeField]
        private InteractiveSO data;

        [Header("Optional Narrative")]
        [SerializeField]
        private DialogueData observationDialogue;

        [Header("Interaction Settings")]
        [SerializeField]
        private bool interactionEnabled = true;

        public InteractiveSO Data => data;

        public DialogueData ObservationDialogue =>
            observationDialogue;

        public bool HasDirectObservation =>
            observationDialogue != null ||
            (
                data != null &&
                data.HasObservation &&
                !string.IsNullOrWhiteSpace(
                    data.ObserveText)
            );

        public bool Explored { get; private set; }
        public bool CanUseHandCursor => interactionEnabled && HasDirectObservation &&
            sceneController != null && sceneController.CanExplore();

        public bool InteractionEnabled =>
            interactionEnabled;

        private Coroutine hint;
        private Quaternion restRotation;
        private bool alwaysShowOutline;
        [SerializeField] private InteractiveOutline outline = new InteractiveOutline();
        private Image image;
        private DirectInteractiveScene sceneController;

        public void SetAlwaysShowOutline(bool value)
        {
            alwaysShowOutline = value;
        }

        #region Pointer Interaction

        public void OnPointerClick(
            PointerEventData eventData)
        {
            if (!isActiveAndEnabled ||
                !interactionEnabled ||
                !HasDirectObservation)
            {
                return;
            }

            if (eventData.button !=
                PointerEventData.InputButton.Left)
            {
                return;
            }

            DirectInteractiveScene scene =
                GetComponentInParent
                <DirectInteractiveScene>();

            if (scene == null)
            {
                Debug.LogWarning(
                    "[DirectInteractions] Missing scene controller.",
                    this
                );

                return;
            }

            scene.Select(this);
        }

        #endregion

        #region Interaction State

        public void SetData(InteractiveSO newData)
        {
            if (newData == null)
            {
                Debug.LogWarning(
                    "[DirectInteractions] Invalid interaction data.",
                    this
                );

                return;
            }

            StopHint();

            data = newData;

            observationDialogue = null;

            Explored = false;
        }

        public void SetObservationDialogue(
            DialogueData newDialogue)
        {
            if (newDialogue != null &&
                !newDialogue.IsValid(out string error))
            {
                Debug.LogError(
                    $"[DirectInteractions] Invalid dialogue: {error}",
                    this
                );

                return;
            }

            StopHint();

            observationDialogue = newDialogue;

            Explored = false;
        }

        public void SetInteractionEnabled(bool value)
        {
            interactionEnabled = value;

            if (!value)
            {
                StopHint();
            }
        }

        public void MarkExplored()
        {
            Explored = true;

            StopHint();
        }

        public void ResetExploration()
        {
            Explored = false;
        }

        #endregion

        #region Hint Animation

        public void ShowHint(AnimationClip clip)
        {
            if (Explored ||
                !interactionEnabled ||
                !isActiveAndEnabled ||
                hint != null ||
                clip == null ||
                clip.length <= 0)
            {
                return;
            }

            restRotation = transform.localRotation;

            hint = StartCoroutine(Shake(clip));
        }

        private IEnumerator Shake(AnimationClip clip)
        {
            for (float time = 0;
                 time < clip.length;
                 time += Time.unscaledDeltaTime)
            {
                clip.SampleAnimation(gameObject, time);

                transform.localRotation =
                    restRotation * transform.localRotation;

                yield return null;
            }

            transform.localRotation = restRotation;

            hint = null;
        }

        private void StopHint()
        {
            if (hint == null)
                return;

            StopCoroutine(hint);

            hint = null;

            transform.localRotation = restRotation;
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            image = GetComponent<Image>();
            sceneController = GetComponentInParent<DirectInteractiveScene>();
        }

        private void LateUpdate()
        {
            if (alwaysShowOutline ||
                (!Explored && CanUseHandCursor))
                outline.Show(image);
            else
                outline.Hide();
        }

        private void OnDisable()
        {
            outline.Hide();
            StopHint();
        }

        private void OnDestroy() => outline.Dispose();

        #endregion
    }
}
