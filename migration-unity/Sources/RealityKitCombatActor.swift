import RealityKit
import UIKit
import simd

/// Uses the Python/Blender-authored EnemySoldier USDZ when bundled; otherwise
/// keeps the fully procedural RealityKit soldier as a safe fallback.
@MainActor
final class RealityKitCombatActor {
    let root: Entity
    let bodyHitbox = Entity()
    let headHitbox = Entity()

    private let proceduralRig: RealityKitProceduralSoldierRig?
    private let importedSoldier: Entity?
    private var weaponAttachment: RealityKitJointWeaponAttachment?
    private var activeClipName = ""
    private var isDead = false

    init(weaponTemplate: Entity? = nil, soldierTemplate: Entity? = nil) {
        root = Entity()
        root.name = soldierTemplate == nil ? "realityKitProceduralEnemy" : "enemySoldierPythonGLB"

        if let soldierTemplate {
            let model = soldierTemplate.clone(recursive: true)
            model.name = "EnemySoldierImportedModel"
            root.addChild(model)
            importedSoldier = model
            proceduralRig = nil
        } else {
            let rig = RealityKitProceduralSoldierRig()
            root.addChild(rig.root)
            importedSoldier = nil
            proceduralRig = rig
        }

        bodyHitbox.name = "enemyBodyHitbox"
        headHitbox.name = "enemyHeadHitbox"
        bodyHitbox.components.set(CollisionComponent(shapes: [.generateCapsule(height: 0.92, radius: 0.23)]))
        headHitbox.components.set(CollisionComponent(shapes: [.generateSphere(radius: 0.145)]))
        bodyHitbox.components.set(PhysicsBodyComponent(mode: .kinematic))
        headHitbox.components.set(PhysicsBodyComponent(mode: .kinematic))
        bodyHitbox.position = SIMD3<Float>(0, 1.00, 0)
        headHitbox.position = SIMD3<Float>(0, 1.70, 0)
        root.addChild(bodyHitbox)
        root.addChild(headHitbox)

        // The imported EnemySoldier already contains its rifle. The optional
        // weapon attachment is only needed by the procedural fallback.
        if soldierTemplate == nil {
            let weapon = weaponTemplate?.clone(recursive: true)
                ?? RealityKitJointWeaponAttachment.makeFallbackRifle()
            if let attachment = RealityKitJointWeaponAttachment(weapon: weapon, character: root) {
                weaponAttachment = attachment
            } else {
                weapon.scale = SIMD3<Float>(repeating: 0.72)
                weapon.position = SIMD3<Float>(0.34, 1.20, -0.28)
                root.addChild(weapon)
            }
        }
    }

    func synchronize(position: SIMD3<Float>, yaw: Float, speed: Float, aiming: Bool, deltaTime: Float) {
        root.position = position
        root.orientation = simd_quatf(angle: yaw, axis: SIMD3<Float>(0, 1, 0))

        if let proceduralRig {
            proceduralRig.update(
                deltaTime: deltaTime,
                speed: isDead ? 0 : speed,
                aiming: isDead ? false : aiming,
                crouched: false,
                dead: isDead
            )
            weaponAttachment?.update()
        } else {
            playImportedAnimation(speed: isDead ? 0 : speed, aiming: isDead ? false : aiming)
        }
    }

    private func playImportedAnimation(speed: Float, aiming: Bool) {
        guard let importedSoldier else { return }
        let desired = isDead ? "idle" : (aiming ? "aim" : (speed > 2.2 ? "run" : (speed > 0.12 ? "walk" : "idle")))

        // USDZ imports often store clips on nested armature/mesh entities,
        // not on the scene root. Collect each clip with its owning entity so
        // RealityKit evaluates the animation against the correct hierarchy.
        var clips: [(owner: Entity, resource: AnimationResource, name: String)] = []
        func collectAnimations(from entity: Entity) {
            for resource in entity.availableAnimations {
                let name = resource.name ?? ""
                clips.append((entity, resource, name))
            }
            for child in entity.children {
                collectAnimations(from: child)
            }
        }
        collectAnimations(from: importedSoldier)

        if let match = clips.first(where: {
            $0.name.localizedCaseInsensitiveContains(desired)
        }) {
            guard desired != activeClipName else { return }
            match.owner.playAnimation(match.resource, transitionDuration: 0.18, startsPaused: false)
            activeClipName = desired
        } else if activeClipName.isEmpty, let first = clips.first {
            first.owner.playAnimation(first.resource, transitionDuration: 0.18, startsPaused: false)
            activeClipName = first.name.isEmpty ? desired : first.name
        }
    }

    func setAlive() {
        isDead = false
        bodyHitbox.isEnabled = true
        headHitbox.isEnabled = true
    }

    func setDead() {
        guard !isDead else { return }
        isDead = true
        bodyHitbox.isEnabled = false
        headHitbox.isEnabled = false
    }

    func setVisible(_ visible: Bool) {
        root.isEnabled = visible
    }
}
