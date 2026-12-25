# CBT 式认知重构阶段

本目录实现正念观察之后的 CBT 认知重构练习。当前场景按 2026-10-10 的新要求启用 `CBT_PAGED_2.0`：`useQuickPaging=true`、`readingPageSeconds=3`、`advanceOnSelection=true`。`Fixed` 实验模式和 `Standard` 呈现支持不变，但当前流程不再固定为 300 秒。暂停时间不计入有效时间，界面不显示倒计时。

完整衔接为：正念完成 → CBT 前焦虑 VAS → CBT 分页流程 → CBT 后焦虑 VAS → 后续 STAI。两次 VAS 和 STAI 的作答时间都不计入 CBT 的实际有效时长。

## 当前快速分页

- 普通阅读页和最后的表述回显页各显示 3 秒，随后继续下一页。
- 两处选择页选中后在下一个流程帧继续，并记录最终选择；不能再在原阶段内修改。
- 未选择时仍分别按 `identifySeconds=40`、`balanceSeconds=70` 的超时继续，正确记录未作答和示例分支。选择页不是仅显示 3 秒。
- 大于 3 秒的阅读音频会提示开发者，并等待整句播放完成；无音频时严格使用 3 秒。选择后立即继续会停止当前选择提示音频。
- 完成日志记录实际有效时长，不补写成 300 秒；`pacing_configured` 区分快速分页与原阶段预算。
- 关闭 `useQuickPaging` 可恢复下面的原固定时长逻辑。不同节奏版本应在实验分析中分开。
- 当前大厅 STAI-0 和结果面板中心为世界坐标 Y=2.5；教室首次 VAS-0 为 `(0.32, 0.73, 4.43)`。这些 UI 设置不改变 XR Origin 或地面高度。
- 重设当前配置：`Tools > ClearMood > Apply Requested UI Heights and CBT Paging`。打开 hall 和 Space2 后执行。

## 原固定流程

当前版本验证（2026-10-10）：无 C# 编译错误；独立运行的普通阅读页间隔为 3 秒；两处实际 Button 回调选择后立即推进并保留 A/A1 记录；重复开始被忽略；暂停前后有效时间不变；取消/禁用不触发正常完成；正常完成各触发一次。未作答测试使用配置副本将两处选择超时临时缩为 0.5 秒，记录为 NONE/EXAMPLE，正式配置仍为 40/70 秒。测试日志隔离到 temporaryCachePath 的软件验证目录。大厅实际问卷和结果中心均为 Y=2.5，进入教室后首次 VAS 实际 Y=0.73。Quest 2 真实输入和坐姿可读性仍需实机检查。

| 阶段 | 有效时间 | 行为 |
| --- | ---: | --- |
| 1. 过渡与说明 | 30 秒 | 分页说明事实与判断，不评价玩家 |
| 2. 识别想法 | 40 秒 | 四个选项，可在本阶段内修改；不提前结束 |
| 3. 区分事实与解释 | 50 秒 | 只使用明确标注的虚构教学示例 |
| 4. 检查证据 | 70 秒 | 每次显示一个问题，只要求安静思考 |
| 5. 形成平衡想法 | 70 秒 | 两条分支表述和“暂时没有适合我的表述”；不提前结束 |
| 6. 小行动与结束 | 40 秒 | 回显已选表述或保留不确定，随后触发完成事件 |

阶段 2 未选择时记录 `unanswered`，并进入 `EXAMPLE` 分支，不会被记录为 A。阶段 5 未选择或选择 `NO_FIT` 都能正常完成。正念阶段看过的词语不会被当作玩家认同的想法。

## 场景接入

`Assets/Space2.unity` 已完成以下配置：

- 场景对象 `CBT Session Controller` 挂载 `CBTSessionController` 和 `AudioSource`。
- 场景对象 `CBT Anxiety VAS Controller` 挂载 `CBTAnxietyVASController`。
- `MindfulnessSequence.On Completed` 只调用 `CBTAnxietyVASController.ShowPreCBT`。
- `CBTAnxietyVASController.On Pre Completed` 只调用 `CBTSessionController.StartSession`。
- `CBTSessionController.On Completed` 只调用 `CBTAnxietyVASController.ShowPostCBT`。
- 不保留“正念直接启动 CBT”的旁路，避免跳过前测或重复启动。
- CBT 不在 `OnEnable` 或运行时代码中再次订阅正念事件，避免重复启动。
- 正念取消调用 `StopObservation`，不会触发 `On Completed`，因此不会误启动 CBT。
- UI 在开始时生成一次，并固定放置在玩家前方；不会每帧跟随头部。

如需重建配置，先打开 `Assets/Space2.unity`，再执行：

1. `Tools > ClearMood > Configure CBT in Space2`
2. `Tools > ClearMood > Validate CBT Setup`

第二个菜单会检查唯一 CBT/VAS 控制器、配置、相机、中文字体、Fixed/Standard 默认值、完整事件链，以及旧直连已移除。

## Inspector 配置

`CBT Session Controller`：

- `Config`：`Assets/Scripts/CBT/CBTSessionConfig.asset`
- `Player Camera`：XR Rig 的 Main Camera
- `Source Font`：`Assets/Scripts/Mindfulness/NotoSansCJKsc-Regular.otf`
- `Experiment Mode`：默认 `Fixed`
- `Fixed Support Level`：默认 `Standard`
- `Viewing Distance`：默认 2.3 米
- `Height Offset`：默认 0
- `On Started`：CBT 正常开始时触发
- `On Completed`：仅 300 秒正常完成时触发一次
- `On Cancelled`：用户取消时触发一次

