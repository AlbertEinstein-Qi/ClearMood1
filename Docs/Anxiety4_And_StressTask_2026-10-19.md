# ClearMood1 四点评分与考试压力任务方案

日期：2026-10-19

## 本轮实际修改

四次原 VAS 界面（T0、T1、T2、T3）统一改为四点单项焦虑评分。
题干保持“此时此刻，你感到多大程度的焦虑？”。
选项依次为：完全不焦虑 / 有一点焦虑 / 比较焦虑 / 非常焦虑，后台编码 1–4。
玩家看不到分数数字，默认未选择；明确选择后才可确认，确认前允许修改。
保存失败不会继续到下一阶段，确认按钮显示“保存失败，重试”。
复用现有中文字体、World Space Canvas 与 XR Interaction Toolkit 射线输入。
没有引入 Meta ISDK 或第二套输入系统。保留界面的世界坐标和朝向；CBT 评分面板扩高以容纳按钮。
保留场景序列化字段、事件和带 VAS 的旧代码名称，以免破坏已有绑定。
呼吸、正念、CBT内容、考试题目、考试时长、STAI题库及计分未改。

这不是经过验证的新量表，也不是 STAI 总分；更换为四点后不再是连续 VAS。
四点可能减轻操作负担，但分辨率更低，不保证更容易检出前后差异。
新旧数据不能直接合并，也不要把1–4简单换算成0–100后当作同一量表。

## 保存与衔接

Windows Editor / Windows 游戏：
`D:\AA-My_research_project\PolarBridge\exports\Anxiety4-<sessionId>.csv`

Quest Android 独立运行：
`Application.persistentDataPath/AnxietyRatings/Anxiety4-<sessionId>.csv`
Quest 无法直接写入电脑 D 盘。

CSV 保存匿名 session_id、Polar run_id/participant_id（若可用）、T0–T3阶段、
instrument_version、量程1–4、选项数值与中文标签、confirmed状态、确认反应时间、
UTC时间、应用单调时间和 Polar 横坐标秒数。
版本：ANXIETY_SINGLE_ITEM_4_ZH_1.0。
未连接 Polar 时仍可保存，polar_elapsed_s=-1；不会编造匹配时间。
考试和CBT沿用各自原有sessionId；跨模块关联优先使用Polar run_id/participant_id，
不要假定它们的sessionId一定相同。未提交不会被补成1或其他默认值。

CBT阶段仍附加保存事件日志：
`Application.persistentDataPath/CBTLogs/cbt_anxiety4_<sessionId>.jsonl`。
STAI CSV 增加 preceding_rating_instrument，说明 preceding_vas 字段的来源，
STAI20题原始选项及总分算法不变，既有STAI文件不会被本次修改重写。

重要兼容边界：新评分刻意不写入旧 polar_vas CSV，防止旧分析脚本当成1–100分。
现有 PolarBridge/main.py 只读取旧 VAS 文件，因此暂不会自动在实时图上显示新评分标记；
新 CSV 已保存可对齐的时间，可离线关联。PolarBridge及旧统计脚本本轮未修改。

## 文件与接入

- Assets/Scripts/FourPointAnxietyOptions.cs：共用四点按钮、标签、选择状态。
- Assets/Scripts/ExamQuestionController.cs：T0/T1替换滑块；保留Startpage高度逻辑。
- Assets/Scripts/CBT/CBTAnxietyVASView.cs：T2/T3界面。
- Assets/Scripts/CBT/CBTAnxietyVASController.cs：未选择拦截、保存成功后衔接。
- Assets/Scripts/VASPolarBridgeLogger.cs：独立四点评分CSV。
- Assets/Scripts/CBT/CBTAnxietyVASLogger.cs：版本化事件日志。
- Assets/Scripts/STAI/STAIQuestionnaireController.cs、STAIRecordStore.cs、
  PostCBTSTAIFlow.cs：附带上一份评分的量表版本，不改STAI计分。

界面由已有控制器运行时生成，无需新增挂载或重新绑定Inspector。
当前Space2中的vasCanvas为空引用，使用此运行时构建路径。
本轮不启动Play、不运行模拟被试、不生成实验评分。
已使用Unity2022.3.62f3c1自带Roslyn和项目Assembly-CSharp.rsp离线编译运行时代码，
通过后才写回项目。仍需之后用Quest2确认按钮射线命中、文字清晰度和完整真人流程。

## 检索范围与判断

