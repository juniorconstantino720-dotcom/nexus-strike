import RealityKit
import UIKit
import simd

/// Runtime-built Nexus Strike operator. Every visible body segment is attached to
/// a named pivot so the character can be posed and animated without external models.
@MainActor
final class RealityKitProceduralSoldierRig {
    let root = Entity()
    let rightHand: Entity

    private let hips = Entity()
    private let spine = Entity()
    private let chest = Entity()
    private let neck = Entity()
    private let headPivot = Entity()

    private let leftArm = Entity()
    private let rightArm = Entity()
    private let leftForeArm = Entity()
    private let rightForeArm = Entity()
    private let leftHand = Entity()
    private let leftUpLeg = Entity()
    private let rightUpLeg = Entity()
    private let leftLeg = Entity()
    private let rightLeg = Entity()
    private let leftFoot = Entity()
    private let rightFoot = Entity()

    private var clock: Float = 0
    private var deathBlend: Float = 0

    private static let uniform = SimpleMaterial(
        color: UIColor(red: 0.20, green: 0.25, blue: 0.16, alpha: 1),
        roughness: 0.94, isMetallic: false
    )
    private static let uniformLight = SimpleMaterial(
        color: UIColor(red: 0.29, green: 0.32, blue: 0.20, alpha: 1),
        roughness: 0.92, isMetallic: false
    )
    private static let uniformDark = SimpleMaterial(
        color: UIColor(red: 0.105, green: 0.135, blue: 0.10, alpha: 1),
        roughness: 0.96, isMetallic: false
    )
    private static let armor = SimpleMaterial(
        color: UIColor(red: 0.105, green: 0.125, blue: 0.115, alpha: 1),
        roughness: 0.74, isMetallic: false
    )
    private static let armorEdge = SimpleMaterial(
        color: UIColor(red: 0.23, green: 0.25, blue: 0.21, alpha: 1),
        roughness: 0.58, isMetallic: true
    )
    private static let pouch = SimpleMaterial(
        color: UIColor(red: 0.30, green: 0.29, blue: 0.21, alpha: 1),
        roughness: 0.91, isMetallic: false
    )
    private static let skin = SimpleMaterial(
        color: UIColor(red: 0.40, green: 0.31, blue: 0.24, alpha: 1),
        roughness: 0.88, isMetallic: false
    )
    private static let black = SimpleMaterial(
        color: UIColor(red: 0.025, green: 0.031, blue: 0.029, alpha: 1),
        roughness: 0.76, isMetallic: false
    )
    private static let glass = SimpleMaterial(
        color: UIColor(red: 0.035, green: 0.09, blue: 0.095, alpha: 1),
        roughness: 0.18, isMetallic: true
    )
    private static let boot = SimpleMaterial(
        color: UIColor(red: 0.055, green: 0.061, blue: 0.052, alpha: 1),
        roughness: 0.93, isMetallic: false
    )
    private static let patch = SimpleMaterial(
        color: UIColor(red: 0.48, green: 0.43, blue: 0.29, alpha: 1),
        roughness: 0.88, isMetallic: false
    )

