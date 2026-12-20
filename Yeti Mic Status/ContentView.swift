import SwiftUI
import WidgetKit
import Combine

struct ContentView: View {
    @State private var status: MicStatus = .unavailable
    private let timer = Timer.publish(every: 2, on: .main, in: .common).autoconnect()
    
    var body: some View {
        VStack(spacing: 16) {
            Image(systemName: status == .connected ? "mic.fill" : "mic.slash")
                .font(.system(size: 36))
                .foregroundStyle(status == .connected ? Color.green : Color.secondary)
            Text("Yeti microphone")
                .font(.title2.bold())
            Text(statusText)
                .font(.headline)
            Text("Recognition only — not mute or input selection")
                .font(.caption)
                .foregroundStyle(.secondary)
            Button("Check now") { refresh() }
            Text("Live while this app is open. Widget updates can be delayed.")
                .font(.caption)
                .foregroundStyle(.secondary)
        }
        .padding(32)
        .frame(minWidth: 360, minHeight: 230)
        .onAppear { refresh() }
        .onReceive(timer) { _ in refresh() }
    }
    
    private var statusText: String {
        switch status {
        case .connected: "Recognized by this Mac"
        case .notDetected: "Not detected"
        case .unavailable: "Unable to check"
        }
    }
    
    private func refresh() {
        let next = MicStatus.read()
        if next != status {
            status = next
            WidgetCenter.shared.reloadAllTimelines()
        }
    }
}
