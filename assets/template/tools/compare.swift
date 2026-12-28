// swift tools/compare.swift OFF_FOLDER ON_FOLDER OUT_FOLDER
// For every picture found in both folders: off | on | difference x4, and how much really changed. An effect that changes nothing is not working.
import AppKit
let a = CommandLine.arguments; guard a.count == 4 else { print("compare.swift OFF_FOLDER ON_FOLDER OUT_FOLDER"); exit(1) }
let fm = FileManager.default; try? fm.createDirectory(atPath: a[3], withIntermediateDirectories: true)
func load(_ p: String) -> (CGImage, [UInt8])? {
    guard let d = NSImage(contentsOfFile: p), let g = d.cgImage(forProposedRect: nil, context: nil, hints: nil) else { return nil }
    var b = [UInt8](repeating: 0, count: g.width * g.height * 4)
    let c = CGContext(data: &b, width: g.width, height: g.height, bitsPerComponent: 8, bytesPerRow: g.width * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
    c.draw(g, in: CGRect(x: 0, y: 0, width: g.width, height: g.height)); return (g, b)
}
let names = ((try? fm.contentsOfDirectory(atPath: a[2])) ?? []).filter { $0.hasSuffix(".png") && fm.fileExists(atPath: a[1] + "/" + $0) }.sorted()
if names.isEmpty { print("COMPARE no pictures found in both folders"); exit(1) }
for n in names {
    guard let (g0, p0) = load(a[1] + "/" + n), let (g1, p1) = load(a[2] + "/" + n), g0.width == g1.width, g0.height == g1.height else { print("COMPARE \(n): sizes differ"); continue }
    let w = g1.width, h = g1.height; var out = [UInt8](repeating: 255, count: w * h * 4), changed = 0, sum = 0
    for i in 0..<(w * h) { var most = 0; for k in 0..<3 { let d = abs(Int(p0[i*4+k]) - Int(p1[i*4+k])); out[i*4+k] = UInt8(min(255, d * 4)); most = max(most, d); sum += d }; if most > 6 { changed += 1 } }
    let c = CGContext(data: nil, width: w * 3 + 20, height: h, bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
    let diff = out.withUnsafeMutableBytes { CGContext(data: $0.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!.makeImage()! }
    for (i, g) in [g0, g1, diff].enumerated() { c.draw(g, in: CGRect(x: i * (w + 10), y: 0, width: w, height: h)) }
    try! NSBitmapImageRep(cgImage: c.makeImage()!).representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: a[3] + "/" + n))
    let share = Double(changed) / Double(w * h) * 100
    print(String(format: "COMPARE %@ changed %.1f%% of the picture, average difference %.2f%@", n, share, Double(sum) / Double(w * h * 3), share < 0.2 ? "  (ALMOST) NOTHING CHANGED" : ""))
}
