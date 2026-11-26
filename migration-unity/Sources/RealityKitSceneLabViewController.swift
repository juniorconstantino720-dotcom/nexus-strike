import UIKit
import RealityKit

/// Isolated RealityKit scene prototype. It is intentionally not presented by the
/// production game flow; it can be developed and validated without touching gameplay.
final class RealityKitSceneLabViewController: UIViewController {
    private var arView: ARView?

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = UIColor(red: 0.07, green: 0.08, blue: 0.09, alpha: 1)

        let view3D = ARView(
            frame: view.bounds,
            cameraMode: .nonAR,
            automaticallyConfigureSession: false
        )
        view3D.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        let anchor = AnchorEntity(world: SIMD3<Float>(0, 0, 0))
        let floorMaterial = SimpleMaterial(
            color: UIColor(red: 0.34, green: 0.35, blue: 0.33, alpha: 1),
            roughness: 0.92,
            isMetallic: false
        )
        let floor = ModelEntity(
            mesh: .generatePlane(width: 5, depth: 5),
            materials: [floorMaterial]
        )
        floor.position = SIMD3<Float>(0, -0.02, 0)
        anchor.addChild(floor)

        let markerMaterial = SimpleMaterial(
            color: UIColor(red: 0.78, green: 0.39, blue: 0.16, alpha: 1),
            roughness: 0.68,
            isMetallic: false
        )
        let marker = ModelEntity(
            mesh: .generateBox(size: SIMD3<Float>(0.35, 0.7, 0.35)),
            materials: [markerMaterial]
        )
        marker.position = SIMD3<Float>(0, 0.35, -1.2)
        anchor.addChild(marker)

        view3D.scene.addAnchor(anchor)
        view.addSubview(view3D)
        arView = view3D
    }

    deinit {
        arView?.session.pause()
    }
}
