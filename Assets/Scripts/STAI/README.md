# Post-VAS1 and Post-VAS3 STAI-S

The active project is ClearMood1; the configured scene is Assets/Space2.unity.
Flow: exam -> T1/VAS1 confirmation -> STAI-S 20 items -> healing teleport.
Bindings use runtime listeners in ExamQuestionController.Start only.

## After CBT and VAS3

Flow: CBT normal completion -> existing post-CBT VAS/T3 -> VAS3 confirmation ->
independent Chinese STAI-S (20) -> PostCBTSTAIFlow.OnCompleted.
The two assessments share the same source bank but have separate controllers,
attempt IDs and filenames STAI-pre_<sessionId>_<attemptId> (after VAS1) or
STAI-post_<sessionId>_<attemptId> (after VAS3), with .json/.csv/.jsonl extensions.
Internal phase fields remain POST_VAS1/POST_VAS3; existing files are not renamed. No questions/scores
are overwritten. Windows output: D:/AA-My_research_project/STAI-Score.
Quest cannot access a Windows D: drive; it keeps its application storage path.

Tools > ClearMood > STAI > Configure After VAS3 creates/configures the
Post-VAS3 STAI-S Controller in Space2. It contains PostCBTSTAIFlow and
STAIQuestionnaireController. Flow references: existing CBT Anxiety VAS Controller,
ExamQuestionController, and the independent questionnaire. Start binding is
runtime-only in OnEnable/OnDisable; do not add an Inspector OnPostCompleted
start binding. Configure is idempotent; Validate After VAS3 checks these references.

The stable World Space UI reuses the Meta VR sizing guidance and current XRI
controller rays; no Meta SDK migration or additional input system is installed.
Chinese instructions, all 20 items, four options, revisions, pause and exit are
available. Submission requires every answer and successful saving; participants
receive no score or diagnosis. After successful STAI-post saving, normal submission
hides the questionnaire and shows a final task-completion panel at the same pose:
"恭喜你！完成了所有的任务！". Its completion/exit buttons close only this panel.
Flow.OnCompleted still fires once on successful submission, not on panel dismissal;
bind this event to your subsequent experiment step. Cancellation or failed saving
does not show the task-completion panel. The scene's existing PostCBTSTAIFlow creates
it automatically, with no extra Inspector event binding.
Exit saves an incomplete attempt and invokes Flow.OnCancelled, not completion.
Researchers can restart via the Flow component context menu after confirmed VAS3;
the previous attempt is retained. Disabling the flow cancels the questionnaire.

POST_VAS3 records have precedingVASPhase=T3, precedingVAS=confirmed VAS3,
precedingVAS1=-1 (legacy field is not repurposed), and relatedCBTSessionId.
sessionId uses the exam anonymous ID when available so both STAI timepoints can
be paired; relatedCBTSessionId links the existing CBT/VAS session. CSV includes
these extra fields; JSONL events include the phase. UTC/session timing remains.

PostCBTSTAIValidation.RunPlayChecks() uses an isolated VAS fixture with a simulated
confirmed value, no real VAS/Polar logging, and temporaryCachePath/STAI_SOFTWARE_TESTS.
It tests VAS3-only start, cancelled/unconfirmed VAS guard, duplicates, pause,
partial cancellation/restart, 20 button responses, source-key total, per-item
exports, phase/session metadata and single completion/re-enable behavior.

## Chinese question bank from the supplied questionnaire

STAIStateQuestionBank.zh-CN.json contains the 20 state-anxiety items, instructions,
and four response labels from D:/AA-My_research_project/大学生焦虑调查问卷4级.docx.
It is imported into STAIStateQuestionBank.asset for runtime use by STAI-0,
STAI-pre and STAI-post. See TRANSLATION.zh-CN.md for the wording and scoring audit.
Version: STAI-S_COLLEGE_4LEVEL_ZH_2026-10-11_v1.

contentAndScoringVerified means alignment with the user-provided document only,
not independent psychometric validation or evidence of licensing. Source/version
metadata is included in each result.

Even-numbered items 2, 4, 6, 8, 10, 12, 14, 16, 18 and 20 are reverse scored.
All raw responses 1 give 50; all 4 give 50; the possible total range is 20..80.

## Editor setup

Tools > ClearMood > STAI > Configure After VAS1 is idempotent. It creates the
Post-VAS1 STAI-S Controller and binds ExamQuestionController.postVAS1STAI.
The controller needs questionBank, playerCamera, chineseSourceFont; form is State20,
viewingDistance is 2m; verticalOffset defaults to +0.2m to keep the lower controls
above the classroom foreground. Adjust it in the Inspector after headset checks.
Validate Scene Setup checks wiring separately from content.
Scene setup and save run through Unity Editor, not manual scene YAML edits.

Import Authorized Question Bank JSON accepts a STAIBankData object with:
version, sourceReference, contentAndScoringVerified, stateInstructions,
stateOptions (four labels in response-value order 1..4), and items (20).
Each item has id, scale: 0 (State), text, reverseScored. See the empty JSON schema
example. The asset Inspector can also be used directly.

## UI and behavior

World Space Canvas, 0.001 scale, 1.48m x 1.12m at 2m; TMP fixed-size 48pt+
for question/options; 280mm x 140mm response targets, 50mm horizontal gaps.
No CanvasScaler. All labels/backgrounds disable raycastTarget. One shared runtime
2048px SDF font per panel, using the existing NotoSansCJKsc font.
XRI 2.6.5 TrackedDeviceGraphicRaycaster and existing XRUIInputModule/controllers
are used; Meta Interaction SDK is not installed and is not added.
The panel is placed once; it does not follow the head every frame.

