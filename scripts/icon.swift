// Draws the app icon: swift scripts/icon.swift   (writes Resources/icon.icns and site/icon.png)
// scripts/icon-sea.png is a picture of the app's own sea.
import AppKit

let sea = NSImage(contentsOfFile: "scripts/icon-sea.png")!
func draw(_ px: Int) -> Data {
    let r = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: r); NSGraphicsContext.current!.imageInterpolation = .high
    let t = NSAffineTransform(); t.scale(by: CGFloat(px) / 1024); t.concat()
    func c(_ v: Int, _ a: CGFloat = 1) -> NSColor { NSColor(srgbRed: CGFloat(v >> 16) / 255, green: CGFloat(v >> 8 & 255) / 255, blue: CGFloat(v & 255) / 255, alpha: a) }
    func circle(_ d: CGFloat) -> NSBezierPath { NSBezierPath(ovalIn: NSRect(x: 512 - d / 2, y: 512 - d / 2, width: d, height: d)) }
    NSBezierPath(roundedRect: NSRect(x: 100, y: 100, width: 824, height: 824), xRadius: 186, yRadius: 186).addClip()
    NSGradient(colors: [c(0xf7f4ee), c(0xd9d5cc)])!.draw(in: NSRect(x: 100, y: 100, width: 824, height: 824), angle: -90)
    NSGradient(colors: [c(0xe9c98e), c(0xa9793a)])!.draw(in: circle(700), angle: -70)
    NSGradient(colors: [c(0x8f6229), c(0xd9b271)])!.draw(in: circle(560), angle: -70)
    c(0x7c5320).setFill()
    for i in 0..<8 { let a = (Double(i) + 0.5) * .pi / 4; NSBezierPath(ovalIn: NSRect(x: 512 + cos(a) * 315 - 19, y: 512 + sin(a) * 315 - 19, width: 38, height: 38)).fill() }
    NSGraphicsContext.saveGraphicsState(); circle(520).addClip(); sea.draw(in: NSRect(x: 60, y: 240, width: 870, height: 544)); 
    c(0xffffff, 0.16).setFill(); let g = NSBezierPath(); g.move(to: NSPoint(x: 252, y: 560)); g.curve(to: NSPoint(x: 560, y: 772), controlPoint1: NSPoint(x: 290, y: 700), controlPoint2: NSPoint(x: 420, y: 772)); g.curve(to: NSPoint(x: 252, y: 560), controlPoint1: NSPoint(x: 420, y: 720), controlPoint2: NSPoint(x: 320, y: 660)); g.fill()
    NSGraphicsContext.restoreGraphicsState()
    NSGraphicsContext.restoreGraphicsState(); return r.representation(using: .png, properties: [:])!
}
let set = FileManager.default.temporaryDirectory.appendingPathComponent("oblo.iconset"); try? FileManager.default.removeItem(at: set); try! FileManager.default.createDirectory(at: set, withIntermediateDirectories: true)
for s in [16, 32, 128, 256, 512] { try! draw(s).write(to: set.appendingPathComponent("icon_\(s)x\(s).png")); try! draw(s * 2).write(to: set.appendingPathComponent("icon_\(s)x\(s)@2x.png")) }
let p = Process(); p.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil"); p.arguments = ["-c", "icns", set.path, "-o", "Resources/icon.icns"]; try! p.run(); p.waitUntilExit()
try! draw(256).write(to: URL(fileURLWithPath: "site/icon.png"))
