using System;
using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    public static class SessionChecks
    {
        [MenuItem("Virtually Local/Run session checks")]
        public static void Run()
        {
            var timer = new AssessmentClock();
            Check(!timer.Change(AssessmentState.Running, 0), "Cannot resume before start");
            timer.Start(0);
            timer.Change(AssessmentState.Paused, 12);
            Check(timer.Active(16) == 12, "Pause freezes active time");
            timer.Change(AssessmentState.Running, 20);
            Check(timer.Active(36) == 28 && timer.Paused(36) == 8, "M3");
            timer.Change(AssessmentState.Turning, 36);
            timer.Change(AssessmentState.Running, 40);
            timer.Change(AssessmentState.Complete, 43);
            Check(timer.Active(60) == 31 && timer.Turning(60) == 4 && timer.Total(60) == 43, "Turn and end");
            Check(!timer.Change(AssessmentState.Running, 64), "Completed run stays frozen");
            timer.Start(70);
            Check(timer.Total(70) == 0 && timer.Paused(70) == 0 && timer.Turning(70) == 0 &&
                  timer.Active(70) == 0, "Clean restart");
            var a = new CrossingAttempt { traffic = TrafficCondition.Stopped };
            Check(a.Score == 0f, "No button");
            a.pressed = true;
            Check(a.Score == 1f, "Waited");
            a.traffic = TrafficCondition.Moving;
            Check(a.Score == 0.5f, "Early");
            a.traffic = TrafficCondition.Unknown;
            Check(a.Score == null, "Missing observation");
            var half = new Vector2(5, 3);
            foreach (var d in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                Check(RoomPreview.FreePath(Vector2.zero, d, half) == (d.x == 0 ? 3 : 5), "Axis clearance");
            Check(Mathf.Approximately(RoomPreview.FreePath(Vector2.zero, half.normalized, half), half.magnitude), "Corner");
            Check(RoomPreview.FreePath(new Vector2(4, 0), Vector2.left, half) == 9, "Backtracking");
            Debug.Log("Virtually Local session checks passed.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
