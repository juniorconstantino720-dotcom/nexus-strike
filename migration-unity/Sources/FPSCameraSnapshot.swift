import Foundation
import simd

/// Immutable camera state shared by the gameplay simulation and RealityKit renderer.
/// Angles follow the existing FPS convention: yaw and pitch are radians.
struct FPSCameraSnapshot {
    let position: SIMD3<Float>
    let yaw: Float
    let pitch: Float
    let fieldOfView: Float
}

/// Renderer-neutral state for one enemy, emitted after each simulation frame.
struct EnemyRenderSnapshot {
    let id: Int
    let position: SIMD3<Float>
    let yaw: Float
    let speed: Float
    let aiming: Bool
    let visible: Bool
    let dead: Bool
}
