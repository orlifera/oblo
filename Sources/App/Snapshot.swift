#if DEBUG
import AppKit
import SwiftUI

/// The pictures of the README and of the tests, without showing anything. Not part of release builds.
@MainActor enum Snapshot {
    static func take(to path: String) {
        if ProcessInfo.processInfo.environment["OBLO_SEA"] != nil { sea(to: path) }
        let v = NSHostingView(rootView: PanelView().background(Color(nsColor: .windowBackgroundColor))), w = NSWindow(contentRect: CGRect(origin: .zero, size: v.fittingSize), styleMask: .borderless, backing: .buffered, defer: false)
        w.contentView = v; Shot.save(w, to: path, fit: true)
    }
    /// The water at the chosen depth, always at the same moment.
    private static func sea(to path: String) -> Never {
        let n = Sea.now, i = try? Painter(source: waterShader).picture(width: 960, height: 600, [60, Float(n.metres), Float(n.light), store.state.fish ? 1 : 0])
        Shot.finish(i.flatMap { NSBitmapImageRep(cgImage: $0).representation(using: .png, properties: [:]) }, path)
    }
}
#endif
