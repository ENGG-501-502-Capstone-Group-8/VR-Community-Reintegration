using UnityEngine;
using UnityEngine.InputSystem;

namespace VRCommunityReintegration.Metrics
{
    // All input paths use the same transaction model as the independent Editor window.
    public sealed class MarketInteraction : MonoBehaviour
    {
        private enum Target { None, Apple, Pear, Bread, Juice, Bar, Bag, Request, Accept, Decline, Pay, Receipt, Basket }
        private CivicMarket kit;
        private Transform[] counters;
        private Transform head, left, right, prop;
        private readonly Transform[] slips = new Transform[3];
        private int observedEventCount = -1;
        private InputAction leftPress, rightPress, holding;
        private MarketSession market;
        private int current = -1;
        private float nextAction;
        private string feedback;
        private float feedbackUntil;

        internal void Configure(CivicMarket owner, Transform[] stalls)
        {
            kit = owner;
            counters = stalls;
            for (int i = 0; i < slips.Length; i++)
            {
                var slip = kit.Prop(11, "Printed receipt", counters[i]);
                slip.localPosition = new Vector3(1.536f, 1.18f, -.68f);
                slip.gameObject.SetActive(false);
                slips[i] = slip;
            }
        }

        private void Start()
        {
            head = Camera.main != null ? Camera.main.transform : null;
            left = GameObject.Find("Left Hand")?.transform;
            right = GameObject.Find("Right Hand")?.transform;
            leftPress = new InputAction("Left market", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
            rightPress = new InputAction("Right market", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            leftPress.Enable();
            rightPress.Enable();
        }

        private void ClearProp()
        {
            if (prop != null) Destroy(prop.gameObject);
            prop = null;
            holding = null;
        }

        private void OnDestroy()
        {
            ClearProp();
            leftPress?.Dispose();
            rightPress?.Dispose();
        }

        private int Nearby()
        {
            for (int i = 0; i < counters.Length; i++)
            {
                var p = counters[i].InverseTransformPoint(head.position);
                float extra = current == i ? .18f : 0f;
                if (Mathf.Abs(p.x) < 2.1f + extra && p.z < -.65f + extra && p.z > -2.38f - extra) return i;
            }
            return -1;
        }

        private void Update()
        {
            var session = SessionMetrics.Instance;
            if (head == null || session == null || counters == null) return;
            if (session.Market != market)
            {
                ClearProp();
                market = session.Market;
                observedEventCount = -1;
                current = -1;
                feedback = null;
                nextAction = 0;
            }
            if (holding != null && (!holding.IsPressed() || session.HasEnded)) ClearProp();
            if (market != null && observedEventCount != session.Events.Count)
            {
                observedEventCount = session.Events.Count;
                var items = market.Items;
                for (int i = 0; i < slips.Length; i++)
                {
                    bool printed = false;
                    foreach (var item in items)
                        if (item.Status == Ownership.Paid && !item.Receipt &&
                            (int)MarketSession.Source(item.Kind) == i + 1) { printed = true; break; }
                    slips[i].gameObject.SetActive(printed);
                }
            }
            if (!session.IsRunning || market == null) return;
            int near = Nearby();
            if (near != current)
            {
                current = near;
                market.Visit((Stall)(current + 1));
            }
            if (current < 0 || holding != null || Time.unscaledTime < nextAction) return;
            if (TryHand(left, leftPress) || TryHand(right, rightPress)) return;
#if UNITY_EDITOR
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f6Key.wasPressedThisFrame) Use(Gaze(), null, null);
            if (kb.f7Key.wasPressedThisFrame) PutBack();
#endif
        }

        private bool TryHand(Transform hand, InputAction button)
        {
            if (hand == null || !button.WasPressedThisFrame()) return false;
            Vector3 p = counters[current].InverseTransformPoint(hand.position);
            if (p.z < -1.25f || p.z > -.28f || p.y < .49f || p.y > 1.48f) return false;
            Use(Identify(p.x, p.y), hand, button);
            return true;
        }

        private Target Gaze()
        {
            var stall = counters[current];
            Vector3 p = stall.InverseTransformPoint(head.position);
            Vector3 d = stall.InverseTransformDirection(head.forward);
            if (d.z < .05f) return Target.None;
            float t = (-.88f - p.z) / d.z;
            if (t < 0 || t > 2.6f) return Target.None;
            var at = p + d * t;
            return at.y < .13f || at.y > 1.53f ? Target.None : Identify(at.x, at.y);
        }

        private Target Identify(float x, float y)
        {
            if (y < .55f) return Mathf.Abs(x + .63f) < .39f ? Target.Basket : Target.None;
            if (x > .74f && x < 1.84f)
            {
                bool first = x < 1.285f;
                if (current == 3) return first ? Target.Accept : Target.Decline;
                return first ? Target.Pay : Target.Receipt;
            }
            switch (current)
            {
                case 0:
                    if (Mathf.Abs(x + 1.4f) < .41f) return Target.Apple;
                    if (Mathf.Abs(x + .55f) < .41f) return Target.Pear;
                    if (Mathf.Abs(x - .30f) < .41f) return Target.Bag;
                    break;
                case 1: if (Mathf.Abs(x + .66f) < 1.02f) return Target.Bread; break;
                case 2:
                    if (Mathf.Abs(x + 1.12f) < .53f) return Target.Juice;
                    if (Mathf.Abs(x) < .53f) return Target.Bar;
                    break;
                case 3: if (Mathf.Abs(x + .65f) < .82f) return Target.Request; break;
            }
            return Target.None;
        }

        private void Report(string text)
        {
            feedback = text;
            feedbackUntil = Time.unscaledTime + 2;
        }

        private MarketSession.Item Latest(Target operation)
        {
            var items = market.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                if (MarketSession.Source(item.Kind) != market.Current) continue;
                if (operation == Target.Receipt)
                {
                    if (item.Status == Ownership.Paid && !item.Receipt) return item;
                }
                else if (item.Held && (operation != Target.Pay || item.Status == Ownership.Unpaid))
                    return item;
            }
            return null;
        }

