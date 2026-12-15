using System;
using UnityEngine;
using Game.Systems.Dialogue.Core;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;
using Game.Systems.Dialogue.Interfaces;

namespace Game.Systems.Dialogue.Tests
{
    public class DialogueRobustnessTest : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueService dialogueService;

        [SerializeField]
        private DialogueEventChannelsSO events;

        [Header("Test Data")]
        [SerializeField]
        private DialogueData validDialogue;

        [SerializeField]
        private DialogueData invalidDialogue;

        private IDialogueService service;

        private int totalTests;
        private int passedTests;
        private int failedTests;

        private bool isRunning;

        #region Infrastructure

        private bool ValidateReferences()
        {
            if (dialogueService == null)
            {
                Debug.LogError(
                    "[Dialogue Test] DialogueService is missing.",
                    this
                );

                return false;
            }

            if (!dialogueService.isActiveAndEnabled)
            {
                Debug.LogError(
                    "[Dialogue Test] DialogueService is not active.",
                    this
                );

                return false;
            }

            if (events == null)
            {
                Debug.LogError(
                    "[Dialogue Test] Event channels are missing.",
                    this
                );

                return false;
            }

            if (validDialogue == null)
            {
                Debug.LogError(
                    "[Dialogue Test] Valid dialogue is missing.",
                    this
                );

                return false;
            }

            if (!validDialogue.IsValid(out string error))
            {
                Debug.LogError(
                    $"[Dialogue Test] Invalid test data: {error}",
                    this
                );

                return false;
            }

            service = dialogueService;

            return true;
        }

        private bool PrepareTestRun()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "[Dialogue Test] Enter Play Mode first.",
                    this
                );

                return false;
            }

            if (isRunning)
            {
                Debug.LogWarning(
                    "[Dialogue Test] Tests are already running.",
                    this
                );

                return false;
            }

            if (!ValidateReferences())
                return false;

            if (service.IsDialogueActive)
            {
                Debug.LogWarning(
                    "[Dialogue Test] Finish the active dialogue first.",
                    this
                );

                return false;
            }

            ResetResults();

            return true;
        }

private bool ValidateInvalidRequestTestData()
{
    if (invalidDialogue == null)
    {
        Debug.LogError(
            "[Dialogue Test] Invalid dialogue is missing.",
            this
        );

        return false;
    }

    if (invalidDialogue == validDialogue)
    {
        Debug.LogError(
            "[Dialogue Test] Test dialogues must be different assets.",
            this
        );

        return false;
    }

    if (invalidDialogue.IsValid(out _))
    {
        Debug.LogError(
            "[Dialogue Test] Invalid dialogue is actually valid.",
            this
        );

        return false;
    }

    DialogueNode startNode =
        validDialogue.GetNode(validDialogue.StartNodeId);

    if (startNode == null || !startNode.HasChoices)
    {
        Debug.LogError(
            "[Dialogue Test] Valid dialogue must start with choices.",
            this
        );

        return false;
    }

    return true;
}


        private void ResetResults()
        {
            totalTests = 0;
            passedTests = 0;
            failedTests = 0;
        }

        #endregion

        #region Test Execution

        [ContextMenu("Run Infrastructure Test")]
        public void RunInfrastructureTest()
        {
            if (!PrepareTestRun())
                return;

            isRunning = true;

            Debug.Log(
                "[Dialogue Test] Starting infrastructure test.",
                this
            );

            try
            {
                RunTest(
                    "INF01",
                    "Initial service state",
                    IsServiceStateClean
                );
            }
            finally
            {
                isRunning = false;

                PrintSummary();
            }
        }

