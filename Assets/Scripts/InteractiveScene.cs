using Game.Presentation.Effects;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InteractiveScene : MonoBehaviour
{
    [SerializeField] private DialogueEventChannelsSO events;
    [SerializeField] private AppEventChannelsSO appEvents;
    [SerializeField] private DialogueData openingDialogue;
    [SerializeField] private string alternateOpeningFromScene;
    [SerializeField] private DialogueData alternateOpeningDialogue;
    [SerializeField] private InteractiveObject alternateOpeningTarget;
    [SerializeField] private string alternateOpeningDestination;
    [SerializeField] private ScreenShake alternateOpeningShake;
    [SerializeField] private AnimationClip shake;
    [SerializeField, Min(1f)] private float idleSeconds = 15f;
    [SerializeField] private RectTransform choiceMenu;
    [SerializeField] private Button observeButton;
    [SerializeField] private Button interactButton;
    [SerializeField] private Vector2 choiceMenuOffset = new Vector2(0f, 60f);
    [Header("Exploración al regresar")]
    [SerializeField] private string returnFromScene;
    [SerializeField] private InteractiveObject[] returnOrder = System.Array.Empty<InteractiveObject>();

    private InteractiveObject selected;
    private DialogueData interaction;
    private DialogueData activeDialogue;
    private InteractionAction pendingAction;
    private DialogueSO pendingDialogue;
    private InteractiveSO pendingData;
    private string pendingDestination;
    private string pendingReturnScene;
    private float nextHint;
    private bool menuListenersBound;
    private bool usingAlternateOpening;
    private int returnStep = -1;

    private void Awake()
    {
        var flow = FindFirstObjectByType<SceneFlowManager>();
        if (flow == null || string.IsNullOrEmpty(flow.PreviousContentSceneName)) return;
        if (flow.PreviousContentSceneName == alternateOpeningFromScene && alternateOpeningDialogue != null)
        {
            usingAlternateOpening = true;
            openingDialogue = alternateOpeningDialogue;
        }
        if (flow.PreviousContentSceneName == returnFromScene && returnOrder.Length > 0)
            returnStep = 0;
    }

    private void OnEnable()
    {
        events.DialogueStarted += OnStarted;
        events.DialogueNodeChanged += OnPage;
        events.DialogueFinished += OnFinished;
        events.DialogueCancelled += OnCancelled;
        ResolveChoiceMenuReferences();
        BindChoiceMenu();
        ResetTimer();
    }

    private void Start()
    {
        if (usingAlternateOpening && alternateOpeningShake != null)
            alternateOpeningShake.PlayContinuous();
        if (returnStep < 0 && openingDialogue != null)
            events.RequestDialogue(openingDialogue, gameObject.scene.handle);
        else
            HintUnexplored();
    }

    private void Update()
    {
        if (activeDialogue != null) return;
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            ResetTimer();
        if (Time.unscaledTime >= nextHint)
            HintUnexplored();
    }

    private void HintUnexplored()
    {
        ResetTimer();
        foreach (var item in GetComponentsInChildren<InteractiveObject>())
            if (CanSelect(item) && (item.Data.HasObservation || item.Data.HasUse))
                item.ShowHint(shake);
    }

    private bool CanSelect(InteractiveObject item) =>
        item != null && item.Data != null && item.CanInteract &&
        (!usingAlternateOpening || alternateOpeningTarget == null || item == alternateOpeningTarget) &&
        (returnStep < 0 || item == returnOrder[returnStep]);

    internal bool CanInteractWith(InteractiveObject item) =>
        isActiveAndEnabled && activeDialogue == null && CanSelect(item) &&
        (item.Data.HasObservation || item.Data.HasUse);

    internal bool CanHighlight(InteractiveObject item) => !item.Explored && CanInteractWith(item);

    private void ResetTimer() => nextHint = Time.unscaledTime + idleSeconds;

    public void Select(InteractiveObject item)
    {
        if (!CanInteractWith(item)) return;
        var data = item.Data;
        if (usingAlternateOpening && item == alternateOpeningTarget)
        {
            data.PlayTouchSound(gameObject);
            appEvents.RequestGameplayDestination(alternateOpeningDestination);
            return;
        }

        if (selected == item && choiceMenu != null && choiceMenu.gameObject.activeSelf)
        {
            HideChoiceMenu();
            selected = null;
            return;
        }

        selected = item;
        data.PlayTouchSound(gameObject);
        ResetTimer();

        if (choiceMenu != null)
            UpdateChoiceMenu(data);
        else if (data.HasUse)
            OpenUse();
        else
            OpenObservation();
    }

    private void UpdateChoiceMenu(InteractiveSO data)
    {
        if (choiceMenu == null || selected == null)
            return;

        RectTransform itemRect = selected.GetComponent<RectTransform>();
        if (itemRect != null)
        {
            RectTransform menuParent =
                choiceMenu.parent as RectTransform;
            RectTransform itemParent =
                itemRect.parent as RectTransform;

            if (menuParent == itemParent)
            {
                choiceMenu.anchoredPosition =
                    itemRect.anchoredPosition +
                    choiceMenuOffset +
                    new Vector2(
                        0f,
                        itemRect.rect.height *
                        itemRect.localScale.y * 0.5f
                    );
            }
        }

        if (observeButton != null)
            observeButton.gameObject.SetActive(data.HasObservation);
        if (interactButton != null)
            interactButton.gameObject.SetActive(data.HasUse);

        choiceMenu.gameObject.SetActive(true);
    }

    private void ResolveChoiceMenuReferences()
    {
        if (choiceMenu == null)
        {
            Transform menu = transform.Find("ButtonsChoices");
            if (menu == null)
            {
                foreach (Transform item
                         in GetComponentsInChildren<Transform>(true))
                {
                    if (item.name == "ButtonsChoices")
                    {
                        menu = item;
                        break;
                    }
                }
            }
            choiceMenu = menu as RectTransform;
        }

        if (choiceMenu != null)
        {
            observeButton = observeButton != null
                ? observeButton
                : choiceMenu.Find("ButtonObserve")?.GetComponent<Button>();
            interactButton = interactButton != null
                ? interactButton
                : choiceMenu.Find("ButtonInteract")?.GetComponent<Button>();
        }
    }

    private void BindChoiceMenu()
    {
        if (menuListenersBound)
            return;

        if (observeButton != null)
            observeButton.onClick.AddListener(OpenObservation);
        if (interactButton != null)
            interactButton.onClick.AddListener(OpenUse);
        menuListenersBound = true;
    }

    private void OpenObservation()
    {
        if (selected == null) return;
        string destination = returnStep >= 0 ? selected.SceneAfterReturnObservation : null;
        ExecuteInteraction(
            selected.Data,
            selected.ObservationText(returnStep >= 0),
            selected.Data.ObserveAction,
            selected.Data.ObserveDialogue,
            destination);
    }

    private void OpenUse()
    {
        if (selected != null)
            ExecuteInteraction(
                selected.Data,
                selected.Data.UseText,
                selected.Data.UseAction,
                selected.Data.UseDialogue);
    }

    private void ExecuteInteraction(
        InteractiveSO data,
        string text,
        InteractionAction action,
        DialogueSO dialogue,
        string destination = null)
    {
        if (selected == null || data == null)
            return;

        pendingAction = action;
        pendingDialogue = dialogue;
        pendingData = data;
        pendingReturnScene = string.IsNullOrWhiteSpace(destination) ? null : destination.Trim();
        pendingDestination = string.IsNullOrWhiteSpace(data.SceneAfterDialogue)
            ? gameObject.scene.name : data.SceneAfterDialogue.Trim();

        if (string.IsNullOrWhiteSpace(text))
        {
            HideChoiceMenu();
            CompleteSelection();
            selected = null;
            ExecuteAction(data);
            return;
        }

        string title = string.IsNullOrWhiteSpace(data.ObjectName)
            ? data.name
            : data.ObjectName;

        interaction = DialogueData.CreateRuntime(
            title,
            DialogueNode.PaginatedNarration(text)
        );

        HideChoiceMenu();
        if (returnStep < 0) selected.MarkExplored();
        events.RequestDialogue(interaction, gameObject.scene.handle);
        if (activeDialogue != interaction)
            ReleaseInteraction();
    }

    private void HideChoiceMenu()
    {
        if (choiceMenu != null)
            choiceMenu.gameObject.SetActive(false);
    }

    private void OnStarted(DialogueData dialogue) => activeDialogue = dialogue;

    private void OnPage(DialogueNode node, int page, bool canGoBack)
    {
        if (returnStep < 0 && selected != null && activeDialogue == interaction && page > 1)
            selected.MarkExplored();
    }

    private void CompleteSelection()
    {
        selected.MarkExplored();
        if (pendingReturnScene == null && returnStep >= 0 && returnStep + 1 < returnOrder.Length)
        {
            returnStep++;
            HintUnexplored();
        }
    }

    private void OnFinished(DialogueData dialogue)
    {
        if (dialogue == interaction)
        {
            InteractiveSO data = pendingData;
            if (returnStep >= 0) CompleteSelection();
            ReleaseInteraction();
            if (data != null)
                ExecuteAction(data);
        }
        if (dialogue == activeDialogue) activeDialogue = null;
        ResetTimer();
        if (dialogue == openingDialogue)
            HintUnexplored();
    }

    private void OnCancelled(DialogueData dialogue)
    {
        if (dialogue == interaction)
        {
            ReleaseInteraction();
            pendingAction = InteractionAction.ShowText;
            pendingDialogue = null;
            pendingData = null;
            pendingDestination = null;
            pendingReturnScene = null;
        }
        if (dialogue == activeDialogue) activeDialogue = null;
        ResetTimer();
    }

    private void ExecuteAction(InteractiveSO data)
    {
        InteractionAction action = pendingAction;
        DialogueSO dialogue = pendingDialogue;
        string destination = pendingDestination;

        pendingAction = InteractionAction.ShowText;
        pendingDialogue = null;
        pendingData = null;
        pendingDestination = null;

        if (pendingReturnScene != null)
        {
            string returnScene = pendingReturnScene;
            pendingReturnScene = null;
            appEvents.RequestGameplayDestination(returnScene);
            return;
        }

        switch (action)
        {
            case InteractionAction.StartDialogue:
                if (dialogue == null ||
                    !dialogue.HasPages ||
                    NarrativeSceneController.IsDialogueCompleted(dialogue))
                    return;

                if (appEvents != null)
                {
                    appEvents.RequestNarrative(
                        dialogue,
                        destination);
                }
                break;

            case InteractionAction.ShowText:
            case InteractionAction.OpenBook:
            case InteractionAction.AdvanceStory:
                break;
        }
    }

    private void ReleaseInteraction()
    {
        if (interaction != null) Destroy(interaction);
        interaction = null;
        selected = null;
    }

    private void OnDisable()
    {
        if (activeDialogue != null && (activeDialogue == interaction || activeDialogue == openingDialogue))
            events.RequestCancel();
        if (observeButton != null)
            observeButton.onClick.RemoveListener(OpenObservation);
        if (interactButton != null)
            interactButton.onClick.RemoveListener(OpenUse);
        menuListenersBound = false;
        HideChoiceMenu();
        events.DialogueStarted -= OnStarted;
        events.DialogueNodeChanged -= OnPage;
        events.DialogueFinished -= OnFinished;
        events.DialogueCancelled -= OnCancelled;
        activeDialogue = null;
        ReleaseInteraction();
    }
}