        private void PutBack()
        {
            if (market.Current != (Stall)(current + 1)) return;
            var item = Latest(Target.Basket);
            if (item == null) return;
            market.SetHeld(item, false);
            Report("Put back " + item.Kind);
        }

        private void Use(Target action, Transform hand, InputAction button)
        {
            if (action == Target.None) return;
            if (market.Current != (Stall)(current + 1)) market.Visit((Stall)(current + 1));
            nextAction = Time.unscaledTime + .35f;
            int model;
            if (action == Target.Pay)
            {
                var item = Latest(action);
                if (item == null) { Report("No unpaid item here"); return; }
                market.Pay(item);
                Report(item.Status == Ownership.Paid ? "Paid for " + item.Kind : "Insufficient funds");
                return;
            }
            if (action == Target.Receipt)
            {
                var item = Latest(action);
                if (item == null) { Report("No receipt ready"); return; }
                market.CollectReceipt(item);
                model = 7;
                Report("Receipt collected");
            }
            else
            {
                if (action == Target.Basket) { PutBack(); return; }
                if (action == Target.Request) { market.RequestPacket(); Report("Packet offered"); return; }
                if (action == Target.Decline) { market.Decline(); Report("Offer closed"); return; }
                Goods kind = action switch
                {
                    Target.Apple => Goods.Apple, Target.Pear => Goods.Pear,
                    Target.Juice => Goods.Juice, Target.Bread => Goods.BreadRoll,
                    Target.Bar => Goods.Chocolate, Target.Bag => Goods.PaperBag,
                    _ => Goods.Packet
                };
                var picked = market.Pick(kind);
                if (picked == null) { Report("No offer available"); return; }
                model = (int)kind;
                Report("Collected " + kind);
            }
            if (hand == null) return;
            holding = button;
            prop = kit.Prop(4 + model, "Held market item", hand);
            prop.localPosition = Vector3.forward * .09f;
        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (current < 0 || head == null || market == null || SessionMetrics.Instance == null ||
                !SessionMetrics.Instance.IsRunning) return;
            GUI.Label(new Rect(Screen.width * .5f - 5, Screen.height * .5f - 10, 20, 22), "+");
            string status = Time.unscaledTime < feedbackUntil ? feedback : "Aim at a product or terminal";
            GUI.Box(new Rect(Screen.width / 2f - 210, Screen.height - 74, 420, 60),
                $"{status}   ·   {MarketSession.Money(market.Balance)}\nF6  {Gaze()}      F7  Put back last item");
        }
#endif
    }
}
