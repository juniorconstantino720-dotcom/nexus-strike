import SwiftUI
import RealityKit
import Combine
import UIKit
import simd

/// Non-AR lobby preview of the same procedural soldier rig used by gameplay enemies.
struct SoldierLobbyPreview: UIViewRepresentable {
    func makeCoordinator() -> Coordinator { Coordinator() }

    func makeUIView(context: Context) -> ARView {
        let view = ARView(frame: .zero, cameraMode: .nonAR, automaticallyConfigureSession: false)
        view.backgroundColor = .clear
        view.environment.background = .color(UIColor(red: 0.035, green: 0.055, blue: 0.07, alpha: 0))

        let anchor = AnchorEntity(world: .zero)
        view.scene.addAnchor(anchor)
        context.coordinator.anchor = anchor

        let platformBaseMesh: MeshResource
        if #available(iOS 18.0, *) {
            platformBaseMesh = .generateCylinder(height: 0.075, radius: 0.72)
        } else {
            platformBaseMesh = .generateBox(size: SIMD3<Float>(1.44, 0.075, 1.44), cornerRadius: 0.12)
        }
        let platformBase = ModelEntity(
            mesh: platformBaseMesh,
            materials: [SimpleMaterial(
                color: UIColor(red: 0.055, green: 0.070, blue: 0.078, alpha: 1),
                roughness: 0.38,
                isMetallic: true
            )]
        )
        platformBase.name = "lobbyOperatorDisplayPlatform"
        platformBase.position = SIMD3<Float>(0, 0.035, 0)
        anchor.addChild(platformBase)

        let platformInsetMesh: MeshResource
        if #available(iOS 18.0, *) {
            platformInsetMesh = .generateCylinder(height: 0.012, radius: 0.64)
        } else {
            platformInsetMesh = .generateBox(size: SIMD3<Float>(1.28, 0.012, 1.28), cornerRadius: 0.10)
        }
        let platformInset = ModelEntity(
            mesh: platformInsetMesh,
            materials: [SimpleMaterial(
                color: UIColor(red: 0.22, green: 0.105, blue: 0.045, alpha: 1),
                roughness: 0.32,
                isMetallic: true
            )]
        )
        platformInset.name = "lobbyPlatformAccent"
        platformInset.position = SIMD3<Float>(0, 0.078, 0)
        anchor.addChild(platformInset)

        let camera = PerspectiveCamera()
        camera.camera = PerspectiveCameraComponent(near: 0.03, far: 30, fieldOfViewInDegrees: 34)
        camera.look(at: SIMD3<Float>(0, 1.0, 0), from: SIMD3<Float>(0, 1.0, 3.5), relativeTo: nil)
        anchor.addChild(camera)

        let key = DirectionalLight()
        key.light.intensity = 950
        key.light.color = .white
        key.orientation = simd_quatf(angle: -0.72, axis: SIMD3<Float>(1, 0, 0))
            * simd_quatf(angle: -0.42, axis: SIMD3<Float>(0, 1, 0))
        anchor.addChild(key)

        let fill = PointLight()
        fill.light.intensity = 180
        fill.light.attenuationRadius = 5
        fill.position = SIMD3<Float>(-1.4, 2.2, 1.6)
        anchor.addChild(fill)

        context.coordinator.loadOperator(into: anchor, scene: view.scene)
        return view
    }

    func updateUIView(_ uiView: ARView, context: Context) {}

    static func dismantleUIView(_ uiView: ARView, coordinator: Coordinator) {
        coordinator.cancel()
    }

    @MainActor
    final class Coordinator {
        weak var anchor: AnchorEntity?
        private var loadTask: Task<Void, Never>?
        private var loadID = UUID()
        private var soldierRig: RealityKitProceduralSoldierRig?
        private var weaponAttachment: RealityKitJointWeaponAttachment?
        private var sceneUpdateSubscription: (any Cancellable)?

        func loadOperator(into anchor: AnchorEntity, scene: RealityKit.Scene) {
            let currentID = UUID()
            loadID = currentID
            loadTask = Task { @MainActor [weak self, weak anchor] in
                guard let self, let anchor, self.loadID == currentID else { return }

                let rig = RealityKitProceduralSoldierRig()
                rig.root.name = "nexusLobbyProceduralOperator"
                // Face the lobby camera; gameplay actors keep their -Z forward axis.
                rig.root.orientation = simd_quatf(angle: .pi, axis: SIMD3<Float>(0, 1, 0))
                rig.root.position.y = 0.084
                anchor.addChild(rig.root)
                self.soldierRig = rig

                let rifle = await RealityKitAssetLoader.makeAssaultRifleInstance()
                    ?? RealityKitJointWeaponAttachment.makeFallbackRifle()
                guard self.loadID == currentID, self.anchor === anchor else { return }

                if let attachment = RealityKitJointWeaponAttachment(
                    weapon: rifle,
                    character: rig.root
                ) {
                    self.weaponAttachment = attachment
                } else {
                    rifle.position = SIMD3<Float>(0.28, 1.28, -0.34)
                    rifle.scale = SIMD3<Float>(repeating: 0.66)
                    rig.root.addChild(rifle)
                }

                self.sceneUpdateSubscription = scene.subscribe(to: SceneEvents.Update.self, on: nil) { [weak self] _ in
                    self?.soldierRig?.update(
                        deltaTime: 1.0 / 60.0,
                        speed: 0,
                        aiming: true,
                        crouched: false,
                        dead: false
                    )
                    self?.weaponAttachment?.update()
                }
            }
        }

        func cancel() {
            loadID = UUID()
            loadTask?.cancel()
            loadTask = nil
            sceneUpdateSubscription?.cancel()
            sceneUpdateSubscription = nil
            weaponAttachment = nil
            soldierRig = nil
        }
    }
}
