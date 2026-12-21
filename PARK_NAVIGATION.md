# Civic Park navigation checkpoint

![Park directory, turn and junction signs](Tools/Market/park2.jpg)
![Transit, diversion and works barrier](Tools/Market/park3.jpg)

These are Blender previews from the packed Unity model data. The signs are staged together here for inspection.

## Run a simulator check

1. Open Main Hub. Run **Virtually Local → Run park checks** in the Editor. Enter Play Mode, then choose **Virtually Local → Open session dashboard**.
2. Start on Intermediate. Cross at the zebra stripes. Stop at the junction to check the directory. The route should stay blank until you proceed far enough down a path.
3. Take the west path toward the outer loop, return to the junction and go toward the gazebo. Review the branch, return and change events in Park navigation. No navigation error should be awarded. Follow the left side of the gazebo ring to the paved market aisle.
4. End the run. Return to the start in the simulator before starting a new session. Choose Advanced and start again. The directory should now point straight for the market. The west path should have a striped barrier and cones. Walk toward the closure, then backtrack and take the gazebo route. Expect one approach event, a junction return and a route change. The barrier is a visual cue and does not block motion.
5. Try a pause or guided turn and verify no route entry is recorded from the relocation alone. End and restart Basic. The barrier should disappear, the original directory should return and the route history should clear.

The west path closure is a proposed difficulty setting applied at session start. It does not appear unexpectedly mid-walk. The earlier maintenance model east of the pond remains unchanged. Market view shortcuts bypass the route and should only be used to inspect counters. No scene edits are required.

## Interpretation and layout

Route history uses active session timestamps. It records entry into named regions, not intent, hazard perception or a clinical score. The distance at market arrival is cumulative sampled horizontal travel since session start. Samples smaller than 6 cm accumulate until they clear that threshold. Pose jumps above 1.5 m between samples are treated as relocations. Time and distance during pauses and guided turns are excluded. Distances have not been validated against a physical walk.

The four counters now flank the existing west spur centred at Z = 24. A local copy of the furniture mesh moves the bench and lamp behind the north stalls. If the original vertex group changes, review the placement warning in the Console. The ground, furniture assets and Main Hub scene file remain unchanged.

Run python Tests/check_stalls.py and node Tests/dashboard.cjs for asset and dashboard checks. The existing generation instructions in MARKET_STALLS.md also rebuild the park signs and barrier. Unity execution and headset testing are separate checks.
