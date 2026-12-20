import WidgetKit
import SwiftUI

struct StatusEntry: TimelineEntry {
    let date: Date
    let status: MicStatus
}

struct Provider: TimelineProvider {
    private func readShared() -> MicStatus {
        guard let record = UserDefaults(suiteName: "group.com.andrewbaker.yetimicstatus")?.dictionary(forKey: "monitorSnapshot"), let checkedAt = record["checkedAt"] as? Date, abs(checkedAt.timeIntervalSinceNow) < 30, let raw = record["status"] as? String, let status = MicStatus(rawValue: raw) else { return .unavailable }
        return status
    }
    func placeholder(in context: Context) -> StatusEntry {
        StatusEntry(date: Date(), status: .unavailable)
    }
    func getSnapshot(in context: Context, completion: @escaping (StatusEntry) -> ()) {
        completion(StatusEntry(date: Date(), status: readShared()))
    }
    func getTimeline(in context: Context, completion: @escaping (Timeline<StatusEntry>) -> ()) {
        let now = Date()
        let entry = StatusEntry(date: now, status: readShared())
        completion(Timeline(entries: [entry], policy: .after(now.addingTimeInterval(15 * 60))))
    }
}

struct YetiStatusWidgetEntryView: View {
    var entry: StatusEntry
    private var statusText: String {
        switch entry.status {
        case .connected: "Recognized"
        case .notDetected: "Not detected"
        case .unavailable: "Unable to check"
        }
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Label("Yeti mic", systemImage: "mic.fill")
                .font(.headline)
            Text(statusText)
                .font(.title3.bold())
                .foregroundStyle(entry.status == .connected ? Color.green : Color.secondary)
            Text("Checked \(entry.date, style: .time)")
                .font(.caption)
            Text("Monitor • updates may lag")
                .font(.caption2)
                .foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading)
        .containerBackground(.fill.tertiary, for: .widget)
    }
}

struct YetiStatusWidget: Widget {
    let kind = "YetiStatusWidget"
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: kind, provider: Provider()) { entry in
            YetiStatusWidgetEntryView(entry: entry)
        }
        .configurationDisplayName("Yeti Mic Status")
        .description("Shows whether this Mac recognizes a Yeti microphone.")
        .supportedFamilies([.systemSmall, .systemMedium])
    }
}
