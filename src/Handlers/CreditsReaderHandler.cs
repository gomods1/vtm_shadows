using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShadowsAccess.Handlers
{
    /// <summary>
    /// Reads the end credits aloud as each line scrolls into view, so a blind player gets the same
    /// running list a sighted player reads off the screen.
    ///
    /// The credits are a SINGLE scrolling <c>Text</c> object (confirmed at runtime: one uGUI
    /// <c>Text</c>, ~6000 chars, rich-text colours for the section headers), not one object per line.
    /// So this handler splits that Text into its VISUAL lines via <c>Text.cachedTextGenerator</c>
    /// (<c>UILineInfo.startCharIdx</c> gives where each wrapped line starts in the generated,
    /// tag-stripped character stream; <c>topY</c> gives its vertical offset). Each frame it converts a
    /// line's local top-Y to a screen position through the (scrolling) <c>RectTransform</c> and
    /// announces the line once its centre enters the viewport, top-to-bottom. Because the block
    /// scrolls up, lines enter in document order, so the reading order matches the layout.
    ///
    /// Runs in <c>Main</c>'s GLOBAL update path (before the game-ready gate): the credits scene has no
    /// <c>GameplayManager</c>. Armed by scene name "Credits" (reached from the main menu AND both
    /// endings), inert elsewhere. The line-Y math depends on the TextGenerator coordinate convention,
    /// so it debug-logs (F12) what it captures/announces to refine against a real run.
    /// </summary>
    public class CreditsReaderHandler
    {
        private struct Line
        {
            public int Id;            // unique per visual line, for the announced-once set
            public RectTransform Rt;  // the (scrolling) parent Text rect
            public Camera Cam;        // resolved once from the owning Canvas
            public float LocalY;      // line top, in the rect's local space
            public string Text;       // cleaned, ready to speak
        }

        private bool _active;
        private bool _captured;
        private int _captureAttempts;
        private readonly List<Line> _lines = new List<Line>();
        private readonly HashSet<int> _announced = new HashSet<int>();

        private const int MaxCaptureAttempts = 120; // ~2s at 60fps; the generator must have rendered
        private const int LineIdStride = 1000;      // room for line index within a component's id

        private static readonly Regex _tagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);

        // Reflected private fields on CreditsController (content root + skip-prompt to exclude).
        private static FieldInfo _canvasGroupField;
        private static FieldInfo _skipPromptField;
        private static bool _reflectionDone;

        /// <summary>Called from Main on every scene load; arms the reader only in the credits scene.</summary>
        public void OnSceneLoaded(string sceneName)
        {
            Reset();
            if (sceneName == "Credits")
            {
                _active = true;
                DebugLogger.Log(LogCategory.State, "Credits", "credits scene armed");
            }
        }

        private void Reset()
        {
            _active = false;
            _captured = false;
            _captureAttempts = 0;
            _lines.Clear();
            _announced.Clear();
        }

        /// <summary>Per-frame poll (global). No-op unless armed in the credits scene.</summary>
        public void Update()
        {
            if (!_active) return;

            if (!_captured)
            {
                TryCapture();
                if (!_captured) return;
            }

            AnnounceEntrants();
        }

        private void TryCapture()
        {
            _captureAttempts++;

            var controller = Object.FindObjectOfType<CreditsController>();
            if (controller == null)
            {
                if (_captureAttempts >= MaxCaptureAttempts) _active = false;
                return;
            }

            EnsureReflection();
            Transform root = GetRoot(controller) ?? controller.transform;
            Transform skipPrompt = GetSkipPrompt(controller);

            CollectLines(root, skipPrompt);

            if (_lines.Count > 0)
            {
                _captured = true;
                DebugLogger.Log(LogCategory.State, "Credits", $"captured {_lines.Count} credit lines");
                LogCaptureDiagnostics();
            }
            else if (_captureAttempts >= MaxCaptureAttempts)
            {
                _active = false;
                DebugLogger.Log(LogCategory.State, "Credits", "no credit text lines found; reader disabled");
            }
        }

        private void CollectLines(Transform root, Transform skipPrompt)
        {
            _lines.Clear();

            foreach (var t in root.GetComponentsInChildren<Text>(includeInactive: false))
            {
                if (Excluded(t.rectTransform, skipPrompt)) continue;
                AddTextLines(t);
            }

            // Fallback for any TMP text (not expected in credits): read the whole object as one line.
            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(includeInactive: false))
            {
                if (Excluded(tmp.rectTransform, skipPrompt)) continue;
                AddWholeObject(tmp, tmp.rectTransform, tmp.text);
            }
        }

        // Split a uGUI Text into its wrapped visual lines using the cached TextGenerator. Returns
        // without adding anything if the generator hasn't rendered yet (capture will retry).
        private void AddTextLines(Text t)
        {
            var gen = t.cachedTextGenerator;
            if (gen == null || gen.lineCount == 0) return;

            // UILineInfo.startCharIdx indexes the ORIGINAL source string, INCLUDING rich-text markup.
            // So slice the raw text at those boundaries first, then strip tags per line — slicing the
            // already-stripped string would drift (every <color> header shifts later indices earlier,
            // which fragments the names further down the list).
            string raw = t.text ?? string.Empty;
            IList<UILineInfo> lines = gen.lines;
            int count = gen.lineCount;
            float ppu = t.pixelsPerUnit > 0f ? t.pixelsPerUnit : 1f;
            Camera cam = ResolveCamera(t);
            int baseId = t.GetInstanceID() * LineIdStride;

            for (int i = 0; i < count; i++)
            {
                int start = Mathf.Clamp(lines[i].startCharIdx, 0, raw.Length);
                int end = (i + 1 < count) ? Mathf.Clamp(lines[i + 1].startCharIdx, start, raw.Length)
                                          : raw.Length;

                string lineText = UIHeadingReader.Clean(raw.Substring(start, end - start));
                if (string.IsNullOrEmpty(lineText)) continue; // skip blank spacer lines

                _lines.Add(new Line
                {
                    Id = baseId + i,
                    Rt = t.rectTransform,
                    Cam = cam,
                    LocalY = lines[i].topY / ppu,
                    Text = lineText
                });
            }
        }

        private void AddWholeObject(Component comp, RectTransform rt, string raw)
        {
            string text = UIHeadingReader.Clean(raw);
            if (string.IsNullOrEmpty(text)) return;
            _lines.Add(new Line
            {
                Id = comp.GetInstanceID() * LineIdStride,
                Rt = rt,
                Cam = ResolveCamera(comp),
                LocalY = 0f, // rect centre
                Text = text
            });
        }

        private void AnnounceEntrants()
        {
            List<KeyValuePair<float, Line>> entrants = null;

            foreach (var line in _lines)
            {
                if (_announced.Contains(line.Id)) continue;
                if (line.Rt == null) { _announced.Add(line.Id); continue; }

                float screenY = LineScreenY(line);
                if (screenY < 0f || screenY > Screen.height) continue; // not visible yet

                if (entrants == null) entrants = new List<KeyValuePair<float, Line>>();
                entrants.Add(new KeyValuePair<float, Line>(screenY, line));
            }

            if (entrants == null) return;

            // Higher screen-Y = nearer the top → read first.
            entrants.Sort((a, b) => b.Key.CompareTo(a.Key));

            foreach (var kv in entrants)
            {
                _announced.Add(kv.Value.Id);
                DebugLogger.Log(LogCategory.Handler, "Credits", $"line -> \"{kv.Value.Text}\"");
                ScreenReader.SayQueued(kv.Value.Text); // queue so lines read in sequence, not cut
            }
        }

        private static float LineScreenY(Line line)
        {
            Vector3 world = line.Rt.TransformPoint(new Vector3(0f, line.LocalY, 0f));
            return RectTransformUtility.WorldToScreenPoint(line.Cam, world).y;
        }

        private static Camera ResolveCamera(Component comp)
        {
            var canvas = comp.GetComponentInParent<Canvas>();
            return (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? canvas.worldCamera
                : null;
        }

        private static bool Excluded(RectTransform rt, Transform skipPrompt)
        {
            return rt == null || (skipPrompt != null && rt.IsChildOf(skipPrompt));
        }

        // One-shot F12 snapshot: line count + screen-Y range + first lines, to confirm the split and
        // the coordinate mapping in a single real run.
        private void LogCaptureDiagnostics()
        {
            float h = Screen.height;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var line in _lines)
            {
                float y = LineScreenY(line);
                if (y < min) min = y;
                if (y > max) max = y;
            }
            DebugLogger.Log(LogCategory.State, "Credits",
                $"diag: Screen.height={h}, lines={_lines.Count}, screenY range=[{min:F0}..{max:F0}]");

            int shown = 0;
            foreach (var line in _lines)
            {
                if (shown++ >= 8) break;
                DebugLogger.Log(LogCategory.State, "Credits",
                    $"diag line[{shown - 1}]: y={LineScreenY(line):F0} \"{line.Text}\"");
            }
        }

        private static void EnsureReflection()
        {
            if (_reflectionDone) return;
            var type = typeof(CreditsController);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            _canvasGroupField = type.GetField("canvasGroup", flags);
            _skipPromptField = type.GetField("skipPrompt", flags);
            _reflectionDone = true;
        }

        private static Transform GetRoot(CreditsController controller)
        {
            var cg = _canvasGroupField?.GetValue(controller) as CanvasGroup;
            return cg != null ? cg.transform : null;
        }

        private static Transform GetSkipPrompt(CreditsController controller)
        {
            var cg = _skipPromptField?.GetValue(controller) as CanvasGroup;
            return cg != null ? cg.transform : null;
        }
    }
}
