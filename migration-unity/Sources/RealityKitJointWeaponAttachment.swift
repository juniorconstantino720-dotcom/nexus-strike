import UIKit
import RealityKit
import simd

/// Attaches a weapon to a named humanoid joint in an imported, skinned RealityKit model.
@MainActor
final class RealityKitJointWeaponAttachment {
    private weak var skinnedModel: ModelEntity?
    private weak var entityBone: Entity?
    private let jointAnchor = Entity()
    private let weapon: Entity
    private var jointIndex: Int?

    static let rifleOffset = Transform(
        scale: SIMD3<Float>(repeating: 0.72),
        rotation: simd_quatf(angle: 0.08, axis: SIMD3<Float>(0, 1, 0)),
        translation: SIMD3<Float>(0.015, -0.018, -0.055)
    )

    /// Detailed native-geometry rifle; no imported textures or USDZ materials.
    static func makeFallbackRifle() -> Entity {
        let rifle = Entity()
        rifle.name = "nexusProceduralAssaultRifle"
        let dark = SimpleMaterial(color: UIColor(red: 0.035, green: 0.045, blue: 0.04, alpha: 1), roughness: 0.78, isMetallic: false)
        let metal = SimpleMaterial(color: UIColor(red: 0.31, green: 0.34, blue: 0.33, alpha: 1), roughness: 0.32, isMetallic: true)
        let receiver = SimpleMaterial(color: UIColor(red: 0.105, green: 0.12, blue: 0.115, alpha: 1), roughness: 0.43, isMetallic: true)
        func box(_ name: String, _ size: SIMD3<Float>, _ pos: SIMD3<Float>, _ mat: SimpleMaterial, _ radius: Float = 0.008) {
            let e = ModelEntity(mesh: .generateBox(size: size, cornerRadius: radius), materials: [mat])
            e.name = name; e.position = pos; rifle.addChild(e)
        }
        func cylinder(_ name: String, _ radius: Float, _ length: Float, _ pos: SIMD3<Float>) {
            let e = ModelEntity(mesh: .generateCylinder(height: length, radius: radius), materials: [metal])
            e.name = name; e.position = pos
            e.orientation = simd_quatf(angle: .pi / 2, axis: SIMD3<Float>(1, 0, 0))
            rifle.addChild(e)
        }
        box("receiver", SIMD3<Float>(0.12,0.105,0.48), SIMD3<Float>(0,0,0), receiver, 0.018)
        box("upperReceiver", SIMD3<Float>(0.12,0.035,0.40), SIMD3<Float>(0,0.065,-0.02), metal)
        box("ejectionPort", SIMD3<Float>(0.006,0.025,0.12), SIMD3<Float>(0.062,0.01,-0.02), dark)
        box("handguard", SIMD3<Float>(0.135,0.095,0.34), SIMD3<Float>(0,0.005,-0.36), dark, 0.015)
        box("sideRailLeft", SIMD3<Float>(0.018,0.025,0.28), SIMD3<Float>(-0.075,0.005,-0.36), metal)
        box("sideRailRight", SIMD3<Float>(0.018,0.025,0.28), SIMD3<Float>(0.075,0.005,-0.36), metal)
        cylinder("barrel", 0.018, 0.38, SIMD3<Float>(0,0.018,-0.70))
        cylinder("muzzleBrake", 0.027, 0.075, SIMD3<Float>(0,0.018,-0.91))
        box("topPicatinnyRail", SIMD3<Float>(0.045,0.018,0.48), SIMD3<Float>(0,0.095,-0.13), metal, 0.003)
        box("opticMount", SIMD3<Float>(0.07,0.035,0.10), SIMD3<Float>(0,0.13,-0.19), dark)
        box("redDotOptic", SIMD3<Float>(0.065,0.075,0.085), SIMD3<Float>(0,0.18,-0.19), receiver)
        box("frontSight", SIMD3<Float>(0.025,0.06,0.025), SIMD3<Float>(0,0.13,-0.48), metal)
        box("rearSight", SIMD3<Float>(0.04,0.045,0.03), SIMD3<Float>(0,0.13,0.13), dark)
        box("magazineNeck", SIMD3<Float>(0.075,0.06,0.10), SIMD3<Float>(0,-0.09,0.04), metal)
        box("magazine", SIMD3<Float>(0.085,0.22,0.13), SIMD3<Float>(0,-0.205,0.055), dark, 0.014)
        box("magazineBase", SIMD3<Float>(0.09,0.025,0.14), SIMD3<Float>(0,-0.325,0.055), receiver)
        box("pistolGrip", SIMD3<Float>(0.085,0.18,0.11), SIMD3<Float>(0,-0.12,0.235), dark, 0.014)
        box("trigger", SIMD3<Float>(0.018,0.055,0.018), SIMD3<Float>(0,-0.065,0.16), metal)
        box("triggerGuard", SIMD3<Float>(0.07,0.012,0.10), SIMD3<Float>(0,-0.095,0.155), metal)
        box("bufferTube", SIMD3<Float>(0.07,0.07,0.20), SIMD3<Float>(0,0,0.31), metal)
        box("stock", SIMD3<Float>(0.105,0.13,0.28), SIMD3<Float>(0,-0.005,0.48), dark, 0.018)
        box("cheekRest", SIMD3<Float>(0.11,0.035,0.18), SIMD3<Float>(0,0.075,0.47), receiver)
        box("buttPad", SIMD3<Float>(0.11,0.12,0.035), SIMD3<Float>(0,-0.005,0.625), dark)
        box("selector", SIMD3<Float>(0.018,0.035,0.06), SIMD3<Float>(0.066,0.005,0.12), metal)
        return rifle
    }

