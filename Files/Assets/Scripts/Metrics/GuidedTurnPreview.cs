#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics
{
    // Opt-in Game view experiment. No scene serialization or headset build hooks.
    [DefaultExecutionOrder(-200)]
    public sealed class GuidedTurnPreview : MonoBehaviour
    {
        private SessionMetrics session;
        private Transform head;
        private Vector2 centre, last, half, stablePoint;
        private Vector3 anchor;
        private float target, originalYaw, stillSince, fade;
        private bool guiding, aligned, armed = true;
        private int run;
        private const float Margin = 0.15f;

        [MenuItem("Virtually Local/Guided turn/Start in 5 m square")]
        private static void Small() => StartPreview(new Vector2(5, 5), 0.75f);

        [MenuItem("Virtually Local/Guided turn/Start in gym")]
        private static void Gym() => StartPreview(new Vector2(12.19f, 7.62f), 1.07f);

        private static void StartPreview(Vector2 dimensions, float inset)
        {
            var s = SessionMetrics.Instance;
            var camera = Camera.main;
            var player = GameObject.Find("VR Player");
            if (!Application.isPlaying || s == null || !s.IsRunning || camera == null ||
                player == null || !camera.transform.IsChildOf(player.transform) ||
                player.transform.lossyScale != Vector3.one)
            {
                Debug.LogWarning("Start a running Main Hub session with the original VR Player rig.");
                return;
            }
            var preview = player.GetComponent<GuidedTurnPreview>();
            if (preview == null) preview = player.AddComponent<GuidedTurnPreview>();
            preview.session = s;
            preview.head = camera.transform;
            preview.half = dimensions * 0.5f - Vector2.one * inset;
            preview.Calibrate();
        }

        private Vector2 LocalPoint()
        {
            Vector3 p = transform.InverseTransformPoint(head.position);
            return new Vector2(p.x, p.z);
        }

        private void Calibrate()
        {
            centre = LocalPoint();
            last = Vector2.zero;
            armed = true;
            run = session.RunId;
            guiding = aligned = false;
            fade = 0;
            Debug.Log("Guided turn simulator centred on current camera. Exit Play Mode to restore rig.");
        }

        public static bool Approaching(Vector2 p, Vector2 delta, Vector2 limits)
        {
            return (Mathf.Abs(p.x) >= limits.x - Margin && p.x * delta.x > 0) ||
                   (Mathf.Abs(p.y) >= limits.y - Margin && p.y * delta.y > 0);
        }

        private static float Yaw(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        private float Remaining => Mathf.DeltaAngle(Yaw(transform.InverseTransformDirection(head.forward)), target);

        public static void RestorePose(Transform root, Transform camera, Vector3 point, float yaw)
        {
            root.RotateAround(camera.position, Vector3.up, Mathf.DeltaAngle(Yaw(camera.forward), yaw));
            Vector3 shift = point - camera.position;
            root.position += new Vector3(shift.x, 0, shift.z);
        }

        private void Update()
        {
            if (session == null || head == null) return;
            if (run != session.RunId) Calibrate();
            Vector2 p = LocalPoint() - centre;
            Vector2 motion = p - last;
            last = p;
            if (session.HasEnded) { guiding = false; fade = 0; return; }
            if (!guiding)
            {
                fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime * 4);
                if (Mathf.Abs(p.x) < half.x - 0.20f && Mathf.Abs(p.y) < half.y - 0.20f) armed = true;
                if (!session.IsRunning || !armed || !Approaching(p, motion, half)) return;
                stablePoint = p;
                anchor = head.position;
                originalYaw = Yaw(head.forward);
                target = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg;
                session.BeginTurn();
                guiding = true;
                aligned = false;
                stillSince = Time.unscaledTime;
            }
            fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime * 4);
            if (Vector2.Distance(stablePoint, p) > 0.015f || Mathf.Abs(Remaining) > 8 ||
                Mathf.Abs(head.forward.y) > 0.95f)
            {
                stablePoint = p;
                stillSince = Time.unscaledTime;
            }
            aligned = Time.unscaledTime - stillSince >= 0.5f;
        }

        private void OnGUI()
        {
            if (session == null || head == null || session.HasEnded) return;
            if (!guiding && fade <= 0)
            {
                GUI.Box(new Rect(12, 12, 300, 30), $"Room simulator   X {last.x:F2} m   Z {last.y:F2} m");
                return;
            }
            var previous = GUI.color;
            GUI.color = new Color(0.06f, 0.15f, 0.2f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
            if (!guiding) return;
            float x = Screen.width / 2f, y = Screen.height / 2f;
            string instruction = Mathf.Abs(Remaining) <= 8 ? "Hold still and look level" :
                $"Rotate the simulated headset {(Remaining > 0 ? "right" : "left")} {Mathf.Abs(Remaining):F0}°";
            GUI.Box(new Rect(x - 175, y - 60, 350, 54), "Stop walking\n" + instruction);
            if (aligned && GUI.Button(new Rect(x - 100, y, 200, 44), "Continue route"))
            {
                RestorePose(transform, head, anchor, originalYaw);
                guiding = false;
                armed = false;
                session.FinishTurn();
            }
        }

        public static bool OwnsTurn => FindFirstObjectByType<GuidedTurnPreview>()?.guiding == true;
    }
}
#endif