[ContextMenu("Run Invalid Request Tests")]
public void RunInvalidRequestTests()
{
    if (!PrepareTestRun())
        return;

    if (!ValidateInvalidRequestTestData())
        return;

    isRunning = true;

    Debug.Log(
        "[Dialogue Test] Starting invalid request tests.",
        this
    );

    try
    {
        if (!RunIsolatedTest(
            "T01",
            "Null dialogue",
            TestT01_NullDialogue))
            return;

        if (!RunIsolatedTest(
            "T02",
            "Invalid dialogue",
            TestT02_InvalidDialogue))
            return;

        if (!RunIsolatedTest(
            "T03",
            "Duplicate dialogue request",
            TestT03_DuplicateDialogue))
            return;

        if (!RunIsolatedTest(
            "T04",
            "Advance without dialogue",
            TestT04_AdvanceWithoutDialogue))
            return;

        if (!RunIsolatedTest(
            "T05",
            "Go back without dialogue",
            TestT05_GoBackWithoutDialogue))
            return;

        if (!RunIsolatedTest(
            "T06",
            "Go back from initial node",
            TestT06_GoBackFromInitialNode))
            return;

        if (!RunIsolatedTest(
            "T07",
            "Advance from choice node",
            TestT07_AdvanceFromChoiceNode))
            return;

        if (!RunIsolatedTest(
            "T08",
            "Invalid choice ID",
            TestT08_InvalidChoiceId))
            return;

        if (!RunIsolatedTest(
            "T09",
            "Null, empty and whitespace choice IDs",
            TestT09_EmptyChoiceId))
            return;
    }
    finally
    {
        isRunning = false;

        PrintSummary();

        if (totalTests < 9)
        {
            Debug.LogError(
                "[Dialogue Test] Suite incomplete.",
                this
            );
        }
    }
}

        private void RunTest(
            string testId,
            string testName,
            Func<bool> test)
        {
            totalTests++;

            bool passed;

            try
            {
                passed = test();
            }
            catch (Exception exception)
            {
                passed = false;

                Debug.LogException(exception, this);
            }

            RegisterResult(
                testId,
                testName,
                passed
            );
        }

private bool RunIsolatedTest(
    string testId,
    string testName,
    Func<bool> test)
{
    if (!IsServiceStateClean())
    {
        Debug.LogError(
            "[Dialogue Test] Suite aborted: initial state is not clean.",
            this
        );

        return false;
    }

    bool cleanupSucceeded = false;

    RunTest(testId, testName, () =>
    {
        bool passed = false;

        try
        {
            passed = test();
        }
        finally
        {
            if (service.IsDialogueActive)
            {
                service.CancelDialogue();
            }

            cleanupSucceeded = IsServiceStateClean();

            if (!cleanupSucceeded)
            {
                Debug.LogError(
                    "[Dialogue Test] Cleanup failed.",
                    this
                );
            }
        }

        return passed && cleanupSucceeded;
    });

    return cleanupSucceeded;
}


        #endregion

        #region State Verification

        private readonly struct DialogueStateSnapshot
        {
            private readonly bool isActive;
            private readonly bool canGoBack;
            private readonly int currentPage;

            private readonly DialogueData currentDialogue;
            private readonly DialogueNode currentNode;

            public DialogueStateSnapshot(IDialogueService service)
            {
                isActive = service.IsDialogueActive;
                canGoBack = service.CanGoBack;
                currentPage = service.CurrentPage;

                currentDialogue = service.CurrentDialogue;
                currentNode = service.CurrentNode;
            }

            public bool Matches(IDialogueService service)
            {
                return
                    isActive == service.IsDialogueActive &&
                    canGoBack == service.CanGoBack &&
                    currentPage == service.CurrentPage &&
                    currentDialogue == service.CurrentDialogue &&
                    currentNode == service.CurrentNode;
            }
        }

        private bool IsServiceStateClean()
        {
            return
                !service.IsDialogueActive &&
                service.CurrentDialogue == null &&
                service.CurrentNode == null &&
                service.CurrentPage == 0 &&
                !service.CanGoBack;
        }

private bool RejectWithoutStateChange(Func<bool> request)
{
    DialogueStateSnapshot before =
        new DialogueStateSnapshot(service);

    bool accepted = request();

    bool stateUnchanged = before.Matches(service);

    if (accepted)
    {
        Debug.LogError(
            "[Dialogue Test] Invalid request was accepted.",
            this
        );
    }

    if (!stateUnchanged)
    {
        Debug.LogError(
            "[Dialogue Test] Service state changed unexpectedly.",
            this
        );
    }

    return !accepted && stateUnchanged;
}