按多来源检索流程，尝试Google Scholar关键词检索，但Scholar页面访问失败；
以下引用来自可核实的期刊网页、PubMed/PMC。可用完整论文题名在Scholar复查。
不是系统综述，不宣称覆盖所有研究。
关键词：Montreal Imaging Stress Task; virtual reality social evaluative threat;
Open TSST VR; virtual reality test anxiety.

代码检查发现当前考试三题没有可判定的正确答案，各选项调用ChooseWrongAnswer，
且包含模拟手柄停顿和系统延迟。由此推断任务可能混合焦虑、挫败和操作困扰；
这只是对实现的风险判断，不能据此断言参与者的实际情绪。

推荐先做“可解的限时心算 + 真实表现记录 + 温和评价情境”的预试验，
而不是继续加大振动、闪烁、必错反馈或制造系统失灵。
以下时间和难度是ClearMood建议值，不是原论文的完整复刻，也尚未写入游戏。

## 方案A：最适合当前教室的低改造成本版本

1. 正式静坐基线之前做2–3分钟无评价的射线/心算练习。确认操作理解，
   记录同类题的正确作答时间；不足5个有效正确试次时标记校准不足，
   使用预试验确定的固定预算或中止校准，不以零秒或猜测值替代。
2. 保留5分钟静坐、STAI-0和进入教室后的T0四点评分顺序。
3. T0后用约30秒说明任务：“接下来进行限时计算。研究人员将查看本次
   正确率和作答时间。请在规定时间内尽量准确作答。”仅在确实记录且研究人员
   会查看时使用该措辞；明确不影响真实成绩、报酬或个人评价。
4. 正式任务建议180秒，每题四选一、只有一个正确答案，真实判分。
   每题显示清晰的进度条；反馈仅为“正确”“不正确”“本题时间到”，约0.6秒。
   到总时限就结束，不等答对，不延长到被试焦虑或HRV下降。
5. 最后一道题结束后立即收集T1，再STAI-pre；进入疗愈、T2、CBT、T3、
   STAI-post的现有顺序保持不变。记录任务结束至各问卷开始/提交的延迟。

题目例子（供题库设计，不是已验证的诱发材料）：

| 等级 | 题目 | 四个选项 | 正确答案 |
|---|---|---|---|
| 易 | 27 + 18 | 35 / 45 / 46 / 55 | 45 |
| 中 | 14 × 3 − 9 | 23 / 31 / 33 / 43 | 33 |
| 较难 | (96 ÷ 8) × 7 − 15 | 59 / 69 / 79 / 81 | 69 |

答案位置应平衡或受控随机，保存题目ID、随机种子和实际选项顺序；
不要让正确选项总在同一个位置。运算顺序、整数除法和干扰项都需预先校验。

初始每题预算可取同类正确反应时间中位数的0.9倍，下限4秒、上限12秒。
这是适应VR点击成本的建议参数，不等同原MIST的均值算法。
连续3题正确后预算乘0.9，连续3题错/超时后乘1.1，仍限制在4–12秒；
只调整后续题的时间，不篡改已提交答案。硬限值导致压力不足时，
在下一轮预试验调整题库，不能当场无限加难直到出现目标结果。
难度、预算变化和原因均记录；不能把低正确率当作实际能力差。

社会评价呈现建议：
- 第一版不必增加NPC；用真实的研究者观察情境、统一预录说明和表现记录即可。
- 本地当前正确率可以展示，但是否展示应固定为一种实验条件。
- 不虚构“同龄人平均90%”“你排名最后”，不假装有人在线监视。
- 若比较真实常模，必须有匹配题目/限时/样本的实际数据并说明其来源。
- 不把“你能力不行”“你的未来受影响”等人身或现实后果评价作为反馈。

需要实现的代码边界：
题库配置（题目、答案、难度）+限时任务控制器+每题日志；
复用当前四个答题按钮，替换ChooseWrongAnswer的无条件错误逻辑。
反馈视图与判分解耦；系统延迟、手柄失灵模拟建议从标准任务版本移除，
环境色和触觉反馈也应固定或关闭，避免同时操纵多个变量。
保留可用的暂停/退出入口；输入故障应暂停并记为技术事件，不计作心理学错误。

## 方案B：需要更完整社会评价情境时

