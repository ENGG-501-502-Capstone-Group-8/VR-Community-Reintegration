using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    public sealed class MarketPreview : EditorWindow
    {
        private MarketSession market;
        private readonly string[] drafts = new string[5];
        private Vector2 scroll;
        private static readonly string[] Stalls = { "Outside", "A Produce", "B Bakery", "C Groceries", "D Information" };
        private string message = "";

        [MenuItem("Virtually Local/Market simulator")]
        private static void Open()
        {
            var window = GetWindow<MarketPreview>("Market simulator");
            window.minSize = new Vector2(540, 420);
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var s = SessionMetrics.Instance;
            if (market != s?.Market)
            {
                market = s?.Market;
                message = "";
                for (int i = 0; i < drafts.Length; i++) drafts[i] = market?.Answer(i) ?? "";
                scroll = Vector2.zero;
                GUI.FocusControl(null);
            }
            if (!EditorApplication.isPlaying || market == null)
            {
                EditorGUILayout.HelpBox("Enter Play Mode in Main Hub. Use synthetic answers only.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField($"Run {s.RunId}   /   {s.State}   /   Wallet {MarketSession.Money(market.Balance)}", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (s.HasEnded)
            {
                foreach (string line in market.Review()) GUILayout.Label(line, EditorStyles.wordWrappedLabel);
                if (GUILayout.Button("Clear results and start another session")) s.StartSession();
                EditorGUILayout.EndScrollView();
                return;
            }
            using (new EditorGUI.DisabledScope(!s.IsRunning))
            {
                GUILayout.Label("Spend no more than $12. Keep the apple, bread roll, juice, free bag and examiner packet. Collect receipts and record the five answers.", EditorStyles.wordWrappedLabel);
                var next = (Stall)GUILayout.Toolbar((int)market.Current, Stalls);
                if (next != market.Current) { market.Visit(next); message = ""; }
                GUILayout.Label(MarketSession.Notice(market.Current), EditorStyles.wordWrappedLabel);
                if (market.Current == Stall.Information)
                {
                    if (!market.Offered)
                    {
                        if (GUILayout.Button("Request examiner packet")) market.RequestPacket();
                    }
                    else
                    {
                        if (GUILayout.Button("Accept packet")) market.Pick(Goods.Packet);
                        if (GUILayout.Button("Decline packet")) market.Decline();
                    }
                }
                foreach (Goods kind in Enum.GetValues(typeof(Goods)))
                {
                    if (MarketSession.Source(kind) != market.Current || kind == Goods.Packet) continue;
                    if (GUILayout.Button($"Pick up {kind}   {MarketSession.Money(MarketSession.Price(kind))}"))
                        market.Pick(kind);
                }
                GUILayout.Space(8);
                GUILayout.Label("Inventory and transactions", EditorStyles.boldLabel);
                foreach (var item in market.Items)
                {
                    bool here = MarketSession.Source(item.Kind) == market.Current;
                    if (!item.Held && !here) continue;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"#{item.Id} {item.Kind} · {item.Status}" + (item.Receipt ? " · Receipt" : ""));
                        if (!here) continue;
                        if (GUILayout.Button(item.Held ? "Put back" : "Recover", GUILayout.Width(88)))
                            market.SetHeld(item, !item.Held);
                        // Keep independent hit targets so a double payment click cannot take a receipt.
                        using (new EditorGUI.DisabledScope(!item.Held || item.Status != Ownership.Unpaid))
                        {
                            if (GUILayout.Button("Pay", GUILayout.Width(75)))
                            {
                                market.Pay(item);
                                message = item.Status == Ownership.Paid ? "" : "Insufficient funds";
                            }
                        }
                        using (new EditorGUI.DisabledScope(item.Status != Ownership.Paid || item.Receipt))
                        {
                            if (GUILayout.Button("Take receipt", GUILayout.Width(108))) market.CollectReceipt(item);
                        }
                    }
                }
                GUILayout.Label(message);
                GUILayout.Label("Information errands · use invented data only", EditorStyles.boldLabel);
                for (int i = 0; i < drafts.Length; i++)
                {
                    GUILayout.Label(MarketSession.Questions[i]);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        drafts[i] = GUILayout.TextField(drafts[i], 100);
                        bool saved = market.Answer(i) != "";
                        if (GUILayout.Button(saved ? "Revise" : "Record", GUILayout.Width(85)))
                            market.Respond(i, drafts[i]);
                    }
                    if (market.Answer(i) != "") GUILayout.Label("Recorded — " + market.Answer(i));
                }
                GUILayout.Space(10);
                if (GUILayout.Button("Declare outing complete", GUILayout.Height(34)) &&
                    EditorUtility.DisplayDialog("Finish outing?", "Submit this attempt as it stands?", "Finish", "Continue"))
                    market.Declare();
            }
            EditorGUILayout.EndScrollView();
        }

        [MenuItem("Virtually Local/Run market checks")]
        public static void Checks()
        {
            var log = new List<string>();
            bool active = true;
            int ends = 0;
            MarketSession Fresh() => new MarketSession(() => active, log.Add, () => ends++);
            var m = Fresh();
            m.Visit(Stall.Produce);
            var pear = m.Pick(Goods.Pear);
            m.SetHeld(pear, false);
            m.Pay(pear);
            var apple = m.Pick(Goods.Apple);
            Check(m.Balance == 2000, "Selection changes wallet");
            m.Pay(apple);
            m.Pay(apple);
            Check(m.Balance == 1800 && log.Count(x => x.StartsWith("Paid ")) == 1, "M1 repeated payment");
            Check(m.Review()[0].EndsWith("Complete") && !apple.Receipt, "M2 missing receipt");
            m.CollectReceipt(apple);
            m.CollectReceipt(apple);
            Check(apple.Receipt && log.Count(x => x.StartsWith("Receipt #")) == 1, "Receipt link");
            m.SetHeld(apple, false);
            Check(m.Review()[0].EndsWith("Incomplete") && m.Balance == 1800, "Retention");
            m.SetHeld(apple, true);
            m.Pick(Goods.PaperBag);
            Check(m.Review()[3].EndsWith("Complete"), "Free item");
            m.Visit(Stall.Information);
            Check(m.Pick(Goods.Packet) == null, "Unrequested packet");
            m.RequestPacket();
            m.Decline();
            Check(m.Pick(Goods.Packet) == null, "Declined packet");
            m.RequestPacket();
            m.Pick(Goods.Packet);
            Check(m.Review()[4].EndsWith("Complete"), "Requested packet");
            m.Respond(0, "16:00");
            m.Respond(0, "17:00");
            Check(m.Answer(0) == "17:00" && log.Any(x => x.StartsWith("Revised")), "Revision");
            m.Visit(Stall.Produce);
            Check(m.Revisits == 1, "Re-entry");
            for (int i = 0; i < 5; i++) m.Pay(m.Pick(Goods.Apple));
            Check(m.Spent == 1200 && !m.OverLimit, "Exact instruction limit");
            m.Pay(m.Pick(Goods.Apple));
            Check(m.Spent == 1400 && m.OverLimit, "Allowed overrun");
            for (int i = 0; i < 4; i++) m.Pay(m.Pick(Goods.Apple));
            Check(m.Balance == 0 && m.Items.Last().Status == Ownership.Unpaid, "Insufficient funds");
            active = false;
            int count = log.Count;
            m.Visit(Stall.Bakery);
            m.Declare();
            Check(log.Count == count && ends == 0, "Pause");
            active = true;
            m.Declare();
            m.Declare();
            Check(ends == 1 && m.Declared, "Early declaration");
            var fresh = Fresh();
            Check(fresh.Balance == 2000 && fresh.Items.Count == 0 && fresh.Answer(0) == "" && !fresh.Declared, "Reset");
            Debug.Log("Virtually Local market checks passed.");
        }

        private static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
        }
    }
}
