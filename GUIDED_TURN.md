# Guided turn experiment

Editor simulator only. Use synthetic sessions. Do not use this as room protection or a physical walking cue. No Quest code or scene edits are included.

1. Open Main Hub and enter Play Mode. Run **Virtually Local → Run session checks** for the new geometry and pose assertions.
2. Optionally open the session dashboard. With the simulator stationary on a sidewalk, select **Virtually Local → Guided turn → Start in 5 m square**. The current camera becomes the centre. Use the simulator's headset translation controls, not rig locomotion.
3. Walk forward about 1.60 m. The Game view should fade to a neutral screen. Confirm traffic and active time freeze and the turn counter advances. Use simulated headset rotation to follow the direction in the text. Hold level and still for half a second, then click **Continue route** in the Game view. Release simulator mouse capture if needed. Dashboard Finish turn cannot override the guided cue.
4. Confirm the same street view returns with the same horizontal position and yaw. Continue walking. Room X and Z should now move toward zero while the virtual route continues forward.
5. Try a diagonal path, side approach, natural turn and backtracking. Looking around in place should not trigger the cue. Move at least 5 cm back inside the cue line before the next approach. Repeat during a crossing and check for a single attempt and no turn time in the crossing duration.
6. Try **Start in gym** for a 12.19 × 7.62 m model. The inset is 1.07 m in gym mode and 0.75 m in square mode. Both add a 15 cm simulation trigger margin. These values are unvalidated.
7. Exit Play Mode to discard the rig transform. Restarting the assessment recentres the model at the current pose. Stop Play Mode and restart if the simulator gets stuck.

The simulated turn aims toward the centre. Alignment uses headset yaw as a proxy for body direction. Vertical head position and pitch remain under simulator control. There is no passthrough, actual room calibration, tracking-loss handling or physical safety validation. Movement during the cue is not constrained. Keep the simulated headset in place while turning.
