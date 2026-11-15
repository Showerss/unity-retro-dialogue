using System;
using UnityEngine;

namespace Retro.Dialogue
{
    /// <summary>A selectable response and its optional follow-up, requirements, and consequences.</summary>
    [Serializable]
    public sealed class DialogueChoice
    {
        [Tooltip("Text shown to the player.")]
        [SerializeField] private string _label;

        [Tooltip("Dialogue to open after this choice. Empty ends the conversation.")]
        [SerializeField] private DialogueDefinition _next;

        [Tooltip("Every condition must be met for this choice to appear.")]
        [SerializeField] private DialogueCondition[] _conditions = Array.Empty<DialogueCondition>();

        [Tooltip("Applied once when the player confirms this choice.")]
        [SerializeField] private DialogueEffect[] _effects = Array.Empty<DialogueEffect>();

        public string Label => _label;
        public DialogueDefinition Next => _next;

        internal bool IsAvailable()
        {
            if (_conditions == null) return true;
            foreach (DialogueCondition condition in _conditions)
            {
                if (condition != null && !condition.IsMet()) return false;
            }
            return true;
        }

        internal void ApplyEffects()
        {
            if (_effects == null) return;
            foreach (DialogueEffect effect in _effects)
            {
                if (effect != null) effect.Apply();
            }
        }
    }
}
