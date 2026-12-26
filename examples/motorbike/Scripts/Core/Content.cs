using System;
using System.Collections.Generic;

namespace Example.Core
{
    public class BikeInfo { public string id, name, note, model; public int price, level; public float power, top, brake, turn, comfort, fuel; }

    public static class Content
    {
        public static readonly BikeInfo[] Bikes =
        {
            new BikeInfo { id="underbone", name="Heirloom Underbone 110", note="Thrifty and tough, but out of breath on climbs.", model="r_underbone", power=18, top=23, brake=7.4f, turn=1.05f, comfort=1, fuel=.95f },
            new BikeInfo { id="maxi", name="Maxi 155", note="Strong on climbs and soft. Passengers love it.", model="r_maxi", price=280000, level=3, power=27, top=29, brake=8.8f, turn=1, comfort=1.35f, fuel=1.2f },
        };
        public static BikeInfo Bike(string id) => Array.Find(Bikes, b => b.id == id) ?? Bikes[0];
        public static readonly string[] UpgradeNames = { "Engine", "Brake", "Tire", "Suspension" };
        public static readonly string[] UpgradeNotes = { "Acceleration +8% per level", "Braking +10%, handles heat better", "Wet grip +6%, more puncture resistant", "Shaking reduced by 12%" };
        public static readonly string[] Slots = { "Morning", "Noon", "Evening", "Night" };
        public static readonly float[] SlotJam = { .85f, .5f, 1f, .35f }, SlotFare = { 1.05f, 1f, 1.15f, 1.1f };
        public static readonly string[] SlotNotes = { "People heading to work, the lower roads are packed.", "Food orders pour in, scorching sun.", "Rush hour, the worst traffic, the highest fares.", "Quiet and dark. Watch out for potholes." };

        public static readonly CustomerType[] Customers =
        {
            new CustomerType { id="relaxed", kind=OrderKind.Passenger, weight=3, label="Passenger", time=1.1f, tip=.3f, chat="Hi, I'm out front. Wearing the most visible shirt I own.", lines=new[]{"So cool up here.","You ride nicely.","Any route is fine."} },
            new CustomerType { id="late", kind=OrderKind.Passenger, weight=2, label="In a hurry", time=.82f, tip=.75f, sens=.7f, fare=1.2f, chat="Please hurry a little, I'm late for an interview!", lines=new[]{"Could you go a bit faster?","Oh no, HR is already calling...","You can squeeze by on the left!"} },
            new CustomerType { id="scared", kind=OrderKind.Passenger, weight=2, label="Scared of speed", time=1.35f, tip=.5f, sens=1.7f, slowKmh=40, chat="Nice and slow, please. I startle easily.", lines=new[]{"Slowly, please...","These bends are so sharp...","I'll just close my eyes."} },
            new CustomerType { id="groceries", kind=OrderKind.Passenger, weight=1.5f, label="Carrying groceries", time=1.2f, tip=.45f, sens=1.1f, heavy=true, chat="I've got quite a lot of groceries. Will they fit?", lines=new[]{"Chili prices are up again. What a headache.","The eggs are safe, right?","Heavy going uphill, isn't it?"} },
            new CustomerType { id="chatty", kind=OrderKind.Passenger, weight=1.5f, label="Loves to chat", time=1.15f, tip=.6f, chat="Come pick me up. I could use someone to talk to.", lines=new[]{"They answered my message with just \"ok\".","Do you think I was wrong?","Thanks for listening."} },
            new CustomerType { id="casual", kind=OrderKind.Food, weight=3, label="Food", time=1.15f, tip=.3f, sens=.9f, chat="The order is as shown in the app.", items=new[]{"Smashed fried chicken","Sweet iced tea","Fried rice","Crispy tofu","Grilled chicken","Extra chili sauce","Crackers","Chicken satay"} },
            new CustomerType { id="soup", kind=OrderKind.Food, weight=2.5f, label="Full of soup", time=1.25f, tip=.45f, sens=1.6f, note="It's full of soup, don't let it spill.", chat="Lots of broth with the meatballs, please.", items=new[]{"Beef tendon meatballs","Chicken soto","Chicken noodles","Oxtail soup","Mixed shaved ice","Crackers","Spicy wet crackers","Iced orange juice"} },
            new CustomerType { id="cake", kind=OrderKind.Food, weight=1, label="Birthday cake", time=1.4f, tip=.9f, sens=2, fare=1.3f, note="The cream shifts easily. Carry it as smoothly as you can.", chat="The cake is a surprise, please be careful!", items=new[]{"Chocolate cake","Number candles","Cake knife","Greeting card","Pudding","Doughnut"} },
            new CustomerType { id="package", kind=OrderKind.Package, weight=1.2f, label="Package", time=1.25f, tip=.2f, sens=.8f, chat="The package is ready out front." },
            new CustomerType { id="document", kind=OrderKind.Package, weight=.8f, label="Important documents", time=.88f, tip=.5f, sens=.5f, fare=1.2f, note="Must arrive before the office closes.", chat="Tender documents. Please don't be late." },
            new CustomerType { id="glass", kind=OrderKind.Package, weight=.7f, label="Fragile items", time=1.4f, tip=.6f, sens=2.1f, fare=1.25f, note="Glass inside. Avoid potholes.", chat="It's all glass inside. Slowly, please." },
        };
        public static readonly string[] Names = { "Rina","Dewi","Agus","Budi","Sari","Fajar","Putri","Yoga","Nadia","Rizky","Wulan","Hendra","Maya","Bayu","Intan","Doni","Siska","Eko","Lestari","Tono","Ayu","Galih","Mega","Arif","Citra","Joko" };

