using System;
using System.Collections.Generic;

namespace ShadowsAccess
{
    /// <summary>
    /// Central source of truth for the active accessibility context (decided Tier 1.4,
    /// see project_status.md "Architecture Decisions").
    ///
    /// The game has many overlapping UI surfaces (subtitles, choice menu, log,
    /// journal/dictionary, settings, pause, quest popup) and PixelCrushers moves focus
    /// through a single Unity <c>EventSystem</c>. A central context avoids desynced
    /// per-handler flags and lets any handler answer "where are we now?".
    ///
    /// Layer separation (CLAUDE.md): input -> handlers -> AccessStateManager -> ScreenReader.
    /// This class holds state only. It NEVER calls Tolk directly — handlers decide what to
    /// announce based on the current context.
    ///
    /// Usage:
    /// - Handlers call <see cref="Push"/> on panel Show and <see cref="Pop"/> on Hide
    ///   for nested panels (e.g. settings over pause), or <see cref="Set"/> to replace the
    ///   current context outright.
    /// - Use <see cref="Reset"/> on scene changes / global close.
    /// - Use <see cref="LastAnnounced"/> to dedupe repeated reads (store the announced
    ///   STRING, not cached game state — pairs with "cache references, not values").
    /// </summary>
    public static class AccessStateManager
    {
        /// <summary>
        /// Accessibility contexts. Extend as features land.
        /// </summary>
        public enum AccessContext
        {
            None,
            Dialogue,
            Choices,
            Log,
            Journal,
            Dictionary,
            Settings,
            Pause,
            QuestPopup
        }

        // Stack supports nested panels (e.g. Settings opened over Pause).
        private static readonly Stack<AccessContext> _stack = new Stack<AccessContext>();

        /// <summary>
        /// The currently active context (top of the stack, or None when empty).
        /// </summary>
        public static AccessContext Current =>
            _stack.Count > 0 ? _stack.Peek() : AccessContext.None;

        /// <summary>
        /// The last string announced to the screen reader. Handlers set this to dedupe
        /// repeat reads. Holds the announced text, NOT cached game state.
        /// </summary>
        public static string LastAnnounced { get; set; } = string.Empty;

        /// <summary>
        /// Fired when the active context changes. Parameters: (oldContext, newContext).
        /// </summary>
        public static event Action<AccessContext, AccessContext> OnContextChanged;

        /// <summary>
        /// Pushes a nested context (panel opened on top of another).
        /// </summary>
        public static void Push(AccessContext context)
        {
            var old = Current;
            _stack.Push(context);
            DebugLogger.Log(LogCategory.State, "AccessState", $"Push {context} (over {old})");
            if (old != context) OnContextChanged?.Invoke(old, context);
        }

        /// <summary>
        /// Pops the given context if it is on top. No-op if it is not the active context
        /// (guards against out-of-order Hide events).
        /// </summary>
        public static void Pop(AccessContext context)
        {
            if (_stack.Count == 0 || _stack.Peek() != context)
            {
                DebugLogger.Log(LogCategory.State, "AccessState",
                    $"Pop {context} ignored (current is {Current})");
                return;
            }

            var old = _stack.Pop();
            var now = Current;
            DebugLogger.Log(LogCategory.State, "AccessState", $"Pop {old} -> {now}");
            if (old != now) OnContextChanged?.Invoke(old, now);
        }

        /// <summary>
        /// Replaces the active context (clears any nesting first). Use for flat
        /// transitions where the previous context is fully superseded.
        /// </summary>
        public static void Set(AccessContext context)
        {
            var old = Current;
            _stack.Clear();
            if (context != AccessContext.None) _stack.Push(context);
            DebugLogger.Log(LogCategory.State, "AccessState", $"Set {old} -> {context}");
            if (old != context) OnContextChanged?.Invoke(old, context);
        }

        /// <summary>
        /// Clears all context. Use on scene changes or any global close.
        /// </summary>
        public static void Reset()
        {
            if (_stack.Count == 0) return;

            var old = Current;
            _stack.Clear();
            LastAnnounced = string.Empty;
            DebugLogger.Log(LogCategory.State, "AccessState", $"Reset from {old}");
            if (old != AccessContext.None) OnContextChanged?.Invoke(old, AccessContext.None);
        }

        /// <summary>
        /// True if the given context is the active one.
        /// </summary>
        public static bool IsIn(AccessContext context) => Current == context;
    }
}
