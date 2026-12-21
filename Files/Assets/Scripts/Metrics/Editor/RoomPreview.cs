using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    // Model only. Never moves the XR rig or substitutes for headset boundary protection.
    public sealed class RoomPreview : EditorWindow
    {
        private Vector2 size = new Vector2(12.19f, 7.62f);
        private Vector2 physical, route;
        private float buffer = 1.07f, heading, mapping;
        private bool stopped;
        private Vector2 Half => size * 0.5f - Vector2.one * buffer;
        private Vector2 Direction => Rotate(Vector2.right, heading);

        [MenuItem("Virtually Local/Room simulator")]
        private static void Open()
        {
            var window = GetWindow<RoomPreview>("Room simulator");
            window.minSize = new Vector2(410, 490);
        }

        private static Vector2 Rotate(Vector2 v, float degrees) =>
            (Vector2)(Quaternion.Euler(0, 0, degrees) * (Vector3)v);

        private static float Limit(float position, float direction, float half)
        {
            if (Mathf.Abs(direction) < 0.00001f) return float.PositiveInfinity;
            return (Mathf.Sign(direction) * half - position) / direction;
        }

        internal static float FreePath(Vector2 p, Vector2 d, Vector2 half) =>
            Mathf.Max(0, Mathf.Min(Limit(p.x, d.x, half.x), Limit(p.y, d.y, half.y)));

        private void Step()
        {
            Vector2 d = Direction;
            float room = FreePath(physical, d, Half);
            float step = Mathf.Min(0.25f, Mathf.Max(0, room - 0.15f));
            physical += d * step;
            route += Rotate(d, mapping) * step;
            stopped = room - step <= 0.151f;
        }

        private void OnGUI()
        {
            GUILayout.Label("Physical room · simulation only", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            size.x = EditorGUILayout.Slider("Length (m)", size.x, 3, 16);
            size.y = EditorGUILayout.Slider("Width (m)", size.y, 3, 16);
            buffer = EditorGUILayout.Slider("Inset (m)", buffer, 0.1f, Mathf.Min(size.x, size.y) / 2 - 0.3f);
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("Reset route") || changed)
            {
                physical = route = Vector2.zero;
                heading = mapping = 0;
                stopped = false;
            }
            Rect area = GUILayoutUtility.GetRect(1, Mathf.Max(140, position.height - 330));
            float scale = Mathf.Min((area.width - 20) / size.x, (area.height - 10) / size.y);
            Vector2 ScreenPoint(Vector2 p) => area.center + new Vector2(p.x, -p.y) * scale;
            Rect Box(Vector2 h) => new Rect(ScreenPoint(new Vector2(-h.x, h.y)), h * 2 * scale);
            EditorGUI.DrawRect(Box(size / 2), new Color(0.5f, 0.26f, 0.15f));
            EditorGUI.DrawRect(Box(Half), new Color(0.06f, 0.26f, 0.29f));
            float free = FreePath(physical, Direction, Half);
            Handles.BeginGUI();
            Handles.color = Color.yellow;
            Handles.DrawLine(ScreenPoint(physical), ScreenPoint(physical + free * Direction));
            Handles.DrawSolidDisc(ScreenPoint(physical), Vector3.forward, 5);
            Handles.EndGUI();
            GUILayout.Label($"Physical {physical:F2} m     Virtual {route:F2} m");
            GUILayout.Label($"Room to inset {free:F2} m     Virtual direction {Mathf.Repeat(heading + mapping, 360):F0}°");
            using (new EditorGUI.DisabledScope(stopped))
            {
                heading = EditorGUILayout.Slider("Physical direction", heading, -180, 180);
                if (GUILayout.Button("Walk 0.25 m")) Step();
            }
            if (stopped)
            {
                EditorGUILayout.HelpBox("Stop. Reorient toward the centre before continuing.", MessageType.Warning);
                if (GUILayout.Button("Simulate guided turn"))
                {
                    float inward = Vector2.SignedAngle(Vector2.right, -physical);
                    mapping += heading - inward;
                    heading = inward;
                    stopped = false;
                }
            }
            else EditorGUILayout.HelpBox("Change direction for natural turns. The yellow line projects travel to the inset. This model is independent of Play Mode.", MessageType.Info);
        }
    }
}
