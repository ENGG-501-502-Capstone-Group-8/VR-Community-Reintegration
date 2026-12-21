# Virtually Local simulator checkpoint

Use Unity 6000.6.7f1, project folder `Files`. Use synthetic test sessions only.
No scene editing, packages, hosting account or headset required.

## Run the first check

1. Choose **Virtually Local → Run session checks**. Look for the passing Console message.
   This runs deterministic timer, entry rubric and room geometry checks. It does not run an XR scenario.
2. Open **Assets → Scenes → Main Hub → Main Hub.unity**. Enter Play Mode.
   The crossing uses the existing SessionMetrics instance or creates one at runtime.
3. Choose **Virtually Local → Open session dashboard**. Keep Play Mode running.
   The default browser opens a private preview on this computer. Keep its generated URL private.
   If port 8765 is occupied, stop the conflicting preview. Check the Unity Console for listener errors.
   Reopen from the menu after script reloads. Exit Play Mode to shut down the listener.
4. On the sidewalk, approach within 1.2 m of the button horizontally and press **E** in the Game view.
   Wait for the lane leaders to stop, then cross. Verify wait and traversal are separate.
5. Pause using the browser. Cars, flashing, active time and metric collection should freeze.
   Stay stationary. Resume after eight seconds. Total time includes the interruption.
   Simulate turn and Finish turn exercise the separate clock. These buttons do not move the XR rig.
6. End session, choose Basic or Advanced, then start a new session. Check the old history,
   crossing signal, traffic and attempts clear. Restart from the sidewalk. The headset pose is not reset.
7. Stop the preview. The browser should disable controls and label its last reading as disconnected.
   Close the tab to remove the old display. Reopen via Unity to view the current run.

## Test cases

| Check | Expected observation |
|---|---|
| Begin at 0, pause at 12, resume at 20, finish at 36 | 28 active seconds and 8 paused |
| Enter before pressing | Entry score 0, wait shown as unavailable |
| Press and enter with a moving lane leader | Entry score 0.5 |
| Press and enter after stopping | Entry score 1 |
| Enter on an empty road after pressing | Clear, provisionally 1. Confirm treatment with clinicians |
| Traffic reference unavailable after pressing | Unknown, no score |
| Return to starting curb | Separate attempt, no destination success |
| Move across a curb while paused | Pending attempt discarded on resume |
| Leave stripes, then reach opposite side | Deviation remains visible with the outcome |
| End midway, restart twice | No old events, lamps or attempts. Repeat zone entries count again |

For F3 repeat each button condition ten times. Use a visible car for waited and early trials.
The score describes entry only. It does not establish safety or assess clinical readiness.
Wait starts at the button press. Traffic uses the first car in each lane that has not fully cleared
the crossing. Any moving leader, even a distant one, counts as moving. Confirm this rule in review.
The latest 50 events appear in the browser. Full events and completed attempts remain in session memory.

| Traffic preset | Target speed (m/s) | Spawn interval (s) |
|---|---:|---:|
| Basic | 4 | 4–7 |
| Intermediate | 6 | 2.2–4.8 |
| Advanced | 7 | 1.6–3 |

These are development values. The first car in each lane uses the same randomized initial delay.
Other assessment settings are unchanged.

## Room model

Open **Virtually Local → Room simulator** even outside Play Mode. Change direction and take
quarter-metre steps. Try an angled route, all four walls and backtracking. The inner rectangle
uses the proposed inset. A simulated stop happens 15 cm before that inset. A guided turn points
toward the centre and offsets the virtual heading. Check the virtual coordinates and heading
remain unchanged across the turn, then walk again. Natural direction changes should affect both.

The room model is separate from Main Hub. It does not measure tracking, stopping distance or
physical safety. No physical walking test, fade, passthrough or automatic rig realignment is enabled.

## Development boundary

The Editor preview uses loopback HTTP polling with a per-launch token. No network listener is
built into the Android player. Run `node Tests/dashboard.cjs` from the repository root to test
the dashboard script against simulated browser and network objects. This does not test actual HTTP,
browser layout or Unity execution.

The intended deployment remains Quest plus iPad only. Before LAN testing, implement and verify
device pairing, transport security, connection loss and local stop behaviour on an approved network.
Do not expose the development listener to the LAN. Keep headset boundary protection enabled.
