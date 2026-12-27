import ServiceManagement
import SwiftUI

struct PanelView: View {
    @State private var login = SMAppService.mainApp.status == .enabled
    private func bind<V: Equatable>(_ k: WritableKeyPath<AppState, V>) -> Binding<V> { Binding(get: { store.state[keyPath: k] }, set: { v in store.update { $0[keyPath: k] = v } }) }
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            HStack { Text("Oblò").font(.system(size: 20, weight: .semibold)); Spacer(); Toggle("Show the sea", isOn: bind(\.on)).toggleStyle(.switch).labelsHidden() }
            TimelineView(.periodic(from: .now, by: 30)) { _ in
                VStack(alignment: .leading, spacing: 4) {
                    HStack { Text("Depth"); Spacer(); Text("\(Int(Sea.now.metres.rounded())) m").foregroundStyle(.secondary).monospacedDigit() }
                    Slider(value: Binding(get: { Sea.now.metres }, set: { v in store.update { $0.depth = v } }), in: Dive.range) { Text("Depth") }.labelsHidden()
                }
            }
            Toggle("Go down with the day", isOn: Binding(get: { store.state.depth == nil }, set: { on in let d = Sea.now.metres; store.update { $0.depth = on ? nil : d } }))
            Divider()
            Toggle("Fish", isOn: bind(\.fish)); Toggle("Show the depth on the desktop", isOn: bind(\.gauge)); Toggle("Stand still in Low Power Mode", isOn: bind(\.still))
            Divider()
            Toggle("Open at login", isOn: Binding(get: { login }, set: { on in
                guard customData == nil else { return }
                try? on ? SMAppService.mainApp.register() : SMAppService.mainApp.unregister(); login = SMAppService.mainApp.status == .enabled
            }))
            HStack { Spacer(); Button("Quit") { NSApp.terminate(nil) } }
        }.toggleStyle(.checkbox).padding(20).frame(width: 310)
    }
}
