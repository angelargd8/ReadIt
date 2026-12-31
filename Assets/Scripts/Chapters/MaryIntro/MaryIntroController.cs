using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Game.Presentation.Effects;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;
using Game.Systems.DirectInteractions;
using UnityEngine.SceneManagement;

namespace Game.Chapters.MaryIntro
{

    public enum MaryIntroState
    {
        Introduction,
        Exploring,
        ExploringOpenedChest,
        ReadingLetters,
        ChestFalling,
        LettersScattered,
        Transitioning,
        BookAvailable
    }

    public class MaryIntroController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueEventChannelsSO dialogueEvents;

        [SerializeField]
        private DirectInteractiveScene interactiveScene;

        [Header("Narrative Data")]
        [SerializeField]
        private DialogueData introduction;

        [Header("Interactive Objects")]
        [SerializeField]
        private DirectInteractiveObject keyObject;

        [SerializeField]
        private DirectInteractiveObject chestObject;

        [Header("Chest Configuration")]
        [SerializeField]
        private InteractiveSO chestWithKeyData;

        [Header("Opened Chest Narrative")]
        [SerializeField]
        private InteractiveSO openedChestData;

        [SerializeField]
        private DialogueData lettersDiscovery;

        [Header("Chest Fall Sequence")]
        [SerializeField]
        private ScreenShake screenShake;

        [SerializeField]
        private GameObject panelCartas;

        [SerializeField]
        private DialogueData lettersScattered;

        [SerializeField, Min(0f)]
        private float postFallDelay = 0.5f;

        [SerializeField]
        private Image chestImage;

        [SerializeField]
        private Sprite openedChestSprite;

        [Header("Book Return")]
        [SerializeField]
        private GameObject frankensteinBook;

        [SerializeField]
        private Button frankensteinBookButton;

        [SerializeField]
        private ScreenShake bookShake;

        [SerializeField]
        private GameObject panelBook;

        [SerializeField]
        private Button continueBookButton;

        [SerializeField]
        private string bookSceneName = "LaboratoryC3";

        [Header("Exploration State")]
        [SerializeField]
        private bool hasKey;

        [SerializeField]
        private bool chestOpened;
        [SerializeField]
        private MaryIntroState currentState;

        public MaryIntroState CurrentState =>
            currentState;

        [Header("Scene Transition")]
        [SerializeField]
        private string nextSceneName = "Timeline";
        private bool initialized;
        private bool awaitingStart;
        private bool narrativeActive;

        public bool IsCompleted { get; private set; }

        public bool HasKey => hasKey;

        public bool ChestOpened => chestOpened;
        private Coroutine chestFallRoutine;

        private bool closingDialogueRequested;

        private bool closingDialogueActive;

        private bool closingDialogueCompleted;

        private bool sceneLoadRequested;

        private Coroutine sceneTransitionRoutine;

        private static bool returnFromTimelinePending;
        private bool returningFromTimeline;
        private DirectInteractiveObject frankensteinBookInteraction;

        #region Unity Lifecycle

        public static void PrepareForTimelineReturn()
        {
            returnFromTimelinePending = true;
        }

        private void Awake()
        {
            // Bloquear la exploración desde el inicio.
            if (interactiveScene != null)
            {
                interactiveScene.SetExplorationEnabled(false);
            }

            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            frankensteinBookInteraction =
                frankensteinBook.GetComponent<DirectInteractiveObject>();

            if (frankensteinBookInteraction == null)
            {
                Debug.LogError(
                    "[MaryIntro] FrankensteinBook needs a " +
                    "DirectInteractiveObject component.",
                    this
                );

                enabled = false;
                return;
            }

            returningFromTimeline = returnFromTimelinePending;
            returnFromTimelinePending = false;

            hasKey = false;
            chestOpened = false;
            currentState = returningFromTimeline
                ? MaryIntroState.BookAvailable
                : MaryIntroState.Introduction;
            IsCompleted = returningFromTimeline;

            closingDialogueRequested = false;

            closingDialogueActive = false;

            closingDialogueCompleted = false;

            sceneLoadRequested = false;
            sceneTransitionRoutine = null;

            if (panelCartas != null)
            {
                panelCartas.SetActive(false);
            }

            panelBook.SetActive(false);
            frankensteinBook.SetActive(returningFromTimeline);
            frankensteinBookInteraction.SetAlwaysShowOutline(
                returningFromTimeline
            );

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

            interactiveScene.InteractionCompleted +=
                HandleInteractionCompleted;

            frankensteinBookButton.onClick.AddListener(
                HandleFrankensteinBookClicked
            );

            continueBookButton.onClick.AddListener(
                HandleContinueBookClicked
            );
        }

