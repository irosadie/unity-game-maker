// swift kontras.swift gambar...   Mengukur gelap-terang dan kepekatan warna tangkapan layar (sRGB 0-255).
// Patokan yang disetujui: rentang p5-p95 sekitar 140-180, hitam total 0 %, putih total <= 1 %, paruh bawah layar p50 >= 60.
import CoreImage
let context = CIContext(), space = CGColorSpace(name: CGColorSpace.sRGB)!
for file in CommandLine.arguments.dropFirst() {
    guard let image = CIImage(contentsOf: URL(fileURLWithPath: file)) else { print("tidak terbaca: \(file)"); continue }
    let w = Int(image.extent.width), h = Int(image.extent.height); var d = [UInt8](repeating: 0, count: w * h * 4)
    context.render(image, toBitmap: &d, rowBytes: w * 4, bounds: image.extent, format: .RGBA8, colorSpace: space)
    print(file)
    for (name, from, to) in [("semua", 0.0, 1.0), ("atas ", 0.0, 0.42), ("bawah", 0.45, 0.97)] {
        var light = [Double](), color = 0.0
        for y in Int(Double(h) * from)..<Int(Double(h) * to) { for x in 0..<w {
            let o = (y * w + x) * 4, r = Double(d[o]), g = Double(d[o + 1]), b = Double(d[o + 2]), top = max(r, g, b)
            light.append(0.2126 * r + 0.7152 * g + 0.0722 * b); color += top > 0 ? (top - min(r, g, b)) / top : 0
        } }
        light.sort(); let n = light.count
        func p(_ q: Double) -> Int { Int(light[Int(Double(n - 1) * q)]) }
        func share(_ test: (Double) -> Bool) -> String { String(format: "%.1f", Double(light.filter(test).count) / Double(n) * 100) }
        print("  \(name) p5=\(p(0.05)) p50=\(p(0.5)) p95=\(p(0.95)) rentang=\(p(0.95) - p(0.05)) jenuh=\(Int(color / Double(n) * 100))% hitam=\(share { $0 < 8 })% putih=\(share { $0 > 247 })%")
    }
}
