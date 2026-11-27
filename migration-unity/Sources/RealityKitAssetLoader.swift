import Combine
import Foundation
import RealityKit

/// Procedural-first asset policy. Weapon visuals are generated in RealityKit so
/// missing or incompatible USDZ materials cannot produce the magenta weapon bug.
@MainActor
enum RealityKitAssetLoader {
    static func preloadLobbyOperator() async {
        _ = RealityKitProceduralSoldierRig()
        print("NEXUS STRIKE: procedural lobby operator geometry prepared")
    }

    static func loadEnemySoldierTemplate() async -> Entity? {
        print("NEXUS STRIKE: imported enemy model disabled; procedural soldier active")
        return nil
    }

    static func preloadLobbyRifle() async {
        _ = RealityKitJointWeaponAttachment.makeFallbackRifle()
    }

    static func loadWeaponModels() async -> [String: Entity] {
        [:]
    }

    static func makeAssaultRifleInstance() async -> Entity? {
        nil
    }
}