    init() {
        root.name = "NexusProceduralSoldier"

        hips.name = "Hips"
        spine.name = "Spine"
        chest.name = "Spine1"
        neck.name = "Neck"
        headPivot.name = "Head"

        leftArm.name = "LeftArm"
        rightArm.name = "RightArm"
        leftForeArm.name = "LeftForeArm"
        rightForeArm.name = "RightForeArm"
        leftHand.name = "LeftHand"
        rightHand = Entity()
        rightHand.name = "RightHand"

        leftUpLeg.name = "LeftUpLeg"
        rightUpLeg.name = "RightUpLeg"
        leftLeg.name = "LeftLeg"
        rightLeg.name = "RightLeg"
        leftFoot.name = "LeftFoot"
        rightFoot.name = "RightFoot"

        hips.position = SIMD3<Float>(0, 0.91, 0)
        spine.position = SIMD3<Float>(0, 0.13, 0)
        chest.position = SIMD3<Float>(0, 0.17, 0)
        neck.position = SIMD3<Float>(0, 0.27, 0)
        headPivot.position = SIMD3<Float>(0, 0.09, 0)

        root.addChild(hips)
        hips.addChild(spine)
        spine.addChild(chest)
        chest.addChild(neck)
        neck.addChild(headPivot)

        leftArm.position = SIMD3<Float>(-0.245, 0.14, 0)
        rightArm.position = SIMD3<Float>(0.245, 0.14, 0)
        chest.addChild(leftArm)
        chest.addChild(rightArm)

        leftForeArm.position = SIMD3<Float>(0, -0.315, 0)
        rightForeArm.position = SIMD3<Float>(0, -0.315, 0)
        leftArm.addChild(leftForeArm)
        rightArm.addChild(rightForeArm)

        leftHand.position = SIMD3<Float>(0, -0.30, 0)
        rightHand.position = SIMD3<Float>(0, -0.30, 0)
        leftForeArm.addChild(leftHand)
        rightForeArm.addChild(rightHand)

        leftUpLeg.position = SIMD3<Float>(-0.125, -0.075, 0)
        rightUpLeg.position = SIMD3<Float>(0.125, -0.075, 0)
        hips.addChild(leftUpLeg)
        hips.addChild(rightUpLeg)

        leftLeg.position = SIMD3<Float>(0, -0.425, 0)
        rightLeg.position = SIMD3<Float>(0, -0.425, 0)
        leftUpLeg.addChild(leftLeg)
        rightUpLeg.addChild(rightLeg)

        leftFoot.position = SIMD3<Float>(0, -0.425, 0)
        rightFoot.position = SIMD3<Float>(0, -0.425, 0)
        leftLeg.addChild(leftFoot)
        rightLeg.addChild(rightFoot)

        buildPelvisAndCarrier()
        buildHeadAndHelmet()
        buildArms()
        buildLegs()
    }

    private func sphere(
        _ name: String,
        parent: Entity,
        position: SIMD3<Float>,
        scale: SIMD3<Float>,
        material: SimpleMaterial
    ) -> ModelEntity {
        let model = ModelEntity(mesh: .generateSphere(radius: 1), materials: [material])
        model.name = name
        model.position = position
        model.scale = scale
        parent.addChild(model)
        return model
    }

    private func box(
        _ name: String,
        parent: Entity,
        position: SIMD3<Float>,
        size: SIMD3<Float>,
        material: SimpleMaterial,
        corner: Float = 0.018
    ) -> ModelEntity {
        let model = ModelEntity(
            mesh: .generateBox(size: size, cornerRadius: min(corner, min(size.x, min(size.y, size.z)) * 0.22)),
            materials: [material]
        )
        model.name = name
        model.position = position
        parent.addChild(model)
        return model
    }

