using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Narrative
{
    public sealed class InkChoiceNode
    {
        public string Text;
        public string TargetKnot;
    }

    public sealed class InkKnotNode
    {
        public string Name;
        public string Speaker = "Narrator";
        public string EndingId;
        public readonly List<string> Lines = new List<string>();
        public readonly List<InkChoiceNode> Choices = new List<InkChoiceNode>();
        public readonly List<(string itemId, int count)> GrantedItems = new List<(string, int)>();
        public string AutoDivert;
    }

    public sealed class InkStoryRunner
    {
        private readonly Dictionary<string, InkKnotNode> _knots = new Dictionary<string, InkKnotNode>(StringComparer.Ordinal);
        public string CurrentKnotName { get; private set; }
        public bool IsAtEnd => string.IsNullOrEmpty(CurrentKnotName) || !_knots.ContainsKey(CurrentKnotName);

        public IReadOnlyDictionary<string, InkKnotNode> Knots => _knots;

        public void Load(string inkSource)
        {
            _knots.Clear();
            CurrentKnotName = null;
            if (string.IsNullOrWhiteSpace(inkSource)) return;

            string[] rawLines = inkSource.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            InkKnotNode current = null;

            for (int i = 0; i < rawLines.Length; i++)
            {
                string line = rawLines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//", StringComparison.Ordinal))
                    continue;

                if (line.StartsWith("===", StringComparison.Ordinal))
                {
                    string knotName = line.Trim('=').Trim();
                    current = new InkKnotNode { Name = knotName };
                    _knots[knotName] = current;
                    continue;
                }

                if (current == null) continue;

                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    ParseTag(line.Substring(1).Trim(), current);
                    continue;
                }

                if (line.StartsWith("*", StringComparison.Ordinal) || line.StartsWith("+", StringComparison.Ordinal))
                {
                    ParseChoice(line.Substring(1).Trim(), current);
                    continue;
                }

                if (line.StartsWith("->", StringComparison.Ordinal))
                {
                    string target = line.Substring(2).Trim();
                    current.AutoDivert = target;
                    continue;
                }

                current.Lines.Add(line);
            }
        }

        public InkKnotNode StartKnot(string knotName)
        {
            if (string.IsNullOrEmpty(knotName) || !_knots.TryGetValue(knotName, out InkKnotNode knot))
            {
                CurrentKnotName = null;
                return null;
            }

            CurrentKnotName = knotName;
            return knot;
        }

        public InkKnotNode Choose(int choiceIndex)
        {
            if (IsAtEnd) return null;
            InkKnotNode current = _knots[CurrentKnotName];
            if (choiceIndex < 0 || choiceIndex >= current.Choices.Count)
            {
                CurrentKnotName = null;
                return null;
            }

            string target = current.Choices[choiceIndex].TargetKnot;
            if (string.IsNullOrEmpty(target) || string.Equals(target, "END", StringComparison.OrdinalIgnoreCase))
            {
                CurrentKnotName = null;
                return null;
            }

            return StartKnot(target);
        }

        public bool ValidateNoDeadEnds(out List<string> errors)
        {
            errors = new List<string>();
            if (_knots.Count == 0)
            {
                errors.Add("Ink script defines zero knots.");
                return false;
            }

            foreach (KeyValuePair<string, InkKnotNode> kvp in _knots)
            {
                InkKnotNode knot = kvp.Value;
                bool hasExit = knot.Choices.Count > 0 || !string.IsNullOrEmpty(knot.AutoDivert);
                if (!hasExit)
                {
                    errors.Add($"Knot '{knot.Name}' has no choices and no -> divert/END (dead-end).");
                }

                for (int i = 0; i < knot.Choices.Count; i++)
                {
                    string target = knot.Choices[i].TargetKnot;
                    if (!string.Equals(target, "END", StringComparison.OrdinalIgnoreCase) && !_knots.ContainsKey(target))
                    {
                        errors.Add($"Knot '{knot.Name}' choice '{knot.Choices[i].Text}' targets missing knot '{target}'.");
                    }
                }

                if (!string.IsNullOrEmpty(knot.AutoDivert) &&
                    !string.Equals(knot.AutoDivert, "END", StringComparison.OrdinalIgnoreCase) &&
                    !_knots.ContainsKey(knot.AutoDivert))
                {
                    errors.Add($"Knot '{knot.Name}' auto-diverts to missing knot '{knot.AutoDivert}'.");
                }
            }

            return errors.Count == 0;
        }

        private static void ParseTag(string tag, InkKnotNode knot)
        {
            int colon = tag.IndexOf(':');
            if (colon < 0) return;

            string key = tag.Substring(0, colon).Trim();
            string value = tag.Substring(colon + 1).Trim();

            if (string.Equals(key, "speaker", StringComparison.OrdinalIgnoreCase))
            {
                knot.Speaker = value;
            }
            else if (string.Equals(key, "ending", StringComparison.OrdinalIgnoreCase))
            {
                knot.EndingId = value;
            }
            else if (string.Equals(key, "grant_item", StringComparison.OrdinalIgnoreCase))
            {
                int count = 1;
                string itemId = value;
                int secondColon = value.IndexOf(':');
                if (secondColon > 0)
                {
                    itemId = value.Substring(0, secondColon).Trim();
                    int.TryParse(value.Substring(secondColon + 1).Trim(), out count);
                    count = Mathf.Max(1, count);
                }
                knot.GrantedItems.Add((itemId, count));
            }
        }

        private static void ParseChoice(string rawChoice, InkKnotNode knot)
        {
            string text = rawChoice;
            string target = "END";

            int arrowIndex = rawChoice.IndexOf("->", StringComparison.Ordinal);
            if (arrowIndex >= 0)
            {
                text = rawChoice.Substring(0, arrowIndex).Trim();
                target = rawChoice.Substring(arrowIndex + 2).Trim();
            }

            text = text.Trim('[', ']', ' ');
            knot.Choices.Add(new InkChoiceNode { Text = text, TargetKnot = target });
        }
    }
}
