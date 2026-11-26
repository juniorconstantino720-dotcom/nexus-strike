import RealityKit
import UIKit
import simd

/// Complete RealityKit presentation layer for the arena, player camera, weapons and combat actors.
@MainActor
final class RealityKitSceneHost {
    let view: ARView
    let worldAnchor: AnchorEntity
    private let cameraEntity = PerspectiveCamera()
    private var combatActors: [Int: RealityKitCombatActor] = [:]
    private var weaponTemplates: [String: Entity]
    private var enemySoldierTemplate: Entity?
    private var weaponRig: RealityKitWeaponRig?

    private var stone = RealityKitResourceCache.stone
    private var plaster = RealityKitResourceCache.plaster
    private var wood = RealityKitResourceCache.wood
    private var trim = RealityKitResourceCache.trim

    init(
        frame: CGRect = .zero,
        weaponTemplates: [String: Entity] = [:]
    ) {
        self.weaponTemplates = weaponTemplates
        view = ARView(
            frame: frame,
            cameraMode: .nonAR,
            automaticallyConfigureSession: false
        )
        worldAnchor = AnchorEntity(world: .zero)
        view.scene.addAnchor(worldAnchor)
        configureEnvironment()
        cameraEntity.camera = PerspectiveCameraComponent(near: 0.05, far: 150, fieldOfViewInDegrees: 70)
        worldAnchor.addChild(cameraEntity)
        setPlayerCamera(position: SIMD3<Float>(0, 1.68, 8.4), yaw: 0, pitch: 0, fieldOfView: 70)
    }

    func refreshMaterialsFromCache() {
        stone = RealityKitResourceCache.stone
        plaster = RealityKitResourceCache.plaster
        wood = RealityKitResourceCache.wood
        trim = RealityKitResourceCache.trim
    }

    func setWeaponTemplates(_ templates: [String: Entity]) {
        weaponTemplates = templates
    }

    /// Creates or updates the RealityKit visual for one authoritative gameplay enemy.
    func synchronizeEnemy(
        id: Int,
        position: SIMD3<Float>,
        yaw: Float,
        speed: Float,
        aiming: Bool,
        deltaTime: Float,
        visible: Bool,
        dead: Bool
    ) {
        let actor: RealityKitCombatActor
        if let existing = combatActors[id] {
            actor = existing
        } else {
            actor = RealityKitCombatActor(weaponTemplate: weaponTemplates["assault-rifle"], soldierTemplate: enemySoldierTemplate)
            combatActors[id] = actor
            worldAnchor.addChild(actor.root)
        }
        if !dead { actor.setAlive() }
        actor.synchronize(position: position, yaw: yaw, speed: speed, aiming: aiming, deltaTime: deltaTime)
        actor.setVisible(visible)
        if dead { actor.setDead() }
    }

    func removeEnemy(id: Int) {
        combatActors[id]?.setVisible(false)
    }

    func synchronizeEnemies(_ snapshots: [EnemyRenderSnapshot], deltaTime: Float) {
        let activeIDs = Set(snapshots.map(\.id))
        for (id, actor) in combatActors where !activeIDs.contains(id) {
            actor.setVisible(false)
        }
        for snapshot in snapshots {
            synchronizeEnemy(
                id: snapshot.id,
                position: snapshot.position,
                yaw: snapshot.yaw,
                speed: snapshot.speed,
                aiming: snapshot.aiming,
                deltaTime: deltaTime,
                visible: snapshot.visible,
                dead: snapshot.dead
            )
        }
    }

    func synchronizeCamera(from snapshot: FPSCameraSnapshot) {
        setPlayerCamera(
            position: snapshot.position,
            yaw: snapshot.yaw,
            pitch: snapshot.pitch,
            fieldOfView: snapshot.fieldOfView
        )
    }

    func synchronizeWeapon(
        deltaTime: Float,
        moving: Bool,
        aiming: Bool,
        crouched: Bool,
        dead: Bool,
        reloadProgress: Float,
        selectedSlot: Int,
        fired: Bool
    ) {
        guard let weaponRig else { return }
        if selectedSlot != weaponSlot { weaponSlot = selectedSlot; weaponRig.setWeaponSlot(selectedSlot) }
        if fired { weaponRig.kick() }
        weaponRig.update(
            deltaTime: deltaTime,
            moving: moving,
            aiming: aiming,
            crouched: crouched,
            dead: dead,
            reload: reloadProgress
        )
    }

    private var weaponSlot = 0

    /// Mirrors the existing FPS camera convention: forward is negative Z at yaw zero.
    func setPlayerCamera(position: SIMD3<Float>, yaw: Float, pitch: Float, fieldOfView: Float) {
        let rotation = simd_quatf(angle: yaw, axis: SIMD3<Float>(0, 1, 0))
            * simd_quatf(angle: pitch, axis: SIMD3<Float>(1, 0, 0))
        cameraEntity.transform = Transform(
            scale: .one,
            rotation: rotation,
            translation: position
        )
        cameraEntity.camera.fieldOfViewInDegrees = fieldOfView
    }

    private func configureEnvironment() {
        view.environment.background = .color(UIColor(red: 0.39, green: 0.48, blue: 0.54, alpha: 1))

        // The arena already uses a warm directional sun with real-time shadows.
        // Keep a single shadow-casting key light to avoid duplicate shadow passes.
        let sun = DirectionalLight()
        sun.light.color = UIColor(red: 0.98, green: 0.94, blue: 0.86, alpha: 1)
        sun.light.intensity = 700
        sun.shadow = DirectionalLightComponent.Shadow()
        sun.orientation = simd_quatf(angle: -0.9, axis: SIMD3<Float>(1, 0, 0))
            * simd_quatf(angle: -0.55, axis: SIMD3<Float>(0, 1, 0))
        worldAnchor.addChild(sun)

        let fill = PointLight()
        fill.light.color = UIColor(red: 0.78, green: 0.80, blue: 0.82, alpha: 1)
        fill.light.intensity = 110
        fill.light.attenuationRadius = 45
        fill.position = SIMD3<Float>(0, 8, 0)
        worldAnchor.addChild(fill)
    }

