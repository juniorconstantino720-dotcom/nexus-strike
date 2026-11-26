import RealityKit
import UIKit
import simd

/// First-person weapon presentation. Imported USDZ assets are preferred; cached
/// procedural geometry remains a safe fallback. Ammo and reload remain gameplay-owned.
@MainActor
final class RealityKitWeaponRig {
    let root = Entity()
    private let rifle = Entity()
    private let pistol = Entity()
    private let knife = Entity()
    private let importedRifle: Entity?
    private let importedPistol: Entity?
    private let importedKnife: Entity?
    private let supportArm = ModelEntity(mesh: RealityKitResourceCache.weaponSupportArm)
    private let receiver = RealityKitResourceCache.weaponReceiver
    private let polymer = RealityKitResourceCache.weaponPolymer
    private let metal = RealityKitResourceCache.weaponMetal
    private var recoil: Float = 0
    private var bob: Float = 0
    private var selectedSlot = 0
    private var muzzleFlashRemaining: Float = 0
    private let muzzleFlash: ModelEntity = {
        let mesh: MeshResource
        if #available(iOS 18.0, *) {
            mesh = .generateCone(height: 0.24, radius: 0.075)
        } else {
            // iOS 16 fallback: a compact box approximates the muzzle-flash volume.
            mesh = .generateBox(size: SIMD3<Float>(0.15, 0.15, 0.24))
        }
        let material = SimpleMaterial(
            color: UIColor(red: 1.0, green: 0.58, blue: 0.16, alpha: 0.92),
            roughness: 0.2,
            isMetallic: false
        )
        return ModelEntity(mesh: mesh, materials: [material])
    }()
    private let muzzleFlashCore = ModelEntity(
        mesh: .generateSphere(radius: 0.045),
        materials: [SimpleMaterial(
            color: UIColor(red: 1.0, green: 0.88, blue: 0.48, alpha: 1),
            roughness: 0.15,
            isMetallic: false
        )]
    )

    init(importedWeapons: [String: Entity] = [:]) {
        importedRifle = importedWeapons["assault-rifle"]?.clone(recursive: true)
        importedPistol = importedWeapons["pistol"]?.clone(recursive: true)
        importedKnife = importedWeapons["combat-knife"]?.clone(recursive: true)
        root.name = "realityKitFirstPersonWeapon"
        buildRifle()
        buildPistol()
        buildKnife()
        muzzleFlash.name = "weaponMuzzleFlash"
        muzzleFlash.orientation = simd_quatf(angle: -.pi / 2, axis: SIMD3<Float>(1, 0, 0))
        muzzleFlash.position = SIMD3<Float>(0.22, -0.14, -1.02)
        muzzleFlash.isEnabled = false
        muzzleFlashCore.name = "weaponMuzzleFlashCore"
        muzzleFlashCore.position = SIMD3<Float>(0.22, -0.14, -1.02)
        muzzleFlashCore.isEnabled = false
        root.addChild(muzzleFlash)
        root.addChild(muzzleFlashCore)
        supportArm.model?.materials = [polymer]
        supportArm.position = SIMD3<Float>(-0.12, -0.18, -0.39)
        supportArm.orientation = simd_quatf(angle: -0.18, axis: SIMD3<Float>(0, 0, 1))
        root.addChild(supportArm)
        setWeaponSlot(0)
    }

    func setWeaponSlot(_ slot: Int) {
        selectedSlot = max(0, min(2, slot))
        rifle.isEnabled = selectedSlot == 0 && importedRifle == nil
        importedRifle?.isEnabled = selectedSlot == 0
        pistol.isEnabled = selectedSlot == 1 && importedPistol == nil
        importedPistol?.isEnabled = selectedSlot == 1
        knife.isEnabled = selectedSlot == 2 && importedKnife == nil
        importedKnife?.isEnabled = selectedSlot == 2
        supportArm.isEnabled = selectedSlot == 0
    }

    func kick() {
        recoil = min(1, recoil + 0.62)
        guard selectedSlot != 2 else { return }
        muzzleFlashRemaining = 0.055
        muzzleFlash.isEnabled = true
        muzzleFlashCore.isEnabled = true
    }

    func update(deltaTime: Float, moving: Bool, aiming: Bool, crouched: Bool, dead: Bool, reload: Float) {
        bob += deltaTime * (moving ? 9.5 : 1.4)
        recoil = max(0, recoil - deltaTime * 8.5)
        muzzleFlashRemaining = max(0, muzzleFlashRemaining - deltaTime)
        let flashVisible = muzzleFlashRemaining > 0
        muzzleFlash.isEnabled = flashVisible
        muzzleFlashCore.isEnabled = flashVisible
        var target = SIMD3<Float>(0.22, -0.22, -0.45)
        if aiming { target = SIMD3<Float>(0.02, -0.18, -0.39) }
        if crouched && !aiming { target.y -= 0.04 }
        if dead { target = SIMD3<Float>(0.32, -0.54, -0.34) }
        let sway: Float = moving && !aiming ? 1 : 0
        let reloadTilt = reload >= 0 ? sin(min(1, max(0, reload)) * .pi) : 0
        target.x += sin(bob) * 0.012 * sway
        target.y += abs(cos(bob)) * 0.01 * sway
        target.z += recoil * 0.075
        root.position += (target - root.position) * min(1, deltaTime * 12)
        let pitch = -recoil * 0.14 + reloadTilt * 0.5 + (dead ? 0.8 : 0)
        root.orientation = simd_slerp(root.orientation, simd_quatf(angle: pitch, axis: SIMD3<Float>(1, 0, 0)), min(1, deltaTime * 12))
    }

    private func buildRifle() {
        let body = ModelEntity(mesh: RealityKitResourceCache.weaponRifleBody, materials: [receiver])
        body.position = SIMD3<Float>(0, 0, -0.02)
        rifle.addChild(body)
        let handguard = ModelEntity(mesh: RealityKitResourceCache.weaponHandguard, materials: [polymer])
        handguard.position = SIMD3<Float>(0, 0.005, -0.34)
        rifle.addChild(handguard)
        let barrel = ModelEntity(mesh: RealityKitResourceCache.weaponBarrel, materials: [metal])
        barrel.position = SIMD3<Float>(0, 0.015, -0.65)
        rifle.addChild(barrel)
        let stock = ModelEntity(mesh: RealityKitResourceCache.weaponStock, materials: [polymer])
        stock.position = SIMD3<Float>(0, -0.015, 0.34)
        rifle.addChild(stock)
        let magazine = ModelEntity(mesh: RealityKitResourceCache.weaponMagazine, materials: [polymer])
        magazine.position = SIMD3<Float>(0, -0.15, 0.08)
        magazine.orientation = simd_quatf(angle: -0.12, axis: SIMD3<Float>(1, 0, 0))
        rifle.addChild(magazine)
        let sight = ModelEntity(mesh: RealityKitResourceCache.weaponSight, materials: [metal])
        sight.position = SIMD3<Float>(0, 0.075, -0.04)
        rifle.addChild(sight)
        rifle.position = SIMD3<Float>(0, 0, 0)
        root.addChild(rifle)
        if let importedRifle {
            importedRifle.name = "importedAssaultRifle"
            importedRifle.scale = SIMD3<Float>(repeating: 0.75)
            // Align the imported barrel with the FPS camera's -Z forward axis.
            // Flip only the first-person copy; the lobby's hand-mounted rifle
            // keeps its own independently tuned local transform.
            importedRifle.orientation = simd_quatf(
                angle: .pi,
                axis: SIMD3<Float>(0, 1, 0)
            )
            importedRifle.position = SIMD3<Float>(0, -0.015, -0.12)
            root.addChild(importedRifle)
        }
    }

    private func buildPistol() {
        let slide = ModelEntity(mesh: RealityKitResourceCache.weaponPistolSlide, materials: [receiver])
        pistol.addChild(slide)
        let grip = ModelEntity(mesh: RealityKitResourceCache.weaponPistolGrip, materials: [polymer])
        grip.position = SIMD3<Float>(0, -0.105, 0.055)
        pistol.addChild(grip)
        pistol.position = SIMD3<Float>(0.02, -0.015, -0.12)
        root.addChild(pistol)
        if let importedPistol {
            importedPistol.name = "importedPistol"
            importedPistol.scale = SIMD3<Float>(repeating: 0.55)
            importedPistol.position = SIMD3<Float>(0.02, -0.08, -0.16)
            root.addChild(importedPistol)
        }
    }

    private func buildKnife() {
        let handle = ModelEntity(mesh: RealityKitResourceCache.weaponKnifeHandle, materials: [polymer])
        knife.addChild(handle)
        let blade = ModelEntity(mesh: RealityKitResourceCache.weaponKnifeBlade, materials: [metal])
        blade.position = SIMD3<Float>(0, 0.012, -0.235)
        knife.addChild(blade)
        knife.position = SIMD3<Float>(0.12, -0.16, -0.32)
        root.addChild(knife)
        if let importedKnife {
            importedKnife.name = "importedCombatKnife"
            importedKnife.scale = SIMD3<Float>(repeating: 0.55)
            importedKnife.position = SIMD3<Float>(0.12, -0.16, -0.32)
            root.addChild(importedKnife)
        }
    }
}
