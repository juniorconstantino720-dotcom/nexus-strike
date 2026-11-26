import AVFoundation

final class SynthAudio {
    private var live: [AVAudioPlayer] = []
    private let shot: Data
    private let hit: Data
    private let hurtClip: Data
    private let footstepClip: Data

    init() {
        shot = Self.tone(duration: 0.09, decay: 28, freq: 90, noise: 0.8, volume: 0.9, seed: 11)
        hit = Self.tone(duration: 0.075, decay: 24, freq: 1040, noise: 0.08, volume: 0.72, seed: 3)
        hurtClip = Self.tone(duration: 0.16, decay: 12, freq: 70, noise: 0.35, volume: 0.7, seed: 9)
        footstepClip = Self.tone(duration: 0.065, decay: 52, freq: 105, noise: 0.94, volume: 0.34, seed: 17)
        try? AVAudioSession.sharedInstance().setCategory(.ambient, options: [.mixWithOthers])
        try? AVAudioSession.sharedInstance().setActive(true)
    }

    func shoot() { play(shot, volume: 0.85) }
    func confirmHit() { play(hit, volume: 0.55) }
    func hurt() { play(hurtClip, volume: 0.8) }
    func footstep() { play(footstepClip, volume: 0.48) }

    private func play(_ data: Data, volume: Float) {
        DispatchQueue.main.async { [weak self] in
            guard let self, let player = try? AVAudioPlayer(data: data) else { return }
            player.volume = volume
            player.play()
            self.live.append(player)
            if self.live.count > 8 {
                self.live.removeAll { !$0.isPlaying }
            }
        }
    }

    private static func tone(duration: Double, decay: Double, freq: Double, noise: Double, volume: Double, seed: UInt32) -> Data {
        let rate = 22050
        let count = Int(duration * Double(rate))
        var pcm = Data(count: count * 2)
        var state = seed == 0 ? 1 : seed
        pcm.withUnsafeMutableBytes { raw in
            guard let base = raw.bindMemory(to: Int16.self).baseAddress else { return }
            for index in 0..<count {
                state = state &* 1664525 &+ 1013904223
                let white = Double(Int32(bitPattern: state)) / Double(Int32.max)
                let t = Double(index) / Double(rate)
                let env = exp(-t * decay)
                let sample = (white * noise + sin(t * freq * 2 * Double.pi) * (1 - noise)) * env * volume
                base[index] = Int16(max(-1, min(1, sample)) * 32000)
            }
        }
        var data = header(count: count, rate: rate)
        data.append(pcm)
        return data
    }

    private static func header(count: Int, rate: Int) -> Data {
        var data = Data()
        func ascii(_ value: String) { data.append(contentsOf: value.utf8) }
        func u32(_ value: UInt32) {
            var little = value.littleEndian
            withUnsafeBytes(of: &little) { data.append(contentsOf: $0) }
        }
        func u16(_ value: UInt16) {
            var little = value.littleEndian
            withUnsafeBytes(of: &little) { data.append(contentsOf: $0) }
        }
        let bytes = count * 2
        ascii("RIFF")
        u32(UInt32(36 + bytes))
        ascii("WAVE")
        ascii("fmt ")
        u32(16)
        u16(1)
        u16(1)
        u32(UInt32(rate))
        u32(UInt32(rate * 2))
        u16(2)
        u16(16)
        ascii("data")
        u32(UInt32(bytes))
        return data
    }
}
