import Foundation
import UIKit
import simd

private enum ArenaMaterial { case concrete, wood }
private struct ArenaCollider {
    let min: SIMD3<Float>
    let max: SIMD3<Float>
    let material: ArenaMaterial
}

private final class EnemyUnit {
    var position: SIMD3<Float>
    var yaw: Float = 0
    var health = 100
    var cooldown: Float
    var strafe: Float = Bool.random() ? 1 : -1
    var strafeTimer = Float.random(in: 0.6...1.5)
    var stepTimer: Float = 0
    var dead = false
    var renderSpeed: Float = 0
    var renderAiming = false
    var renderVisible = true
    var deathProgress: Float = 0
    var navigationTarget: SIMD2<Float>?
    var navigationReplanTimer: Float = 0

    init(position: SIMD3<Float>) {
        self.position = position
        cooldown = Float.random(in: 0.35...1.0)
    }
}

@MainActor
final class FPSGameScene {
    private let session: GameSession
    private let audio = SynthAudio()
    private var units: [EnemyUnit] = []
    private var colliders: [ArenaCollider] = []
    private var cameraPosition = SIMD3<Float>(0, 1.68, 8.4)
    private var yaw: Float = 0
    private var pitch: Float = 0
    private var fieldOfView: Float = 70
    private var lastUpdateTime: TimeInterval = 0
    private var lastLook = CGSize.zero
    private var lastFireTrigger = 0
    private var lastReloadTrigger = 0
    private var lastJumpTrigger = 0
    private var lastWeaponCycleTrigger = 0
    private var lastGrenadeTrigger = 0
    private var restartSeen = 0
    private var fireCooldown: Float = 0
    private var playerStepTimer: Float = 0
    private var playerEyeHeight: Float = 1.68
    private var verticalOffset: Float = 0
    private var verticalVelocity: Float = 0
    private var jumpBuffer: Float = 0
    private var coyoteTime: Float = 0
    private var isGrounded = true
    private var reloadLeft: Float = 0
    private var bloom: Float = 0
    private var pitchReturn: Float = 0
    private var grace: Float = 1.2
    private var pain: Float = 0
    private var elapsed: Float = 0
    private var hudAccum: Float = 0
    private var toastLeft: Float = 1.5
    private var pendingToast: String?
    private var clearToast = false
    private var waveGap: Float = 0
    private var waiting = false
    private var waveIndex = 1
    private var mag = 30
    private var reserve = 90
    private var hp = 100
    private var armorPts = 100
    private var pistolMag = 12
    private var pistolReserve = 48
    private var grenadeCount = 2
    private var grenadeFuse: Float = 0
    private var grenadePoint = SIMD3<Float>(repeating: 0)
    private let magSize = 30

    init(session: GameSession) {
        self.session = session
        buildCollisionWorld()
        session.toast = "ONDA 1"
        spawnWave()
    }

    func cameraSnapshot() -> FPSCameraSnapshot {
        FPSCameraSnapshot(position: cameraPosition, yaw: yaw, pitch: pitch, fieldOfView: fieldOfView)
    }

    func enemyRenderSnapshots() -> [EnemyRenderSnapshot] {
        units.enumerated().map { index, unit in
            EnemyRenderSnapshot(id: index, position: unit.position, yaw: unit.yaw,
                                speed: unit.renderSpeed, aiming: unit.renderAiming,
                                visible: unit.renderVisible, dead: unit.dead)
        }
    }

    func updateFrame(at time: TimeInterval) {
        let delta = lastUpdateTime == 0 ? 0 : min(time - lastUpdateTime, 1.0 / 20.0)
        lastUpdateTime = time
        let dt = Float(delta)
        guard dt > 0 else { return }
        if consumeRestart() { return }

        if !playerDead { elapsed += dt }
        grace = max(0, grace - dt)
        fireCooldown = max(0, fireCooldown - dt)
        bloom = max(0, bloom - dt * (session.isAiming ? 3.5 : 2.15))
        pain = max(0, pain - dt * 4.8)
        if toastLeft > 0 {
            toastLeft -= dt
            if toastLeft <= 0 { clearToast = true }
        }
        if reloadLeft > 0 {
            reloadLeft -= dt
            if reloadLeft <= 0 { finishReload() }
        }
        if session.reloadTrigger != lastReloadTrigger {
            lastReloadTrigger = session.reloadTrigger
            beginReload()
        }
        if session.fireTrigger != lastFireTrigger {
            lastFireTrigger = session.fireTrigger
            fire()
        }
        if session.weaponCycleTrigger != lastWeaponCycleTrigger {
            lastWeaponCycleTrigger = session.weaponCycleTrigger
            cycleWeapon()
        }
        if session.grenadeTrigger != lastGrenadeTrigger {
            lastGrenadeTrigger = session.grenadeTrigger
            throwHEGrenade()
        }
        if grenadeFuse > 0 {
            grenadeFuse -= dt
            if grenadeFuse <= 0 { detonateHEGrenade() }
        }

        updatePlayer(dt: dt)
        playerStepTimer = max(0, playerStepTimer - dt)
        let moving = simd_length(SIMD2<Float>(Float(session.joystick.width), Float(session.joystick.height))) > 0.12
        if moving && !playerDead && playerStepTimer <= 0 {
            audio.footstep()
            playerStepTimer = session.isCrouching ? 0.58 : 0.36
        }
        if session.isFiring { fire() }
        updateEnemies(dt: dt)

        hudAccum += dt
        if hudAccum >= 0.1 {
            hudAccum = 0
            syncHUD(moving: moving)
        }
    }

