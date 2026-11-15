using Retro.Dialogue;
using Retro.QuestSystem.Events;
using UnityEngine;

namespace Retro.Dialogue.Adapters.QuestSystem
{
    /// <summary>A dialogue choice requirement backed by a saved story flag.</summary>
    [CreateAssetMenu(menuName = "Retro/Dialogue/Flag Condition", fileName = "SO_DialogueCondition_Flag_")]
    public sealed class FlagCondition : DialogueCondition
    {
        [SerializeField] private FlagDefinition _flag;
        [SerializeField] private bool _mustBeSet = true;

        public override bool IsMet()
            => _flag != null && GameFlags.IsSet(_flag) == _mustBeSet;
    }
}
