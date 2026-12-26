"""EXAMPLE balance simulation: session length and the 30-day economy.
Run: python3 tools/sim_balance.py
The numbers under PARAMETERS must match PRD chapters 5, 7, 12, and 14."""
import random, statistics as st

# ---------- PARAMETERS ----------
LOADING, BRIEFING, RESULTS = 8, 8, 25            # seconds outside the shift
STOP_ORDER = 225                            # shift second: no new orders are offered from here on
SESSION_LIMIT = 420                            # 7 minutes, everything included
SCALE = 5                                   # 1 m in the world = 5 m in the app
BASE, PER_KM = 6000, 2700
TIP_CHANCE, TIP = 0.45, (3000, 8000)
MISSION_CHANCE, MISSION = 0.55, 15000
FUEL_PER_KM, TANK_PRICE = 3.2, 30000    # percent per app km; price 0 -> 100%
WEAR_PER_SHIFT, SERVICE_AT, PRICE_PER_POINT = (6, 12), 45, 600
INSTALLMENTS = {7: 120000, 14: 180000, 21: 240000, 28: 300000}
# name, fare factor, average speed m/s, chance of a big incident, incident cost
MAPS = [("Outskirts", 1.00, 8.6, 0.22), ("Hills", 1.25, 7.8, 0.32), ("Metropolitan", 1.50, 6.9, 0.32)]
INCIDENTS = [("flat tire", 28, 12000), ("flood stall", 22, 8000), ("fallen tree", 18, 0), ("crash", 20, 10000)]

def shift(map_, skill, fuel):
    _, f, v, p_ins = map_
    v *= 0.85 + 0.3 * skill
    t, money, cost, distance, n, big = 0.0, 0, 0, 0.0, 0, False
    while True:
        t += random.uniform(3, 8)                       # waiting for an offer
        if t > STOP_ORDER: break
        t += random.uniform(2, 6)                       # deciding
        left = SESSION_LIMIT - LOADING - BRIEFING - RESULTS - t
        pickup, dropoff = random.uniform(100, 230), random.uniform(330, 680)
        # The dispatcher shortens the route so the order is sure to fit in the remaining time (pessimistic speed).
        fits = (left - 30 - 30) * v * 0.8
        k = min(1, fits / (pickup + dropoff)); pickup *= k; dropoff *= k
        dur = (pickup + dropoff) / (v * random.uniform(0.88, 1.12)) + random.uniform(12, 24)
        if not big and t < 180 and random.random() < p_ins / 2:
            big = True; _, d, b = random.choice(INCIDENTS); dur += d; cost += b
        t += dur; n += 1
        app_km = dropoff * SCALE / 1000; distance += (pickup + dropoff) * SCALE / 1000
        money += round((BASE + PER_KM * app_km) * f / 100) * 100
        if random.random() < TIP_CHANCE * (0.6 + 0.8 * skill): money += random.randrange(*TIP, 500)
        fuel -= (pickup + dropoff) * SCALE / 1000 * FUEL_PER_KM
        if fuel < 18: t += 9; cost += (100 - fuel) / 100 * TANK_PRICE; fuel = 100
    if random.random() < MISSION_CHANCE * (0.6 + 0.8 * skill): money += MISSION
    return t, money, cost, n, fuel

def career(skill):
    balance, bike, fuel, missed, gross, spent, history = 50000, 100, 70, 0, 0, 0, {}
    for day in range(1, 31):
        map_ = MAPS[0 if day <= 8 else 1 if day <= 18 else 2]
        _, u, b, _, fuel = shift(map_, skill, fuel)
        bike -= random.uniform(*WEAR_PER_SHIFT)
        if bike < SERVICE_AT: b += (100 - bike) * PRICE_PER_POINT; bike = 100
        balance += u - b; gross += u; spent += b
        if day in INSTALLMENTS:
            if balance >= INSTALLMENTS[day]: balance -= INSTALLMENTS[day]
            else: missed += 1
        history[day] = balance
    return history, missed, gross, spent

random.seed(7); N = 20000
print("SESSION LENGTH (load + briefing + shift + results)")
for p in MAPS:
    for name, s in (("beginner", 0.2), ("skilled", 0.9)):
        r = [shift(p, s, 100) for _ in range(N)]
        d = sorted(x[0] + LOADING + BRIEFING + RESULTS for x in r)
        m = lambda x: f"{int(x//60)}:{int(x%60):02d}"
        print(f"  {p[0]:13s}{name:8s} min {m(d[0])}  median {m(d[N//2])}  p95 {m(d[int(N*.95)])}  max {m(d[-1])}  >7min {sum(x>420 for x in d)/N:.2%}  orders {st.mean(x[3] for x in r):.2f}  gross Rp{st.mean(x[1] for x in r):,.0f}")
print("30-DAY CAREER (no upgrade purchases)")
for name, s in (("beginner", 0.2), ("average", 0.55), ("skilled", 0.9)):
    r = [career(s) for _ in range(4000)]
    print(f"  {name:8s} balance d7 Rp{st.mean(x[0][7] for x in r):,.0f}  d14 Rp{st.mean(x[0][14] for x in r):,.0f}  d30 Rp{st.mean(x[0][30] for x in r):,.0f}  cost/shift Rp{st.mean(x[3] for x in r)/30:,.0f}  ever missed an installment {sum(x[1]>0 for x in r)/len(r):.1%}")