    private func buildPelvisAndCarrier() {
        sphere(
            "PelvisUniform",
            parent: hips,
            position: .zero,
            scale: SIMD3<Float>(0.225, 0.155, 0.15),
            material: Self.uniform
        )
        box(
            "TacticalBelt",
            parent: hips,
            position: SIMD3<Float>(0, -0.015, -0.018),
            size: SIMD3<Float>(0.43, 0.075, 0.31),
            material: Self.armor
        )
        box(
            "BeltBuckle",
            parent: hips,
            position: SIMD3<Float>(0, -0.015, -0.18),
            size: SIMD3<Float>(0.075, 0.052, 0.018),
            material: Self.armorEdge
        )
        for side in [-1.0, 1.0] {
            box(
                "HipUtilityPouch",
                parent: hips,
                position: SIMD3<Float>(Float(side) * 0.205, -0.01, -0.035),
                size: SIMD3<Float>(0.09, 0.13, 0.10),
                material: Self.pouch
            )
        }

        sphere(
            "TorsoUniform",
            parent: chest,
            position: SIMD3<Float>(0, 0.005, 0),
            scale: SIMD3<Float>(0.255, 0.305, 0.155),
            material: Self.uniform
        )
        box(
            "PlateCarrierMain",
            parent: chest,
            position: SIMD3<Float>(0, -0.01, -0.128),
            size: SIMD3<Float>(0.425, 0.385, 0.145),
            material: Self.armor,
            corner: 0.045
        )
        box(
            "FrontArmorPlate",
            parent: chest,
            position: SIMD3<Float>(0, 0.035, -0.207),
            size: SIMD3<Float>(0.285, 0.205, 0.025),
            material: Self.uniformDark,
            corner: 0.028
        )
        for side in [-1.0, 1.0] {
            box(
                "CarrierShoulderStrap",
                parent: chest,
                position: SIMD3<Float>(Float(side) * 0.155, 0.19, -0.12),
                size: SIMD3<Float>(0.062, 0.28, 0.075),
                material: Self.pouch
            )
        }

        for index in 0..<3 {
            let x = Float(index - 1) * 0.125
            box(
                "MagazinePouch_\(index)",
                parent: chest,
                position: SIMD3<Float>(x, -0.135, -0.218),
                size: SIMD3<Float>(0.105, 0.125, 0.072),
                material: Self.pouch,
                corner: 0.012
            )
            box(
                "MagazinePouchFlap_\(index)",
                parent: chest,
                position: SIMD3<Float>(x, -0.085, -0.259),
                size: SIMD3<Float>(0.094, 0.035, 0.012),
                material: Self.uniformLight,
                corner: 0.006
            )
        }
        box(
            "OperatorChestPatch",
            parent: chest,
            position: SIMD3<Float>(-0.12, 0.105, -0.214),
            size: SIMD3<Float>(0.072, 0.055, 0.014),
            material: Self.patch,
            corner: 0.006
        )
        box(
            "CarrierRadio",
            parent: chest,
            position: SIMD3<Float>(-0.205, 0.06, -0.045),
            size: SIMD3<Float>(0.075, 0.16, 0.085),
            material: Self.uniformDark
        )
        sphere(
            "RadioAntenna",
            parent: chest,
            position: SIMD3<Float>(-0.205, 0.19, -0.045),
            scale: SIMD3<Float>(0.008, 0.10, 0.008),
            material: Self.black
        )

        box(
            "BackpackCore",
            parent: chest,
            position: SIMD3<Float>(0, 0.015, 0.175),
            size: SIMD3<Float>(0.29, 0.39, 0.16),
            material: Self.uniformDark,
            corner: 0.035
        )
        box(
            "BackpackTopFlap",
            parent: chest,
            position: SIMD3<Float>(0, 0.205, 0.175),
            size: SIMD3<Float>(0.25, 0.075, 0.17),
            material: Self.pouch
        )
        for side in [-1.0, 1.0] {
            box(
                "BackpackSidePouch",
                parent: chest,
                position: SIMD3<Float>(Float(side) * 0.17, -0.01, 0.17),
                size: SIMD3<Float>(0.065, 0.21, 0.11),
                material: Self.pouch
            )
        }
    }