    private var playerDead: Bool { hp <= 0 }
    private var playerForward: SIMD3<Float> {
        safeNorm3(SIMD3(-sin(yaw) * cos(pitch), sin(pitch), -cos(yaw) * cos(pitch)))
    }
    private var playerRight: SIMD3<Float> { safeNorm3(SIMD3(cos(yaw), 0, -sin(yaw))) }
    private var playerUp: SIMD3<Float> { safeNorm3(simd_cross(playerRight, playerForward)) }

    private func buildCollisionWorld() {
        func add(_ size: SIMD3<Float>, _ center: SIMD3<Float>, _ material: ArenaMaterial = .concrete) {
            let half = size * 0.5
            colliders.append(ArenaCollider(min: center - half, max: center + half, material: material))
        }
        for side in [-1.0, 1.0] {
            for index in 0..<5 {
                let center = SIMD3<Float>(Float(side) * 8.2, 2.15, Float(-17 + index * 9))
                add(SIMD3(6.8, 4.4, 6.6), center)
                add(SIMD3(7.0, 0.16, 6.8), SIMD3(center.x, 4.42, center.z))
            }
        }
        for index in 0..<8 {
            let x: Float = index.isMultiple(of: 2) ? -3.15 : 3.15
            add(SIMD3(1.25, 1.2, 1.15), SIMD3(x, 0.6, Float(-15 + index * 4)), .wood)
        }
        for index in 0..<3 {
            let x: Float = index.isMultiple(of: 2) ? -11.2 : 11.2
            add(SIMD3(3.6, 2.6, 0.35), SIMD3(x, 1.3, Float(-8 - index * 12)))
        }
        add(SIMD3(2.8, 1.75, 0.42), SIMD3(0, 0.88, -5.4))
        add(SIMD3(1.5, 1.12, 0.9), SIMD3(0.2, 0.56, 3.1), .wood)
        add(SIMD3(1.15, 1.05, 1.15), SIMD3(-2.15, 0.52, -0.6), .wood)
        add(SIMD3(1.7, 1.05, 0.7), SIMD3(2.3, 0.52, -8.6), .wood)
    }

    private func updatePlayer(dt: Float) {
        let look = session.lookTranslation
        if look == .zero { lastLook = .zero }
        else if !playerDead {
            let dx = Float(look.width - lastLook.width)
            let dy = Float(look.height - lastLook.height)
            lastLook = look
            let adsScale: Float = session.isAiming ? Float(session.sensitivityADS) : 1
            yaw -= dx * 0.0044 * Float(session.lookSensitivity) * adsScale
            pitch = max(-1.15, min(1.15, pitch - dy * 0.0035 * Float(session.lookSensitivity) * adsScale))
        }
        if pitchReturn > 0 {
            let back = min(pitchReturn, dt * 0.11)
            pitch += back
            pitchReturn -= back
        }
        if session.jumpTrigger != lastJumpTrigger {
            lastJumpTrigger = session.jumpTrigger
            jumpBuffer = 0.14
        }
        let targetEye: Float = session.isCrouching && !playerDead ? 1.02 : 1.68
        playerEyeHeight += (targetEye - playerEyeHeight) * min(1, dt * 9)
        if isGrounded { coyoteTime = 0.10 } else { coyoteTime = max(0, coyoteTime - dt) }
        jumpBuffer = max(0, jumpBuffer - dt)
        if !playerDead && jumpBuffer > 0 && coyoteTime > 0 {
            verticalVelocity = 5.25
            isGrounded = false
            coyoteTime = 0
            jumpBuffer = 0
        }
        if !isGrounded {
            verticalVelocity -= 15.5 * dt
            verticalOffset += verticalVelocity * dt
            if verticalOffset <= 0 {
                verticalOffset = 0
                verticalVelocity = 0
                isGrounded = true
            }
        }
        cameraPosition.y = playerEyeHeight + verticalOffset
        let targetFOV: Float = session.isAiming && !playerDead ? 44 : 70
        fieldOfView += (targetFOV - fieldOfView) * min(1, dt * 11)
        guard !playerDead else { return }
        let input = SIMD2<Float>(Float(session.joystick.width), Float(session.joystick.height))
        let magnitude = simd_length(input)
        guard magnitude >= 0.08 else { return }
        let forward = SIMD2<Float>(-sin(yaw), -cos(yaw))
        let right = SIMD2<Float>(cos(yaw), -sin(yaw))
        let wish = right * input.x + forward * (-input.y)
        let speed: Float = (session.isAiming ? 2.55 : (session.isCrouching ? 2.7 : 5.15)) * min(1, magnitude)
        var x = cameraPosition.x
        var z = cameraPosition.z
        trySlide(x: &x, z: &z, delta: safeNorm(wish) * speed * dt, radius: 0.32)
        cameraPosition.x = x
        cameraPosition.z = z
    }

