import AppKit
import IOKit.ps

/// Runs the sea: how deep it is now, and how often it is drawn.
@MainActor final class Sea {
    static let shared = Sea()
    private(set) var desktop: Desktop?
    private let began = Date.now
    private var gauges: [NSWindow] = []

    static var now: (metres: Double, light: Double) {
        let day = Dive.at(hour: Dive.hour(.now)); guard let d = store.state.depth else { return day }
        return (d, max(0.25, 1 - d / 60)) // a depth picked by hand is lit as if by day
    }
    func values() -> [Float] { let n = Self.now; return [Float(Date.now.timeIntervalSince(began) + 60), Float(n.metres), Float(n.light), store.state.fish ? 1 : 0] }
    func start() throws {
        desktop = Desktop(painter: try Painter(source: waterShader), opaque: true, raise: 1, scale: 0.7) { Sea.shared.values() }
        store.onChange.append { [weak self] in self?.apply() }
        for n in [Notification.Name.NSProcessInfoPowerStateDidChange, NSApplication.didChangeScreenParametersNotification] { NotificationCenter.default.addObserver(forName: n, object: nil, queue: .main) { _ in MainActor.assumeIsolated { Sea.shared.apply() } } }
        every(30) { [weak self] in self?.apply() }; apply()
    }
    /// 20 pictures a second on a charger, 12 on the battery, one every half minute in Low Power Mode.
    static func rate(onBattery: Bool, lowPower: Bool, still: Bool) -> Double { lowPower && still ? 0 : onBattery ? 12 : 20 }
    private var onBattery: Bool { IOPSGetProvidingPowerSourceType(IOPSCopyPowerSourcesInfo().takeRetainedValue()).takeUnretainedValue() as String == kIOPMBatteryPowerKey }
    func apply() {
        guard let desktop else { return }
        desktop.shown = store.state.on; desktop.rate = store.state.on ? Self.rate(onBattery: onBattery, lowPower: ProcessInfo.processInfo.isLowPowerModeEnabled, still: store.state.still) : 0
        if desktop.rate == 0, store.state.on { desktop.redraw() }
        gauge()
    }
    /// The depth in a corner, like a dive computer.
    private func gauge() {
        let show = store.state.on && store.state.gauge
        if !show || gauges.count != NSScreen.screens.count { gauges.forEach { $0.orderOut(nil) }; gauges = [] }
        guard show else { return }
        if gauges.isEmpty {
            gauges = NSScreen.screens.map { s in
                let w = NSWindow(contentRect: CGRect(x: s.frame.minX + 32, y: s.visibleFrame.minY + 24, width: 200, height: 60), styleMask: .borderless, backing: .buffered, defer: false)
                w.isReleasedWhenClosed = false; w.level = NSWindow.Level(Int(CGWindowLevelForKey(.desktopWindow)) + 2); w.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]
                w.isOpaque = false; w.backgroundColor = .clear; w.ignoresMouseEvents = true; w.hasShadow = false
                let t = NSTextField(labelWithString: ""); t.textColor = NSColor.white.withAlphaComponent(0.7); t.font = .monospacedDigitSystemFont(ofSize: 34, weight: .light); w.contentView = t; w.orderFront(nil); return w
            }
        }
        for g in gauges { (g.contentView as? NSTextField)?.stringValue = "\(Int(Self.now.metres.rounded())) m" }
    }
}