    private func buildHeadAndHelmet() {
        sphere(
            "Neck",
            parent: neck,
            position: .zero,
            scale: SIMD3<Float>(0.075, 0.105, 0.075),
            material: Self.uniformDark
        )
        sphere(
            "HeadBase",
            parent: headPivot,
            position: .zero,
            scale: SIMD3<Float>(0.108, 0.145, 0.10),
            material: Self.skin
        )
        sphere(
            "BalaclavaLowerFace",
            parent: headPivot,
            position: SIMD3<Float>(0, -0.055, -0.065),
            scale: SIMD3<Float>(0.096, 0.078, 0.045),
            material: Self.black
        )
        box(
            "BalaclavaEyeOpening",
            parent: headPivot,
            position: SIMD3<Float>(0, 0.012, -0.094),
            size: SIMD3<Float>(0.15, 0.045, 0.018),
            material: Self.uniformDark,
            corner: 0.01
        )
        for side in [-1.0, 1.0] {
            sphere(
                "GoggleLens",
                parent: headPivot,
                position: SIMD3<Float>(Float(side) * 0.038, 0.012, -0.108),
                scale: SIMD3<Float>(0.032, 0.021, 0.012),
                material: Self.glass
            )
        }
        sphere(
            "HelmetShell",
            parent: headPivot,
            position: SIMD3<Float>(0, 0.092, 0.005),
            scale: SIMD3<Float>(0.132, 0.092, 0.125),
            material: Self.uniformDark
        )
        box(
            "HelmetFrontBrim",
            parent: headPivot,
            position: SIMD3<Float>(0, 0.055, -0.055),
            size: SIMD3<Float>(0.245, 0.025, 0.13),
            material: Self.uniformDark
        )
        box(
            "HelmetNVGMount",
            parent: headPivot,
            position: SIMD3<Float>(0, 0.045, -0.145),
            size: SIMD3<Float>(0.065, 0.075, 0.045),
            material: Self.armorEdge
        )
        sphere(
            "HelmetNVGLens",
            parent: headPivot,
            position: SIMD3<Float>(0, 0.035, -0.171),
            scale: SIMD3<Float>(0.025, 0.025, 0.012),
            material: Self.glass
        )
        for side in [-1.0, 1.0] {
            sphere(
                "HelmetEarCup",
                parent: headPivot,
                position: SIMD3<Float>(Float(side) * 0.124, -0.005, 0.005),
                scale: SIMD3<Float>(0.032, 0.058, 0.075),
                material: Self.armor
            )
            box(
                "HelmetSideRail",
                parent: headPivot,
                position: SIMD3<Float>(Float(side) * 0.125, 0.045, -0.005),
                size: SIMD3<Float>(0.018, 0.11, 0.14),
                material: Self.armorEdge
            )
        }
        box(
            "HelmetChinStrap",
            parent: headPivot,
            position: SIMD3<Float>(0, -0.115, 0.035),
            size: SIMD3<Float>(0.12, 0.018, 0.025),
            material: Self.black
        )
    }

    private func buildArms() {
        for (side, pivot, forearm, hand) in [
            (-1.0, leftArm, leftForeArm, leftHand),
            (1.0, rightArm, rightForeArm, rightHand)
        ] {
            sphere(
                "UpperSleeve",
                parent: pivot,
                position: SIMD3<Float>(0, -0.15, 0),
                scale: SIMD3<Float>(0.092, 0.185, 0.098),
                material: Self.uniform
            )
            sphere(
                "ShoulderPad",
                parent: pivot,
                position: SIMD3<Float>(0, -0.018, -0.012),
                scale: SIMD3<Float>(0.112, 0.095, 0.115),
                material: Self.uniformDark
            )
            box(
                "SleevePatch",
                parent: pivot,
                position: SIMD3<Float>(Float(side) * -0.005, -0.085, -0.09),
                size: SIMD3<Float>(0.07, 0.052, 0.012),
                material: Self.patch,
                corner: 0.005
            )
            sphere(
                "ForearmUniform",
                parent: forearm,
                position: SIMD3<Float>(0, -0.145, 0),
                scale: SIMD3<Float>(0.078, 0.17, 0.082),
                material: Self.uniform
            )
            box(
                "ForearmGuard",
                parent: forearm,
                position: SIMD3<Float>(0, -0.13, -0.065),
                size: SIMD3<Float>(0.11, 0.15, 0.035),
                material: Self.uniformDark,
                corner: 0.014
            )
            sphere(
                "GlovePalm",
                parent: hand,
                position: SIMD3<Float>(0, -0.005, -0.01),
                scale: SIMD3<Float>(0.058, 0.043, 0.033),
                material: Self.black
            )
            for finger in 0..<4 {
                let x = (Float(finger) - 1.5) * 0.025
                sphere(
                    "GloveFinger_\(finger)",
                    parent: hand,
                    position: SIMD3<Float>(x, -0.055, -0.012),
                    scale: SIMD3<Float>(0.014, 0.052, 0.014),
                    material: Self.black
                )
            }
            sphere(
                "GloveThumb",
                parent: hand,
                position: SIMD3<Float>(Float(side) * 0.067, -0.012, -0.005),
                scale: SIMD3<Float>(0.019, 0.043, 0.017),
                material: Self.black
            )
        }
    }