    private func updateEnemies(dt: Float) {
        let player = cameraPosition
        for unit in units {
            let offset2 = SIMD2<Float>(unit.position.x - player.x, unit.position.z - player.z)
            unit.renderVisible = simd_length(offset2) < 55 && isInPlayerView(unit)
            if unit.dead {
                unit.renderSpeed = 0
                unit.renderAiming = false
                unit.deathProgress = min(1, unit.deathProgress + dt * 1.35)
                continue
            }
            face(unit, toward: player)
            if playerDead {
                unit.renderSpeed = 0
                unit.renderAiming = false
                continue
            }
            unit.cooldown -= dt
            unit.strafeTimer -= dt
            if unit.strafeTimer <= 0 {
                unit.strafeTimer = Float.random(in: 0.75...1.8)
                unit.strafe = -unit.strafe
            }
            let origin = SIMD2<Float>(unit.position.x, unit.position.z)
            let target = SIMD2<Float>(player.x, player.z)
            let offset = target - origin
            let dist = simd_length(offset)
            let muzzle = unit.position + SIMD3<Float>(0.12, 1.34, 0) + forwardForYaw(unit.yaw) * 0.42
            let lineBlocked = segmentBlocked(muzzle, player)
            // A low crate can block the soldier's body while the higher muzzle ray
            // still passes above it. Test the navigation corridor at torso height too.
            let bodyPathBlocked = segmentBlocked(
                SIMD3<Float>(origin.x, 0.85, origin.y),
                SIMD3<Float>(target.x, 0.85, target.y)
            )
            let needsDetour = lineBlocked || bodyPathBlocked
            let canSee = dist < 30 && !lineBlocked
            var wish = SIMD2<Float>.zero
            var aiming = false
            var speed: Float = 0
            if dist > 1.4 {
                let toward = dist > 0.001 ? offset / dist : .zero
                let side = SIMD2<Float>(-toward.y, toward.x) * unit.strafe
                if needsDetour {
                    unit.navigationReplanTimer = max(0, unit.navigationReplanTimer - dt)
                    let targetIsBlocked = unit.navigationTarget.map {
                        blocked($0.x, $0.y, 0.70)
                    } ?? true
                    if targetIsBlocked || unit.navigationReplanTimer <= 0 {
                        unit.navigationTarget = navigationWaypoint(from: origin, to: target)
                        unit.navigationReplanTimer = 0.45
                    }

                    if let waypoint = unit.navigationTarget {
                        let route = waypoint - origin
                        if simd_length(route) > 0.48 {
                            wish = route
                        } else {
                            unit.navigationTarget = nil
                            unit.navigationReplanTimer = 0
                            wish = toward + side * 0.9
                        }
                    } else {
                        // If no corner waypoint is currently clear, sidestep first
                        // instead of repeatedly pushing the capsule into the obstacle.
                        wish = side + toward * 0.12
                    }
                    speed = 2.8 + Float(min(waveIndex, 6)) * 0.08
                    aiming = canSee
                } else if dist > 11 {
                    unit.navigationTarget = nil
                    unit.navigationReplanTimer = 0
                    wish = toward
                    speed = 2.65 + Float(min(waveIndex, 6)) * 0.08
                } else {
                    unit.navigationTarget = nil
                    unit.navigationReplanTimer = 0
                    let bias: Float = dist > 6.2 ? 0.3 : (dist < 3.3 ? -0.4 : 0)
                    wish = side + toward * bias
                    speed = 1.7
                    aiming = true
                }
            } else {
                unit.navigationTarget = nil
                unit.navigationReplanTimer = 0
                aiming = canSee
            }
            let before = origin
            if speed > 0 && simd_length(wish) > 0.05 {
                moveUnit(unit, delta: safeNorm(wish) * speed * dt)
            }
            let after = SIMD2<Float>(unit.position.x, unit.position.z)
            let moved = simd_length(after - before)
            unit.stepTimer = max(0, unit.stepTimer - dt)
            if moved > dt * 0.45 && unit.stepTimer <= 0 {
                audio.footstep()
                unit.stepTimer = 0.43
            }
            if speed > 0.5 && moved < dt * 0.05 { unit.strafe = -unit.strafe }
            face(unit, toward: player)
            unit.renderSpeed = moved / max(dt, 0.0001)
            unit.renderAiming = aiming
            if grace <= 0 && unit.cooldown <= 0 {
                if dist <= 1.45 {
                    unit.cooldown = 0.85
                    hurtPlayer(12)
                } else if aiming && canSee {
                    unit.cooldown = max(0.4, 0.82 - Float(waveIndex) * 0.035)
                    enemyFire(unit, player: player)
                }
            }
        }
        let someoneAlive = units.contains { !$0.dead }
        let corpsesSettled = units.allSatisfy { !$0.dead || $0.deathProgress >= 1 }
        if !someoneAlive && corpsesSettled && !waiting && !playerDead && !units.isEmpty {
            waiting = true
            waveGap = 1.65
        }
        if waiting {
            waveGap -= dt
            if waveGap <= 0 && !playerDead {
                waiting = false
                waveIndex += 1
                hp = min(100, hp + 16)
                armorPts = min(100, armorPts + 30)
                pendingToast = "ONDA \(waveIndex)"
                toastLeft = 1.6
                syncVitals()
                let wave = waveIndex
                DispatchQueue.main.async { [weak session] in session?.wave = wave }
                spawnWave()
            }
        }
    }

