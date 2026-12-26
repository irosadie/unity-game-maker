import AppKit
import CoreImage

// promo.swift KONFIGURASI.json [--audio-filter | --info]
// Dipanggil oleh promo.sh. Mengeluarkan bingkai BGRA mentah ke stdout: potongan rekaman, peralihan,
// angka combo dan koin dari log permainan, lalu kartu judul di akhir.

struct Config: Decodable {
    var frames: String, log: String, segments: [[Double]], title: String
    var fps: Double?, fade: Double?, titleSeconds: Double?
    var tagline: String?, cta: String?, font: String?, fontName: String?
    var combo: String?, counter: String?, counterEvent: String?
}
func stop(_ why: String) -> Never { FileHandle.standardError.write("promo: \(why)\n".data(using: .utf8)!); exit(1) }

let a = CommandLine.arguments
guard a.count > 1, let raw = FileManager.default.contents(atPath: a[1]) else { stop("konfigurasi tidak ditemukan") }
let c: Config
do { c = try JSONDecoder().decode(Config.self, from: raw) } catch { stop("konfigurasi salah: \(error)") }
let fps = c.fps ?? 60, fade = c.fade ?? 0.25
let segments = c.segments.map { ($0[0], $0[1]) }
guard let end = segments.last?.1, segments.allSatisfy({ $0.1 - $0.0 > fade * 2 }) else { stop("tiap potongan harus lebih panjang dari dua kali peralihan") }
let titleAt = end - (c.titleSeconds ?? 3)

if a.contains("--audio-filter") {
    // potongan suara yang sama, dengan peralihan sepanjang peralihan gambar
    var f = segments.enumerated().map { "[0:a]atrim=\($1.0):\($1.1),asetpts=PTS-STARTPTS[s\($0)]" }, last = "[s0]"
    for i in 1..<max(1, segments.count) { f.append("\(last)[s\(i)]acrossfade=d=\(fade)[x\(i)]"); last = "[x\(i)]" }
    let total = segments.reduce(0) { $0 + $1.1 - $1.0 } - fade * Double(segments.count - 1)
    f.append("\(last)afade=t=in:d=0.2,afade=t=out:st=\(total - 1):d=1[au]")
    print(f.joined(separator: ";")); exit(0)
}

func path(_ t: Double) -> String { String(format: "%@/f%05d.jpg", c.frames, Int((t * fps).rounded())) }
for s in segments { for t in [s.0, s.1 - 1 / fps] where !FileManager.default.fileExists(atPath: path(t)) { stop("bingkai detik \(t) tidak ada: \(path(t))") } }
func load(_ t: Double) -> CGImage {
    guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path(t)) as CFURL, nil), let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else { stop("gagal membaca \(path(t))") }
    return img
}
let first = load(segments[0].0), W = first.width, H = first.height, U = CGFloat(W) / 1080
if a.contains("--info") { print("\(W)x\(H) \(Int(fps))"); exit(0) }

if let f = c.font { CTFontManagerRegisterFontsForURL(URL(fileURLWithPath: f) as CFURL, .process, nil) }
func font(_ size: CGFloat) -> NSFont {
    if let n = c.fontName { guard let f = NSFont(name: n, size: size) else { stop("huruf \(n) tidak ditemukan") }; return f }
    return .systemFont(ofSize: size, weight: .black)
}

guard let log = try? String(contentsOfFile: c.log, encoding: .utf8) else { stop("log tidak terbaca: \(c.log)") }
var combos: [(Double, Int)] = [], coins: [Double] = []
for line in log.split(separator: "\n") where line.hasPrefix("EV ") {
    let p = line.split(separator: " ")
    guard p.count > 2, let t = Double(p[1]) else { continue }
    if p[2] == "combo", p.count > 3, let n = Int(p[3]) { combos.append((t, n)) }
    if p[2] == (c.counterEvent ?? "coin") { coins.append(t) }
}

let ctx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!,
                    bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!
NSGraphicsContext.current = NSGraphicsContext(cgContext: ctx, flipped: false)
let ci = CIContext()
let ink = NSColor(red: 0.05, green: 0.24, blue: 0.29, alpha: 1), orange = NSColor(red: 1, green: 0.64, blue: 0.2, alpha: 1), cream = NSColor(red: 0.99, green: 0.96, blue: 0.9, alpha: 1)

func back(_ t: Double, _ alpha: CGFloat) { ctx.setAlpha(alpha); ctx.draw(load(t), in: CGRect(x: 0, y: 0, width: W, height: H)); ctx.setAlpha(1) }

