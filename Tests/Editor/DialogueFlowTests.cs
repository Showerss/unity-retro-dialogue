using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Retro.Dialogue.Tests
{
    public sealed class DialogueFlowTests
    {
        private sealed class CountingEffect : DialogueEffect
        {
            public int Applied;
            public override void Apply() => Applied++;
        }

        private sealed class FixedCondition : DialogueCondition
        {
            public bool Result;
            public override bool IsMet() => Result;
        }

        private static DialogueDefinition Make(params string[] lines)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueDefinition>();
            var so = new SerializedObject(dialogue);
            SerializedProperty array = so.FindProperty("_lines");
            array.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) array.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        private static void SetContinue(DialogueDefinition dialogue, DialogueDefinition next)
        {
            var so = new SerializedObject(dialogue);
            so.FindProperty("_continueTo").objectReferenceValue = next;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetOnStart(DialogueDefinition dialogue, params DialogueEffect[] effects)
        {
            var so = new SerializedObject(dialogue);
            SerializedProperty array = so.FindProperty("_onStart");
            array.arraySize = effects.Length;
            for (int i = 0; i < effects.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = effects[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddChoice(DialogueDefinition dialogue, DialogueCondition condition)
        {
            var so = new SerializedObject(dialogue);
            SerializedProperty choices = so.FindProperty("_choices");
            choices.arraySize = 1;
            SerializedProperty choice = choices.GetArrayElementAtIndex(0);
            choice.FindPropertyRelative("_label").stringValue = "Pick me";
            SerializedProperty conditions = choice.FindPropertyRelative("_conditions");
            conditions.arraySize = condition != null ? 1 : 0;
            if (condition != null) conditions.GetArrayElementAtIndex(0).objectReferenceValue = condition;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void Enter_AppliesOnStartEffectsOnce()
        {
            DialogueDefinition dialogue = Make("Hi");
            var first = ScriptableObject.CreateInstance<CountingEffect>();
            var second = ScriptableObject.CreateInstance<CountingEffect>();
            SetOnStart(dialogue, first, null, second);

            DialogueFlow.Enter(dialogue);

            Assert.AreEqual(1, first.Applied);
            Assert.AreEqual(1, second.Applied);
            Assert.AreEqual(3, dialogue.OnStartEffectCount);
        }

        [Test]
        public void FollowAfterLastLine_NoChoices_ReturnsContinueTo()
        {
            DialogueDefinition dialogue = Make("Hi");
            DialogueDefinition next = Make("Bye");
            SetContinue(dialogue, next);

            Assert.AreSame(next, DialogueFlow.FollowAfterLastLine(dialogue, new DialogueChoiceMenu(dialogue)));
            Assert.AreSame(next, DialogueFlow.FollowAfterLastLine(dialogue, null));
        }

        [Test]
        public void FollowAfterLastLine_WithAvailableChoice_ReturnsNull()
        {
            DialogueDefinition dialogue = Make("Hi");
            SetContinue(dialogue, Make("Bye"));
            AddChoice(dialogue, null);

            Assert.IsNull(DialogueFlow.FollowAfterLastLine(dialogue, new DialogueChoiceMenu(dialogue)));
        }

        [Test]
        public void FollowAfterLastLine_OnlyUnavailableChoices_ReturnsContinueTo()
        {
            DialogueDefinition dialogue = Make("Hi");
            DialogueDefinition next = Make("Bye");
            SetContinue(dialogue, next);
            var never = ScriptableObject.CreateInstance<FixedCondition>();
            AddChoice(dialogue, never);

            Assert.AreSame(next, DialogueFlow.FollowAfterLastLine(dialogue, new DialogueChoiceMenu(dialogue)));
        }

        [Test]
        public void DefaultAsset_HasNoContinueAndNoEffects()
        {
            DialogueDefinition dialogue = Make("Hi");

            Assert.IsNull(dialogue.ContinueTo);
            Assert.AreEqual(0, dialogue.OnStartEffectCount);
            Assert.DoesNotThrow(() => DialogueFlow.Enter(dialogue));
            Assert.IsNull(DialogueFlow.FollowAfterLastLine(dialogue, new DialogueChoiceMenu(dialogue)));
        }
    }
}
