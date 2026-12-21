using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VRCommunityReintegration.Metrics
{
    public enum Stall { Outside, Produce, Bakery, Groceries, Information }
    public enum Goods { Apple, Pear, BreadRoll, Juice, Chocolate, PaperBag, Packet }
    public enum Ownership { Unpaid, Paid, Free }

    // One instance per outing. Prices and notices other than the apple are simulator fixtures.
    public sealed class MarketSession
    {
        public const int Wallet = 2000, InstructionLimit = 1200;
        public static string Money(int cents) => "$" + (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        public sealed class Item
        {
            public readonly Goods Kind;
            public readonly int Id;
            public Ownership Status { get; internal set; }
            public bool Held { get; internal set; } = true;
            public bool Receipt { get; internal set; }
            internal Item(Goods kind, int id)
            {
                Kind = kind;
                Id = id;
                Status = Price(kind) == 0 ? Ownership.Free : Ownership.Unpaid;
            }
        }

        public static Stall Source(Goods kind) => kind switch
        {
            Goods.Apple or Goods.Pear or Goods.PaperBag => Stall.Produce,
            Goods.BreadRoll => Stall.Bakery,
            Goods.Juice or Goods.Chocolate => Stall.Groceries,
            Goods.Packet => Stall.Information,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public static int Price(Goods kind) => kind switch
        {
            Goods.Apple => 200, Goods.Pear => 250, Goods.BreadRoll => 300,
            Goods.Juice => 400, Goods.Chocolate => 175,
            Goods.PaperBag or Goods.Packet => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public static readonly IReadOnlyList<string> Questions = Array.AsReadOnly(new[] {
            "Produce Friday closing time", "Bakery Saturday opening time",
            "Chocolate bar price", "Market bulletin headline", "Information desk Monday hours"
        });
        private static readonly string[] notices = {
            "17:00", "08:00", Money(Price(Goods.Chocolate)), "Park opens new walking trail", "09:00–16:00"
        };
        public static string Notice(Stall stall) => stall switch
        {
            Stall.Produce => "Friday closes at " + notices[0],
            Stall.Bakery => "Saturday opens at " + notices[1],
            Stall.Groceries => "Chocolate bar " + notices[2],
            Stall.Information => "Bulletin — " + notices[3] + "  |  Monday hours " + notices[4],
            _ => ""
        };

        private readonly List<Item> items = new List<Item>();
        private readonly HashSet<Stall> visited = new HashSet<Stall>();
        private readonly string[] answers = new string[5];
        private readonly Func<bool> running;
        private readonly Action<string> record;
        private readonly Action finish;
        public Stall Current { get; private set; }
        public int Balance { get; private set; } = Wallet;
        public int Spent => Wallet - Balance;
        public bool OverLimit => Spent > InstructionLimit;
        public bool Offered { get; private set; }
        public bool Declared { get; private set; }
        public int Revisits { get; private set; }
        public IReadOnlyList<Item> Items => items.AsReadOnly();
        public string Answer(int index) => answers[index] ?? "";
        private bool Enabled => !Declared && running();

        public MarketSession(Func<bool> isRunning, Action<string> log, Action end)
        {
            running = isRunning;
            record = log;
            finish = end;
        }

        public void Visit(Stall next)
        {
            if (!Enabled || next == Current || !Enum.IsDefined(typeof(Stall), next)) return;
            Offered = false;
            Current = next;
            bool repeat = next != Stall.Outside && !visited.Add(next);
            if (repeat) Revisits++;
            record((repeat ? "Revisited " : "Entered ") + next);
        }

        public void RequestPacket()
        {
            if (!Enabled || Current != Stall.Information || Offered) return;
            Offered = true;
            record("Requested examiner packet");
        }

        public void Decline()
        {
            if (!Enabled || !Offered) return;
            Offered = false;
            record("Declined packet");
        }

        public Item Pick(Goods kind)
        {
            if (!Enabled || Source(kind) != Current || (kind == Goods.Packet && !Offered)) return null;
            if (kind == Goods.Packet) Offered = false;
            var item = new Item(kind, items.Count + 1);
            items.Add(item);
            record($"Picked #{item.Id} {kind} at {Current} ({item.Status})");
            return item;
        }

        private bool CanUse(Item item) => Enabled && item != null && items.Contains(item) &&
            Current == Source(item.Kind);

        public void SetHeld(Item item, bool held)
        {
            if (!CanUse(item) || item.Held == held) return;
            item.Held = held;
            record($"{(held ? "Recovered" : "Put back")} #{item.Id} {item.Kind} ({item.Status})");
        }

        public void Pay(Item item)
        {
            if (!CanUse(item) || !item.Held || item.Status != Ownership.Unpaid) return;
            int price = Price(item.Kind);
            if (Balance < price)
            {
                record($"Insufficient funds for #{item.Id} {item.Kind}");
                return;
            }
            bool alreadyOver = OverLimit;
            item.Status = Ownership.Paid;
            Balance -= price;
            record($"Paid {Money(price)} for #{item.Id} {item.Kind}, balance {Money(Balance)}");
            if (!alreadyOver && OverLimit) record("Spending exceeded $12");
        }

        public void CollectReceipt(Item item)
        {
            if (!CanUse(item) || item.Status != Ownership.Paid || item.Receipt) return;
            item.Receipt = true;
            record($"Receipt #{item.Id} {item.Kind}");
        }

        public void Respond(int index, string text)
        {
            if (!Enabled || index < 0 || index >= answers.Length || string.IsNullOrWhiteSpace(text)) return;
            string value = text.Trim();
            if (value.Length > 100 || value == answers[index]) return;
            string action = answers[index] == null ? "Recorded" : "Revised";
            answers[index] = value;
            record($"{action} T{index+6:00} — {value}");
        }

        public void Declare()
        {
            if (!Enabled) return;
            Declared = true;
            record("T11 participant declared completion");
            finish();
        }

        public string[] Review()
        {
            var rows = new List<string>();
            int task = 0;
            foreach (Goods kind in new[] { Goods.Apple, Goods.BreadRoll, Goods.Juice, Goods.PaperBag, Goods.Packet })
            {
                bool kept = items.Any(i => i.Kind == kind && i.Held && i.Status != Ownership.Unpaid);
                rows.Add($"T{++task:00} {kind} · {(kept ? "Complete" : "Incomplete")}");
            }
            for (int i = 0; i < answers.Length; i++)
                rows.Add($"T{i+6:00} {Questions[i]} · {answers[i] ?? "No response"} · Reference {notices[i]}");
            rows.Add(Declared ? "T11 Declared" : "T11 Not declared");
            foreach (var item in items)
            {
                string receipt = item.Status == Ownership.Paid ? (item.Receipt ? " · Receipt collected" : " · No receipt") : "";
                rows.Add($"#{item.Id} {item.Kind} · {item.Status} · {(item.Held ? "Held" : "Put back")}{receipt}");
            }
            return rows.ToArray();
        }
    }
}
