import Combine
import RealityKit
import UIKit

/// Main-thread cache for immutable RealityKit geometry, PBR materials and textures.
/// Entities remain per-instance; expensive GPU resources are loaded once before the scene is created.
@MainActor
enum RealityKitResourceCache {
    private final class PendingTextureLoad {
        var cancellable: AnyCancellable?
    }

    private static var textures: [String: TextureResource] = [:]
    private static var pendingTextureLoads: [UUID: PendingTextureLoad] = [:]

    static let arenaGround = MeshResource.generatePlane(width: 30, depth: 50)
    static let arenaStoneCover = MeshResource.generateBox(size: SIMD3<Float>(6.8, 4.4, 6.6), cornerRadius: 0.025)
    static let arenaStoneTrim = MeshResource.generateBox(size: SIMD3<Float>(7.0, 0.16, 6.8), cornerRadius: 0.025)
    static let arenaWoodCover = MeshResource.generateBox(size: SIMD3<Float>(1.25, 1.2, 1.15), cornerRadius: 0.025)
    static let arenaPlasterWall = MeshResource.generateBox(size: SIMD3<Float>(3.6, 2.6, 0.35), cornerRadius: 0.025)
    static let arenaCenterBarrier = MeshResource.generateBox(size: SIMD3<Float>(2.8, 1.75, 0.42), cornerRadius: 0.025)
    static let arenaWoodCrateLarge = MeshResource.generateBox(size: SIMD3<Float>(1.5, 1.12, 0.9), cornerRadius: 0.025)
    static let arenaWoodCrateSmall = MeshResource.generateBox(size: SIMD3<Float>(1.15, 1.05, 1.15), cornerRadius: 0.025)
    static let arenaWoodCrateLong = MeshResource.generateBox(size: SIMD3<Float>(1.7, 1.05, 0.7), cornerRadius: 0.025)

    static let weaponSupportArm = MeshResource.generateBox(size: SIMD3<Float>(0.13, 0.13, 0.48))
    static let weaponRifleBody = MeshResource.generateBox(size: SIMD3<Float>(0.11, 0.10, 0.54))
    static let weaponHandguard = MeshResource.generateBox(size: SIMD3<Float>(0.13, 0.085, 0.31))
    static let weaponBarrel = MeshResource.generateBox(size: SIMD3<Float>(0.035, 0.035, 0.35))
    static let weaponStock = MeshResource.generateBox(size: SIMD3<Float>(0.09, 0.12, 0.25))
    static let weaponMagazine = MeshResource.generateBox(size: SIMD3<Float>(0.075, 0.22, 0.12))
    static let weaponSight = MeshResource.generateBox(size: SIMD3<Float>(0.055, 0.055, 0.09))
    static let weaponPistolSlide = MeshResource.generateBox(size: SIMD3<Float>(0.10, 0.075, 0.25))
    static let weaponPistolGrip = MeshResource.generateBox(size: SIMD3<Float>(0.085, 0.18, 0.10))
    static let weaponKnifeHandle = MeshResource.generateBox(size: SIMD3<Float>(0.055, 0.055, 0.20))
    static let weaponKnifeBlade = MeshResource.generateBox(size: SIMD3<Float>(0.035, 0.018, 0.29))

    static let enemyBody = MeshResource.generateBox(size: SIMD3<Float>(0.48, 0.72, 0.28))
    static let enemyHead = MeshResource.generateSphere(radius: 0.145)
    static let enemyArm = MeshResource.generateBox(size: SIMD3<Float>(0.14, 0.48, 0.14))
    static let enemyLeg = MeshResource.generateBox(size: SIMD3<Float>(0.17, 0.58, 0.19))
    static let enemyBodyHitbox = MeshResource.generateBox(size: SIMD3<Float>(0.46, 0.92, 0.46))
    static let enemyHeadHitbox = MeshResource.generateSphere(radius: 0.145)

