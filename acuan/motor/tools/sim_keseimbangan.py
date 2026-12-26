"""Simulasi keseimbangan ACUAN: durasi sesi dan ekonomi 30 hari.
Jalankan: python3 tools/sim_keseimbangan.py
Angka di bagian PARAMETER harus sama dengan PRD bab 5, 7, 12, dan 14."""
import random, statistics as st

# ---------- PARAMETER ----------
MUAT, BRIEFING, HASIL = 8, 8, 25            # detik di luar shift
STOP_ORDER = 225                            # detik shift: order baru berhenti ditawarkan
BATAS_SESI = 420                            # 7 menit, semua termasuk
SKALA = 5                                   # 1 m dunia = 5 m di aplikasi
DASAR, PER_KM = 6000, 2700
TIP_PELUANG, TIP = 0.45, (3000, 8000)
MISI_PELUANG, MISI = 0.55, 15000
BENSIN_PER_KM, HARGA_TANGKI = 3.2, 30000    # persen per km aplikasi; harga 0 -> 100%
AUS_PER_SHIFT, SERVIS_DI, HARGA_PER_POIN = (6, 12), 45, 600
CICILAN = {7: 120000, 14: 180000, 21: 240000, 28: 300000}
# nama, faktor tarif, kecepatan rata-rata m/s, peluang insiden besar, biaya insiden
PETA = [("Pinggiran", 1.00, 8.6, 0.22), ("Perbukitan", 1.25, 7.8, 0.32), ("Metropolitan", 1.50, 6.9, 0.32)]
INSIDEN = [("ban bocor", 28, 12000), ("mogok banjir", 22, 8000), ("pohon tumbang", 18, 0), ("tabrakan", 20, 10000)]

def shift(peta, skill, bensin):
    _, f, v, p_ins = peta
    v *= 0.85 + 0.3 * skill
    t, uang, biaya, jarak, n, besar = 0.0, 0, 0, 0.0, 0, False
    while True:
        t += random.uniform(3, 8)                       # menunggu tawaran
        if t > STOP_ORDER: break
        t += random.uniform(2, 6)                       # memutuskan
        sisa = BATAS_SESI - MUAT - BRIEFING - HASIL - t
        jemput, antar = random.uniform(100, 230), random.uniform(330, 680)
        # Dispatcher memendekkan rute agar order pasti muat di sisa waktu (kecepatan pesimis).
        muat = (sisa - 30 - 30) * v * 0.8
        k = min(1, muat / (jemput + antar)); jemput *= k; antar *= k
        dur = (jemput + antar) / (v * random.uniform(0.88, 1.12)) + random.uniform(12, 24)
        if not besar and t < 180 and random.random() < p_ins / 2:
            besar = True; _, d, b = random.choice(INSIDEN); dur += d; biaya += b
        t += dur; n += 1
        kmapp = antar * SKALA / 1000; jarak += (jemput + antar) * SKALA / 1000
        uang += round((DASAR + PER_KM * kmapp) * f / 100) * 100
        if random.random() < TIP_PELUANG * (0.6 + 0.8 * skill): uang += random.randrange(*TIP, 500)
        bensin -= (jemput + antar) * SKALA / 1000 * BENSIN_PER_KM
        if bensin < 18: t += 9; biaya += (100 - bensin) / 100 * HARGA_TANGKI; bensin = 100
    if random.random() < MISI_PELUANG * (0.6 + 0.8 * skill): uang += MISI
    return t, uang, biaya, n, bensin

def karier(skill):
    saldo, motor, bensin, gagal, gross, cost, riwayat = 50000, 100, 70, 0, 0, 0, {}
    for hari in range(1, 31):
        peta = PETA[0 if hari <= 8 else 1 if hari <= 18 else 2]
        _, u, b, _, bensin = shift(peta, skill, bensin)
        motor -= random.uniform(*AUS_PER_SHIFT)
        if motor < SERVIS_DI: b += (100 - motor) * HARGA_PER_POIN; motor = 100
        saldo += u - b; gross += u; cost += b
        if hari in CICILAN:
            if saldo >= CICILAN[hari]: saldo -= CICILAN[hari]
            else: gagal += 1
        riwayat[hari] = saldo
    return riwayat, gagal, gross, cost

random.seed(7); N = 20000
print("DURASI SESI (muat + briefing + shift + hasil)")
for p in PETA:
    for nama, s in (("pemula", 0.2), ("mahir", 0.9)):
        r = [shift(p, s, 100) for _ in range(N)]
        d = sorted(x[0] + MUAT + BRIEFING + HASIL for x in r)
        m = lambda x: f"{int(x//60)}:{int(x%60):02d}"
        print(f"  {p[0]:13s}{nama:7s} min {m(d[0])}  median {m(d[N//2])}  p95 {m(d[int(N*.95)])}  max {m(d[-1])}  >7mnt {sum(x>420 for x in d)/N:.2%}  order {st.mean(x[3] for x in r):.2f}  kotor Rp{st.mean(x[1] for x in r):,.0f}")
print("KARIER 30 HARI (tanpa belanja upgrade)")
for nama, s in (("pemula", 0.2), ("sedang", 0.55), ("mahir", 0.9)):
    r = [karier(s) for _ in range(4000)]
    print(f"  {nama:7s} saldo h7 Rp{st.mean(x[0][7] for x in r):,.0f}  h14 Rp{st.mean(x[0][14] for x in r):,.0f}  h30 Rp{st.mean(x[0][30] for x in r):,.0f}  biaya/shift Rp{st.mean(x[3] for x in r)/30:,.0f}  pernah gagal cicil {sum(x[1]>0 for x in r)/len(r):.1%}")
