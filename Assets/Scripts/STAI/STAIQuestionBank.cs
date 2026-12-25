using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClearMood.STAI
{
    public enum STAIScale { State, Trait }
    public enum STAIForm { State20, StateAndTrait40 }

    [Serializable]
    public sealed class STAIItem
    {
        public string id;
        public STAIScale scale;
        [TextArea(2, 5)] public string text;
        public bool reverseScored;
    }

    [Serializable]
    public sealed class STAIBankData
    {
        public string version;
        public string sourceReference;
        public bool contentAndScoringVerified;
        [TextArea(2, 6)] public string stateInstructions;
        [TextArea(2, 6)] public string traitInstructions;
        public string[] stateOptions = new string[4];
        public string[] traitOptions = new string[4];
        public STAIItem[] items = new STAIItem[0];

        public bool Validate(STAIForm form, out string error)
        {
            error = string.Empty;
            if (!contentAndScoringVerified || string.IsNullOrWhiteSpace(version) ||
                string.IsNullOrWhiteSpace(sourceReference))
            {
                error = "Import and verify the authorized Chinese instrument and scoring key first.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(stateInstructions) || !ValidOptions(stateOptions) ||
                (form == STAIForm.StateAndTrait40 &&
                    (string.IsNullOrWhiteSpace(traitInstructions) || !ValidOptions(traitOptions))))
            {
                error = "Each administered scale requires its original instructions and four response labels.";
                return false;
            }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int states = 0, traits = 0;
            bool sawTrait = false;
            if (items == null) { error = "Missing items."; return false; }
            foreach (STAIItem item in items)
            {
                if (item == null || !Enum.IsDefined(typeof(STAIScale), item.scale) ||
                    string.IsNullOrWhiteSpace(item.id) || string.IsNullOrWhiteSpace(item.text) ||
                    !ids.Add(item.id))
                { error = "Items must have unique IDs, valid scales, and original nonempty text."; return false; }
                if (item.scale == STAIScale.Trait) { sawTrait = true; traits++; }
                else
                {
                    if (sawTrait) { error = "Keep original order: State items, then Trait items."; return false; }
                    states++;
                }
            }
            if (states != 20 || (form == STAIForm.StateAndTrait40 && traits != 20) ||
                (form == STAIForm.State20 && traits != 0 && traits != 20))
            { error = "State requires 20 items; full STAI requires 20 State and 20 Trait items."; return false; }
            return true;
        }

        private static bool ValidOptions(string[] options)
        {
            if (options == null || options.Length != 4) return false;
            foreach (string option in options) if (string.IsNullOrWhiteSpace(option)) return false;
            return true;
        }

        public static int ScoreItem(int rawResponse, bool reverseScored)
        {
            if (rawResponse < 1 || rawResponse > 4)
                throw new ArgumentOutOfRangeException(nameof(rawResponse));
            return reverseScored ? 5 - rawResponse : rawResponse;
        }
    }

    [CreateAssetMenu(menuName = "ClearMood/STAI Question Bank")]
    public sealed class STAIQuestionBank : ScriptableObject
    {
        public STAIBankData data = new STAIBankData();

        public STAIItem[] GetItems(STAIForm form)
        {
            var result = new List<STAIItem>();
            foreach (STAIItem item in data.items)
                if (form == STAIForm.StateAndTrait40 || item.scale == STAIScale.State)
                    result.Add(item);
            return result.ToArray();
        }
    }
}
