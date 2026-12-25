# Hall STAI-0

Scene: Assets/Scenes/the hall.unity. Hall STAI-0 Controller has HallSTAIFlow
and an independent STAIQuestionnaireController, using the same Chinese 20-item
bank as STAI-pre/STAI-post. The bank follows the user-provided four-level college
anxiety questionnaire and its even-item reverse-scoring key.

Start Play with the hall scene loaded. Space2 supplies the shared XR Origin,
existing XRI ray input, EventSystem and classroom systems. If Space2 is not loaded,
the flow loads it additively. Both scenes are enabled in Build Settings; for a build
that must start in the hall, select the hall as the startup/first scene yourself.
The existing build startup order has not been changed.

Hall Entry defines the initial XR Origin world position and horizontal viewing direction.
It is currently (-16.53, 1.6, 0.86), yaw 265.11 degrees. The 1.6m world elevation
matches the requested seated view of the offset hall model; it is not a headset
height or CameraYOffset. Floor tracking keeps the real tracked head height.
The hall questionnaire is 2m ahead, with its world-space center fixed at Y=2.5m
by HallSTAIFlow.panelWorldHeight. This overrides the generic questionnaire's
head-relative vertical offset. The departure panel reuses the questionnaire pose.
Tools/ClearMood/STAI/Apply Hall Seated Height reapplies these hall-only settings.
Do not copy this elevation to Space2: its Anchor -1 is at Y=0.082 while the
nearby Invisible Floor Collider top is approximately Y=1.558. This mismatch
needs a separate classroom floor/anchor/UI alignment check on the device.
Adjust Hall Entry in the hall scene after Quest seated-view testing. The flow waits
0.5 seconds for tracking to settle before positioning its UI; this is not a five-minute
adaptation/baseline timer. No five-minute stage was added in this task.

The hall Main Camera/AudioListener are disabled to avoid competing with the XR rig.
No second XR player or Meta input module was added. Meta VR UI/immersive-design
guidance is applied with the installed XRI 2.6.5 instead of migrating the project
to Meta ISDK: World Space 0.001 scale, stable placement at 2m, fixed-size Chinese
TMP text, large targets, 5cm horizontal option gaps, noninteractive labels that
do not intercept rays, no CanvasScaler. Head-following motion is not introduced.

Classroom UI and automatic exam start are suspended while the hall assessment
runs. Teleport providers are temporarily locked. All 20 responses are required;
no response is selected by default. Previous permits edits; pause disables choices;
exit saves an incomplete attempt and offers restart. Researchers can also use
HallSTAIFlow's Start or Restart Hall STAI-0 context menu in Play Mode.

Only successful final save raises completion. A neutral submitted panel then
offers "前往教室"; there is no automatic departure or visible score/diagnosis.
The button moves the existing XR player to Space2's Teleport Anchor -1, aligning
the tracked head's horizontal position/yaw and preserving seated/standing tracking
height. It restores teleport providers and starts/reveals classroom VAS0.
This entry is separate from the existing VAS1-gated healing teleport.

Windows output: D:/AA-My_research_project/STAI-Score.
Files: STAI-0_<anonymous-sessionId>_<attemptId>.json / .csv / .jsonl.
phase=BASELINE_0; precedingVAS/precedingVAS1=-1; precedingVASPhase is empty because
no VAS was measured before this questionnaire. The session ID is shared with
the existing exam/STAI timepoints. Each attempt keeps all raw choices, Chinese
response labels, scored values, missing count, source/version, UTC/session times
and final stateScore (20..80 only after successful full submission).
STAI-pre and STAI-post filenames/measurements are unchanged. Quest saves into its
application storage; it cannot directly write to a computer D: drive.

## Checks performed 2026-10-10

- Scripts compiled without C# errors; hall and Space2 references were saved.
- Actual hall Play flow started STAI-0 while the exam remained suspended.
- Early classroom access and repeat starts were blocked; pause/resume passed.
- All 20 Chinese option/Next callbacks use the shared runtime bank. With the current
  ten even-numbered reverse items, an all-1 response set totals 50.
- Completion showed a departure button without automatically moving the player.
- Rendered XRI ray hit the departure button; pointer click reached Anchor -1,
  enabled the exam and hid the outcome panel. Repeat departure did not move again.
- Outcome text had no overflow; scale and absence of CanvasScaler were checked.
- Completed test results use temporaryCachePath/STAI_SOFTWARE_TESTS. The initial
  empty validation attempt was moved there too, not retained as participant data.
- Background rendering was enabled only for the Editor ray test and restored.
- Quest 2 actual trigger input, seated tracking, hall spawn/floor/collision,
  physical readability, scene-load performance and comfort remain device checks.