    private func spawnWave() {
        units.removeAll()
        let count = min(1 + waveIndex, 3)
        for index in 0..<count {
            units.append(EnemyUnit(position: spawnPoint(index: index)))
        }
    }

    private func spawnPoint(index: Int) -> SIMD3<Float> {
        let z = -8.2 - Float(index) * 1.4
        let x = (index % 2 == 0 ? -1.0 : 1.0) * (1.05 + Float(index % 3) * 0.6)
        if !blocked(x, z, 0.5) { return SIMD3(x, 0, z) }
        for _ in 0..<16 {
            let rx = Float.random(in: -3.2...3.2)
            let rz = Float.random(in: -17 ... -7)
            if !blocked(rx, rz, 0.5) { return SIMD3(rx, 0, rz) }
        }
        return SIMD3(0, 0, -10 - Float(index))
    }

    private func face(_ unit: EnemyUnit, toward player: SIMD3<Float>) {
        unit.yaw = atan2(-(player.x - unit.position.x), -(player.z - unit.position.z))
    }

    private func moveUnit(_ unit: EnemyUnit, delta: SIMD2<Float>) {
        var x = unit.position.x
        var z = unit.position.z
        var push = SIMD2<Float>.zero
        for other in units where other !== unit && !other.dead {
            let dx = x - other.position.x
            let dz = z - other.position.z
            let d2 = dx * dx + dz * dz
            if d2 > 0.0001 && d2 < 0.78 * 0.78 {
                let d = sqrt(d2)
                push += SIMD2(dx, dz) / d * (0.78 - d)
            }
        }
        // Mixamo soldiers are wider than the old primitive placeholder.
        // Use a conservative footprint and substeps so fast AI updates cannot
        // tunnel through the arena's axis-aligned cover colliders.
        let movement = delta + push
        let distance = simd_length(movement)
        let maxStep: Float = 0.12
        let steps = max(1, Int(ceil(distance / maxStep)))
        let step = movement / Float(steps)
        for _ in 0..<steps {
            trySlide(x: &x, z: &z, delta: step, radius: 0.68)
        }
        unit.position.x = x
        unit.position.z = z
    }

    private func trySlide(x: inout Float, z: inout Float, delta: SIMD2<Float>, radius: Float) {
        let nx = x + delta.x
        if !blocked(nx, z, radius) { x = nx }
        let nz = z + delta.y
        if !blocked(x, nz, radius) { z = nz }
    }

    private func blocked(_ x: Float, _ z: Float, _ radius: Float) -> Bool {
        if x < -13.8 || x > 13.8 || z > 12.2 || z < -22.5 { return true }
        for box in colliders where box.max.y > 0.45 {
            if x + radius > box.min.x && x - radius < box.max.x &&
                z + radius > box.min.z && z - radius < box.max.z { return true }
        }
        return false
    }