    /// Builds visible geometry in small batches, yielding to the main actor between batches.
    func prepare(initialEnemies: [EnemyRenderSnapshot]) async {
        await buildArenaStaggered()
        guard !Task.isCancelled else { return }
        enemySoldierTemplate = await RealityKitAssetLoader.loadEnemySoldierTemplate()
        guard !Task.isCancelled else { return }

        await staggeredPause()
        let rig = RealityKitWeaponRig(importedWeapons: weaponTemplates)
        weaponRig = rig
        cameraEntity.addChild(rig.root)

        for snapshot in initialEnemies {
            guard !Task.isCancelled else { return }
            let actor = RealityKitCombatActor(weaponTemplate: weaponTemplates["assault-rifle"], soldierTemplate: enemySoldierTemplate)
            combatActors[snapshot.id] = actor
            worldAnchor.addChild(actor.root)
            actor.synchronize(
                position: snapshot.position,
                yaw: snapshot.yaw,
                speed: snapshot.speed,
                aiming: snapshot.aiming,
                deltaTime: 1.0 / 60.0
            )
            actor.setVisible(snapshot.visible)
            if snapshot.dead { actor.setDead() }
            await staggeredPause()
        }
    }

    private func staggeredPause() async {
        try? await Task.sleep(for: .milliseconds(30))
    }

    private func buildArenaStaggered() async {
        let ground = ModelEntity(
            mesh: RealityKitResourceCache.arenaGround,
            materials: [RealityKitResourceCache.ground]
        )
        ground.position = SIMD3<Float>(0, -0.02, -5)
        ground.name = "arenaGround"
        worldAnchor.addChild(ground)
        await staggeredPause()

        for side in [-1.0, 1.0] {
            for index in 0..<5 {
                let z = Float(-17 + index * 9)
                let x = Float(side) * 8.2
                addBox(size: SIMD3<Float>(6.8, 4.4, 6.6),
                       position: SIMD3<Float>(x, 2.15, z),
                       material: stone,
                       name: "stoneCover")
                addBox(size: SIMD3<Float>(7.0, 0.16, 6.8),
                       position: SIMD3<Float>(x, 4.42, z),
                       material: trim,
                       name: "stoneTrim")
                await staggeredPause()
            }
        }

        for index in 0..<8 {
            let x: Float = index.isMultiple(of: 2) ? -3.15 : 3.15
            addBox(size: SIMD3<Float>(1.25, 1.2, 1.15),
                   position: SIMD3<Float>(x, 0.6, Float(-15 + index * 4)),
                   material: wood,
                   name: "woodCover")
            if index.isMultiple(of: 2) { await staggeredPause() }
        }

        for index in 0..<3 {
            let x: Float = index.isMultiple(of: 2) ? -11.2 : 11.2
            addBox(size: SIMD3<Float>(3.6, 2.6, 0.35),
                   position: SIMD3<Float>(x, 1.3, Float(-8 - index * 12)),
                   material: plaster,
                   name: "plasterWall")
            await staggeredPause()
        }

        addBox(size: SIMD3<Float>(2.8, 1.75, 0.42),
               position: SIMD3<Float>(0, 0.88, -5.4),
               material: plaster,
               name: "centerBarrier")
        await staggeredPause()
        addBox(size: SIMD3<Float>(1.5, 1.12, 0.9),
               position: SIMD3<Float>(0.2, 0.56, 3.1),
               material: wood,
               name: "woodCrate")
        await staggeredPause()
        addBox(size: SIMD3<Float>(1.15, 1.05, 1.15),
               position: SIMD3<Float>(-2.15, 0.52, -0.6),
               material: wood,
               name: "woodCrate")
        await staggeredPause()
        addBox(size: SIMD3<Float>(1.7, 1.05, 0.7),
               position: SIMD3<Float>(2.3, 0.52, -8.6),
               material: wood,
               name: "woodCrate")
    }

    private func addBox(
        size: SIMD3<Float>,
        position: SIMD3<Float>,
        material: PhysicallyBasedMaterial,
        name: String
    ) {
        let mesh: MeshResource
        switch name {
        case "stoneCover": mesh = RealityKitResourceCache.arenaStoneCover
        case "stoneTrim": mesh = RealityKitResourceCache.arenaStoneTrim
        case "woodCover": mesh = RealityKitResourceCache.arenaWoodCover
        case "plasterWall": mesh = RealityKitResourceCache.arenaPlasterWall
        case "centerBarrier": mesh = RealityKitResourceCache.arenaCenterBarrier
        case "woodCrate" where size.x == 1.5: mesh = RealityKitResourceCache.arenaWoodCrateLarge
        case "woodCrate" where size.x == 1.15: mesh = RealityKitResourceCache.arenaWoodCrateSmall
        case "woodCrate": mesh = RealityKitResourceCache.arenaWoodCrateLong
        default: mesh = .generateBox(size: size, cornerRadius: 0.025)
        }
        let entity = ModelEntity(mesh: mesh, materials: [material])
        entity.position = position
        entity.name = name
        worldAnchor.addChild(entity)
    }
}