private bool StartValidDialogue()
{
    if (!IsServiceStateClean())
        return false;

    if (!service.RequestDialogue(validDialogue))
        return false;

    return
        service.IsDialogueActive &&
        service.CurrentDialogue == validDialogue &&
        service.CurrentNode ==
            validDialogue.GetNode(validDialogue.StartNodeId) &&
        service.CurrentPage == 1 &&
        !service.CanGoBack;
}

private bool RunWithActiveDialogue(Func<bool> test)
{
    try
    {
        if (!StartValidDialogue())
        {
            Debug.LogError(
                "[Dialogue Test] Unable to prepare active dialogue.",
                this
            );

            return false;
        }

        return test();
    }
    finally
    {
        if (service.IsDialogueActive)
        {
            service.CancelDialogue();
        }
    }
}


        #endregion

#region Invalid Request Tests

private bool TestT01_NullDialogue()
{
    return RejectWithoutStateChange(
        () => service.RequestDialogue(null)
    );
}

private bool TestT02_InvalidDialogue()
{
    return RejectWithoutStateChange(
        () => service.RequestDialogue(invalidDialogue)
    );
}

private bool TestT03_DuplicateDialogue()
{
    return RunWithActiveDialogue(() =>
    {
        return RejectWithoutStateChange(
            () => service.RequestDialogue(validDialogue)
        );
    });
}

private bool TestT04_AdvanceWithoutDialogue()
{
    return RejectWithoutStateChange(
        () => service.Advance()
    );
}

private bool TestT05_GoBackWithoutDialogue()
{
    return RejectWithoutStateChange(
        () => service.GoBack()
    );
}

private bool TestT06_GoBackFromInitialNode()
{
    return RunWithActiveDialogue(() =>
    {
        return RejectWithoutStateChange(
            () => service.GoBack()
        );
    });
}

private bool TestT07_AdvanceFromChoiceNode()
{
    return RunWithActiveDialogue(() =>
    {
        if (!service.CurrentNode.HasChoices)
            return false;

        return RejectWithoutStateChange(
            () => service.Advance()
        );
    });
}

private bool TestT08_InvalidChoiceId()
{
    return RunWithActiveDialogue(() =>
    {
        if (!service.CurrentNode.HasChoices)
            return false;

        const string invalidChoiceId =
            "INVALID_CHOICE_ID";

        foreach (DialogueChoice choice
                 in service.CurrentNode.Choices)
        {
            if (choice.ChoiceId == invalidChoiceId)
                return false;
        }

        return RejectWithoutStateChange(
            () => service.SelectChoice(invalidChoiceId)
        );
    });
}

private bool TestT09_EmptyChoiceId()
{
    return RunWithActiveDialogue(() =>
    {
        if (!service.CurrentNode.HasChoices)
            return false;

        bool nullRejected =
            RejectWithoutStateChange(
                () => service.SelectChoice(null)
            );

        bool emptyRejected =
            RejectWithoutStateChange(
                () => service.SelectChoice(string.Empty)
            );

        bool whitespaceRejected =
            RejectWithoutStateChange(
                () => service.SelectChoice("   ")
            );

        return
            nullRejected &&
            emptyRejected &&
            whitespaceRejected;
    });
}

#endregion


        #region Results

        private void RegisterResult(
            string testId,
            string testName,
            bool passed)
        {
            if (passed)
            {
                passedTests++;

                Debug.Log(
                    $"[Dialogue Test] PASS | {testId} | {testName}",
                    this
                );
            }
            else
            {
                failedTests++;

                Debug.LogError(
                    $"[Dialogue Test] FAIL | {testId} | {testName}",
                    this
                );
            }
        }

        private void PrintSummary()
        {
            Debug.Log(
                "[Dialogue Test] Execution completed.\n" +
                $"Total: {totalTests}\n" +
                $"Passed: {passedTests}\n" +
                $"Failed: {failedTests}",
                this
            );
        }

        #endregion
    }
}