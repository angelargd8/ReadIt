using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Chapters.Cap3
{
    public class Chapter3Controller :
        MonoBehaviour, IDragHandler
    {
        [Header("Dependencies")]
        [SerializeField]
        private AppEventChannelsSO appEvents;

        [SerializeField]
        private DialogueEventChannelsSO dialogueEvents;

        [Header("Narrative Data")]
        [SerializeField]
        private DialogueData introduction;

        [SerializeField]
        private DialogueData reflection;

        [SerializeField]
        private DialogueData closing;

        [Header("Workshop")]
        [SerializeField]
        private GameObject frankenstina;

        [SerializeField]
        private GameObject clothingControls;

        [SerializeField]
        private Button createButton;

        [SerializeField]
        private TMP_Text createLabel;

        [Header("Image Presentation")]
        [SerializeField]
        private Button frankensteinPanel;

        private enum ChapterStage
        {
            None,
            Introduction,
            Customization,
            Created,
            Reflection,
            Image,
            Closing,
            Completed,
            Interrupted
        }

        private ChapterStage currentStage =
            ChapterStage.None;

        private DialogueData expectedDialogue;

        private bool initialized;
        private bool awaitingStart;

        private Coroutine completionRoutine;

        #region Unity Lifecycle

        private void Awake()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            ShowWorkshop(false);

            frankensteinPanel.gameObject.SetActive(false);

            createLabel.text = "Crear";

            initialized = true;
        }

        private void OnEnable()
        {
            if (!initialized)
                return;

            dialogueEvents.DialogueStarted +=
                HandleDialogueStarted;

            dialogueEvents.DialogueFinished +=
                HandleDialogueFinished;

            dialogueEvents.DialogueCancelled +=
                HandleDialogueCancelled;

            dialogueEvents.DialogueRejected +=
                HandleDialogueRejected;

            createButton.onClick.AddListener(
                HandleCreateOrDestroy
            );

            frankensteinPanel.onClick.AddListener(
                HandleCloseImage
            );
        }

        private void Start()
        {
            if (!initialized)
                return;

            BeginDialogue(
                ChapterStage.Introduction,
                introduction
            );
        }

        private void OnDisable()
        {
            if (!initialized)
                return;

            dialogueEvents.DialogueStarted -=
                HandleDialogueStarted;

            dialogueEvents.DialogueFinished -=
                HandleDialogueFinished;

            dialogueEvents.DialogueCancelled -=
                HandleDialogueCancelled;

            dialogueEvents.DialogueRejected -=
                HandleDialogueRejected;

            createButton.onClick.RemoveListener(
                HandleCreateOrDestroy
            );

            frankensteinPanel.onClick.RemoveListener(
                HandleCloseImage
            );

            if (completionRoutine != null)
            {
                StopCoroutine(completionRoutine);
                completionRoutine = null;
            }

            awaitingStart = false;
            expectedDialogue = null;
        }

        #endregion

        #region Narrative Flow

        private void BeginDialogue(
            ChapterStage stage,
            DialogueData dialogue)
        {
            currentStage = stage;

            expectedDialogue = dialogue;

            awaitingStart = true;

            Debug.Log(
                $"[Cap3] Requesting: {dialogue.DialogueName}",
                this
            );

            dialogueEvents.RequestDialogue(
                dialogue,
                gameObject.scene.handle
            );

            // Las solicitudes y notificaciones actuales
            // del servicio son síncronas.
            if (awaitingStart)
            {
                InterruptChapter(
                    "Dialogue request received no response."
                );
            }
        }

        private void HandleDialogueStarted(
            DialogueData dialogue)
        {
            if (!awaitingStart ||
                dialogue != expectedDialogue)
            {
                return;
            }

            awaitingStart = false;

            Debug.Log(
                $"[Cap3] Started: {dialogue.DialogueName}",
                this
            );
        }

        private void HandleDialogueFinished(
            DialogueData dialogue)
        {
            if (expectedDialogue == null ||
                dialogue != expectedDialogue)
            {
                return;
            }

            expectedDialogue = null;
            awaitingStart = false;

            switch (currentStage)
            {
                case ChapterStage.Introduction:

                    currentStage =
                        ChapterStage.Customization;

                    ShowWorkshop(true);

                    break;

                case ChapterStage.Reflection:

                    currentStage =
                        ChapterStage.Image;

                    frankensteinPanel.gameObject
                        .SetActive(true);

                    break;

                case ChapterStage.Closing:

                    currentStage =
                        ChapterStage.Completed;

                    completionRoutine =
                        StartCoroutine(CompleteChapter());

                    break;
            }

            Debug.Log(
                $"[Cap3] Stage: {currentStage}",
                this
            );
        }

        private void HandleDialogueCancelled(
            DialogueData dialogue)
        {
            if (expectedDialogue == null ||
                dialogue != expectedDialogue)
            {
                return;
            }

            InterruptChapter(
                "The active dialogue was cancelled."
            );
        }

        private void HandleDialogueRejected(
            string reason)
        {
            if (!awaitingStart)
                return;

            InterruptChapter(
                $"Dialogue rejected: {reason}"
            );
        }

        #endregion

        #region Workshop

        private void HandleCreateOrDestroy()
        {
            switch (currentStage)
            {
                case ChapterStage.Customization:

                    currentStage =
                        ChapterStage.Created;

                    createLabel.text = "Destruir";

                    break;

                case ChapterStage.Created:

                    ShowWorkshop(false);

                    BeginDialogue(
                        ChapterStage.Reflection,
                        reflection
                    );

                    break;
            }
        }

        private void ShowWorkshop(bool visible)
        {
            frankenstina.SetActive(visible);

            clothingControls.SetActive(visible);

            createButton.gameObject.SetActive(visible);
        }

        #endregion

        #region Image Presentation

        private void HandleCloseImage()
        {
            if (currentStage != ChapterStage.Image)
                return;

            frankensteinPanel.gameObject.SetActive(false);

            BeginDialogue(
                ChapterStage.Closing,
                closing
            );
        }

        #endregion

        #region Input

        public void OnDrag(PointerEventData eventData)
        {
            eventData.eligibleForClick = false;
        }

        #endregion

        #region Chapter Completion

        private IEnumerator CompleteChapter()
        {
            // Esperar a que termine la publicación
            // de DialogueFinished.
            yield return null;

            completionRoutine = null;

            if (!isActiveAndEnabled ||
                currentStage != ChapterStage.Completed)
            {
                yield break;
            }

            Debug.Log(
                "[Cap3] Chapter completed.",
                this
            );

            if (appEvents == null ||
                !appEvents.TryRequestStudentHub())
            {
                SceneFlowManager.LoadStandalone(
                    "StudentHub"
                );
            }
        }

        private void InterruptChapter(string reason)
        {
            awaitingStart = false;

            expectedDialogue = null;

            currentStage = ChapterStage.Interrupted;

            ShowWorkshop(false);

            frankensteinPanel.gameObject.SetActive(false);

            Debug.LogError(
                $"[Cap3] Chapter interrupted: {reason}",
                this
            );
        }

        #endregion

        #region Validation

        private bool ValidateReferences()
        {
            if (dialogueEvents == null ||
                introduction == null ||
                reflection == null ||
                closing == null ||
                frankenstina == null ||
                clothingControls == null ||
                createButton == null ||
                createLabel == null ||
                frankensteinPanel == null)
            {
                Debug.LogError(
                    "[Cap3] Missing required references.",
                    this
                );

                return false;
            }

            if (introduction == reflection ||
                introduction == closing ||
                reflection == closing)
            {
                Debug.LogError(
                    "[Cap3] Narrative assets must be distinct.",
                    this
                );

                return false;
            }

            if (!ValidateDialogue(introduction) ||
                !ValidateDialogue(reflection) ||
                !ValidateDialogue(closing))
            {
                return false;
            }

            return true;
        }

        private bool ValidateDialogue(
            DialogueData dialogue)
        {
            if (dialogue.IsValid(out string error))
                return true;

            Debug.LogError(
                $"[Cap3] Invalid dialogue " +
                $"'{dialogue.DialogueName}': {error}",
                this
            );

            return false;
        }

        #endregion
    }
}