    private func buildLegs() {
        for (side, upper, lower, foot) in [
            (-1.0, leftUpLeg, leftLeg, leftFoot),
            (1.0, rightUpLeg, rightLeg, rightFoot)
        ] {
            sphere(
                "CombatTrouserUpper",
                parent: upper,
                position: SIMD3<Float>(0, -0.205, 0),
                scale: SIMD3<Float>(0.12, 0.245, 0.135),
                material: Self.uniform
            )
            box(
                "ThighCargoPocket",
                parent: upper,
                position: SIMD3<Float>(Float(side) * 0.09, -0.18, -0.085),
                size: SIMD3<Float>(0.07, 0.13, 0.045),
                material: Self.pouch,
                corner: 0.01
            )
            sphere(
                "KneePad",
                parent: lower,
                position: SIMD3<Float>(0, 0.005, -0.088),
                scale: SIMD3<Float>(0.105, 0.105, 0.035),
                material: Self.armor
            )
            sphere(
                "CombatTrouserLower",
                parent: lower,
                position: SIMD3<Float>(0, -0.205, 0),
                scale: SIMD3<Float>(0.096, 0.235, 0.108),
                material: Self.uniform
            )
            box(
                "ShinGuard",
                parent: lower,
                position: SIMD3<Float>(0, -0.22, -0.082),
                size: SIMD3<Float>(0.11, 0.18, 0.035),
                material: Self.uniformDark,
                corner: 0.012
            )
            box(
                "CombatBoot",
                parent: foot,
                position: SIMD3<Float>(0, -0.055, -0.055),
                size: SIMD3<Float>(0.15, 0.14, 0.27),
                material: Self.boot,
                corner: 0.035
            )
            box(
                "BootSole",
                parent: foot,
                position: SIMD3<Float>(0, -0.126, -0.055),
                size: SIMD3<Float>(0.155, 0.025, 0.28),
                material: Self.black,
                corner: 0.008
            )
            box(
                "BootToeCap",
                parent: foot,
                position: SIMD3<Float>(0, -0.028, -0.16),
                size: SIMD3<Float>(0.135, 0.075, 0.075),
                material: Self.uniformDark,
                corner: 0.018
            )
        }
    }

