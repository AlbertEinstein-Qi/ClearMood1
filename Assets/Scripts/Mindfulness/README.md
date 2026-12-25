# Mindfulness observation

Space2: `Paced Breathing Guide` now also has `MindfulnessSequence`.
The sequence subscribes to the existing breathing completion event; it does not run when breathing is cancelled.

## Inspector

- Player Camera: XR rig Main Camera (already assigned in Space2).
- Source Font: NotoSansCJKsc-Regular (included with its OFL license).
- Thoughts: 3 to 8 items (seven configured in Space2). Each item's text, viewport position, gaze duration (2 seconds), rise speed (0.12 m/s), fade duration (4 seconds), and optional controller-ray input are independent.
- Viewing Distance: minimum 2.5 m; widened as needed to fit the larger text and rise trajectory in the initial camera view.
- Interval: 0.75 seconds between released thoughts.

Each runtime child `Mindfulness Thought N` has a reusable `MindfulnessThought`, TextMeshPro, BoxCollider, and XRSimpleInteractable. For a manually placed thought, attach MindfulnessThought to a GameObject, assign its TMP font, configure its fields, and call Present(position, rotation) to arm it.

Continuous XRI gaze hover is required. Looking away resets progress; completion starts an independent float/fade coroutine that continues even when the player looks away. Released thoughts stay active with alpha zero and their interaction/collider disabled. A replay reuses those same objects.

If there is a compatible active XRGazeInteractor, it is reused without modifying it. Otherwise the sequence creates a temporary XRI head-gaze interactor parented to Player Camera, active only during this exercise. Head direction is not eye tracking; existing eye-gaze input remains usable. The dedicated gaze uses XRI interaction bit 30. Thoughts accept bits 0 and 30. No new Input Actions, controller mappings, scoring or selection behavior are introduced. Allow Controller Ray optionally accepts XRRayInteractor hover too.

## Verification in Unity

1. Finish the 80-second breathing session: only the first thought appears. The seven thoughts appear at different viewport positions, with twice the previous font size.
2. Look for less than two seconds, look away, then return: the countdown starts again.
3. Keep looking for two seconds: the text rises 0.48 m over four seconds and fades to zero.
4. The next thought appears after 0.75 seconds. All seven remain in the Hierarchy after completion.
5. Cancel breathing before completion: no thought sequence starts. Leave the anchor during observation: the existing StopSession signal cancels observation.
6. Test existing gaze input and optional controller rays in the headset. Verify Chinese glyphs and text framing in each direction.

Unity MCP recovered after initialization. Unity compiled the scripts without new console errors. Play Mode showed the first Chinese thought, XRI head gaze, the first thought released without destruction, and the second thought beginning to fade. Complete three-thought timing and headset gaze still need a focused Editor/headset run; the Editor pauses animation while unfocused when runInBackground is false.