/// Tulisan di tengah mendatar; y = pusat dari atas; skala untuk efek "pop".
func text(_ parts: [(String, NSColor)], size: CGFloat, y: CGFloat, scale: CGFloat = 1, alpha: CGFloat = 1) {
    let s = NSMutableAttributedString()
    for (str, color) in parts {
        s.append(NSAttributedString(string: str, attributes: [.font: font(size * U), .foregroundColor: color]))
    }
    let box = s.size()
    ctx.saveGState()
    ctx.setAlpha(alpha)
    ctx.translateBy(x: CGFloat(W) / 2, y: CGFloat(H) - y * CGFloat(H) / 1920); ctx.scaleBy(x: scale, y: scale)
    ctx.beginTransparencyLayer(auxiliaryInfo: nil)
    // garis tepi dulu, baru isi, supaya hurufnya tetap gemuk
    let edge = NSMutableAttributedString(attributedString: s)
    edge.addAttributes([.strokeColor: ink, .strokeWidth: 16, .foregroundColor: ink], range: NSRange(location: 0, length: edge.length))
    ctx.setShadow(offset: CGSize(width: 0, height: -8 * U), blur: 18 * U, color: CGColor(gray: 0, alpha: 0.45))
    edge.draw(at: NSPoint(x: -box.width / 2, y: -box.height / 2))
    ctx.setShadow(offset: .zero, blur: 0, color: nil)
    s.draw(at: NSPoint(x: -box.width / 2, y: -box.height / 2))
    ctx.endTransparencyLayer()
    ctx.restoreGState()
}

/// Membesar lalu mental balik ke ukuran asli.
func pop(_ since: Double, _ big: CGFloat) -> CGFloat {
    let d = 0.28
    if since < 0 || since > d { return 1 }
    let k = CGFloat(since / d)
    return 1 + big * (1 - k) * cos(k * 4.2)
}

func hud(_ t: Double, _ alpha: CGFloat) {
    guard alpha > 0.01, let now = combos.last(where: { $0.0 <= t }), now.1 > 0 else { return }
    text([((c.combo ?? "COMBO") + " ", cream), ("×\(now.1)", orange)], size: 132, y: 205, scale: pop(t - now.0, 0.5), alpha: alpha)
    guard let label = c.counter else { return }
    let n = coins.filter { $0 <= t }.count
    if n > 0 { text([("\(n) \(label)", cream)], size: 62, y: 318, scale: pop(t - coins[n - 1], 0.22), alpha: alpha) }
}

// judul mengecil sendiri bila panjang
let titleSize: CGFloat = {
    let w = NSAttributedString(string: c.title, attributes: [.font: font(250 * U)]).size().width
    return min(250, 250 * CGFloat(W) * 0.86 / w)
}()

// daftar bingkai keluaran: (waktu rekaman, waktu lintasan sebelumnya untuk peralihan, bobot)
var plan: [(Double, Double?, CGFloat)] = []
for (i, seg) in segments.enumerated() {
    let n = Int(((seg.1 - seg.0) * fps).rounded()), mix = i == 0 ? 0 : Int(fade * fps)
    for f in 0..<n {
        let t = seg.0 + Double(f) / fps
        if f < mix {
            let slot = plan.count - mix + f
            plan[slot] = (t, plan[slot].0, CGFloat(f + 1) / CGFloat(mix + 1))
        } else { plan.append((t, nil, 1)) }
    }
}

let out = FileHandle.standardOutput
for (i, (t, old, w)) in plan.enumerated() {
    autoreleasepool {
        let ending = t >= titleAt && old == nil ? CGFloat(min(1, (t - titleAt) / 0.6)) : 0
        if let o = old { back(o, 1); back(t, w) } else { back(t, 1) }
        if ending > 0 {
            var img = CIImage(cgImage: ctx.makeImage()!)
            img = img.clampedToExtent().applyingGaussianBlur(sigma: Double(ending * 16 * U)).cropped(to: CGRect(x: 0, y: 0, width: W, height: H))
            ctx.draw(ci.createCGImage(img, from: img.extent)!, in: img.extent)
            ctx.setFillColor(CGColor(red: 0.03, green: 0.14, blue: 0.18, alpha: 0.42 * ending)); ctx.fill(CGRect(x: 0, y: 0, width: W, height: H))
            let s = t - titleAt
            text([(c.title, orange)], size: titleSize, y: 760, scale: pop(s - 0.1, 0.35), alpha: ending)
            if let line = c.tagline { text([(line, cream)], size: 66, y: 980, alpha: CGFloat(min(1, max(0, (s - 0.5) / 0.4)))) }
            if let line = c.cta { text([(line, cream)], size: 84, y: 1100, scale: pop(s - 1.0, 0.3), alpha: CGFloat(min(1, max(0, (s - 1.0) / 0.2)))) }
        }
        hud(t, 1 - ending)
        // pudar dari gelap di awal
        if i < 15 { ctx.setFillColor(CGColor(gray: 0, alpha: 1 - CGFloat(i) / 15)); ctx.fill(CGRect(x: 0, y: 0, width: W, height: H)) }
        out.write(Data(bytesNoCopy: ctx.data!, count: W * H * 4, deallocator: .none))
    }
}
FileHandle.standardError.write("bingkai \(plan.count) = \(Double(plan.count) / fps) detik\n".data(using: .utf8)!)
