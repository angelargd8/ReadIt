using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelinePreviewUI : MonoBehaviour
    {
        [Header("Panel References")]

        [SerializeField]
        private GameObject previewContent;

        [SerializeField]
        private GameObject emptyState;

        [Header("Content References")]

        [SerializeField]
        private TMP_Text previewTitle;

        [SerializeField]
        private TMP_Text previewText;

        [Header("Button References")]

        [SerializeField]
        private Button closePreviewButton;

        public TimelineCardData CurrentData { get; private set; }

        public bool IsShowingCard => CurrentData != null;

        public event Action CloseRequested;

        public bool HasValidReferences =>
            previewContent != null &&
            emptyState != null &&
            previewTitle != null &&
            previewText != null &&
            closePreviewButton != null &&
            previewContent != emptyState &&
            previewTitle != previewText &&
            previewContent.transform.IsChildOf(transform) &&
            emptyState.transform.IsChildOf(transform) &&
            previewContent != gameObject &&
            emptyState != gameObject &&
            !previewContent.transform.IsChildOf(emptyState.transform) &&
            !emptyState.transform.IsChildOf(previewContent.transform) &&
            previewTitle.transform.IsChildOf(previewContent.transform) &&
            previewText.transform.IsChildOf(previewContent.transform) &&
            closePreviewButton.transform.IsChildOf(previewContent.transform);

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelinePreviewUI: Invalid or missing references.",
                    this);

                return;
            }

            ShowEmptyState();
        }

        private void OnEnable()
        {
            if (closePreviewButton != null)
            {
                closePreviewButton.onClick.AddListener(
                    HandleCloseRequested);
            }
        }

        private void OnDisable()
        {
            if (closePreviewButton != null)
            {
                closePreviewButton.onClick.RemoveListener(
                    HandleCloseRequested);
            }
        }

        // Muestra el contenido histórico de una carta.
        public bool ShowCard(TimelineCardData data)
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelinePreviewUI: Invalid or missing references.",
                    this);

                return false;
            }

            if (data == null ||
                string.IsNullOrWhiteSpace(data.Title) ||
                string.IsNullOrWhiteSpace(data.Description))
            {
                Debug.LogWarning(
                    "TimelinePreviewUI: Invalid card data.",
                    this);

                return false;
            }

            CurrentData = data;

            previewTitle.text = data.Title;
            string hint = data.Hint;
            previewText.text = string.IsNullOrWhiteSpace(hint)
                ? data.Description
                : $"{data.Description}\n\n<color=#72533D>{data.HintLabel} <i>{hint}</i></color>";

            emptyState.SetActive(false);
            previewContent.SetActive(true);

            return true;
        }

        // Restablece el estado inicial del panel.
        public void ShowEmptyState()
        {
            if (!HasValidReferences)
            {
                return;
            }

            CurrentData = null;

            previewTitle.text = string.Empty;
            previewText.text = string.Empty;

            previewContent.SetActive(false);
            emptyState.SetActive(true);
        }

        // Comunica la solicitud de cierre al sistema de selección.
        private void HandleCloseRequested()
        {
            if (!IsShowingCard)
            {
                return;
            }

            if (CloseRequested != null)
            {
                CloseRequested.Invoke();
            }
            else
            {
                ShowEmptyState();
            }
        }
    }
}