    static let weaponReceiver = SimpleMaterial(color: UIColor(red: 0.12, green: 0.14, blue: 0.13, alpha: 1), roughness: 0.48, isMetallic: true)
    static let weaponPolymer = SimpleMaterial(color: UIColor(red: 0.055, green: 0.065, blue: 0.06, alpha: 1), roughness: 0.72, isMetallic: false)
    static let weaponMetal = SimpleMaterial(color: UIColor(red: 0.34, green: 0.36, blue: 0.34, alpha: 1), roughness: 0.38, isMetallic: true)

    static private(set) var stone = makePBR(color: UIColor(red: 0.43, green: 0.43, blue: 0.41, alpha: 1), roughness: 0.91)
    static private(set) var plaster = makePBR(color: UIColor(red: 0.49, green: 0.45, blue: 0.38, alpha: 1), roughness: 0.93)
    static private(set) var wood = makePBR(color: UIColor(red: 0.34, green: 0.25, blue: 0.17, alpha: 1), roughness: 0.87)
    static private(set) var trim = makePBR(color: UIColor(red: 0.72, green: 0.61, blue: 0.46, alpha: 1), roughness: 0.86)
    static private(set) var ground = makePBR(
        color: UIColor(red: 0.58, green: 0.46, blue: 0.30, alpha: 1),
        roughness: 0.95,
        metallic: 0
    )

    static let enemyFallbackMaterial = SimpleMaterial(
        color: UIColor(red: 0.25, green: 0.29, blue: 0.16, alpha: 1),
        roughness: 0.85,
        isMetallic: false
    )
    static let enemyBodyMaterial = SimpleMaterial(color: UIColor(red: 0.16, green: 0.22, blue: 0.20, alpha: 1), roughness: 0.88, isMetallic: false)
    static let enemyGearMaterial = SimpleMaterial(color: UIColor(red: 0.30, green: 0.28, blue: 0.22, alpha: 1), roughness: 0.82, isMetallic: false)
    static let enemySkinMaterial = SimpleMaterial(color: UIColor(red: 0.43, green: 0.34, blue: 0.27, alpha: 1), roughness: 0.9, isMetallic: false)
    static let invisibleMaterial = SimpleMaterial(color: .clear, roughness: 1, isMetallic: false)

    /// Loads bundled PBR maps through RealityKit's asynchronous resource pipeline.
    /// Missing maps retain a safe material fallback rather than blocking the match.
    static func prewarm() async {
        async let concreteColor = loadTexture("Concrete012_Color")
        async let concreteNormal = loadTexture("Concrete012_NormalGL")
        async let concreteRoughness = loadTexture("Concrete012_Roughness")
        async let woodColor = loadTexture("Wood002_Color")
        async let woodNormal = loadTexture("Wood002_NormalGL")
        async let woodRoughness = loadTexture("Wood002_Roughness")
        async let plasterColor = loadTexture("Plaster002_Color")
        async let plasterNormal = loadTexture("Plaster002_NormalGL")
        async let plasterRoughness = loadTexture("Plaster002_Roughness")
        async let pavingColor = loadTexture("PavingStones152_1K-JPG_Color")
        async let pavingNormal = loadTexture("PavingStones152_1K-JPG_NormalGL")
        async let pavingRoughness = loadTexture("PavingStones152_1K-JPG_Roughness")

        let maps = await (
            concreteColor, concreteNormal, concreteRoughness,
            woodColor, woodNormal, woodRoughness,
            plasterColor, plasterNormal, plasterRoughness,
            pavingColor, pavingNormal, pavingRoughness
        )

        stone = makePBR(
            color: UIColor(red: 0.43, green: 0.43, blue: 0.41, alpha: 1),
            colorMap: maps.0, normalMap: maps.1, roughnessMap: maps.2, roughness: 0.91
        )
        wood = makePBR(
            color: UIColor(red: 0.34, green: 0.25, blue: 0.17, alpha: 1),
            colorMap: maps.3, normalMap: maps.4, roughnessMap: maps.5, roughness: 0.87
        )
        plaster = makePBR(
            color: UIColor(red: 0.49, green: 0.45, blue: 0.38, alpha: 1),
            colorMap: maps.6, normalMap: maps.7, roughnessMap: maps.8, roughness: 0.93
        )
        ground = makePBR(
            color: UIColor(red: 0.58, green: 0.46, blue: 0.30, alpha: 1),
            colorMap: maps.9, normalMap: maps.10, roughnessMap: maps.11, roughness: 0.95,
            metallic: 0
        )
        trim = makePBR(
            color: UIColor(red: 0.72, green: 0.61, blue: 0.46, alpha: 1),
            colorMap: maps.0, normalMap: maps.1, roughnessMap: maps.2, roughness: 0.86
        )

        // Touch shared meshes/materials before the render loop begins.
        _ = arenaGround
        _ = arenaStoneCover
        _ = arenaStoneTrim
        _ = arenaWoodCover
        _ = arenaPlasterWall
        _ = arenaCenterBarrier
        _ = arenaWoodCrateLarge
        _ = arenaWoodCrateSmall
        _ = arenaWoodCrateLong
        _ = weaponSupportArm
        _ = weaponRifleBody
        _ = weaponHandguard
        _ = weaponBarrel
        _ = weaponStock
        _ = weaponMagazine
        _ = weaponSight
        _ = weaponPistolSlide
        _ = weaponPistolGrip
        _ = weaponKnifeHandle
        _ = weaponKnifeBlade
        _ = weaponReceiver
        _ = weaponPolymer
        _ = weaponMetal
        _ = enemyBody
        _ = enemyHead
        _ = enemyArm
        _ = enemyLeg
        _ = enemyBodyHitbox
        _ = enemyHeadHitbox
        _ = stone
        _ = plaster
        _ = wood
        _ = trim
        _ = ground
        _ = enemyFallbackMaterial
        _ = enemyBodyMaterial
        _ = enemyGearMaterial
        _ = enemySkinMaterial
        _ = invisibleMaterial
    }

