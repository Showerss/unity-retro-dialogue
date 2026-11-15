using Retro.Dialogue;
using Retro.QuestSystem.Events;
using UnityEngine;

namespace Retro.Dialogue.Adapters.QuestSystem
{
    /// <summary>Sets or clears a saved story flag when a dialogue choice is confirmed.</summary>
    [CreateAssetMenu(menuName = "Retro/Dialogue/Set Story Flag", fileName = "SO_DialogueEffect_SetFlag_")]
    public sealed class SetFlagEffect : DialogueEffect
    {
        [SerializeField] private FlagDefinition _flag;
        [SerializeField] private bool _value = true;

        public override void Apply()
        {
            if (_flag != null) GameFlags.Set(_flag, _value ? 1 : 0);
        }
    }
}