    /// Finds a stable corner waypoint around the first obstacle blocking an enemy's route.
    /// Replanning is throttled per enemy so bots do not oscillate between opposite sides of cover.
    private func navigationWaypoint(from origin: SIMD2<Float>, to target: SIMD2<Float>) -> SIMD2<Float>? {
        let start3D = SIMD3<Float>(origin.x, 0.85, origin.y)
        let target3D = SIMD3<Float>(target.x, 0.85, target.y)
        let blockingBoxes = colliders.filter {
            $0.max.y > 0.45 && segmentHits(start3D, target3D, $0)
        }
        guard let firstBlocker = blockingBoxes.min(by: { lhs, rhs in
            func distanceSquaredToBox(_ box: ArenaCollider) -> Float {
                let nearestX = min(max(origin.x, box.min.x), box.max.x)
                let nearestZ = min(max(origin.y, box.min.z), box.max.z)
                let dx = origin.x - nearestX
                let dz = origin.y - nearestZ
                return dx * dx + dz * dz
            }
            return distanceSquaredToBox(lhs) < distanceSquaredToBox(rhs)
        }) else {
            return nil
        }

        let clearance: Float = 1.02
        let candidates = [
            SIMD2<Float>(firstBlocker.min.x - clearance, firstBlocker.min.z - clearance),
            SIMD2<Float>(firstBlocker.min.x - clearance, firstBlocker.max.z + clearance),
            SIMD2<Float>(firstBlocker.max.x + clearance, firstBlocker.min.z - clearance),
            SIMD2<Float>(firstBlocker.max.x + clearance, firstBlocker.max.z + clearance)
        ]

        return candidates
            .filter { !blocked($0.x, $0.y, 0.70) }
            .filter {
                !segmentBlocked(start3D, SIMD3<Float>($0.x, 0.85, $0.y))
            }
            .min { lhs, rhs in
                simd_length(lhs - origin) + simd_length(target - lhs)
                    < simd_length(rhs - origin) + simd_length(target - rhs)
            }
    }

    private func segmentBlocked(_ a: SIMD3<Float>, _ b: SIMD3<Float>) -> Bool {
        colliders.contains { $0.max.y > 0.45 && segmentHits(a, b, $0) }
    }

    private func segmentHits(_ a: SIMD3<Float>, _ b: SIMD3<Float>, _ box: ArenaCollider) -> Bool {
        let delta = b - a
        var tmin: Float = 0
        var tmax: Float = 1
        let o = [a.x, a.y, a.z], d = [delta.x, delta.y, delta.z]
        let lo = [box.min.x, box.min.y, box.min.z], hi = [box.max.x, box.max.y, box.max.z]
        for axis in 0..<3 {
            if abs(d[axis]) < 0.00001 {
                if o[axis] < lo[axis] || o[axis] > hi[axis] { return false }
            } else {
                var t1 = (lo[axis] - o[axis]) / d[axis]
                var t2 = (hi[axis] - o[axis]) / d[axis]
                if t1 > t2 { swap(&t1, &t2) }
                tmin = max(tmin, t1)
                tmax = min(tmax, t2)
                if tmin > tmax { return false }
            }
        }
        return tmax >= 0 && tmin <= 1
    }

    private func fire() {
        guard !playerDead, reloadLeft <= 0, fireCooldown <= 0 else { return }
        if session.selectedWeapon == 2 { fireKnife(); return }
        if session.selectedWeapon == 1 {
            guard pistolMag > 0 else { beginReload(); return }
            fireCooldown = 0.22
            pistolMag -= 1
            audio.shoot()
            let origin = cameraPosition
            let direction = playerForward
            if let target = units.filter({ !$0.dead }).compactMap({ unit -> (EnemyUnit, Float)? in
                let point = unit.position + SIMD3<Float>(0, 1, 0)
                let distance = simd_length(point - origin)
                guard distance < 22, distance > 0.1,
                      simd_dot(safeNorm3(point - origin), direction) > 0.985,
                      !segmentBlocked(origin, point) else { return nil }
                return (unit, distance)
            }).min(by: { $0.1 < $1.1 }) {
                resolveHit(target.0, head: false, leg: false, penetration: 1)
            }
            pushAmmo()
            return
        }
        guard mag > 0 else { beginReload(); return }
        fireCooldown = 0.105
        mag -= 1
        let moving = simd_length(SIMD2<Float>(Float(session.joystick.width), Float(session.joystick.height))) > 0.15
        let added: Float = (session.isAiming ? 0.005 : 0.015) + (moving && !session.isAiming ? 0.006 : 0)
        bloom = min(session.isAiming ? 0.028 : 0.08, bloom + added)
        let kick: Float = session.isAiming ? 0.0065 : 0.014
        pitch -= kick
        pitchReturn += kick
        audio.shoot()
        shootRay()
        pushAmmo()
        if mag == 0 { beginReload() }
    }

