import Foundation
import Darwin
import RealityKit

@main
struct ValidateEnemySoldierUSDZ {
    @MainActor
    static func main() async {
        guard CommandLine.arguments.count == 2 else {
            fputs("Usage: validate-usdz path/to/EnemySoldier.usdz\n", stderr)
            exit(2)
        }

        let url = URL(fileURLWithPath: CommandLine.arguments[1])
        do {
            // Load through RealityKit, not just a ZIP/USD parser.
            let root = try await Entity(contentsOf: url)
            var animations: [AnimationResource] = []

            func collectAnimations(from entity: Entity) {
                animations.append(contentsOf: entity.availableAnimations)
                for child in entity.children {
                    collectAnimations(from: child)
                }
            }

            collectAnimations(from: root)
            guard !animations.isEmpty else {
                fputs("USDZ loaded, but RealityKit found no animation resources.\n", stderr)
                exit(1)
            }

            print("REALITYKIT USDZ LOAD PASSED")
            print("Root entity: \(root.name)")
            print("Animation resources: \(animations.count)")
            for (index, animation) in animations.enumerated() {
                print("Animation \(index + 1): \(animation.name ?? "(unnamed)")")
            }
        } catch {
            fputs("REALITYKIT USDZ LOAD FAILED: \(error)\n", stderr)
            exit(1)
        }
    }
}
