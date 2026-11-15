using UnityEngine;

namespace Retro.Dialogue
{
    /// <summary>A reusable effect applied when a dialogue choice is selected.</summary>
    public abstract class DialogueEffect : ScriptableObject
    {
        public abstract void Apply();
    }
}
