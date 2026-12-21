# Civic Park market

These Blender previews use the shipped geometry and atlas. The pairs are staged front-on for review. Unity places A/B opposite C/D across an aisle. Lighting and scale in the headset still need checking.

![Produce and bakery](Tools/Market/pair0.jpg)
![Groceries and information](Tools/Market/pair1.jpg)

## Try the counters

1. Open Main Hub in Unity 6000.6.7f1, press Play and wait for the session to start. The script creates the stalls at runtime. No prefab installation or scene save is required.
2. Open **Virtually Local → Open session dashboard** for the market review. Use **Virtually Local → Market view → A Produce** to put the simulator at the front of the stall. This test shortcut changes the rig pose. Use a fresh run without guided turns and avoid it in timed trials.
3. Aim the centre cross at the apples or their price card. Check the action label and press **F6**. Repeat on Pay. Check for $18 remaining and a slip in the printer. Aim at Receipt and press F6 to collect it. Check the result before and after each step.
4. Select a pear, put it back with **F7**, and pick the free bag. Visit B and C for the roll and juice. Pay and collect separately. A terminal processes the most recent eligible item at that stall. F7 puts back the last held item from that stall without issuing a refund.
5. At D, target the envelopes to request the packet. Choose the green Accept or orange Decline button. Observe the bulletin and hours. Use **Virtually Local → Market simulator** for typed answers, individual item management and final declaration. It shares the same session. Avoid changing tabs while testing physical stall entry.
6. Alternate input uses the trigger near a product or terminal. While the trigger is held the corresponding prop follows the controller. Release leaves it in inventory. Trigger near the basket to put back an item. The items on the shelves remain stocked. No tracked-finger grab, dynamic physics, headset text-entry UI or automatic wall protection is included.

## Technical notes

- The original Market renderer stays available as a fallback. If it remains visible, check the Console for a missing resource or stripped URP Lit shader. No changes to Main Hub.unity are needed.
- One shared texture and material, four static stall meshes, eight separate prop meshes and six park models. Test frame rate on Quest. The art does not enforce physical collision boundaries.
- Geometry and sign lettering are baked by Tools/Market/build.py using Python and Pillow. Set MARKET_FONT to Montserrat Bold before rebuilding. The font file is not redistributed. Run from the repository root. Changing prices or opening hours also requires updating the generator and rebuilding the pack.
- Run python Tests/check_stalls.py and node Tests/dashboard.cjs. Blender 4.3 can regenerate the preview images with blender -b -P Tools/Market/render.py. These checks do not replace Unity compilation or controller testing.
