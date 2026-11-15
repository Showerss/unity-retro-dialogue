using System;
using System.Collections.Generic;

namespace Retro.Dialogue
{
    /// <summary>Available choices for one dialogue, independent of the UI that presents them.</summary>
    public sealed class DialogueChoiceMenu
    {
        private readonly List<Entry> _available = new List<Entry>();

        public int Count => _available.Count;
        public Entry this[int index] => _available[index];

        public DialogueChoiceMenu(DialogueDefinition dialogue)
        {
            if (dialogue == null) return;

            for (int i = 0; i < dialogue.ChoiceCount; i++)
            {
                DialogueChoice choice = dialogue.GetChoice(i);
                if (choice != null && choice.IsAvailable()) _available.Add(new Entry(choice, i));
            }
        }

        /// <summary>Applies this choice's effects and returns its authored follow-up.</summary>
        public Selection Select(int visibleIndex)
        {
            if (visibleIndex < 0 || visibleIndex >= _available.Count)
                throw new ArgumentOutOfRangeException(nameof(visibleIndex));

            Entry entry = _available[visibleIndex];
            entry.Choice.ApplyEffects();
            return new Selection(entry.Choice.Next, entry.SourceIndex);
        }

        public readonly struct Entry
        {
            public DialogueChoice Choice { get; }
            public int SourceIndex { get; }

            internal Entry(DialogueChoice choice, int sourceIndex)
            {
                Choice = choice;
                SourceIndex = sourceIndex;
            }
        }

        public readonly struct Selection
        {
            public DialogueDefinition Next { get; }
            public int SourceIndex { get; }

            internal Selection(DialogueDefinition next, int sourceIndex)
            {
                Next = next;
                SourceIndex = sourceIndex;
            }
        }
    }
}