    private func shootRay() {
        let moving = simd_length(SIMD2<Float>(Float(session.joystick.width), Float(session.joystick.height))) > 0.15
        let spread = bloom + (session.isAiming ? 0.0015 : 0.011) + (moving && !session.isAiming ? 0.01 : 0)
        let direction = safeNorm3(playerForward + playerRight * Float.random(in: -spread...spread)
                                 + playerUp * Float.random(in: -spread...spread))
        var best: (EnemyUnit, Float, Bool, Bool)?
        for unit in units where !unit.dead {
            let body = unit.position + SIMD3<Float>(0, 1.05, 0)
            let head = unit.position + SIMD3<Float>(0, 1.70, 0)
            let leg = unit.position + SIMD3<Float>(0, 0.39, 0)
            let hitVolumes: [(SIMD3<Float>, Float, Bool, Bool)] = [(body, 0.48, false, false), (head, 0.18, true, false), (leg, 0.24, false, true)]
            for (center, radius, isHead, isLeg) in hitVolumes {
                if let t = raySphere(origin: cameraPosition, direction: direction, center: center, radius: radius),
                   t < (best?.1 ?? .infinity) {
                    best = (unit, t, isHead, isLeg)
                }
            }
        }
        var penetration: Float = 1
        let enemyDistance = best?.1 ?? .infinity
        let firstBlock = colliders.compactMap { rayBox(origin: cameraPosition, direction: direction, box: $0) }.min() ?? .infinity
        if let best, enemyDistance < firstBlock {
            resolveHit(best.0, head: best.2, leg: best.3, penetration: penetration)
            return
        }
        if firstBlock.isFinite, let box = colliders.first(where: { rayBox(origin: cameraPosition, direction: direction, box: $0) == firstBlock }) {
            if box.material == .wood {
                penetration *= 0.5
                if penetration >= 0.24, let best, best.1 < 80 {
                    resolveHit(best.0, head: best.2, leg: best.3, penetration: penetration)
                }
            }
        }
    }

    private func raySphere(origin: SIMD3<Float>, direction: SIMD3<Float>, center: SIMD3<Float>, radius: Float) -> Float? {
        let oc = origin - center
        let b = simd_dot(oc, direction)
        let c = simd_dot(oc, oc) - radius * radius
        let h = b * b - c
        guard h >= 0 else { return nil }
        let t = -b - sqrt(h)
        return t >= 0 ? t : nil
    }

    private func rayBox(origin: SIMD3<Float>, direction: SIMD3<Float>, box: ArenaCollider) -> Float? {
        let end = origin + direction * 80
        guard segmentHits(origin, end, box) else { return nil }
        let delta = end - origin
        var tmin: Float = 0
        var tmax: Float = 1
        let o = [origin.x, origin.y, origin.z], d = [delta.x, delta.y, delta.z]
        let lo = [box.min.x, box.min.y, box.min.z], hi = [box.max.x, box.max.y, box.max.z]
        for axis in 0..<3 {
            if abs(d[axis]) < 0.00001 { continue }
            var a = (lo[axis] - o[axis]) / d[axis]
            var b = (hi[axis] - o[axis]) / d[axis]
            if a > b { swap(&a, &b) }
            tmin = max(tmin, a)
            tmax = min(tmax, b)
        }
        return tmin * 80
    }

    private func resolveHit(_ unit: EnemyUnit, head: Bool, leg: Bool, penetration: Float) {
        guard !unit.dead else { return }
        let damage = head ? 136 : (leg ? 25 : 34)
        unit.health -= max(1, Int(Float(damage) * penetration))
        audio.confirmHit()
        let wasHead = head
        DispatchQueue.main.async { [weak session] in
            session?.hitTick += 1
            session?.hitWasHead = wasHead
        }
        if unit.health <= 0 {
            unit.dead = true
            unit.deathProgress = 0
            DispatchQueue.main.async { [weak session] in session?.kills += 1 }
        }
    }