采用Open TSST-VR式的虚拟评委、面试陈述和连续减法。
原2025论文流程为5分钟准备、5分钟陈述、5分钟计算；
计算从2023开始每次减17，并由实验员控制评委反馈。
有公开用户指南和可执行文件，详见[研究材料](https://osf.io/cmw2g/)。
该方案明显长于现有90秒考试，包含说话，不能只加一个评委模型就声称复刻TSST。
[原始研究](https://link.springer.com/article/10.3758/s13428-025-02662-x)

对当前以RR/HRV为核心的项目，优先方案A：坐姿、少说话、少走动更容易标准化。
若采用方案B，需单独标记说话和动作时段，并与呼吸阶段区分，
不能把所有生理变化都归因为焦虑。增加评委、录音或研究者控制台需另行实现。

## 预试验与解释边界

目标是可重复、可耐受的诱发，不是让每个人评分上升或追求显著性。
你此前报告的STAI变化支持平均状态焦虑升高；VAS方向不一致本身不证明诱发失败。
四点新旧量表、旧90秒任务和新任务都需独立版本号，不能无说明合并。
建议预先固定一个主要操纵检验指标（如STAI-S），四点单项评分和HRV为补充；
主观焦虑、主观压力、心率、HRV和皮质醇并非同一个指标。
可设置任务难度相当但无评价说明、无紧迫限时的主动对照，检验评价情境的额外作用。
不要按参与者是否“成功焦虑”事后剔除；记录技术失败、退出、缺失及预先规定的排除理由。
使用知情同意、可随时退出、研究者可停止和结束后的说明/恢复流程。
若参与者持续不适，应按研究伦理方案停止或延长恢复，而非继续加压。

## 相关文献

### 1. 限时心算：MIST
Dedovic, K., Renwick, R., Khalili Mahani, N., Engert, V., Lupien, S. J., & Pruessner, J. C. (2005).
The Montreal Imaging Stress Task: using functional imaging to investigate the effects of perceiving and processing psychosocial stress in the human brain.
Journal of Psychiatry & Neuroscience, 30(5), 319–325. PMID:16151536.
[原文](https://pmc.ncbi.nlm.nih.gov/articles/PMC1197276/)

核心是经练习校准的心算、时间压力及评价信息，不是随意选择也必错。
原文按平均正确反应时间缩短10%，并依连续成功/失败调整，单轮2–6分钟。
原研究包含较强比较与负反馈，其伦理安排不能直接照搬到本项目。
支持压力诱发可行性，不证明本项目的四选一改版或所有人焦虑评分必然升高。

### 2. VR评委与计算：Open TSST VR
Linnig, K., Seel, S., von Dawans, B., Standard, W., Zielasko, D., Weyers, B., & Domes, G. (2025).
Open TSST VR: Psychobiological reactions to an open version of the Trier Social Stress Test in virtual reality.
Behavior Research Methods, 57, 147.
[DOI及原文](https://doi.org/10.3758/s13428-025-02662-x)

两项研究支持其诱发心理社会压力的可行性，但存在顺序效应，
并不保证每次重复测量都产生同等反应。完整交互流程比单纯限时按键复杂。

### 3. 与考试更贴近的虚拟考官
Chittaro, L., & Serafini, M. (2024; online 2023).
Desktop virtual reality as an exposure method for test anxiety: quantitative and qualitative feasibility study.
Multimedia Tools and Applications, 83, 36129–36155.
[DOI及原文](https://doi.org/10.1007/s11042-023-16917-2)

三种虚拟口试情境通过考官态度操纵焦虑，研究发现情境间主观焦虑存在差异。
这是桌面VR可行性研究，不是Quest2四选一考试的直接验证；
可借鉴评价情境一致性，不应直接移植不友善或羞辱式表达。

### 4. 与“唤起后正念/认知重构”最贴近的反例
Kim, E., Laine, T. H., & Lee, Y. (2025).
Mitigating stress and anxiety in a social VR-based Trier Social Stress Test: The role of trait anxiety in cognitive and mindfulness interventions.
Acta Psychologica, 259, 105361.
[DOI及原文](https://doi.org/10.1016/j.actpsy.2025.105361)

60名大学生随机分组；VR任务提高压力但未显著提高焦虑，
干预相较对照的总体效果未获支持，特质焦虑存在调节作用。
这直接说明“更真实的VR评价压力”也不等于所有量表都必然上升或疗愈必然有效。

### 5. 机制背景（综述，非单一实验）
Dickerson, S. S., & Kemeny, M. E. (2004).
Acute stressors and cortisol responses: a theoretical integration and synthesis of laboratory research.
Psychological Bulletin, 130(3), 355–391.
[PubMed](https://pubmed.ncbi.nlm.nih.gov/15122924/)
[DOI](https://doi.org/10.1037/0033-2909.130.3.355)

208项实验的综合结果支持社会评价威胁与不可控性对皮质醇反应的重要性。
这不是“题目越难焦虑越强”的证据，也不能据此预测个体HRV变化。