    init?(weapon: Entity, character: Entity, localOffset: Transform? = nil) {
        self.weapon = weapon
        weapon.name = "nexusAssaultRifle"
        weapon.transform = localOffset ?? Self.rifleOffset

        // Some imported scenes expose named bone nodes as ordinary child Entities.
        // Prefer a real hand node when one exists; otherwise use ModelEntity joint data.
        if let bone = Self.findRightHandEntity(in: character) {
            entityBone = bone
            bone.addChild(weapon)
            print("NEXUS STRIKE: rifle attached to hierarchy bone '\(bone.name)'")
            return
        }

        if let match = Self.findRightHandJoint(in: character) {
            skinnedModel = match.model
            jointIndex = match.index
            jointAnchor.name = "rightHandWeaponAnchor"
            match.model.addChild(jointAnchor)
            jointAnchor.addChild(weapon)
            update()
            print("NEXUS STRIKE: rifle attached to skeletal joint '\(match.name)' (index \(match.index))")
            return
        }

        print("NEXUS STRIKE: RightHand joint not found; printing available rig names")
        Self.debugPrintJointNames(in: character)
        return nil
    }

    /// Call after RealityKit evaluates the current skeletal animation pose.
    /// jointTransforms are indexed in the same order as ModelEntity.jointNames.
    func update() {
        guard entityBone == nil,
              let skinnedModel,
              let jointIndex,
              skinnedModel.jointTransforms.indices.contains(jointIndex) else {
            return
        }
        jointAnchor.transform = skinnedModel.jointTransforms[jointIndex]
    }

    /// Prints both the Entity hierarchy and exact skinned-joint names/indices.
    static func debugPrintJointNames(in root: Entity) {
        print("NEXUS STRIKE: ----- CHARACTER ENTITY / SKELETON DUMP -----")
        dumpHierarchy(root, prefix: "")
        print("NEXUS STRIKE: ----- END SKELETON DUMP -----")
    }

    private static func dumpHierarchy(_ entity: Entity, prefix: String) {
        let name = entity.name.isEmpty ? String(describing: type(of: entity)) : entity.name
        let path = prefix.isEmpty ? name : prefix + "/" + name
        print("NEXUS STRIKE: entity \(path)")

        if let model = entity as? ModelEntity {
            for (index, jointName) in model.jointNames.enumerated() {
                print("NEXUS STRIKE: joint[\(index)] \(jointName)")
            }
        }

        for child in entity.children {
            dumpHierarchy(child, prefix: path)
        }
    }

    private static func findRightHandEntity(in root: Entity) -> Entity? {
        var matches: [(entity: Entity, score: Int)] = []
        collectEntityBones(root, into: &matches)
        return matches.sorted { $0.score < $1.score }.first?.entity
    }

    private static func collectEntityBones(_ entity: Entity, into matches: inout [(entity: Entity, score: Int)]) {
        if let score = rightHandScore(entity.name) {
            matches.append((entity, score))
        }
        for child in entity.children {
            collectEntityBones(child, into: &matches)
        }
    }

    private static func findRightHandJoint(in root: Entity) -> (model: ModelEntity, index: Int, name: String)? {
        var matches: [(model: ModelEntity, index: Int, name: String, score: Int)] = []
        collectJointMatches(root, into: &matches)
        guard let best = matches.min(by: { $0.score < $1.score }) else { return nil }
        return (best.model, best.index, best.name)
    }

    private static func collectJointMatches(
        _ entity: Entity,
        into matches: inout [(model: ModelEntity, index: Int, name: String, score: Int)]
    ) {
        if let model = entity as? ModelEntity {
            for (index, name) in model.jointNames.enumerated() {
                if let score = rightHandScore(name) {
                    // jointTransforms may not be populated until the model enters a scene.
                    // Keep the name/index now; update() retries the transform every frame.
                    matches.append((model, index, name, score))
                }
            }
        }
        for child in entity.children {
            collectJointMatches(child, into: &matches)
        }
    }

    private static func rightHandScore(_ rawName: String) -> Int? {
        let leaf = rawName.split(separator: "/").last.map(String.init) ?? rawName
        var name = String(leaf.lowercased().filter { $0.isLetter || $0.isNumber })
        if name.hasPrefix("mixamorig") {
            name.removeFirst("mixamorig".count)
        }
        if name.hasSuffix("joint") {
            name.removeLast("joint".count)
        }

        switch name {
        case "righthand": return 0
        case "righthandend": return 1
        case "handright": return 2
        case "handr": return 3
        default:
            if name.hasSuffix("righthand") { return 4 }
            if name.contains("righthand") { return 5 }
            return nil
        }
    }
}