    private func enemyFire(_ unit: EnemyUnit, player: SIMD3<Float>) {
        let muzzle = unit.position + SIMD3<Float>(0.12, 1.34, 0) + forwardForYaw(unit.yaw) * 0.42
        let dist = max(0.001, simd_length(player - muzzle))
        let spread = 0.01 + dist * 0.0032
        var dir = safeNorm3(player - muzzle)
        dir += SIMD3(Float.random(in: -spread...spread), Float.random(in: -spread...spread), Float.random(in: -spread...spread))
        dir = safeNorm3(dir)
        let along = simd_dot(player - muzzle, dir)
        if along > 0 {
            let closest = muzzle + dir * along
            if simd_length(closest - player) < 0.46 && !segmentBlocked(muzzle, closest) {
                hurtPlayer(8)
            }
        }
    }

    private func hurtPlayer(_ amount: Int) {
        guard !playerDead, grace <= 0 else { return }
        var left = amount
        if armorPts > 0 {
            let used = min(armorPts, left)
            armorPts -= used
            left -= used
        }
        if left > 0 { hp = max(0, hp - left) }
        pain = 1
        audio.hurt()
        syncVitals()
    }

    private func beginReload() {
        guard !playerDead, reloadLeft <= 0 else { return }
        if session.selectedWeapon == 1 {
            guard pistolMag < 12, pistolReserve > 0 else { return }
        } else {
            guard session.selectedWeapon == 0, mag < magSize, reserve > 0 else { return }
        }
        reloadLeft = session.selectedWeapon == 1 ? 1.05 : 1.28
        pushAmmo()
    }

    private func finishReload() {
        if session.selectedWeapon == 1 {
            let take = min(12 - pistolMag, pistolReserve)
            pistolMag += take
            pistolReserve -= take
        } else {
            let take = min(magSize - mag, reserve)
            mag += take
            reserve -= take
        }
        reloadLeft = 0
        pushAmmo()
    }

    private func cycleWeapon() {
        guard !playerDead else { return }
        let next = (session.selectedWeapon + 1) % 3
        reloadLeft = 0
        let ammoNow = next == 1 ? pistolMag : (next == 2 ? 0 : mag)
        let reserveNow = next == 1 ? pistolReserve : (next == 2 ? 0 : reserve)
        DispatchQueue.main.async { [weak session] in
            session?.selectedWeapon = next
            session?.ammo = ammoNow
            session?.reserveAmmo = reserveNow
            session?.reloading = false
        }
    }

    private func fireKnife() {
        fireCooldown = 0.48
        audio.shoot()
        let candidates = units.compactMap { unit -> (EnemyUnit, Float)? in
            guard !unit.dead else { return nil }
            let target = unit.position + SIMD3<Float>(0, 1, 0)
            let delta = target - cameraPosition
            let distance = simd_length(delta)
            guard distance <= 2.15, distance > 0.1,
                  simd_dot(safeNorm3(delta), playerForward) > 0.45 else { return nil }
            return (unit, distance)
        }
        if let target = candidates.min(by: { $0.1 < $1.1 }) {
            resolveHit(target.0, head: false, leg: false, penetration: 3)
        }
    }

    private func throwHEGrenade() {
        guard !playerDead, grenadeCount > 0, grenadeFuse <= 0 else { return }
        grenadeCount -= 1
        grenadePoint = cameraPosition + playerForward * 4.2 + SIMD3<Float>(0, -0.8, 0)
        grenadeFuse = 1.15
        let count = grenadeCount
        DispatchQueue.main.async { [weak session] in session?.toast = "GRANADA HE • \(count)" }
    }

    private func detonateHEGrenade() {
        grenadeFuse = 0
        for unit in units where !unit.dead {
            let target = unit.position + SIMD3<Float>(0, 0.9, 0)
            let distance = simd_length(target - grenadePoint)
            guard distance < 4.6 else { continue }
            let damage = max(0, Int(105 * (1 - distance / 4.6)))
            if damage > 0 {
                unit.health -= damage
                if unit.health <= 0 {
                    unit.dead = true
                    unit.deathProgress = 0
                    DispatchQueue.main.async { [weak session] in session?.kills += 1 }
                }
            }
        }
        audio.confirmHit()
    }

    private func consumeRestart() -> Bool {
        let token = session.restartToken
        guard token != restartSeen else { return false }
        restartSeen = token
        units.removeAll()
        hp = 100; armorPts = 100; mag = magSize; reserve = 90
        pistolMag = 12; pistolReserve = 48; grenadeCount = 2; grenadeFuse = 0
        playerEyeHeight = 1.68; verticalOffset = 0; verticalVelocity = 0
        jumpBuffer = 0; coyoteTime = 0; isGrounded = true
        yaw = 0; pitch = 0; cameraPosition = SIMD3(0, 1.68, 8.4)
        waiting = false; waveGap = 0; waveIndex = 1
        reloadLeft = 0; bloom = 0; fireCooldown = 0; grace = 1.15
        pitchReturn = 0; pain = 0; elapsed = 0
        pendingToast = "ONDA 1"; toastLeft = 1.5; clearToast = false
        DispatchQueue.main.async { [weak session] in
            guard let session else { return }
            session.selectedWeapon = 0; session.health = 100; session.armor = 100
            session.ammo = 30; session.reserveAmmo = 90; session.kills = 0
            session.wave = 1; session.elapsedSeconds = 0; session.isDead = false
            session.isAiming = false; session.isFiring = false; session.isCrouching = false
            session.pain = 0; session.reloading = false; session.reloadProgress = 0
            session.toast = "ONDA 1"; session.hitWasHead = false
        }
        spawnWave()
        return true
    }