        private void Start()
        {
            if (!initialized)
                return;

            if (returningFromTimeline)
            {
                bookShake.PlayContinuous();
            }
            else
            {
                BeginNarration();
            }
        }

        private void OnDisable()
        {

            if (sceneTransitionRoutine != null)
            {
                StopCoroutine(sceneTransitionRoutine);

                sceneTransitionRoutine = null;
            }

            if (chestFallRoutine != null)
            {
                StopCoroutine(chestFallRoutine);

                chestFallRoutine = null;
            }

            if (screenShake != null)
            {
                screenShake.StopShake();
            }

            if (bookShake != null)
            {
                bookShake.StopShake();
            }

            closingDialogueRequested = false;

            closingDialogueActive = false;

            if (!initialized)
                return;

            frankensteinBookButton.onClick.RemoveListener(
                HandleFrankensteinBookClicked
            );

            continueBookButton.onClick.RemoveListener(
                HandleContinueBookClicked
            );

            dialogueEvents.DialogueStarted -=
                HandleDialogueStarted;

            dialogueEvents.DialogueFinished -=
                HandleDialogueFinished;

            dialogueEvents.DialogueCancelled -=
                HandleDialogueCancelled;

            dialogueEvents.DialogueRejected -=
                HandleDialogueRejected;

            interactiveScene.InteractionCompleted -=
                HandleInteractionCompleted;

            interactiveScene.SetExplorationEnabled(false);

            awaitingStart = false;
            narrativeActive = false;
        }

        #endregion

        #region Narrative Flow

        private void BeginNarration()
        {
            if (awaitingStart ||
                narrativeActive ||
                IsCompleted)
            {
                return;
            }

            awaitingStart = true;

            Debug.Log(
                $"[MaryIntro] Requesting: " +
                $"{introduction.DialogueName}",
                this
            );

            dialogueEvents.RequestDialogue(
                introduction,
                gameObject.scene.handle
            );

            if (awaitingStart)
            {
                InterruptNarration(
                    "Dialogue request received no response."
                );
            }
        }



        private void HandleDialogueStarted(DialogueData dialogue)
        {
            // Inicio de la narración de cierre.
            if (dialogue == lettersScattered &&
                currentState == MaryIntroState.LettersScattered &&
                closingDialogueRequested)
            {
                closingDialogueRequested = false;

                closingDialogueActive = true;

                Debug.Log(
                    "[MaryIntro] Closing narration started.",
                    this
                );

                return;
            }

            // Narración del cofre abierto.
            if (dialogue == lettersDiscovery &&
                currentState ==
                    MaryIntroState.ExploringOpenedChest)
            {
                currentState = MaryIntroState.ReadingLetters;

                interactiveScene.SetExplorationEnabled(false);

                Debug.Log(
                    "[MaryIntro] Reading letters.",
                    this
                );

                return;
            }

            // Narración introductoria.
            if (!awaitingStart ||
                dialogue != introduction)
            {
                return;
            }

            awaitingStart = false;

            narrativeActive = true;

            Debug.Log(
                $"[MaryIntro] Started: {dialogue.DialogueName}",
                this
            );
        }



        private void HandleDialogueFinished(
            DialogueData dialogue)
        {

            if (dialogue == lettersScattered &&
                currentState == MaryIntroState.LettersScattered &&
                closingDialogueActive)
            {
                closingDialogueRequested = false;

                closingDialogueActive = false;

                closingDialogueCompleted = true;

                HandleClosingNarrationCompleted();

                return;
            }

            if (!narrativeActive ||
                dialogue != introduction)
            {
                return;
            }

            awaitingStart = false;
            narrativeActive = false;

            IsCompleted = true;

            Debug.Log(
                "[MaryIntro] Narration completed.",
                this
            );

            EnableExploration();
        }


