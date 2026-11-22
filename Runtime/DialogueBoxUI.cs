using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Retro.Dialogue
{
    /// <summary>
    /// DOS-style dialogue box. Lines type out with the speaker's mumble voice. While it is open the player is locked;
    /// pressing advance mid-line speeds up the typing; once the line is done it shows the next line, and closes the box after the last one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueBoxUI : MonoBehaviour
    {
        [Tooltip("Root of the box; hidden while closed. Must be a child, not this object.")]
        [SerializeField] private GameObject _panel;

        [Tooltip("Shows the speaker's name.")]
        [SerializeField] private TMP_Text _speakerText;

        [Tooltip("Types out the current line (its text is the line body).")]
        [SerializeField] private Typewriter _typewriter;

        [Tooltip("Shows the key hint, e.g. '[E] More'. Empty while a line is still typing.")]
        [SerializeField] private TMP_Text _continueText;

        [Tooltip("Hint after the key while more lines follow.")]
        [SerializeField] private string _moreLabel = "More";

        [Tooltip("Hint after the key on the last line.")]
        [SerializeField] private string _closeLabel = "Close";

        [Tooltip("Colour the speaker's name with their voice's text colour.")]
        [SerializeField] private bool _tintSpeakerName = true;

        [Tooltip("Colour the line with the speaker's voice text colour.")]
        [SerializeField] private bool _tintLine = true;

        [Tooltip("Text colour for dialogue whose speaker has no voice.")]
        [SerializeField] private Color _defaultTextColor = Color.white;

        private DialogueDefinition _dialogue;
        private int _lineIndex;
        private int _openedFrame;
        private int _choiceConfirmedFrame = -1;
        private IDialogueHost _host;
        private InputAction _advanceAction;
        private InputAction _navigateAction;
        private DialogueChoiceMenu _choiceMenu;
        private int _selectedChoice;
        private TMP_FontAsset _defaultSpeakerFont;
        private TMP_FontAsset _defaultLineFont;
        private TMP_FontAsset _defaultContinueFont;
        private Color _defaultContinueColor;
        private float _defaultContinueFontSize;
        private TextAlignmentOptions _defaultContinueAlignment;
        private RectTransform _panelRect;
        private RectTransform _bodyRect;
        private RectTransform _continueRect;
        private Vector2 _defaultPanelSize;
        private Vector2 _defaultBodyAnchorMin;
        private Vector2 _defaultBodyAnchorMax;
        private Vector2 _defaultBodyPosition;
        private Vector2 _defaultBodySize;
        private Vector2 _defaultBodyPivot;
        private Vector2 _defaultContinueAnchorMin;
        private Vector2 _defaultContinueAnchorMax;
        private Vector2 _defaultContinuePosition;
        private Vector2 _defaultContinueSize;
        private Vector2 _defaultContinuePivot;

        public bool IsOpen => _dialogue != null;

        /// <summary>Raised after the box closes, once the player has been unlocked.</summary>
        public event Action Closed;

        /// <summary>Raised with the authored dialogue and choice index after a choice is confirmed.</summary>
        public event Action<DialogueDefinition, int> ChoiceSelected;

        private void Awake()
        {
            _panel.SetActive(false);
            _defaultSpeakerFont = _speakerText.font;
            _defaultLineFont = _typewriter.Text.font;
            _defaultContinueFont = _continueText.font;
            _panelRect = _panel.GetComponent<RectTransform>();
            _bodyRect = _typewriter.Text.rectTransform;
            _continueRect = _continueText.rectTransform;
            _defaultPanelSize = _panelRect.sizeDelta;
            _defaultContinueColor = _continueText.color;
            _defaultContinueFontSize = _continueText.fontSize;
            _defaultContinueAlignment = _continueText.alignment;
            _defaultBodyAnchorMin = _bodyRect.anchorMin;
            _defaultBodyAnchorMax = _bodyRect.anchorMax;
            _defaultBodyPosition = _bodyRect.anchoredPosition;
            _defaultBodySize = _bodyRect.sizeDelta;
            _defaultBodyPivot = _bodyRect.pivot;
            _defaultContinueAnchorMin = _continueRect.anchorMin;
            _defaultContinueAnchorMax = _continueRect.anchorMax;
            _defaultContinuePosition = _continueRect.anchoredPosition;
            _defaultContinueSize = _continueRect.sizeDelta;
            _defaultContinuePivot = _continueRect.pivot;
        }

        private void OnEnable()
        {
            _typewriter.Finished += HandleLineFinished;
        }

        private void OnDisable()
        {
            _typewriter.Finished -= HandleLineFinished;
            if (IsOpen) Close(restoreImmediately: true);
        }

        public void Open(DialogueDefinition dialogue, IDialogueHost host)
        {
            if (IsOpen || dialogue == null || dialogue.LineCount == 0 || host == null) return;

            _advanceAction = host.AdvanceAction;
            if (_advanceAction == null)
            {
                Debug.LogError("[DialogueBoxUI] The dialogue host has no advance input.", this);
                return;
            }

            _dialogue = dialogue;
            _lineIndex = 0;
            _openedFrame = Time.frameCount;
            _choiceConfirmedFrame = -1;
            _host = host;
            _navigateAction = host.NavigateAction;

            _advanceAction.performed += HandleAdvance;
            if (_navigateAction != null) _navigateAction.performed += HandleNavigate;
            _host.SetPlayerLocked(true);

            SetDialoguePresentation(dialogue);
            _panel.SetActive(true);
            DialogueFlow.Enter(dialogue);
            ShowLine();
        }

        private void Update()
        {
            if (!IsOpen || _choiceMenu == null || _choiceMenu.Count == 0 ||
                _choiceConfirmedFrame == Time.frameCount) return;

            Keyboard keyboard = Keyboard.current;
            if (_navigateAction == null && keyboard != null)
            {
                if (Pressed(keyboard.upArrowKey, keyboard.wKey)) MoveChoice(-1);
                else if (Pressed(keyboard.downArrowKey, keyboard.sKey)) MoveChoice(1);
            }

            if (keyboard == null) return;

            int directIndex = -1;
            if (keyboard.digit1Key.wasPressedThisFrame) directIndex = 0;
            else if (keyboard.digit2Key.wasPressedThisFrame) directIndex = 1;
            else if (keyboard.digit3Key.wasPressedThisFrame) directIndex = 2;
            else if (keyboard.digit4Key.wasPressedThisFrame) directIndex = 3;
            if (directIndex >= 0 && directIndex < _choiceMenu.Count) SelectChoice(directIndex);
        }

        private static bool Pressed(KeyControl first, KeyControl second)
            => first.wasPressedThisFrame || second.wasPressedThisFrame;

        private void HandleAdvance(InputAction.CallbackContext _)
        {
            // Ignore the press that opened the box.
            if (Time.frameCount == _openedFrame) return;

            if (_typewriter.IsTyping)
            {
                _typewriter.SpeedUp();
                return;
            }

            if (_choiceMenu != null && _choiceMenu.Count > 0)
            {
                SelectChoice(_selectedChoice);
                return;
            }

            _lineIndex++;
            if (_lineIndex < _dialogue.LineCount) ShowLine();
            else
            {
                DialogueDefinition follow = DialogueFlow.FollowAfterLastLine(_dialogue, _choiceMenu);
                if (follow != null && follow.LineCount > 0) SwitchTo(follow);
                else Close(restoreImmediately: false);
            }
        }

        private void HandleNavigate(InputAction.CallbackContext context)
        {
            if (_choiceMenu == null || _choiceMenu.Count == 0 ||
                _choiceConfirmedFrame == Time.frameCount) return;

            Vector2 direction = context.ReadValue<Vector2>();
            if (direction.y > 0.5f) MoveChoice(-1);
            else if (direction.y < -0.5f) MoveChoice(1);
        }

        private void MoveChoice(int direction)
        {
            if (_choiceMenu == null || _choiceMenu.Count == 0) return;
            _selectedChoice = (_selectedChoice + direction + _choiceMenu.Count) % _choiceMenu.Count;
            RefreshChoiceText();
        }

        private void SelectChoice(int visibleIndex)
        {
            if (_choiceMenu == null || visibleIndex < 0 || visibleIndex >= _choiceMenu.Count ||
                _choiceConfirmedFrame == Time.frameCount) return;

            _choiceConfirmedFrame = Time.frameCount;
            DialogueDefinition selectedDialogue = _dialogue;
            DialogueChoiceMenu.Selection selection = _choiceMenu.Select(visibleIndex);
            ChoiceSelected?.Invoke(selectedDialogue, selection.SourceIndex);

            if (selection.Next == null)
            {
                Close(restoreImmediately: false);
                return;
            }

            SwitchTo(selection.Next);
        }

        private void SwitchTo(DialogueDefinition next)
        {
            _dialogue = next;
            _lineIndex = 0;
            _openedFrame = Time.frameCount;
            _choiceMenu = null;
            SetDialoguePresentation(_dialogue);
            DialogueFlow.Enter(_dialogue);
            ShowLine();
        }

        private void SetDialoguePresentation(DialogueDefinition dialogue)
        {
            Color speakerColor = dialogue.Voice != null ? dialogue.Voice.TextColor : _defaultTextColor;
            if (_tintSpeakerName) _speakerText.color = speakerColor;
            if (_tintLine) _typewriter.Text.color = speakerColor;

            TMP_FontAsset voiceFont = dialogue.Voice != null ? dialogue.Voice.Font : null;
            _speakerText.font = voiceFont != null ? voiceFont : _defaultSpeakerFont;
            _typewriter.Text.font = voiceFont != null ? voiceFont : _defaultLineFont;

            _speakerText.text = dialogue.SpeakerName;
        }

        private void ShowLine()
        {
            HideChoices();
            _continueText.text = string.Empty;
            _typewriter.Play(_dialogue.GetLine(_lineIndex), _dialogue.Voice, _dialogue.Mood);
        }

        private void HandleLineFinished()
        {
            if (!IsOpen) return;
            bool isLast = _lineIndex == _dialogue.LineCount - 1;
            if (isLast)
            {
                _choiceMenu = new DialogueChoiceMenu(_dialogue);
                if (_choiceMenu.Count > 0)
                {
                    _selectedChoice = 0;
                    ShowChoices();
                    return;
                }
            }

            bool closes = isLast && DialogueFlow.FollowAfterLastLine(_dialogue, _choiceMenu) == null;
            _continueText.text = $"[{_host.AdvanceKeyLabel}] {(closes ? _closeLabel : _moreLabel)}";
        }

        private void ShowChoices()
        {
            Color normalColor = _dialogue.Voice != null ? _dialogue.Voice.TextColor : _defaultTextColor;
            Color emphasisColor = _dialogue.Voice != null
                ? _dialogue.Voice.EmphasisColor
                : DialogueMarkup.DefaultEmphasisColor;
            TMP_FontAsset voiceFont = _dialogue.Voice != null ? _dialogue.Voice.Font : null;

            _panelRect.sizeDelta = new Vector2(_defaultPanelSize.x, 240f);
            _bodyRect.anchorMin = new Vector2(0f, 1f);
            _bodyRect.anchorMax = Vector2.one;
            _bodyRect.pivot = new Vector2(0.5f, 1f);
            _bodyRect.anchoredPosition = new Vector2(0f, -28f);
            _bodyRect.sizeDelta = new Vector2(-24f, 80f);

            _continueRect.anchorMin = Vector2.zero;
            _continueRect.anchorMax = Vector2.right;
            _continueRect.pivot = new Vector2(0.5f, 0f);
            _continueRect.anchoredPosition = new Vector2(0f, 8f);
            _continueRect.sizeDelta = new Vector2(-24f, 112f);
            _continueText.alignment = TextAlignmentOptions.TopLeft;
            _continueText.fontSize = 14f;
            _continueText.color = normalColor;
            _continueText.font = voiceFont != null ? voiceFont : _defaultLineFont;

            var lines = new string[_choiceMenu.Count + 1];
            string emphasisHex = ColorUtility.ToHtmlStringRGBA(emphasisColor);
            for (int i = 0; i < _choiceMenu.Count; i++)
            {
                string marker = i == _selectedChoice ? "> " : "  ";
                string line = $"{marker}{i + 1}. {EscapeMarkup(_choiceMenu[i].Choice.Label)}";
                lines[i] = i == _selectedChoice ? $"<color=#{emphasisHex}>{line}</color>" : line;
            }
            lines[lines.Length - 1] = $"Up/Down or W/S Select   [1-4] Pick   [{_host.AdvanceKeyLabel}] Choose";
            _continueText.text = string.Join("\n", lines);
        }

        private void RefreshChoiceText()
        {
            ShowChoices();
        }

        private static string EscapeMarkup(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private void HideChoices()
        {
            _choiceMenu = null;
            _panelRect.sizeDelta = _defaultPanelSize;
            _bodyRect.anchorMin = _defaultBodyAnchorMin;
            _bodyRect.anchorMax = _defaultBodyAnchorMax;
            _bodyRect.anchoredPosition = _defaultBodyPosition;
            _bodyRect.sizeDelta = _defaultBodySize;
            _bodyRect.pivot = _defaultBodyPivot;
            _continueRect.anchorMin = _defaultContinueAnchorMin;
            _continueRect.anchorMax = _defaultContinueAnchorMax;
            _continueRect.anchoredPosition = _defaultContinuePosition;
            _continueRect.sizeDelta = _defaultContinueSize;
            _continueRect.pivot = _defaultContinuePivot;
            _continueText.alignment = _defaultContinueAlignment;
            _continueText.fontSize = _defaultContinueFontSize;
            _continueText.color = _defaultContinueColor;
            _continueText.font = _defaultContinueFont;
        }

        private void Close(bool restoreImmediately)
        {
            _advanceAction.performed -= HandleAdvance;
            if (_navigateAction != null) _navigateAction.performed -= HandleNavigate;
            _typewriter.Stop();
            HideChoices();
            _panel.SetActive(false);
            _dialogue = null;

            IDialogueHost host = _host;
            _host = null;
            _advanceAction = null;
            _navigateAction = null;

            if (restoreImmediately || !isActiveAndEnabled || !Application.isPlaying) Restore(host);
            else StartCoroutine(RestoreNextFrame(host));
        }

        // The closing press is still being dispatched; unlocking now would let it reopen the conversation.
        private IEnumerator RestoreNextFrame(IDialogueHost host)
        {
            yield return null;
            Restore(host);
        }

        private void Restore(IDialogueHost host)
        {
            // A destroyed host component still compares non-null as an interface.
            if (!(host is UnityEngine.Object unityObject && unityObject == null)) host.SetPlayerLocked(false);
            Closed?.Invoke();
        }
    }
}
