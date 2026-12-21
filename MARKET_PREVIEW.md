# Market simulator

This is a Unity Editor test window for the outing model. No stall meshes, hand interactions or headset menus are added. Use fictional responses only. All four stalls are represented by tabs, with a separate Outside tab.

1. Open the Files project in Unity 6000.6.7f1. Choose **Virtually Local → Run market checks** and look for the pass message in the Console.
2. Enter Play Mode in Main Hub. Choose **Virtually Local → Market simulator**, then **Virtually Local → Open session dashboard**. Expand the market review in the browser.
3. Visit Produce, pick up a pear, put it back, pick up an apple and double-click Pay. Expect $18 left, one payment, one paid apple held and no receipt until Take receipt is pressed. Check the event history for the original pear selection.
4. Collect the bag and receipt, then switch to Bakery and Groceries. Pay for a roll and juice. The three target purchases cost $9 in this test catalogue.
5. Visit Information, request and decline a packet, then request again and accept. Read the notices. Record a response and revise it. The dashboard shows the latest answer beside the reference. The history preserves both submissions.
6. Revisit Produce. Buy two more apples to bring spending to $13. The dashboard should show $7 remaining and a spending flag. Payments exceeding available funds leave the item unpaid. Pause and simulate a turn from the browser and confirm the market controls stop accepting actions.
7. Declare completion even with errands outstanding. Compare this with using End session from the browser on a separate run. Only the participant action sets T11. A new run clears the inventory, receipts, responses, spending and revisits.

## Interpretation

| Task | Evidence |
|---|---|
| T01–T03 | Keep a paid apple, bread roll and juice respectively |
| T04–T05 | Keep the free paper bag and requested examiner packet |
| T06–T10 | Recorded responses for produce hours, bakery hours, chocolate price, bulletin and information hours |
| T11 | Participant deliberately ends the outing |

Missing receipts never cancel paid purchases. No automatic correctness judgement is made for typed responses. The $20 wallet, $12 instruction and $2 apple come from the design report. Other prices, posted answers and Monday as the information day are test fixtures. Repeated picks create separate items. Putting a purchase back retains payment without a refund. Recovering it does not charge again. Each paid item has one receipt. These rules need clinician review.

Use the Outside tab to simulate leaving a stall. Switching back counts a revisit. Tabs do not detect real positions. The dashboard keeps the newest 50 events visible. Full event history is in session memory. No patient identifiers should be entered.

Run `node Tests/dashboard.cjs` from the repository root for the dashboard logic checks using synthetic state.
