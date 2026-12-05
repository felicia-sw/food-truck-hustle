using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// One tutorial instruction. Completion is checked by polling game state, so a step the player already
    /// did out of order finishes by itself.
    /// </summary>
    public sealed class TutorialStep
    {
        public string Title { get; }
        public string Body { get; }
        /// <summary>Object the arrow points at; may return null (no arrow).</summary>
        public Func<Transform> Target { get; }
        /// <summary>True once the player has done what the step asks.</summary>
        public Func<bool> IsDone { get; }
        /// <summary>Optional: when true on entering the step, the step is skipped (e.g. hands already clean).</summary>
        public Func<bool> SkipIf { get; }
        /// <summary>Optional: runs when the step starts (e.g. remember a counter to compare against).</summary>
        public Action OnEnter { get; }

        public TutorialStep(string title, string body, Func<bool> isDone,
            Func<Transform> target = null, Func<bool> skipIf = null, Action onEnter = null)
        {
            Title = title;
            Body = body;
            IsDone = isDone ?? throw new ArgumentNullException(nameof(isDone));
            Target = target;
            SkipIf = skipIf;
            OnEnter = onEnter;
        }
    }
}
