namespace Retro.Dialogue
{
    /// <summary>How one dialogue leads to the next, independent of the UI that shows it.</summary>
    public static class DialogueFlow
    {
        /// <summary>Applies the dialogue's On Start effects. Call once each time it is shown.</summary>
        public static void Enter(DialogueDefinition dialogue)
        {
            if (dialogue == null) return;
            for (int i = 0; i < dialogue.OnStartEffectCount; i++)
            {
                DialogueEffect effect = dialogue.GetOnStartEffect(i);
                if (effect != null) effect.Apply();
            }
        }

        /// <summary>The dialogue to open after the last line, or null to close. Choices win over Continue To.</summary>
        public static DialogueDefinition FollowAfterLastLine(DialogueDefinition dialogue, DialogueChoiceMenu menu)
        {
            if (dialogue == null || (menu != null && menu.Count > 0)) return null;
            return dialogue.ContinueTo;
        }
    }
}