    private static func loadTexture(_ name: String) async -> TextureResource? {
        if let cached = textures[name] { return cached }

        let url = Bundle.main.url(forResource: name, withExtension: "jpg", subdirectory: "Textures")
            ?? Bundle.main.url(forResource: name, withExtension: "jpg", subdirectory: "Models")
            ?? Bundle.main.url(forResource: name, withExtension: "jpg")
        guard let url else {
            print("NEXUS STRIKE: texture not found: \(name).jpg")
            return nil
        }

        let loadID = UUID()
        return await withCheckedContinuation { continuation in
            let pending = PendingTextureLoad()
            pendingTextureLoads[loadID] = pending
            pending.cancellable = TextureResource.loadAsync(contentsOf: url, withName: name).sink(
                receiveCompletion: { completion in
                    if case .failure(let error) = completion {
                        Task { @MainActor in
                            pendingTextureLoads.removeValue(forKey: loadID)
                            print("NEXUS STRIKE: texture load failed for \(name): \(error)")
                            continuation.resume(returning: nil)
                        }
                    }
                },
                receiveValue: { texture in
                    Task { @MainActor in
                        textures[name] = texture
                        pendingTextureLoads.removeValue(forKey: loadID)
                        continuation.resume(returning: texture)
                    }
                }
            )
        }
    }

    private static func makePBR(
        color: UIColor,
        colorMap: TextureResource? = nil,
        normalMap: TextureResource? = nil,
        roughnessMap: TextureResource? = nil,
        roughness: Float,
        metallic: Float = 0
    ) -> PhysicallyBasedMaterial {
        var material = PhysicallyBasedMaterial()
        let colorTexture = colorMap.map { MaterialParameters.Texture($0) }
        material.baseColor = PhysicallyBasedMaterial.BaseColor(tint: color, texture: colorTexture)
        if let normalMap {
            material.normal = PhysicallyBasedMaterial.Normal(texture: MaterialParameters.Texture(normalMap))
        }
        let roughnessTexture = roughnessMap.map { MaterialParameters.Texture($0) }
        material.roughness = PhysicallyBasedMaterial.Roughness(scale: roughness, texture: roughnessTexture)
        material.metallic = .init(floatLiteral: metallic)
        return material
    }
}
