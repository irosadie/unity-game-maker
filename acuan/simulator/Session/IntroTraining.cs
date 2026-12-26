using UnityEngine;

namespace Acuan
{
    public enum IntroTask { Steering, Gas, Brake, Clutch, Gears, Handbrake, Mirrors, Signals, Panel, Prepare }

    public sealed class IntroTraining
    {
        int index;
        float firstReachedAt;
        bool partial;
        int flags;
        public IntroTask Task => (IntroTask)index;
        public bool Finished => index > (int)IntroTask.Prepare;
        public int Number(bool manual) => index + 1 - (!manual && index > (int)IntroTask.Clutch ? 1 : 0);
        public float Seconds => Time.unscaledTime - firstReachedAt;
        public string Title(bool manual) => Task switch
        {
            IntroTask.Steering => "Setir",
            IntroTask.Gas => "Pedal gas",
            IntroTask.Brake => "Pedal rem",
            IntroTask.Clutch => "Kopling dan titik gigit",
            IntroTask.Gears => manual ? "Tuas gigi manual" : "Tuas matic",
            IntroTask.Handbrake => "Rem tangan",
            IntroTask.Mirrors => "Tiga spion",
            IntroTask.Signals => "Sein dan perlengkapan",
            IntroTask.Panel => "Panel instrumen",
            IntroTask.Prepare => "Persiapan jalan",
            _ => ""
        };

        public string Instruction(bool manual) => Task switch
        {
            IntroTask.Steering => "Setir mengarahkan roda depan. Putar ke kiri, lalu ke kanan.",
            IntroTask.Gas => "Gas menambah tenaga mesin. Coba naikkan putaran ke 2.000 rpm.",
            IntroTask.Brake => "Rem memperlambat mobil. Tekan setengah, lalu penuh.",
            IntroTask.Clutch => "Kopling memutus tenaga ke roda. Injak penuh, lalu lepas perlahan sampai dua piringan mulai bertemu.",
            IntroTask.Gears => manual ? "Injak kopling, lalu coba gigi 1, 2, netral, dan R. Tahan R sebentar." :
                "P menahan mobil, R mundur, N netral, D jalan, L menahan gigi rendah. Tahan rem, lalu pilih D dan R.",
            IntroTask.Handbrake => "Rem tangan menahan mobil saat parkir. Lepas, lalu tarik lagi.",
            IntroTask.Mirrors => "Periksa area di belakang dan di samping. Ketuk ketiga spion di layar.",
            IntroTask.Signals => "Sein memberi tahu arah belok. Nyalakan sein kiri dan kanan. Coba juga lampu, klakson, dan wiper.",
            IntroTask.Panel => "RPM menunjukkan putaran mesin. Pilih angka RPM pada panel.",
            IntroTask.Prepare => manual ? "Pasang sabuk, aktifkan rem tangan, pilih N, lalu nyalakan mesin." :
                "Pasang sabuk, aktifkan rem tangan, pilih P sambil menahan rem, lalu nyalakan mesin.",
            _ => ""
        };

        public void Reset()
        {
            index = flags = 0;
            partial = false;
            firstReachedAt = Time.unscaledTime;
        }

        public void Advance(bool manual)
        {
            index++;
            if (!manual && Task == IntroTask.Clutch) index++;
            flags = 0;
            partial = false;
            firstReachedAt = Time.unscaledTime;
        }

        public void Mirror(int mirror)
        {
            if (Task == IntroTask.Mirrors) flags |= 1 << mirror;
        }

        public void Panel()
        {
            if (Task == IntroTask.Panel) flags = 1;
        }

        public bool Evaluate(IVehicle car, bool belt, bool relaxed)
        {
            DriverInput input = car.Input;
            switch (Task)
            {
                case IntroTask.Steering:
                    if (input.Steer < -.69f) flags |= 1;
                    if (input.Steer > .69f) flags |= 2;
                    return flags == 3;
                case IntroTask.Gas:
                    return car.EngineRpm >= 1950;
                case IntroTask.Brake:
                    partial |= input.Brake >= .42f;
                    return partial && input.Brake >= .91f;
                case IntroTask.Clutch:
                    partial |= input.Clutch > .90f;
                    return (relaxed || partial) && input.Clutch >= .32f && input.Clutch <= .64f;
                case IntroTask.Gears:
                    if (car.Transmission == Transmission.Manual)
                    {
                        if (car.Selection == Selector.First) flags |= 1;
                        if (car.Selection == Selector.Second) flags |= 2;
                        if (car.Selection == Selector.Neutral && (flags & 3) == 3) flags |= 4;
                        if (car.Selection == Selector.Reverse) flags |= 8;
                        return flags == 15;
                    }
                    if (car.Selection == Selector.Drive) flags |= 1;
                    if (car.Selection == Selector.Reverse) flags |= 2;
                    return flags == 3;
                case IntroTask.Handbrake:
                    partial |= !car.Handbrake;
                    return partial && car.Handbrake;
                case IntroTask.Mirrors:
                    return flags == 7;
                case IntroTask.Signals:
                    if (car.Signal < 0) flags |= 1;
                    if (car.Signal > 0) flags |= 2;
                    return flags == 3;
                case IntroTask.Panel:
                    return flags == 1;
                case IntroTask.Prepare:
                    return belt && car.Handbrake && car.EngineRunning &&
                           car.Selection == (car.Transmission == Transmission.Manual ? Selector.Neutral : Selector.Park);
                default:
                    return false;
            }
        }
    }
}
