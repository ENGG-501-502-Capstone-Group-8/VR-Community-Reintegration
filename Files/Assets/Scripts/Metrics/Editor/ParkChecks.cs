using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    internal static class ParkChecks
    {
        [MenuItem("Virtually Local/Run park checks")]
        private static void Run()
        {
            var history = new ParkNavigation.RouteHistory();
            var notes = new List<string>();
            Vector2 position = new Vector2(0, 13);
            history.Rebase(position, true, true);
            void Walk(float x, float z)
            {
                Vector2 goal = new Vector2(x, z);
                while (Vector2.Distance(position, goal) > .001f)
                {
                    position = Vector2.MoveTowards(position, goal, .15f);
                    string note = history.Observe(position, true);
                    if (note != null) notes.Add(note);
                }
            }

            Walk(.2f, 13);
            Walk(0, 13);
            Check(notes.Count == 0, "Pausing at junction");
            Walk(-5, 13);
            Walk(-8, 14);
            Walk(-8.1f, 14);
            Walk(-8, 14);
            Check(notes.Count == 2 && notes[1].Contains("closure"), "Single closure approach");
            Walk(-5, 13);
            Walk(0, 13);
            Walk(0, 17);
            Check(notes.Exists(x => x.Contains("Returned to junction")), "Backtrack");
            Check(notes.Exists(x => x.Contains("GazeboPath after closure")), "Detour");
            Walk(-4, 19);
            Walk(-6, 23);
            Walk(-9, 24);
            Check(notes.FindAll(x => x.Contains("Market aisle")).Count == 1, "Market once");
            history.Rebase(new Vector2(0, 17), true, false);
            Check(history.Observe(new Vector2(.2f, 17), true) == null, "Turn suppression");
            Check(ParkNavigation.Locate(ParkNavigation.Closure, false) != ParkNavigation.Area.Barrier, "Open path");
            Debug.Log("Virtually Local park checks passed.");
        }

        private static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }
    }
}