    /// Procedural animation states: idle, walk/run, aim, crouch and death.
    /// Segmented rigid parts follow the hierarchy; this is not weighted vertex skinning.
    func update(
        deltaTime: Float,
        speed: Float,
        aiming: Bool,
        crouched: Bool,
        dead: Bool
    ) {
        let dt = min(0.05, max(0, deltaTime))
        clock += dt
        deathBlend = dead ? min(1, deathBlend + dt * 1.15) : max(0, deathBlend - dt * 4.0)

        let movement = min(1, max(0, speed / 3.1))
        let phase = clock * (speed > 2.2 ? 10.8 : 7.2)
        let stride = sin(phase) * 0.52 * movement
        let kneeFlex = max(0, sin(phase + 0.9)) * 0.76 * movement
        let crouch: Float = crouched ? 1 : 0
        let aim: Float = aiming ? 1 : 0
        let blend = min(1, dt * 14)
        let breathing = sin(clock * 1.7) * 0.008

        hips.position = SIMD3<Float>(
            0,
            0.91 - 0.20 * crouch + sin(phase * 2) * 0.018 * movement,
            0
        )
        let hipDeath = simd_quatf(angle: 1.18 * deathBlend, axis: SIMD3<Float>(0, 0, 1))
        hips.orientation = simd_slerp(hips.orientation, hipDeath, blend)

        let spineTarget = simd_quatf(
            angle: -0.17 * crouch - 0.15 * deathBlend,
            axis: SIMD3<Float>(1, 0, 0)
        )
        spine.orientation = simd_slerp(spine.orientation, spineTarget, blend)

        let chestTarget = simd_quatf(angle: sin(clock * 0.8) * 0.018 + 0.04 * aim, axis: SIMD3<Float>(0, 1, 0))
        chest.orientation = simd_slerp(chest.orientation, chestTarget, blend)
        chest.scale = SIMD3<Float>(1, 1 + breathing, 1)

        let leftArmTarget =
            simd_quatf(angle: 1.42 * aim + stride * 0.25 - 0.22 * crouch, axis: SIMD3<Float>(1, 0, 0))
            * simd_quatf(angle: 0.36 * aim, axis: SIMD3<Float>(0, 0, 1))
        let rightArmTarget =
            simd_quatf(angle: 1.42 * aim - stride * 0.25 - 0.22 * crouch, axis: SIMD3<Float>(1, 0, 0))
            * simd_quatf(angle: -0.10 * aim, axis: SIMD3<Float>(0, 0, 1))
        leftArm.orientation = simd_slerp(leftArm.orientation, leftArmTarget, blend)
        rightArm.orientation = simd_slerp(rightArm.orientation, rightArmTarget, blend)

        let forearmCurl: Float = aim > 0.5 ? 0.20 : 0.10
        leftForeArm.orientation = simd_slerp(
            leftForeArm.orientation,
            simd_quatf(angle: forearmCurl + kneeFlex * 0.10, axis: SIMD3<Float>(1, 0, 0)),
            blend
        )
        rightForeArm.orientation = simd_slerp(
            rightForeArm.orientation,
            simd_quatf(angle: forearmCurl, axis: SIMD3<Float>(1, 0, 0)),
            blend
        )

        let leftLegTarget = simd_quatf(angle: -0.78 * crouch + stride, axis: SIMD3<Float>(1, 0, 0))
        let rightLegTarget = simd_quatf(angle: -0.78 * crouch - stride, axis: SIMD3<Float>(1, 0, 0))
        leftUpLeg.orientation = simd_slerp(leftUpLeg.orientation, leftLegTarget, blend)
        rightUpLeg.orientation = simd_slerp(rightUpLeg.orientation, rightLegTarget, blend)

        let kneeTargetLeft = simd_quatf(angle: 0.06 + 1.22 * crouch + kneeFlex, axis: SIMD3<Float>(1, 0, 0))
        let kneeTargetRight = simd_quatf(angle: 0.06 + 1.22 * crouch + max(0, sin(phase - 0.9)) * 0.76 * movement, axis: SIMD3<Float>(1, 0, 0))
        leftLeg.orientation = simd_slerp(leftLeg.orientation, kneeTargetLeft, blend)
        rightLeg.orientation = simd_slerp(rightLeg.orientation, kneeTargetRight, blend)

        let ankleTarget = simd_quatf(angle: -0.42 * crouch - 0.15 * kneeFlex, axis: SIMD3<Float>(1, 0, 0))
        leftFoot.orientation = simd_slerp(leftFoot.orientation, ankleTarget, blend)
        rightFoot.orientation = simd_slerp(rightFoot.orientation, ankleTarget, blend)

        let headTarget = simd_quatf(angle: 0.025 * sin(clock * 1.3) - 0.025 * aim, axis: SIMD3<Float>(1, 0, 0))
        headPivot.orientation = simd_slerp(headPivot.orientation, headTarget, blend)
    }
}
