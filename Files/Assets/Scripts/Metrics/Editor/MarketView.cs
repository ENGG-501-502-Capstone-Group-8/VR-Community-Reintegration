using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    public static class MarketView
    {
        [MenuItem("Virtually Local/Market view/A  Produce")]
        private static void A() => View(Stall.Produce);
        [MenuItem("Virtually Local/Market view/B  Bakery")]
        private static void B() => View(Stall.Bakery);
        [MenuItem("Virtually Local/Market view/C  Groceries")]
        private static void C() => View(Stall.Groceries);
        [MenuItem("Virtually Local/Market view/D  Information")]
        private static void D() => View(Stall.Information);

        private static void View(Stall stall)
        {
            var s = SessionMetrics.Instance;
            var camera = Camera.main;
            var kit = Object.FindFirstObjectByType<CivicMarket>();
            var player = GameObject.Find("VR Player");
            if (!Application.isPlaying || s == null || !s.IsRunning || camera == null ||
                kit == null || player == null || !camera.transform.IsChildOf(player.transform) ||
                player.GetComponent<GuidedTurnPreview>() != null)
            {
                Debug.LogWarning("Use a fresh Main Hub Play session without the guided turn experiment.");
                return;
            }
            var counter = kit.transform.Find(stall.ToString());
            if (!counter) return;
            // Rebase crossing and zone sampling across this simulator-only relocation.
            s.PauseSession();
            GuidedTurnPreview.RestorePose(player.transform, camera.transform,
                counter.TransformPoint(0, 0, -2.05f), counter.eulerAngles.y);
            s.ResumeSession();
        }
    }
}
