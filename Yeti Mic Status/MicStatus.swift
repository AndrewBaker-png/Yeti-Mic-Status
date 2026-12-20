import Foundation
import CoreAudio

enum MicStatus: String {
    case connected
    case notDetected
    case unavailable
    
    static func read() -> MicStatus {
        let system = AudioObjectID(kAudioObjectSystemObject)
        var address = AudioObjectPropertyAddress(mSelector: kAudioHardwarePropertyDevices, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
        var size: UInt32 = 0
        guard AudioObjectGetPropertyDataSize(system, &address, 0, nil, &size) == noErr else { return .unavailable }
        var devices = [AudioObjectID](repeating: 0, count: Int(size) / MemoryLayout<AudioObjectID>.size)
        guard !devices.isEmpty else { return .notDetected }
        let result = devices.withUnsafeMutableBytes { buffer in
            AudioObjectGetPropertyData(system, &address, 0, nil, &size, buffer.baseAddress!)
        }
        guard result == noErr else { return .unavailable }
        var hadError = false
        for device in devices {
            var nameAddress = AudioObjectPropertyAddress(mSelector: kAudioObjectPropertyName, mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
            var name: Unmanaged<CFString>?
            var nameSize = UInt32(MemoryLayout<Unmanaged<CFString>?>.size)
            guard AudioObjectGetPropertyData(device, &nameAddress, 0, nil, &nameSize, &name) == noErr else {
                hadError = true
                continue
            }
            guard let name = name?.takeRetainedValue() else { hadError = true; continue }
            guard (name as String).localizedCaseInsensitiveContains("Yeti") else { continue }
            var inputAddress = AudioObjectPropertyAddress(mSelector: kAudioDevicePropertyStreams, mScope: kAudioDevicePropertyScopeInput, mElement: kAudioObjectPropertyElementMain)
            var inputSize: UInt32 = 0
            guard AudioObjectGetPropertyDataSize(device, &inputAddress, 0, nil, &inputSize) == noErr else {
                hadError = true
                continue
            }
            if inputSize > 0 { return .connected }
        }
        return hadError ? .unavailable : .notDetected
    }
}