        private void HandleClosingNarrationCompleted()
        {
            if (currentState != MaryIntroState.LettersScattered ||
                !closingDialogueCompleted ||
                sceneLoadRequested)
            {
                return;
            }

            currentState = MaryIntroState.Transitioning;

            interactiveScene.SetExplorationEnabled(false);

            Debug.Log(
                "[MaryIntro] Closing narration completed.",
                this
            );

            Debug.Log(
                "[MaryIntro] Ready for letters minigame.",
                this
            );

            BeginSceneTransition();
        }

        private void BeginSceneTransition()
        {
            if (!isActiveAndEnabled ||
                currentState != MaryIntroState.Transitioning ||
                !closingDialogueCompleted ||
                sceneLoadRequested ||
                sceneTransitionRoutine != null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(nextSceneName))
            {
                Debug.LogError(
                    "[MaryIntro] Next scene name is empty.",
                    this
                );

                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                Debug.LogError(
                    $"[MaryIntro] Scene unavailable: {nextSceneName}",
                    this
                );

                return;
            }

            sceneLoadRequested = true;

            sceneTransitionRoutine = StartCoroutine(
                LoadNextScene()
            );
        }

        private IEnumerator LoadNextScene()
        {
            // Permitir que finalice el procesamiento
            // del evento narrativo anterior.
            yield return null;

            Debug.Log(
                $"[MaryIntro] Loading scene: {nextSceneName}",
                this
            );

            AsyncOperation operation = null;

            try
            {
                operation = SceneManager.LoadSceneAsync(
                    nextSceneName,
                    LoadSceneMode.Single
                );
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    $"[MaryIntro] Scene loading failed: " +
                    $"{exception.Message}",
                    this
                );
            }

            if (operation == null)
            {
                sceneLoadRequested = false;

                sceneTransitionRoutine = null;

                Debug.LogError(
                    "[MaryIntro] Unable to load next scene.",
                    this
                );

                yield break;
            }

            yield return operation;

