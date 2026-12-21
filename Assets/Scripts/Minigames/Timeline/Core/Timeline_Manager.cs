using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TimelineCardSpawner))]
    [RequireComponent(typeof(TimelineCardSelection))]
    [RequireComponent(typeof(TimelineDragController))]
    [RequireComponent(typeof(TimelineValidationController))]
    [RequireComponent(typeof(TimelineCompletionController))]
    public class Timeline_Manager : MonoBehaviour
    {
        [Header("Component References")]

        [SerializeField]
        private TimelineCardSpawner cardSpawner;
        

        [SerializeField]
        private TimelineCardSelection cardSelection;

        [SerializeField]
        private TimelineDragController dragController;
        [SerializeField]
        private TimelineValidationController validationController;
        [SerializeField]
        private TimelineCompletionController completionController;

        public TimelineCompletionController CompletionController =>completionController;

        public bool IsInitialized { get; private set; }

        public TimelineCardSpawner CardSpawner => cardSpawner;

        public TimelineCardSelection CardSelection => cardSelection;

        public TimelineDragController DragController =>
            dragController;

        private void Start()
        {
            TryInitialize();
        }

        public bool TryInitialize()
        {
            if (!Application.isPlaying)
            {
                return false;
            }
            if (completionController == null ||completionController.gameObject != gameObject ||!completionController.TryInitialize())
            {
                Debug.LogError(
                    "Timeline_Manager: " +
                    "Completion system initialization failed.",
                    this
                );

                return false;
            }

            if (IsInitialized)
            {
                return true;
            }

            // Validar el generador.
            if (cardSpawner == null ||
                cardSpawner.gameObject != gameObject ||
                !cardSpawner.isActiveAndEnabled)
            {
                Debug.LogError(
                    "Timeline_Manager: Invalid card spawner reference.",
                    this);

                return false;
            }

            // Validar el sistema de selección.
            if (cardSelection == null ||
                cardSelection.gameObject != gameObject ||
                !cardSelection.isActiveAndEnabled ||
                !cardSelection.HasValidReferences)
            {
                Debug.LogError(
                    "Timeline_Manager: Invalid card selection reference.",
                    this);

                return false;
            }

            // Validar el controlador y los destinos.
            if (dragController == null ||
                dragController.gameObject != gameObject ||
                !dragController.isActiveAndEnabled ||
                !dragController.ValidateConfiguration(
                    cardSpawner.ExpectedCardCount))
            {
                Debug.LogError(
                    "Timeline_Manager: Invalid drag controller configuration.",
                    this);

                return false;
            }

            if (cardSpawner.IsSpawning)
            {
                return false;
            }

            // Generar las cartas.
            if (!cardSpawner.HasSpawned)
            {
                if (!cardSpawner.TrySpawnCards())
                {
                    Debug.LogError(
                        "Timeline_Manager: Initialization failed.",
                        this);

                    return false;
                }
            }

            // Confirmar la generación.
            if (!cardSpawner.HasSpawned ||
                cardSpawner.SpawnedCount !=
                cardSpawner.ExpectedCardCount)
            {
                Debug.LogError(
                    "Timeline_Manager: Invalid generated card count.",
                    this);

                return false;
            }

            // Conectar las interacciones.
            if (!BindCardInteractions())
            {
                cardSelection.ClearSelection();
                cardSpawner.ClearSpawnedCards();

                Debug.LogError(
                    "Timeline_Manager: Card interaction binding failed.",
                    this);

                return false;
            }

            cardSelection.ClearSelection();

            IsInitialized = true;
            if (!validationController.TryInitialize(this))
                {
                    IsInitialized = false;
                    cardSpawner.ClearSpawnedCards();

                    Debug.LogError(
                        "Timeline_Manager: Controls initialization failed.",
                        this);

                    return false;
                }

            Debug.Log(
                $"Timeline_Manager: Initialized successfully with " +
                $"{cardSpawner.SpawnedCount} cards.",
                this);

            return true;
        }

        // Conecta la selección y el arrastre de cada carta.
        private bool BindCardInteractions()
        {
            foreach (Timeline_Card card in cardSpawner.SpawnedCards)
            {
                if (card == null || !card.IsInitialized)
                {
                    return false;
                }

                TimelineCardClick cardClick =
                    card.GetComponent<TimelineCardClick>();

                TimelineCardDrag cardDrag =
                    card.GetComponent<TimelineCardDrag>();

                if (cardClick == null ||
                    !cardClick.isActiveAndEnabled ||
                    !cardClick.Bind(cardSelection))
                {
                    return false;
                }

                if (cardDrag == null ||
                    !cardDrag.isActiveAndEnabled ||
                    !cardDrag.Bind(dragController))
                {
                    return false;
                }
            }

            Debug.Log(
                $"Timeline_Manager: Bound click and drag interactions " +
                $"for {cardSpawner.SpawnedCount} cards.",
                this);

            return true;
        }
    }
}