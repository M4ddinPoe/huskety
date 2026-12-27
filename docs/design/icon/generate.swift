// Erzeugt alle App-Symbole aus huskety.svg. Nur auf macOS lauffaehig (AppKit, iconutil).
// Aufruf im Projektordner: swift docs/design/icon/generate.swift
import AppKit

func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}

let svgPath = "docs/design/icon/huskety.svg"
guard let svg = NSImage(contentsOfFile: svgPath) else {
    fail("SVG konnte nicht geladen werden: \(svgPath) (im Projektordner starten; SVG braucht eine neuere macOS-Version)")
}

func render(_ size: Int, scale: CGFloat = 1) -> NSBitmapImageRep {
    guard let created = NSBitmapImageRep(
        bitmapDataPlanes: nil, pixelsWide: size, pixelsHigh: size, bitsPerSample: 8, samplesPerPixel: 4,
        hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: size * 4, bitsPerPixel: 32),
        let rep = created.retagging(with: .sRGB),
        let context = NSGraphicsContext(bitmapImageRep: rep) else {
        fail("Bitmap der Groesse \(size) konnte nicht angelegt werden")
    }
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = context
    let edge = CGFloat(size) * scale
    let margin = (CGFloat(size) - edge) / 2
    svg.draw(in: NSRect(x: margin, y: margin, width: edge, height: edge))
    NSGraphicsContext.restoreGraphicsState()
    return rep
}

func png(_ rep: NSBitmapImageRep) -> Data {
    guard let data = rep.representation(using: .png, properties: [:]) else { fail("PNG-Kodierung fehlgeschlagen") }
    return data
}

func write(_ data: Data, _ path: String) throws {
    let url = URL(fileURLWithPath: path)
    try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    try data.write(to: url)
}

func bytes<T: FixedWidthInteger>(_ value: T) -> Data { withUnsafeBytes(of: value.littleEndian) { Data($0) } }

// Kleine Groessen als 32-Bit-BMP, weil nicht jede Windows-Stelle dort PNG liest.
func bmp(_ size: Int) -> Data {
    let rep = render(size)
    guard let pixels = rep.bitmapData else { fail("Keine Bitmap-Daten fuer BMP-Groesse \(size)") }
    var data = bytes(UInt32(40)) + bytes(Int32(size)) + bytes(Int32(size * 2)) + bytes(UInt16(1)) + bytes(UInt16(32))
    data += Data(count: 24)
    for y in (0..<size).reversed() {
        for x in 0..<size {
            let p = pixels + y * rep.bytesPerRow + x * 4
            let alpha = Int(p[3])
            let straight = { (c: UInt8) in alpha == 0 ? UInt8(0) : UInt8(min(255, (Int(c) * 255 + alpha / 2) / alpha)) }
            data += Data([straight(p[2]), straight(p[1]), straight(p[0]), p[3]])
        }
    }
    return data + Data(count: (size + 31) / 32 * 4 * size)
}

func ico() -> Data {
    let sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    let images = sizes.map { $0 == 256 ? png(render($0)) : bmp($0) }
    var header = bytes(UInt16(0)) + bytes(UInt16(1)) + bytes(UInt16(sizes.count))
    var offset = 6 + 16 * sizes.count
    for (size, image) in zip(sizes, images) {
        header += Data([UInt8(size % 256), UInt8(size % 256), 0, 0])
        header += bytes(UInt16(1)) + bytes(UInt16(32)) + bytes(UInt32(image.count)) + bytes(UInt32(offset))
        offset += image.count
    }
    return images.reduce(header, +)
}

func icns(_ path: String) throws {
    let set = FileManager.default.temporaryDirectory.appendingPathComponent("huskety-\(UUID().uuidString).iconset")
    defer { try? FileManager.default.removeItem(at: set) }
    for size in [16, 32, 128, 256, 512] {
        // Apple-Raster: Kachel 824 von 1024, der Rest bleibt durchsichtig.
        try write(png(render(size, scale: 824.0 / 1024)), set.path + "/icon_\(size)x\(size).png")
        try write(png(render(size * 2, scale: 824.0 / 1024)), set.path + "/icon_\(size)x\(size)@2x.png")
    }
    let tool = Process()
    tool.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
    tool.arguments = ["-c", "icns", set.path, "-o", path]
    try tool.run()
    tool.waitUntilExit()
    guard tool.terminationStatus == 0 else { fatalError("iconutil fehlgeschlagen") }
}

try write(ico(), "src/Huskety.App/Assets/Icons/huskety.ico")
try icns("src/Huskety.App.Desktop/macOS/huskety.icns")
for (density, size) in ["mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192] {
    try write(png(render(size, scale: 0.92)), "src/Huskety.App.Android/Resources/mipmap-\(density)/appicon.png")
}
