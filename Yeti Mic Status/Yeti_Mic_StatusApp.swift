import SwiftUI
import WidgetKit
import Combine
import AppKit

@MainActor
final class MicMonitor: ObservableObject {
    @Published private(set) var status: MicStatus = .unavailable
    private var timer: Timer?
    private var pendingReload: Task<Void, Never>?
    
    init() {
        refresh(force: true)
        let timer = Timer(timeInterval: 2, repeats: true) { [weak self] _ in
            guard let self else { return }
            Task { @MainActor in self.refresh() }
        }
        RunLoop.main.add(timer, forMode: .common)
        self.timer = timer
    }
    
    func refresh(force: Bool = false) {
        let next = MicStatus.read()
        UserDefaults(suiteName: "group.com.andrewbaker.yetimicstatus")?.set(["status": next.rawValue, "checkedAt": Date()] as [String: Any], forKey: "monitorSnapshot")
        guard force || next != status else { return }
        status = next
        WidgetCenter.shared.reloadTimelines(ofKind: "YetiStatusWidget")
        pendingReload?.cancel()
        pendingReload = Task {
            try? await Task.sleep(for: .seconds(4))
            guard !Task.isCancelled else { return }
            WidgetCenter.shared.reloadTimelines(ofKind: "YetiStatusWidget")
            
        }
    }
    
    var statusText: String {
        switch status {
        case .connected: "Recognized by this Mac"
        case .notDetected: "Not detected"
        case .unavailable: "Unable to check"
        }
    }
    
    var symbol: String {
        switch status {
        case .connected: "mic.fill"
        case .notDetected: "mic.slash"
        case .unavailable: "questionmark.circle"
        }
    }
}

@main
struct Yeti_Mic_StatusApp: App {
    @StateObject private var monitor = MicMonitor()
    
    init() {
        NSApplication.shared.setActivationPolicy(.accessory)
    }
    
    var body: some Scene {
        MenuBarExtra {
            Text(monitor.statusText)
            Button("Check now") { monitor.refresh(force: true) }
            Divider()
            Button("Quit Yeti Mic Status") { NSApplication.shared.terminate(nil) }
        } label: {
            Image(nsImage: { let color: NSColor = monitor.status == .connected ? .systemGreen : monitor.status == .notDetected ? .systemOrange : .systemGray; let image = NSImage(systemSymbolName: monitor.symbol, accessibilityDescription: monitor.statusText)!.withSymbolConfiguration(NSImage.SymbolConfiguration(paletteColors: [color]))!; image.isTemplate = false; return image }())
        }
    }
}
        
