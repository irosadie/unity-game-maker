// swift lembar.swift KELUARAN.png gambar1 gambar2 ...   (atau satu folder: semua png/jpg di dalamnya)
// Menyatukan tangkapan layar jadi satu gambar supaya bisa diperiksa sekali lihat.
import AppKit
var a = Array(CommandLine.arguments.dropFirst())
guard a.count >= 2 else { print("swift lembar.swift KELUARAN.png gambar... | folder"); exit(1) }
let out = a.removeFirst(); var isDir: ObjCBool = false
if a.count == 1, FileManager.default.fileExists(atPath: a[0], isDirectory: &isDir), isDir.boolValue {
    a = try! FileManager.default.contentsOfDirectory(atPath: a[0]).filter { $0.hasSuffix(".png") || $0.hasSuffix(".jpg") }.sorted().map { a[0] + "/" + $0 }
}
let images = a.compactMap { p -> NSImage? in let i = NSImage(contentsOfFile: p); if i == nil { print("tidak terbaca: \(p)") }; return i }
guard let first = images.first?.representations.first else { print("tidak ada gambar"); exit(1) }
let columns = min(images.count, 4), rows = (images.count + columns - 1) / columns
let w = 420, h = w * first.pixelsHigh / max(1, first.pixelsWide)
let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: w * columns, pixelsHigh: h * rows, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep); NSGraphicsContext.current!.imageInterpolation = .high
for (i, image) in images.enumerated() { image.draw(in: NSRect(x: i % columns * w, y: (rows - 1 - i / columns) * h, width: w - 4, height: h - 4)) }
try! rep.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out)); print("\(out): \(images.count) gambar")
