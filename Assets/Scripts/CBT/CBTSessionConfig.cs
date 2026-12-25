using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClearMood.CBT
{
    [CreateAssetMenu(fileName = "CBTSessionConfig", menuName = "ClearMood/CBT Session Config")]
    public sealed class CBTSessionConfig : ScriptableObject
    {
        [Serializable]
        public sealed class Page
        {
            [TextArea(2, 6)] public string standardText;
            [TextArea(1, 4)] public string[] enhancedSegments = Array.Empty<string>();
            public AudioClip standardAudio;
            public AudioClip[] enhancedAudio = Array.Empty<AudioClip>();
        }

        [Serializable]
        public sealed class Choice
        {
            public string id;
            [TextArea(2, 4)] public string text;
        }

        [Serializable]
        public sealed class BalanceBranch
        {
            public string thoughtId;
            public Choice[] choices = Array.Empty<Choice>();
        }

        [Header("Version and total effective time")]
        public string flowVersion = "CBT_FIXED_1.0";
        [Min(1f)] public float expectedTotalSeconds = 300f;

        [Header("Quick paging (overrides fixed stage reading budgets)")]
        public bool useQuickPaging;
        [Min(0.1f)] public float readingPageSeconds = 3f;
        public bool advanceOnSelection = true;

        [Header("Stage budgets (effective seconds)")]
        [Min(0.1f)] public float transitionSeconds = 30f;
        [Min(0.1f)] public float identifySeconds = 40f;
        [Min(0.1f)] public float factAndInterpretationSeconds = 50f;
        [Min(0.1f)] public float evidenceSeconds = 70f;
        [Min(0.1f)] public float balanceSeconds = 70f;
        [Min(0.1f)] public float actionSeconds = 40f;
        [Min(0.1f)] public float actionSummarySeconds = 8f;

        [Header("Stage 1 - transition")]
        public Page[] transitionPages =
        {
            new Page
            {
                standardText = "刚才，我们练习了注意到想法的出现。",
                enhancedSegments = new[] { "刚才，我们练习了注意想法。", "也练习了看见它的出现。" }
            },
            new Page
            {
                standardText = "接下来，试着看看：这个想法描述了什么事实，又包含了什么判断。",
                enhancedSegments = new[] { "接下来，先看看它描述了什么事实。", "再看看其中包含了什么判断。" }
            },
            new Page
            {
                standardText = "不需要强迫自己乐观，也没有标准答案。",
                enhancedSegments = new[] { "不需要强迫自己乐观。", "这里也没有标准答案。" }
            }
        };

        [Header("Stage 2 - identify a thought")]
        [TextArea(3, 6)]
        public string identifyPrompt =
            "如果刚才的任务让你产生了下面某个想法，可以选择它。\n如果都不符合，也可以只看一个练习示例。";
        public AudioClip identifyPromptAudio;
        public Choice[] thoughtChoices =
        {
            new Choice { id = "A", text = "这次没做好，说明我能力不行。" },
            new Choice { id = "B", text = "一次表现不好，会影响我的整个未来。" },
            new Choice { id = "C", text = "别人可能会因为这次表现而否定我。" },
            new Choice { id = "D", text = "都不符合，我想看示例。" }
        };

        [Header("Stage 3 - fact and interpretation")]
        public Page[] factAndInterpretationPages =
        {
            new Page
            {
                standardText = "虚构教学示例\n某位同学在一次限时练习中，有些题目没有完成。",
                enhancedSegments = new[] { "这是一个虚构的教学示例。", "某位同学参加了一次限时练习。", "有些题目没有完成。" }
            },
            new Page
            {
                standardText = "可观察的事实\n“这次练习有些题目没有完成。”",
                enhancedSegments = new[] { "可观察的事实", "这次练习有些题目没有完成。" }
            },
            new Page
            {
                standardText = "进一步的解释\n“所以，我的能力一直都不行。”",
                enhancedSegments = new[] { "进一步的解释", "所以，我的能力一直都不行。" }
            },
            new Page
            {
                standardText = "事实描述具体发生的事情。",
                enhancedSegments = new[] { "事实描述", "具体发生的事情。" }
            },
            new Page
            {
                standardText = "解释是我们赋予这件事的含义，可以进一步检查。",
                enhancedSegments = new[] { "解释是我们赋予事情的含义。", "这个含义可以进一步检查。" }
            }
        };

        [Header("Stage 4 - review evidence")]
        public Page[] evidencePages =
        {
            new Page
            {
                standardText = "有哪些具体事实，让这个想法显得可信？",
                enhancedSegments = new[] { "有哪些具体事实？", "这些事实怎样让这个想法显得可信？" }
            },
            new Page
            {
                standardText = "有没有不符合这个想法的例外，或者目前还不知道的部分？",
                enhancedSegments = new[] { "有没有不符合这个想法的例外？", "有没有目前还不知道的部分？" }
            },
            new Page
            {
                standardText = "除了能力之外，时间、任务难度或准备情况，是否也可能有关？",
                enhancedSegments = new[] { "除了能力之外，时间是否可能有关？", "任务难度或准备情况呢？" }
            },
            new Page
            {
                standardText = "如果朋友遇到同样的情况，你会怎样完整地描述这件事？",
                enhancedSegments = new[] { "想象一位朋友遇到同样的情况。", "你会怎样完整地描述这件事？" }
            }
        };

        [Header("Stage 5 - balanced thought")]
        [TextArea(3, 6)]
        public string balancePrompt =
            "下面哪句话更接近你愿意尝试的理解？\n不必选择最积极的一句，只需要选择更符合事实的一句。";
        public AudioClip balancePromptAudio;
        public BalanceBranch[] balanceBranches =
        {
            new BalanceBranch
            {
                thoughtId = "A",
                choices = new[]
                {
                    new Choice { id = "A1", text = "一次任务中的困难，不能概括我的全部能力。" },
                    new Choice { id = "A2", text = "我可以先弄清具体卡在哪里，再判断需要怎样改进。" }
                }
            },
            new BalanceBranch
            {
                thoughtId = "B",
                choices = new[]
                {
                    new Choice { id = "B1", text = "这次表现可能有影响，但目前不能据此判断整个未来。" },
                    new Choice { id = "B2", text = "我可以先了解实际后果，再决定下一步。" }
                }
            },
            new BalanceBranch
            {
                thoughtId = "C",
                choices = new[]
                {
                    new Choice { id = "C1", text = "我在担心别人的评价，但目前并不知道他们怎样想。" },
                    new Choice { id = "C2", text = "即使收到批评，也可以区分对这次表现的反馈和对整个人的评价。" }
                }
            },
            new BalanceBranch
            {
                thoughtId = "EXAMPLE",
                choices = new[]
                {
                    new Choice { id = "E1", text = "一次任务中的困难，不能概括我的全部能力。" },
                    new Choice { id = "E2", text = "我可以先弄清具体卡在哪里，再判断需要怎样改进。" }
                }
            }
        };
        public Choice noSuitableBalanceChoice =
            new Choice { id = "NO_FIT", text = "暂时没有适合我的表述。" };

        [Header("Stage 6 - small action and ending")]
        public Page[] actionPages =
        {
            new Page
            {
                standardText = "可以在心里想一个小而具体的下一步。",
                enhancedSegments = new[] { "可以在心里想一个下一步。", "让它小一些，也具体一些。" }
            },
            new Page
            {
                standardText = "例如：查看一道题、寻求一次反馈，或稍作休息后再安排。",
                enhancedSegments = new[] { "例如，查看一道题。", "或者寻求一次反馈。", "也可以稍作休息后再安排。" }
            },
            new Page
            {
                standardText = "你不需要现在完成它。",
                enhancedSegments = new[] { "你不需要", "现在完成它。" }
            },
            new Page
            {
                standardText = "这一段练习结束了。接下来，请报告你此刻的感受。",
                enhancedSegments = new[] { "这一段练习结束了。", "接下来，请报告你此刻的感受。" }
            }
        };

        public float TotalStageSeconds =>
            transitionSeconds + identifySeconds + factAndInterpretationSeconds +
            evidenceSeconds + balanceSeconds + actionSeconds;

        public BalanceBranch FindBalanceBranch(string thoughtId)
        {
            if (balanceBranches != null)
            {
                foreach (BalanceBranch branch in balanceBranches)
                    if (branch != null && string.Equals(branch.thoughtId, thoughtId, StringComparison.Ordinal))
                        return branch;
            }
            return null;
        }

        public List<CBTPresentationPage> BuildPages(Page[] source, CBTSupportLevel support)
        {
            var result = new List<CBTPresentationPage>();
            if (source == null) return result;

            foreach (Page page in source)
            {
                if (page == null) continue;
                if (support == CBTSupportLevel.Enhanced &&
                    page.enhancedSegments != null && page.enhancedSegments.Length > 0)
                {
                    for (int i = 0; i < page.enhancedSegments.Length; i++)
                    {
                        AudioClip clip = page.enhancedAudio != null && i < page.enhancedAudio.Length
                            ? page.enhancedAudio[i]
                            : null;
                        result.Add(new CBTPresentationPage(page.enhancedSegments[i], clip));
                    }
                }
                else
                {
                    result.Add(new CBTPresentationPage(page.standardText, page.standardAudio));
                }
            }
            return result;
        }

        public bool ValidateConfiguration(out string report)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(flowVersion)) errors.Add("Flow Version is required.");
            if (!useQuickPaging && Mathf.Abs(TotalStageSeconds - expectedTotalSeconds) > 0.01f)
                errors.Add($"Stage budgets total {TotalStageSeconds:0.###}s, expected {expectedTotalSeconds:0.###}s.");
            if (useQuickPaging && (float.IsNaN(readingPageSeconds) || float.IsInfinity(readingPageSeconds) || readingPageSeconds < 0.1f))
                errors.Add("Reading Page Seconds must be finite and at least 0.1s.");
            if (thoughtChoices == null || thoughtChoices.Length != 4)
                errors.Add("Stage 2 requires exactly four thought choices.");
            if (FindBalanceBranch("A") == null || FindBalanceBranch("B") == null ||
                FindBalanceBranch("C") == null || FindBalanceBranch("EXAMPLE") == null)
                errors.Add("Balance branches A, B, C and EXAMPLE are required.");
            if (noSuitableBalanceChoice == null || string.IsNullOrWhiteSpace(noSuitableBalanceChoice.id))
                errors.Add("The no-suitable-balance choice is required.");
            if (actionSummarySeconds <= 0f || actionSummarySeconds >= actionSeconds)
                errors.Add("Action Summary Seconds must be greater than zero and shorter than Stage 6.");

            ValidatePages("Stage 1", transitionPages, transitionSeconds, errors);
            ValidatePages("Stage 3", factAndInterpretationPages, factAndInterpretationSeconds, errors);
            ValidatePages("Stage 4", evidencePages, evidenceSeconds, errors);
            ValidatePages("Stage 6", actionPages, Mathf.Max(0.1f, actionSeconds - actionSummarySeconds), errors);
            ValidateSingleAudio("Stage 2 prompt", identifyPromptAudio, identifySeconds, errors);
            ValidateSingleAudio("Stage 5 prompt", balancePromptAudio, balanceSeconds, errors);

            report = string.Join("\n", errors);
            return errors.Count == 0;
        }

        private void ValidatePages(string stageName, Page[] pages, float budget, List<string> errors)
        {
            ValidatePresentation(stageName + " Standard", BuildPages(pages, CBTSupportLevel.Standard), budget, errors);
            ValidatePresentation(stageName + " Enhanced", BuildPages(pages, CBTSupportLevel.Enhanced), budget, errors);
        }

        private void ValidatePresentation(
            string label,
            List<CBTPresentationPage> pages,
            float budget,
            List<string> errors)
        {
            if (pages.Count == 0)
            {
                errors.Add(label + " has no text pages.");
                return;
            }

            float slot = budget / pages.Count;
            for (int i = 0; i < pages.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(pages[i].text))
                    errors.Add($"{label} page {i + 1} has no text.");
                if (!useQuickPaging)
                    ValidateSingleAudio($"{label} page {i + 1}", pages[i].audio, slot, errors);
            }
        }

        private static void ValidateSingleAudio(
            string label,
            AudioClip clip,
            float budget,
            List<string> errors)
        {
            if (clip != null && clip.length > budget + 0.01f)
                errors.Add($"{label} audio is {clip.length:0.###}s but its budget is {budget:0.###}s. Shorten or replace the clip.");
        }

        private void OnValidate()
        {
            if (!ValidateConfiguration(out string message))
                Debug.LogError("Invalid CBT configuration:\n" + message, this);
        }
    }
}