`CBTSessionConfig.asset` 中可以维护阶段时长、字幕、选项和可选音频。配置校验要求各阶段之和等于总时长；音频不得长于它所在分页或阶段的时间槽。没有音频资源时，全部流程仍可只靠字幕运行。

`CBT Anxiety VAS Controller`：

- `Player Camera`：XR Rig 的 Main Camera
- `Source Font`：与 CBT 相同的中文字体
- `CBT Controller`：场景中的 `CBT Session Controller`
- `Viewing Distance`：默认 2.1 米
- `On Pre Completed`：前测确认后启动 CBT
- `On Post Completed`：后测确认后交给后续实验流程
- `On Cancelled`：量表被取消时触发

VAS 题干固定为“此时此刻，你感到多大程度的焦虑？”。界面不显示当前数值，只显示“0 完全不焦虑”和“100 极度焦虑”两个端点。可视滑块为原触控区域的 30%（缩小 70%）且为黑色；透明触控区域保持较大，避免降低 Quest 2 射线操作性。

## 流程控制接口

`CBTSessionController` 公开：

- `StartSession()`：开始；运行中重复调用会被忽略并记录。
- `PauseSession()` / `ResumeSession()`：暂停时间不计入有效 300 秒，音频同步暂停和恢复。
- `CancelSession()`：停止协程和音频、关闭交互，只触发取消事件，不触发完成事件。
- `SetAnonymousSessionId(string)`：开始前注入实验会话 ID；未注入时生成 GUID。
- `SubmitSupportDecision(CBTSupportDecision)`：接收未来上游自适应支持决策。

对象禁用、场景退出或应用退出时，会停止协程和音频并关闭交互。再次开始前会重置本次选择、阶段状态和完成/取消保护位，不会残留并行流程。

## CBT 后焦虑 VAS 接口

CBT 正常完成时会自动显示后测 VAS。后测确认后，后续实验流程应绑定到 `CBT Anxiety VAS Controller > On Post Completed`，不要再直接绑定 `CBT Session Controller > On Completed`，否则会绕过后测。

`PreCBTAnxietyVAS` 和 `PostCBTAnxietyVAS` 保存两次确认值，未作答时均为 -1。若实验设计将 CBT 后评分定义为 Ti，可在 `On Post Completed` 中读取 `PostCBTAnxietyVAS`。当前 `ExamQuestionController` 的 T0/T1 逻辑保持不变。

## Adaptive 预留接口

本轮不包含 HRV 阈值、焦虑识别或模拟数据。只有将 `Experiment Mode` 显式设为 `Adaptive` 后，上游模块才能通过 `SubmitSupportDecision` 提交：

```csharp
controller.SubmitSupportDecision(new CBTSupportDecision(
    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    upstreamMonotonicSeconds,
    isValid: true,
    CBTSupportLevel.Enhanced,
    "valid_upstream_hrv_decision"));
```

决策必须包含 UTC 毫秒时间、上游单调时间、有效性、`Standard`/`Enhanced` 等级和非空原因。决策只在阶段 3、阶段 5 开始时消费；无决策、无效决策或未来时间异常都会回退到 `Standard` 并记录原因。两种支持使用相同核心信息、选项、阶段预算和总时长；`Enhanced` 只把相同内容拆成更短句并强化当前阅读区域。

## 本地日志

日志保存到：

`Application.persistentDataPath/CBTLogs/cbt_<anonymousSessionId>.jsonl`

`Application.persistentDataPath/CBTLogs/cbt_vas_<anonymousSessionId>.jsonl`

每行是一条 JSON 事件，包含匿名会话 ID、流程版本、实验模式、事件、阶段、选项 ID、分支、作答状态、实际呈现支持、支持原因、UTC 时间、会话单调时间、有效时间、累计暂停时间、反应时间和上游决策时间。日志不包含姓名，也不记录玩家没有输入过的心理反思答案。

VAS 日志使用 `CBT_VAS_1.0`，记录 `PreCBT/PostCBT`、确认值、UTC 时间、单调会话时间和反应时。前测生成的匿名 sessionId 会传给 CBT，使两份日志可以对齐。

实验模式记录在 `experimentMode`，实际呈现状态记录在 `presentedSupport`，两者不可混用。若以后接入真实任务事实，只能写入实际采集到的数据，不能推断答错数量、成绩、过往经历或他人评价。

## Quest 2 检查清单

- 当前 Build Settings 只包含旧的 `Assets/Scenes/SampleScene.unity`；制作 APK 前，按项目实际启动流程加入并启用 `Assets/Space2.unity`。本模块不会擅自改变启动场景顺序。
- 前后两次 VAS 都不显示滑块数值，黑色可视滑块尺寸为透明触控块的 30%。
- 前测确认后只启动一次 CBT；后测只在 CBT 正常完成后出现。
- 射线能够选择阶段 2 和阶段 5 的大按钮，并能在阶段结束前修改选择。
- 暂停、恢复、退出按钮在头显中可见且可点击。
- 文字在实际双眼分辨率和常用站位下清晰，无裁切或重叠。
- 面板不会随头部每帧漂移，转头后位置仍符合体验预期。
- 音频空间感、音量和暂停恢复在 Android 构建中正常。
- 完整 300 秒运行以及两次未作答路径生成正确日志，并且只触发一次 Ti 接口。
