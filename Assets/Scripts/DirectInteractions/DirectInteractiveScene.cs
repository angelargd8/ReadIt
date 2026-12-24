using System;
using UnityEngine;
using UnityEngine.InputSystem;

using Game.Systems.Dialogue.Core;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Systems.DirectInteractions
{
    public class DirectInteractiveScene : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueEventChannelsSO events;

        [SerializeField]
        private DialogueService dialogueService;

        [Header("Exploration Settings")]
        [SerializeField]
        private bool explorationEnabled = true;

        [Header("Hint Settings")]
        [SerializeField]
        private AnimationClip shake;

        [SerializeField, Min(1f)]
        private float idleSeconds = 15f;

        private DirectInteractiveObject selected;

        private DialogueData interaction;

        private bool awaitingStart;

        private bool ownsInteraction;

        private float nextHint;

        public bool ExplorationEnabled =>
            explorationEnabled;

        public bool IsInteractionActive =>
            interaction != null;

        public event Action<DirectInteractiveObject>
            InteractionCompleted;

        #region Unity Lifecycle

        private void Awake()
        {
            if (events == null ||
                dialogueService == null)
            {
                Debug.LogError(
                    "[DirectInteractions] Missing dependencies.",
                    this
                );

                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (events == null ||
                dialogueService == null)
            {
                return;
            }

            events.DialogueStarted += OnStarted;

            events.DialogueFinished += OnFinished;

            events.DialogueCancelled += OnCancelled;

            events.DialogueRejected += OnRejected;

            ResetTimer();
        }

        private void Update()
        {
            if (!CanExplore())
                return;

            if (Pointer.current != null &&
                Pointer.current.press.wasPressedThisFrame)
            {
                ResetTimer();
            }

            if (Time.unscaledTime >= nextHint)
            {
                HintUnexplored();
            }
        }

        private void OnDisable()
        {
            if (events != null)
            {
                events.DialogueStarted -= OnStarted;

                events.DialogueFinished -= OnFinished;

                events.DialogueCancelled -= OnCancelled;

                events.DialogueRejected -= OnRejected;
            }

            if (interaction != null &&
                dialogueService != null &&
                dialogueService.IsDialogueActive &&
                dialogueService.CurrentDialogue == interaction)
            {
                dialogueService.CancelDialogue();
            }

            ReleaseInteraction();
        }

        #endregion

        #region Exploration Control

        public void SetExplorationEnabled(bool value)
        {
            explorationEnabled = value;

            ResetTimer();
        }

        internal bool CanExplore()
        {
            return isActiveAndEnabled &&
                   explorationEnabled &&
                   dialogueService != null &&
                   dialogueService.isActiveAndEnabled &&
                   !dialogueService.IsDialogueActive &&
                   interaction == null;
        }

        #endregion

        #region Object Selection

        public void Select(DirectInteractiveObject item)
        {
            if (!CanExplore() ||
                item == null ||
                !item.isActiveAndEnabled ||
                !item.InteractionEnabled ||
                !item.HasDirectObservation)
            {
                return;
            }

            if (item.GetComponentInParent
                <DirectInteractiveScene>() != this)
            {
                return;
            }

            selected = item;
            if (item.Data != null)
                item.Data.PlayTouchSound(gameObject);

            ResetTimer();

            Debug.Log(
                $"[DirectInteractions] Selected: {item.name}",
                item
            );

            // Prioridad para una conversación existente.
            if (item.ObservationDialogue != null)
            {
                BeginAssetInteraction(
                    item.ObservationDialogue
                );

                return;
            }

            // Modalidad de texto sencillo.
            var data = item.Data;

            BeginTextInteraction(
                data.ObjectName,
                data.ObserveText
            );
        }

        private void BeginTextInteraction(
            string title,
            string text)
        {
            if (selected == null)
                return;

            if (string.IsNullOrWhiteSpace(title))
            {
                title = selected.name;
            }

            DialogueData runtimeDialogue =
                DialogueData.CreateRuntime(
                    title,
                    DialogueNode.PaginatedNarration(text)
                );

            BeginInteraction(
                runtimeDialogue,
                true
            );
        }

        private void BeginAssetInteraction(
            DialogueData dialogue)
        {
            BeginInteraction(
                dialogue,
                false
            );
        }

        private void BeginInteraction(
            DialogueData dialogue,
            bool ownsDialogue)
        {
            interaction = dialogue;

            ownsInteraction = ownsDialogue;

            if (interaction == null)
            {
                Debug.LogError(
                    "[DirectInteractions] Missing dialogue.",
                    this
                );

                ReleaseInteraction();

                return;
            }

            if (!interaction.IsValid(out string error))
            {
                Debug.LogError(
                    $"[DirectInteractions] Invalid dialogue: {error}",
                    this
                );

                ReleaseInteraction();

                return;
            }

            awaitingStart = true;

            events.RequestDialogue(
                interaction,
                gameObject.scene.handle
            );

            if (awaitingStart)
            {
                Debug.LogError(
                    "[DirectInteractions] No dialogue response.",
                    this
                );

                ReleaseInteraction();
            }
        }

        #endregion

        #region Dialogue Events

        private void OnStarted(DialogueData dialogue)
        {
            ResetTimer();

            if (interaction == null ||
                dialogue != interaction)
            {
                return;
            }

            awaitingStart = false;

            Debug.Log(
                $"[DirectInteractions] Started: " +
                $"{dialogue.DialogueName}",
                this
            );
        }

        private void OnFinished(DialogueData dialogue)
        {
            ResetTimer();

            if (interaction == null ||
                dialogue != interaction)
            {
                return;
            }

            DirectInteractiveObject completedObject =
                selected;

            ReleaseInteraction();

            if (completedObject == null)
                return;

            completedObject.MarkExplored();

            Debug.Log(
                $"[DirectInteractions] Completed: " +
                $"{completedObject.name}",
                completedObject
            );

            InteractionCompleted?.Invoke(
                completedObject
            );
        }

        private void OnCancelled(DialogueData dialogue)
        {
            ResetTimer();

            if (interaction == null ||
                dialogue != interaction)
            {
                return;
            }

            Debug.LogWarning(
                "[DirectInteractions] Interaction cancelled.",
                this
            );

            ReleaseInteraction();
        }

        private void OnRejected(string reason)
        {
            if (!awaitingStart)
                return;

            Debug.LogWarning(
                $"[DirectInteractions] Rejected: {reason}",
                this
            );

            ReleaseInteraction();

            ResetTimer();
        }

        private void ReleaseInteraction()
        {
            // Destruir solamente los diálogos
            // generados durante la ejecución.
            if (interaction != null &&
                ownsInteraction)
            {
                Destroy(interaction);
            }

            interaction = null;

            selected = null;

            awaitingStart = false;

            ownsInteraction = false;
        }

        #endregion

        #region Hint System

        private void ResetTimer()
        {
            nextHint =
                Time.unscaledTime + idleSeconds;
        }

        private void HintUnexplored()
        {
            ResetTimer();

            if (!CanExplore())
                return;

            foreach (var item in
                GetComponentsInChildren
                <DirectInteractiveObject>())
            {
                if (!item.InteractionEnabled ||
                    !item.HasDirectObservation)
                {
                    continue;
                }

                if (item.GetComponentInParent
                    <DirectInteractiveScene>() != this)
                {
                    continue;
                }

                item.ShowHint(shake);
            }
        }

        #endregion
    }
}