        public class Chat { public string q; public string[] a; public int best; public Chat(string q, int best, params string[] a) { this.q = q; this.best = best; this.a = a; } }
        public static readonly Chat[] Chats =
        {
            new Chat("Where are you now?", 0, "Almost there. Please wait a moment.", "Be patient, it's uphill!"),
            new Chat("Is the pickup point the one on the map?", 1, "Just look at the app.", "Sure, right at the pin."),
            new Chat("Could you bring a clean helmet?", 0, "Of course. I washed it yesterday.", "Bring your own."),
        };
        public static readonly Chat[] Talks =
        {
            new Chat("Should I resign or hang on?", 0, "Build up savings first, then resign.", "No idea, I'm focusing on the road."),
            new Chat("I just got dumped...", 1, "Well, that figures.", "Hang in there. Someone better will come."),
            new Chat("Ever had a strange passenger?", 0, "Plenty! One brought a rooster.", "Yes, right now."),
        };
        public static readonly string[] DropNotes = { "Just knock, I'm home.", "Please leave it at the security post.", "Hang it on the gate, the baby is asleep. Don't ring." };
        public static readonly string[] DropOptions = { "Knock and hand over", "Leave with security", "Hang on the gate" };

        public class Mission { public string text; public Func<ShiftStats, bool> done; }
        public static readonly Mission[] Missions =
        {
            new Mission { text="Finish 3 orders", done=s=>s.done>=3 },
            new Mission { text="Get 2 five-star ratings", done=s=>s.five>=2 },
            new Mission { text="Drive 2 passengers", done=s=>s.riders>=2 },
            new Mission { text="Deliver food without spilling", done=s=>s.perfectFood>=1 },
            new Mission { text="2 orders without a crash", done=s=>s.done>=2&&s.crashes==0 },
            new Mission { text="2 orders without a violation", done=s=>s.done>=2&&s.violations==0 },
            new Mission { text="Collect Rp6,000 in tips", done=s=>s.tips>=6000 },
        };
        public static string StoryBeat(int day)
        {
            switch (day)
            {
                case 1: return "This motorbike was bought on credit. Four installments in 30 days, all of it from riding.";
                case 4: return "Dad calls: \"Don't forget to eat. A motorbike can be paid in installments, a body can't.\"";
                case 7: return "An old friend invites you to the Green Slope driver group. Now someone tells you when a road is closed.";
                case 14: return "Your sibling sends a photo of an acceptance letter. A university in the city said yes.";
                case 21: return "A big storm is expected tonight. People up the hill may need a lot of help.";
                case 28: return "The last installment. The hand holding the envelope trembles a little.";
                default: return "";
            }
        }
    }

    public class ShiftStats { public int done, five, riders, perfectFood, crashes, violations, tips, gross, spent, bonus, failed, xp; public float meters; }
}