Selection highlights neutrally, with no default selected answer or automatic
advance. Next requires an answer; Previous allows revisions. The final Submit
requires all 20 responses and a successful save. No score is shown to participants.
Pause disables choices/navigation; Exit stores partial data and returns to the
exam completion panel with a restart option. Restart preserves the prior attempt
and creates a new attempt ID. A completed attempt cannot submit/start again.
Native teleport providers and direct healing teleport are gated until submission.

## Scores and records

Responses are 1..4; reverse-scored items use 5-response. STAI-S is the sum of
20 scored responses (20..80). The key is read from the verified source asset.
Missing answers are rawResponse=0, not a default choice. An incomplete/cancelled
attempt has hasValidScores=false and stateScore=-1; CSV total fields are blank.
Trait mode is reserved in the data model; this scene administers State20 only.

Windows Editor/Player saves to D:/AA-My_research_project/STAI-Score (created
automatically). Quest/other platforms keep Application.persistentDataPath/STAIRecords;
they cannot write to a Windows D: drive. Existing files are not moved. Explicit test
directory overrides remain isolated. The selected directory contains one set per anonymous
sessionId + unique attemptId:
- .json: snapshot including preceding VAS1, version, 20 final answers, labels,
  item scores/reverse flags, missing count, final total, UTC and session times.
- .csv: one row per item, with the same IDs and total for analysis.
- .jsonl: start, presentations, every changed response, pause/resume, cancel/submit.

Every response is saved immediately; snapshot writes use a .tmp replacement.
Save failure blocks further navigation and completion until retry succeeds.
Completed event is raised once, after all files have been written.
STAI clock is monotonic within the Unity process and includes pauses; UTC ISO8601
allows external alignment. Legacy Polar VAS CSV is unchanged; precedingVAS1 and
phase POST_VAS1 are captured in each STAI record. No synthetic Polar/HRV is generated.
No names, inferred reflection answers, anxiety categories, or diagnoses are stored.

## Validation

STAIValidation.RunConfiguredQuestionnaireChecks(): verifies the configured bank's exact 20 items,
four response labels, even-item reverse key, totals 50/50, bounds 20/80, and missing data.
RunTranslatedPlayChecks() exercises the actual translated bank in an isolated
test controller and verifies source metadata and every saved response/item score.
STAIValidation.RunDataChecks(): forward/reverse formula, bounds, missing answers,
unverified content guard. RunPlayChecks(): uses TEST ONLY synthetic wording/keys
in temporaryCachePath/STAI_SOFTWARE_TESTS, never the research records directory;
checks button callback, pause/resume, cancel/restart, response export,
single submission and total. Temporary test data must not be treated as STAI data.
CreateRayProbe/ValidateRayProbe check actual XRI raycast and pointer-click delivery
across rendered frames; RemoveRayProbe tears down the transient test UI.

Quest 2 still requires an Android build check: actual trigger input, Chinese glyphs,
physical readability/wrapping, Native File.Replace support/storage, and device export.

### Initial UI checks performed on 2026-10-09 (before PDF import)

- Unity 2022.3.62f3c1 compilation succeeded after full asset refresh.
- Scene references passed; VAS1/STAI-S/healing gate saved in Space2.
- Data checks passed: forward/reverse scoring, 20/80 bounds, missing-answer handling.
- Play checks passed using synthetic TEST ONLY fixtures: button callback,
  pause/resume, repeat start, partial cancellation, new attempt, all 20 answers,
  score, one completion event, and JSON/CSV/JSONL export.
- Initially, rendered XR ray-hit check did not pass: graphic depth=-1 in the Editor
  test setup. The XR camera was pointed upward. A separate camera did not resolve
  the rendering check; screenshot capture timed out and MCP disconnected.
  Do not report actual headset ray input or visual readability as verified.
- Unity reconnected, was returned to Edit Mode, and transient test objects were removed.
- At this initial check the bank was empty and blocked. The subsequently supplied
  PDF is now translated and source-aligned; this does not confer Chinese-scale
  psychometric validation. Later translated-bank checks are documented below.

### Supplied questionnaire checks on 2026-10-11

- Imported the document's 20 state-anxiety items, instructions and four response labels.
- Source-specific data checks cover ten even-numbered reverse items,
  all-1/all-4 totals of 50, bounds 20/80, and the missing-answer guard.
- Translated-bank Play checks passed: every raw response/Chinese label/item score,
  source/version metadata, pause/resume, cancellation, restart, one completion,
  and JSON/CSV/JSONL. Test records are isolated in temporaryCachePath.
- All translated content glyphs were available in the existing Noto font.
  Instructions/questions/options fit; increased title height to prevent clipping.
- Resolved the earlier Editor rendering check: Application.runInBackground was
  false and only two frames had rendered. Enabling it temporarily yielded graphic
  depth=5, an actual XRI ray hit, and successful pointer-click callback delivery.
  The setting was restored after testing; project background settings are unchanged.
- Captured and reviewed a Chinese-panel screenshot in the classroom; raised the
  panel 0.2m to avoid scene occlusion of Pause/Exit. No player/scene movement added.
- Quest 2 actual controller input and comfort remain unverified on hardware.
