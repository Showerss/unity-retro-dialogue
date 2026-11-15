using UnityEngine;

namespace Retro.Dialogue
{
    /// <summary>A reusable condition that controls whether a dialogue choice is available.</summary>
    public abstract class DialogueCondition : ScriptableObject
    {
        public abstract bool IsMet();
    }
}