            sceneTransitionRoutine = null;
        }


        private void HandleDialogueCancelled(
            DialogueData dialogue)
        {

            if (dialogue == lettersScattered &&
                currentState == MaryIntroState.LettersScattered &&
                (closingDialogueRequested || closingDialogueActive))
            {
                closingDialogueRequested = false;

                closingDialogueActive = false;

                closingDialogueCompleted = false;

                Debug.LogWarning(
                    "[MaryIntro] Closing narration cancelled.",
                    this
                );

                return;
            }

            // Cancelación de la lectura de las cartas.
            if (dialogue == lettersDiscovery &&
                currentState ==
                    MaryIntroState.ReadingLetters)
            {
                EnableExploration();

                Debug.Log(
                    "[MaryIntro] Letters discovery cancelled.",
                    this
                );

                return;
            }

            // Cancelación de la introducción.
            if ((!awaitingStart && !narrativeActive) ||
                dialogue != introduction)
            {
                return;
            }

            InterruptNarration(
                "The active dialogue was cancelled."
            );
        }


        private void HandleDialogueRejected(
            string reason)
        {

            if (closingDialogueRequested)
            {
                closingDialogueRequested = false;

                closingDialogueActive = false;

                Debug.LogError(
                    $"[MaryIntro] Closing narration rejected: {reason}",
                    this
                );

                return;
            }

            if (!awaitingStart)
                return;

            InterruptNarration(
                $"Dialogue rejected: {reason}"
            );
        }

        private void InterruptNarration(string reason)
        {
            awaitingStart = false;
            narrativeActive = false;

            interactiveScene.SetExplorationEnabled(false);

            Debug.LogError(
                $"[MaryIntro] Narration interrupted: {reason}",
                this
            );
        }

        #endregion

        
        #region Exploration


        private void HandleLettersDiscoveryCompleted()
        {
            if (currentState != MaryIntroState.ReadingLetters ||
                chestFallRoutine != null)
            {
                return;
            }

            currentState = MaryIntroState.ChestFalling;

            // Bloquear todas las interacciones.
            interactiveScene.SetExplorationEnabled(false);

            chestObject.SetInteractionEnabled(false);

            Debug.Log(
                "[MaryIntro] Letters discovery completed.",
                this
            );

            Debug.Log(
                "[MaryIntro] Starting chest fall sequence.",
                this
            );

            chestFallRoutine = StartCoroutine(
                ChestFallSequence()
            );
        }


        private IEnumerator ChestFallSequence()
        {
            // Esperar a que el sistema narrativo termine
            // de procesar la conversación anterior.
            yield return null;

            Debug.Log(
                "[MaryIntro] Playing screen shake.",
                this
            );

            // Reproducir el shake y esperar su finalización.
            yield return screenShake.PlayAndWait();

            Debug.Log(
                "[MaryIntro] Screen shake completed.",
                this
            );

            // Mostrar las cartas desordenadas.
            panelCartas.SetActive(true);

            currentState = MaryIntroState.LettersScattered;

            Debug.Log(
                "[MaryIntro] Scattered letters displayed.",
                this
            );

            // Permitir que el jugador observe la imagen.
            yield return new WaitForSecondsRealtime(
                postFallDelay
            );

            chestFallRoutine = null;

            // Iniciar la narración de cierre.
            BeginClosingNarration();
        }


        private void BeginClosingNarration()
        {
            if (currentState != MaryIntroState.LettersScattered ||
                closingDialogueRequested ||
                closingDialogueActive ||
                closingDialogueCompleted)
            {
                return;
            }

            closingDialogueRequested = true;

            Debug.Log(
                "[MaryIntro] Requesting closing narration.",
                this
            );

            dialogueEvents.RequestDialogue(
                lettersScattered,
                gameObject.scene.handle
            );

            // Comprobar si la solicitud recibió respuesta.
            if (closingDialogueRequested)
            {
                closingDialogueRequested = false;

                Debug.LogError(
                    "[MaryIntro] No response to closing narration.",
                    this
                );
            }
        }



        private void EnableExploration()
        {
            currentState = chestOpened
                ? MaryIntroState.ExploringOpenedChest
                : MaryIntroState.Exploring;

            interactiveScene.SetExplorationEnabled(true);

            Debug.Log(
                $"[MaryIntro] State: {currentState}",
                this
            );

            Debug.Log(
                "[MaryIntro] Exploration enabled.",
                this
            );
        }


        private void HandleInteractionCompleted(
            DirectInteractiveObject item)
        {
            if (!IsCompleted || item == null)
                return;

            // Recolección de la llave.
            if (item == keyObject)
            {
                CollectKey();

                return;
            }

            // Interacciones del cofre.
            if (item == chestObject)
            {
                if (!hasKey)
                {
                    Debug.Log(
                        "[MaryIntro] Chest is locked.",
                        item
                    );

                    return;
                }

                if (!chestOpened)
                {
                    OpenChest();

                    return;
                }

                if (currentState ==
                        MaryIntroState.ReadingLetters &&
                    item.ObservationDialogue == lettersDiscovery)
                {
                    HandleLettersDiscoveryCompleted();

                    return;
                }

                return;
            }

            // Otros objetos.
            Debug.Log(
                $"[MaryIntro] Object explored: {item.name}",
                item
            );
        }



        private void CollectKey()
        {
            if (hasKey)
                return;

            hasKey = true;

            keyObject.SetInteractionEnabled(false);

            keyObject.gameObject.SetActive(false);

            chestObject.SetData(chestWithKeyData);

            Debug.Log(
                "[MaryIntro] Key collected.",
                this
            );
        }


        private void OpenChest()
        {
            if (!hasKey || chestOpened)
                return;

            chestOpened = true;

            // Mostrar el cofre abierto.
            chestImage.sprite = openedChestSprite;

            // Actualizar los datos del objeto.
            chestObject.SetData(openedChestData);

            // Asociar la conversación completa.
            chestObject.SetObservationDialogue(
                lettersDiscovery
            );

            // Mantener disponible la interacción.
            chestObject.SetInteractionEnabled(true);

            // Regresar a la segunda exploración.
            EnableExploration();

            Debug.Log(
                "[MaryIntro] Chest opened.",
                this
            );

            Debug.Log(
                "[MaryIntro] Opened chest ready for exploration.",
                this
            );
        }


        #endregion


        #region Validation

        private bool ValidateReferences()
        {

            if (dialogueEvents == null ||
                interactiveScene == null ||
                introduction == null ||
                keyObject == null ||
                chestObject == null ||
                chestWithKeyData == null ||
                chestImage == null ||
                openedChestSprite == null ||
                openedChestData == null ||
                lettersDiscovery == null ||
                frankensteinBook == null ||
                frankensteinBookButton == null ||
                bookShake == null ||
                panelBook == null ||
                continueBookButton == null)
            {
                Debug.LogError(
                    "[MaryIntro] Missing required references.",
                    this
                );

                return false;
            }

            if (keyObject == chestObject)
            {
                Debug.LogError(
                    "[MaryIntro] Key and chest must be distinct objects.",
                    this
                );

                return false;
            }

            if (keyObject.Data == null ||
                chestObject.Data == null)
            {
                Debug.LogError(
                    "[MaryIntro] Missing interactive data.",
                    this
                );

                return false;
            }

            if (!introduction.IsValid(out string error))
            {
                Debug.LogError(
                    $"[MaryIntro] Invalid dialogue: {error}",
                    this
                );

                return false;
            }

            if (!lettersDiscovery.IsValid(
                out string discoveryError))
            {
                Debug.LogError(
                    $"[MaryIntro] Invalid letters discovery: " +
                    $"{discoveryError}",
                    this
                );

                return false;
            }

            if (lettersDiscovery == introduction)
            {
                Debug.LogError(
                    "[MaryIntro] Introduction and letters discovery " +
                    "must be different dialogues.",
                    this
                );

                return false;
            }


            if (screenShake == null ||
                panelCartas == null ||
                lettersScattered == null)
            {
                Debug.LogError(
                    "[MaryIntro] Missing chest fall references.",
                    this
                );

                return false;
            }

            if (!lettersScattered.IsValid(out string scatteredError))
            {
                Debug.LogError(
                    $"[MaryIntro] Invalid closing dialogue: {scatteredError}",
                    this
                );

                return false;
            }

            if (lettersScattered == introduction ||
                lettersScattered == lettersDiscovery)
            {
                Debug.LogError(
                    "[MaryIntro] Closing dialogue must be a different asset.",
                    this
                );

                return false;
            }

            if (panelCartas.transform.IsChildOf(screenShake.transform))
            {
                Debug.LogError(
                    "[MaryIntro] PanelCartas must be outside the shake container.",
                    this
                );

                return false;
            }

            return true;
        }

        private void HandleFrankensteinBookClicked()
        {
            if (!returningFromTimeline ||
                !frankensteinBook.activeInHierarchy ||
                sceneLoadRequested)
            {
                return;
            }

            frankensteinBookInteraction.SetAlwaysShowOutline(false);
            bookShake.StopShake();
            frankensteinBook.SetActive(false);
            panelBook.SetActive(true);
        }

        private void HandleContinueBookClicked()
        {
            if (!returningFromTimeline ||
                !panelBook.activeInHierarchy ||
                sceneLoadRequested)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(bookSceneName) ||
                !Application.CanStreamedLevelBeLoaded(bookSceneName))
            {
                Debug.LogError(
                    $"[MaryIntro] Scene unavailable: {bookSceneName}",
                    this
                );

                return;
            }

            sceneLoadRequested = true;

            try
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(
                    bookSceneName,
                    LoadSceneMode.Single
                );

                if (operation == null)
                {
                    sceneLoadRequested = false;
                    Debug.LogError(
                        "[MaryIntro] Unable to load the book destination.",
                        this
                    );

                    return;
                }

                panelBook.SetActive(false);
            }
            catch (System.Exception exception)
            {
                sceneLoadRequested = false;
                Debug.LogError(
                    $"[MaryIntro] Book destination loading failed: " +
                    $"{exception.Message}",
                    this
                );
            }
        }

        #endregion

        [ContextMenu("Retry Closing Narration")]
        private void RetryClosingNarration()
        {
            if (!Application.isPlaying ||
                !isActiveAndEnabled)
            {
                return;
            }

            BeginClosingNarration();
        }

        [ContextMenu("Retry Scene Transition")]
        private void RetrySceneTransition()
        {
            if (!Application.isPlaying ||
                !isActiveAndEnabled)
            {
                return;
            }

            BeginSceneTransition();
        }

    }
}
