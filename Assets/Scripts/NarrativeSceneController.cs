using System.Collections;
using System.Collections.Generic;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;
using UnityEngine;
using UnityEngine.UI;

public sealed class NarrativeSceneController : MonoBehaviour
{
    public const string SceneName = "Dialogue";
    [SerializeField] private AppEventChannelsSO navigation;
    [SerializeField] private DialogueEventChannelsSO events;
    [SerializeField] private Image character;

    private static DialogueSO pending;
    private static string pendingDestination;
    private DialogueSO source;
    private string destination;
    private DialogueData runtime;
    private Sprite fallback;
    public static bool IsDialogueCompleted(DialogueSO dialogue) =>
        completedDialogues.Contains(dialogue);

    private static readonly HashSet<DialogueSO> completedDialogues =
        new HashSet<DialogueSO>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSessionProgress()
    {
        completedDialogues.Clear();
        Prepare(null, null);
    }

    public static void Prepare(DialogueSO dialogue, string target)
    {
        pending = dialogue;
        pendingDestination = target;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearPending() => Prepare(null, null);

    private IEnumerator Start()
    {
        source = pending;
        destination = pendingDestination;
        ClearPending();
        if (source == null) yield break;

        // The additive loader must finish before the reader can complete a short dialogue.
        var machine = FindFirstObjectByType<AppStateMachine>();
        while (machine != null ? machine.IsTransitioning : FindFirstObjectByType<SceneFlowManager>() != null)
            yield return null;

        fallback = character.sprite;
        var pages = new List<DialogueNode>(source.PageCount);
        for (int i = 0; i < source.PageCount; i++)
        {
            var page = source.Pages[i];
            if (page == null || string.IsNullOrWhiteSpace(page.Text))
            {
                Debug.LogError($"Empty page {i + 1} in {source.name}.", this);
                yield break;
            }
            pages.Add(DialogueNode.SinglePage(i.ToString(), page.Text,
                i + 1 < source.PageCount ? (i + 1).ToString() : null,
                page.EnglishText));
        }
        runtime = DialogueData.CreateRuntime(source.GetLocalizedDialogueTitle(), pages);
        events.DialogueNodeChanged += RenderCharacter;
        events.DialogueFinished += Finish;
        events.DialogueCancelled += Cancel;
        events.RequestDialogue(runtime, gameObject.scene.handle);
    }

    private void RenderCharacter(DialogueNode node, int page, bool canGoBack)
    {
        if (runtime == null || page < 1 || page > source.PageCount || runtime.GetNode(node.NodeId) != node) return;
        var sprite = source.Pages[page - 1].CharacterSprite;
        character.sprite = sprite != null ? sprite : fallback;
    }

    private void Finish(DialogueData dialogue)
    {
        if (runtime != dialogue) return;
        if (source != null)
            completedDialogues.Add(source);
        string target = destination;
        Release();
        navigation.CompleteNarrative(target);
    }

    private void Release()
    {
        events.DialogueNodeChanged -= RenderCharacter;
        events.DialogueFinished -= Finish;
        events.DialogueCancelled -= Cancel;
        if (runtime != null) Destroy(runtime);
        runtime = null;
        source = null;
        destination = null;
    }

    private void Cancel(DialogueData dialogue)
    {
        if (dialogue == runtime) Release();
    }

    private void OnDestroy() => Release();
}