    private func syncVitals() {
        let healthNow = hp, armorNow = armorPts, deadNow = playerDead
        let painNow = Double(pain)
        DispatchQueue.main.async { [weak session] in
            session?.health = healthNow; session?.armor = armorNow
            session?.isDead = deadNow; session?.pain = painNow
        }
    }

    private func pushAmmo() {
        let ammoNow = session.selectedWeapon == 1 ? pistolMag : mag
        let reserveNow = session.selectedWeapon == 1 ? pistolReserve : reserve
        let reloading = reloadLeft > 0
        DispatchQueue.main.async { [weak session] in
            session?.ammo = ammoNow; session?.reserveAmmo = reserveNow; session?.reloading = reloading
        }
    }

    private func syncHUD(moving: Bool) {
        let blips = computeBlips()
        var gap: Float = 7 + bloom * 300
        if moving { gap += 6 }
        if session.isAiming { gap -= 3 }
        let spread = CGFloat(max(4, min(32, gap)))
        let duration: Float = session.selectedWeapon == 1 ? 1.05 : 1.28
        let progress = reloadLeft > 0 ? Double(max(0, min(1, 1 - reloadLeft / duration))) : 0
        let seconds = Int(elapsed)
        let ammoNow = session.selectedWeapon == 1 ? pistolMag : (session.selectedWeapon == 2 ? 0 : mag)
        let reserveNow = session.selectedWeapon == 1 ? pistolReserve : (session.selectedWeapon == 2 ? 0 : reserve)
        let painNow = Double(pain)
        let reloadingNow = reloadLeft > 0
        let toastNow = pendingToast
        let shouldClear = clearToast
        pendingToast = nil; clearToast = false
        DispatchQueue.main.async { [weak session] in
            guard let session else { return }
            session.blips = blips; session.spread = spread
            session.reloading = reloadingNow; session.reloadProgress = progress
            session.pain = painNow; session.ammo = ammoNow; session.reserveAmmo = reserveNow
            if session.elapsedSeconds != seconds { session.elapsedSeconds = seconds }
            if let toastNow { session.toast = toastNow }
            else if shouldClear { session.toast = "" }
        }
    }

    private func computeBlips() -> [CGPoint] {
        let fx = -sin(yaw), fz = -cos(yaw)
        let rx = cos(yaw), rz = -sin(yaw)
        return units.filter { !$0.dead }.map { unit in
            var x = (unit.position.x - cameraPosition.x) * rx / 16 + (unit.position.z - cameraPosition.z) * rz / 16
            var y = -((unit.position.x - cameraPosition.x) * fx / 16 + (unit.position.z - cameraPosition.z) * fz / 16)
            let limit = max(abs(x), abs(y))
            if limit > 1 { x /= limit; y /= limit }
            return CGPoint(x: CGFloat(x), y: CGFloat(y))
        }
    }

    private func isInPlayerView(_ unit: EnemyUnit) -> Bool {
        simd_dot(playerForward, safeNorm3(unit.position + SIMD3<Float>(0, 1, 0) - cameraPosition)) >= 0.76
    }

    private func collider(at point: SIMD3<Float>) -> ArenaCollider? {
        colliders.first { point.x >= $0.min.x - 0.025 && point.x <= $0.max.x + 0.025 &&
            point.y >= $0.min.y - 0.025 && point.y <= $0.max.y + 0.025 &&
            point.z >= $0.min.z - 0.025 && point.z <= $0.max.z + 0.025 }
    }

    private func forwardForYaw(_ value: Float) -> SIMD3<Float> { SIMD3(-sin(value), 0, -cos(value)) }
    private func safeNorm(_ value: SIMD2<Float>) -> SIMD2<Float> {
        let length = simd_length(value)
        return length < 0.0001 ? .zero : value / length
    }
    private func safeNorm3(_ value: SIMD3<Float>) -> SIMD3<Float> {
        let length = simd_length(value)
        return length < 0.0001 ? SIMD3(0, 0, -1) : value / length
    }
}
