using UnityEngine;
using System;

namespace Retro.Dialogue
{
    /// <summary>
    /// One character's conversation: a name, a voice, and the lines they say, shown one at a time.
    /// </summary>
    [CreateAssetMenu(menuName = "Retro/Dialogue", fileName = "SO_Dialogue_")]
    public sealed class DialogueDefinition : ScriptableObject
    {
        [Tooltip("Name shown in the dialogue box and in the 'Talk to ...' prompt.")]
        [SerializeField] private string _speakerName = "Stranger";

        [Tooltip("How this character mumbles and how fast their text types. Empty = the dialogue box's default voice.")]
        [SerializeField] private SpeechVoice _voice;

        [Tooltip("Default text mood for this conversation. Inline <angry>, <happy>, and <embarrassed> tags override it for individual phrases.")]
        [SerializeField] private DialogueMood _mood;

        [Tooltip("Lines shown one at a time. Interact speeds up a line that is still typing, then advances; the box closes after the last line.")]
        [TextArea(2, 5)]
        [SerializeField] private string[] _lines = new string[0];

        [Tooltip("Choices shown after the final line has finished typing. No available choices closes the conversation.")]
        [SerializeField] private DialogueChoice[] _choices = Array.Empty<DialogueChoice>();

        [Tooltip("Opened after the last line when no choice is available. Empty closes the box.")]
        [SerializeField] private DialogueDefinition _continueTo;

        [Tooltip("Applied when this dialogue is shown.")]
        [SerializeField] private DialogueEffect[] _onStart = Array.Empty<DialogueEffect>();

        public string SpeakerName => _speakerName;
        public SpeechVoice Voice => _voice;
        public DialogueMood Mood => _mood;
        public int LineCount => _lines != null ? _lines.Length : 0;
        public string GetLine(int index) => _lines[index];
        public int ChoiceCount => _choices != null ? _choices.Length : 0;
        public DialogueChoice GetChoice(int index) => _choices[index];
        public DialogueDefinition ContinueTo => _continueTo;
        public int OnStartEffectCount => _onStart != null ? _onStart.Length : 0;
        public DialogueEffect GetOnStartEffect(int index) => _onStart[index];
    }
}
