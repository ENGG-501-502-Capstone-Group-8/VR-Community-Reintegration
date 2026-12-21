using UnityEngine;

namespace VRCommunityReintegration.Metrics
{
    // All points are in Civic Park space. No collision response or automatic player movement.
    public sealed class ParkNavigation : MonoBehaviour
    {
        public enum Area { Between, Junction, WestPath, GazeboPath, PondPath, Market, Barrier }
        private Transform head, normalSign, detourSign, barrier;
        private MeshFilter furniture;
        private Mesh original, adjusted;
        private int run = -1, resume = -1;
        private bool closed;
        private readonly RouteHistory route = new RouteHistory();
        public static readonly Vector2 Closure = new Vector2(-9.45f, 14.65f);

        internal void Configure(CivicMarket kit)
        {
            Transform Place(int index, string label, float x, float z, float yaw)
            {
                Transform obj = kit.Prop(index, label, transform);
                obj.localPosition = new Vector3(x, .035f, z);
                obj.localRotation = Quaternion.Euler(0, yaw, 0);
                return obj;
            }
            normalSign = Place(12, "Park directory", 2.92f, 15.67f, 24);
            detourSign = Place(16, "Diverted directory", 2.92f, 15.67f, 24);
            Place(13, "Market via gazebo", -1.93f, 19.33f, -10);
            Place(14, "West market entrance", -17.38f, 25.55f, 0);
            Place(15, "Return to transit", 2.76f, 12.6f, 180);
            barrier = Place(17, "West loop works", Closure.x, Closure.y, -68);
            SetClosure(false);
            RelocateBench();
        }

        private void RelocateBench()
        {
            // The original west bench and lamp would intersect the bakery.
            // Move that connected furniture group on a runtime copy only.
            var node = transform.parent.Find("Park furniture");
            if (node == null) return;
            furniture = node.GetComponent<MeshFilter>();
            if (furniture == null || !furniture.sharedMesh || !furniture.sharedMesh.isReadable) return;
            original = furniture.sharedMesh;
            Vector3[] v = original.vertices;
            int count = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i].x < -15.3f || v[i].x > -11.9f || v[i].z < 25.7f || v[i].z > 26.5f) continue;
                v[i] += new Vector3(3, 0, 3.6f);
                count++;
            }
            if (count != 624)
            {
                Debug.LogWarning("Park furniture geometry changed. Review bakery clearance.");
                return;
            }
            adjusted = Instantiate(original);
            adjusted.vertices = v;
            adjusted.RecalculateBounds();
            furniture.sharedMesh = adjusted;
        }

        private void OnDestroy()
        {
            if (!adjusted) return;
            if (furniture && furniture.sharedMesh == adjusted) furniture.sharedMesh = original;
            Destroy(adjusted);
        }

        private void SetClosure(bool value)
        {
            closed = value;
            barrier.gameObject.SetActive(value);
            normalSign.gameObject.SetActive(!value);
            detourSign.gameObject.SetActive(value);
        }

        private void Update()
        {
            var s = SessionMetrics.Instance;
            if (s == null || !s.IsRunning) return;
            if (!head)
            {
                if (Camera.main == null) return;
                head = Camera.main.transform;
            }
            Vector3 p = transform.InverseTransformPoint(head.position);
            Vector2 point = new Vector2(p.x, p.z);
            if (run != s.RunId || resume != s.ResumeId)
            {
                bool restart = run != s.RunId;
                run = s.RunId;
                resume = s.ResumeId;
                if (restart) SetClosure(s.Level == Difficulty.Advanced);
                route.Rebase(point, closed, restart);
                return;
            }
            string note = route.Observe(point, closed);
            if (note != null) s.Record(MetricType.Navigation, note);
        }

        public static Area Locate(Vector2 p, bool blocked)
        {
            if (blocked && Vector2.Distance(p, Closure) < 2.1f) return Area.Barrier;
            if (Mathf.Abs(p.x) < 1.95f && p.y > 12 && p.y < 14.7f) return Area.Junction;
            if (p.x < -6.75f && p.x > -15.6f && Mathf.Abs(p.y - 24) < 1.95f) return Area.Market;
            if (p.y > 15.65f && p.y < 19.2f && Mathf.Abs(p.x) < 2.1f) return Area.GazeboPath;
            if (p.y > 11.7f && p.y < 15.9f && p.x < -3.35f && p.x > -7.25f) return Area.WestPath;
            if (p.y > 12.1f && p.y < 16 && p.x > 3.35f && p.x < 7.25f) return Area.PondPath;
            return Area.Between;
        }

        public sealed class RouteHistory
        {
            private Area last, branch;
            private Vector2 previous;
            private float distance;
            private bool approached, returned;
            public void Rebase(Vector2 p, bool blocked, bool reset)
            {
                previous = p;
                last = Locate(p, blocked);
                if (!reset) return;
                distance = 0;
                branch = Area.Between;
                returned = approached = false;
            }

            public string Observe(Vector2 p, bool blocked)
            {
                float step = Vector2.Distance(p, previous);
                if (step > 1.5f) { Rebase(p, blocked, false); return null; }
                if (step < .06f) return null;
                distance += step;
                previous = p;
                Area next = Locate(p, blocked);
                if (next == Area.Between || next == last) return null;
                last = next;
                if (next == Area.Junction)
                {
                    if (branch == Area.Between) return null;
                    returned = true;
                    return $"Returned to junction from {branch}";
                }
                if (next == Area.Barrier)
                {
                    approached = true;
                    return "Approached west path closure";
                }
                if (next == Area.Market)
                {
                    string via = branch == Area.Between ? "unobserved approach" : branch.ToString();
                    string result = $"Market aisle reached · {via} · {distance:F1} m sampled since start";
                    branch = Area.Between;
                    approached = returned = false;
                    return result;
                }
                bool changed = branch != Area.Between && branch != next;
                string message = changed ? $"Route changed from {branch} to {next}" :
                    returned ? $"Re-entered {next}" : $"Entered {next}";
                if (approached && next == Area.GazeboPath) message += " after closure approach";
                branch = next;
                returned = false;
                return message;
            }
        }
    }
}
