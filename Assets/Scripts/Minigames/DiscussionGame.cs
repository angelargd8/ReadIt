using System;
using System.Collections;
using System.Collections.Generic;
using Game.Presentation.Effects;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DiscussionGame : MonoBehaviour
{
    [Serializable]
    private class Turn
    {
        public bool shakeCreature;
        [TextArea] public string[] messages;
        [TextArea] public string[] englishMessages;
        [TextArea] public string[] fragments;
        [TextArea] public string[] englishFragments;
    }

    [SerializeField] private ScreenShake creature;
    [SerializeField] private RectTransform victor;
    [SerializeField] private Button buttonJump;
    [SerializeField] private RectTransform leftBox;
    [SerializeField] private RectTransform rightBox;
    [SerializeField] private RectTransform fragmentArea;
    [SerializeField] private RectTransform answerRow;
    [SerializeField] private RectTransform bankRow;
    [SerializeField] private RectTransform[] answerSlots;
    [SerializeField] private RectTransform[] bankPieces;
    [SerializeField] private TMP_Text instruction;
    [SerializeField] private Turn[] turns;

    private readonly List<RectTransform> messages = new List<RectTransform>();
    private readonly List<RectTransform> slots = new List<RectTransform>();
    private readonly List<DiscussionFragment> pieces = new List<DiscussionFragment>();
    private DiscussionFragment dragged;
    private bool solved;
    private bool advance;
    private const string Prompt = "Arrastra los fragmentos a los espacios en orden.";
    private const string EnglishPrompt = "Drag the fragments into the slots in order.";

    private void Awake()
    {
        leftBox.gameObject.SetActive(false);
        rightBox.gameObject.SetActive(false);
        fragmentArea.gameObject.SetActive(false);
        buttonJump.gameObject.SetActive(false);
        buttonJump.onClick.AddListener(() => advance = true);
        var button = rightBox.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => advance = true);
    }

    private IEnumerator Start()
    {
        while (SceneManager.GetSceneByName(SceneFlowManager.LoadingScene).IsValid()) yield return null;
        for (int i = 0; i < turns.Length; i++)
        {
            var turn = turns[i];
            if (i == turns.Length - 1)
            {
                yield return PlayFinalTurn(turn);
                yield break;
            }
            string[] fragments = GetFragments(turn);
            int offset = 0;
            while (offset < fragments.Length)
            {
                rightBox.gameObject.SetActive(false);
                if (offset == 0) fragmentArea.gameObject.SetActive(false);
                int remaining = fragments.Length - offset;
                int pages = Mathf.CeilToInt(remaining / 4f);
                int count = Mathf.CeilToInt((float)remaining / pages);
                BuildAnswer(turn, fragments, offset, count);
                if (offset == 0)
                {
                    yield return Speak(turn);
                    yield return RevealFragmentArea();
                }
                while (!solved) yield return null;
                yield return SendAnswer();
                offset += count;
                yield return WaitForReply();
            }
        }
    }

    private IEnumerator PlayFinalTurn(Turn turn)
    {
        rightBox.gameObject.SetActive(false);
        fragmentArea.gameObject.SetActive(false);
        yield return Speak(turn);

        advance = false;
        buttonJump.GetComponentInChildren<TMP_Text>(true).text = GameLanguage.Choose("Saltar", "Jump");
        buttonJump.gameObject.SetActive(true);
        while (!advance) yield return null;

        buttonJump.gameObject.SetActive(false);
        ClearMessages();
        ConfigureLabel(rightBox, string.Join(" ", GetFragments(turn)), true, 46f);
        rightBox.gameObject.SetActive(true);
        advance = false;
        yield return WaitForReply();

        rightBox.gameObject.SetActive(false);
        yield return PlayChase();
    }

    private IEnumerator WaitForReply()
    {
        float readingTime = Mathf.Max(2.5f, rightBox.GetComponentInChildren<TMP_Text>().text.Length / 15f);
        for (float t = 0f; t < readingTime && !advance; t += Time.unscaledDeltaTime)
            yield return null;
    }

    private IEnumerator PlayChase()
    {
        var escaping = (RectTransform)creature.transform;
        Vector2 start = escaping.anchoredPosition;
        Vector2 exit = start + Vector2.right * (escaping.rect.width + 8f);
        const float headStart = 0.18f;
        const float pursuit = 0.70f;
        for (float t = 0f; t < headStart + pursuit; t += Time.unscaledDeltaTime)
        {
            escaping.anchoredPosition = Vector2.Lerp(start, exit, Mathf.SmoothStep(0f, 1f, t / 0.55f));
            SetVictorPosition(Mathf.SmoothStep(0f, 1f, (t - headStart) / pursuit));
            yield return null;
        }
        escaping.anchoredPosition = exit;
        escaping.gameObject.SetActive(false);
        SetVictorPosition(1f);
        victor.gameObject.AddComponent<ScreenShake>().PlayShake(0.28f, 4f);
    }

    private void SetVictorPosition(float progress)
    {
        // Move from left-aligned to right-aligned while keeping the portrait inside the frame.
        victor.anchorMin = new Vector2(progress, victor.anchorMin.y);
        victor.anchorMax = new Vector2(progress, victor.anchorMax.y);
        victor.pivot = new Vector2(progress, victor.pivot.y);
    }

    private IEnumerator RevealFragmentArea()
    {
        Canvas.ForceUpdateCanvases();
        Vector2 restPosition = fragmentArea.anchoredPosition;
        float distance = fragmentArea.rect.height;
        fragmentArea.anchoredPosition = restPosition + Vector2.down * distance;
        fragmentArea.gameObject.SetActive(true);

        const float duration = 0.7f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            fragmentArea.anchoredPosition =
                Vector2.Lerp(restPosition + Vector2.down * distance, restPosition, progress);
            yield return null;
        }

        fragmentArea.anchoredPosition = restPosition;
    }

    private IEnumerator Speak(Turn turn)
    {
        if (turn.shakeCreature) creature.PlayContinuous();
        string[] turnMessages = GetMessages(turn);
        bool splitFourMessages = turnMessages.Length == 4;
        int firstBatchCount = splitFourMessages ? 2 : turnMessages.Length;
        for (int j = 0; j < firstBatchCount; j++)
        {
            yield return ShowMessage(turnMessages[j], j, firstBatchCount, splitFourMessages);
            if (j + 1 < firstBatchCount) yield return new WaitForSecondsRealtime(0.16f);
        }

        if (splitFourMessages)
        {
            yield return new WaitForSecondsRealtime(6f);
            for (int j = 0; j < firstBatchCount; j++)
                LayoutMessage(messages[j], turnMessages[j], j, turnMessages.Length, false);
        }

        for (int j = firstBatchCount; j < turnMessages.Length; j++)
        {
            yield return ShowMessage(turnMessages[j], j, turnMessages.Length);
            if (j + 1 < turnMessages.Length) yield return new WaitForSecondsRealtime(0.16f);
        }
        creature.StopShake();
    }

    private static string[] GetMessages(Turn turn) =>
        GameLanguage.IsEnglish ? turn.englishMessages : turn.messages;

    private static string[] GetFragments(Turn turn) =>
        GameLanguage.IsEnglish ? turn.englishFragments : turn.fragments;

    private IEnumerator ShowMessage(string text, int index, int count, bool large = false)
    {
        var box = Instantiate(leftBox, transform);
        LayoutMessage(box, text, index, count, large);
        messages.Add(box);
        box.localScale = Vector3.one * 0.35f;
        box.gameObject.SetActive(true);
        for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime)
        {
            box.localScale = Vector3.one * Mathf.SmoothStep(0.35f, 1f, t / 0.18f);
            yield return null;
        }
        box.localScale = Vector3.one;
    }

    private static void LayoutMessage(RectTransform box, string text, int index, int count, bool large)
    {
        float height = Mathf.Min(0.21f, 0.63f / count);
        if (large) height = 0.24f;
        float top = 0.97f - index * height;
        float pressure = count == 1 ? 0.5f : (float)index / (count - 1);
        float left = 0.12f + index * 0.018f;
        float width = large
            ? Mathf.Lerp(0.64f, 0.78f, pressure)
            : Mathf.Lerp(0.47f, 0.74f, pressure);
        Fit(box, new Vector2(left, top - height + 0.004f),
            new Vector2(left + width, top));
        ConfigureLabel(box, text, true, Mathf.Lerp(34f, 44f, pressure));
    }

    private static void Fit(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static TMP_Text ConfigureLabel(RectTransform box, string text, bool speech, float maxSize)
    {
        var label = box.GetComponentInChildren<TMP_Text>(true);
        Fit(label.rectTransform, new Vector2(0.065f, speech ? 0.28f : 0.1f), new Vector2(0.935f, 0.90f));
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = maxSize;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    private void BuildAnswer(Turn turn, string[] fragments, int offset, int count)
    {
        solved = false;
        instruction.text = GameLanguage.Choose(Prompt, EnglishPrompt);
        instruction.gameObject.SetActive(true);
        var order = new int[count];
        for (int i = 0; i < answerSlots.Length; i++)
        {
            var slot = answerSlots[i];
            slot.gameObject.SetActive(i < count);
            bankPieces[i].gameObject.SetActive(i < count);
            if (i >= count) continue;
            order[i] = i;
            slots.Add(slot);
        }
        for (int i = count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        bool shuffled = false;
        for (int i = 0; i < count; i++)
            if (order[i] != i) shuffled = true;
        if (count > 1 && !shuffled)
            (order[0], order[1]) = (order[1], order[0]);

        for (int i = 0; i < count; i++)
        {
            PositionPiece(slots[i], i, true);
            int index = order[i];
            var rect = bankPieces[i];
            string text = fragments[offset + index];
            rect.GetComponentInChildren<TMP_Text>().text = text;
            var piece = rect.GetComponent<DiscussionFragment>();
            piece.SetUp(this, index, i, text);
            pieces.Add(piece);
        }
    }

    internal void PositionPiece(RectTransform rect, int index, bool inAnswer)
    {
        float width = Mathf.Min(0.36f, 0.94f / slots.Count);
        float x = (1f - width * slots.Count) * 0.5f + width * index;
        rect.SetParent(inAnswer ? answerRow : bankRow, false);
        rect.localScale = Vector3.one;
        Fit(rect, new Vector2(x + 0.004f, 0f), new Vector2(x + width - 0.004f, 1f));
        if (inAnswer && rect.TryGetComponent<DiscussionFragment>(out _)) rect.SetAsLastSibling();
    }

    internal bool BeginDrag(DiscussionFragment piece)
    {
        if (solved || dragged != null) return false;
        dragged = piece;
        return true;
    }

    internal void Drop(DiscussionFragment piece, Vector2 point, Camera camera)
    {
        if (dragged != piece) return;
        dragged = null;
        int target = slots.FindIndex(s => RectTransformUtility.RectangleContainsScreenPoint(s, point, camera));
        if (target >= 0)
        {
            var displaced = pieces.Find(p => p != piece && p.Slot == target);
            if (displaced != null) displaced.Place(piece.Slot);
            piece.Place(target);
        }
        else
        {
            bool inBank = RectTransformUtility.RectangleContainsScreenPoint(bankRow, point, camera);
            piece.Place(inBank ? -1 : piece.Slot);
        }
        solved = pieces.TrueForAll(p => p.Slot == p.AnswerIndex);
        instruction.text = pieces.TrueForAll(p => p.Slot >= 0) && !solved
            ? GameLanguage.Choose(
                "Cambia de lugar los fragmentos para completar la respuesta.",
                "Rearrange the fragments to complete the response.")
            : GameLanguage.Choose(Prompt, EnglishPrompt);
    }

    private void ClearMessages()
    {
        foreach (var box in messages) Destroy(box.gameObject);
        messages.Clear();
    }

    private IEnumerator SendAnswer()
    {
        advance = false;
        ClearMessages();
        foreach (var slot in slots) slot.gameObject.SetActive(false);
        slots.Clear();
        instruction.gameObject.SetActive(false);

        pieces.Sort((a, b) => a.Slot.CompareTo(b.Slot));
        var label = ConfigureLabel(rightBox, string.Join(" ", pieces.ConvertAll(p => p.Text)), true, 46f);
        rightBox.gameObject.SetActive(true);
        label.enabled = false;
        var origins = pieces.ConvertAll(p => p.transform.localPosition);
        for (float t = 0; t < 0.33f; t += Time.unscaledDeltaTime)
        {
            float u = Mathf.SmoothStep(0f, 1f, t / 0.33f);
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i].transform;
                piece.localPosition = Vector3.Lerp(origins[i], piece.parent.InverseTransformPoint(rightBox.position), u);
                piece.localScale = Vector3.one * (1f - u);
            }
            yield return null;
        }
        foreach (var piece in pieces) piece.gameObject.SetActive(false);
        pieces.Clear();
        label.enabled = true;
    }
}
