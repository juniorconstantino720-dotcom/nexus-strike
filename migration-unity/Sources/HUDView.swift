import SwiftUI

struct HUDView: View {
    @StateObject private var session = GameSession()
    @State private var showHit = false

    var body: some View {
        GeometryReader { geometry in
            ZStack {
                GameControllerRepresentable(session: session)
                    .ignoresSafeArea()

                RadialGradient(
                    gradient: Gradient(stops: [
                        .init(color: .clear, location: 0.0),
                        .init(color: .clear, location: 0.52),
                        .init(color: .red.opacity(0.72), location: 1.0)
                    ]),
                    center: .center,
                    startRadius: geometry.size.width * 0.18,
                    endRadius: max(geometry.size.width, geometry.size.height) * 0.72
                )
                .opacity(min(0.9, session.pain * 0.9))
                .ignoresSafeArea()
                .allowsHitTesting(false)

                VStack(spacing: 0) {
                    topHUD
                        .allowsHitTesting(false)
                    Spacer()
                    bottomHUD
                        .allowsHitTesting(false)
                }
                .padding(.horizontal, 22)
                .padding(.top, 14)
                .padding(.bottom, 14)

                crosshair
                    .allowsHitTesting(false)

                if showHit {
                    hitMarker
                        .allowsHitTesting(false)
                }

                if !session.toast.isEmpty {
                    VStack {
                        Text(session.toast)
                            .font(.system(size: 12, weight: .black, design: .rounded))
                            .foregroundStyle(.white)
                            .padding(.horizontal, 12)
                            .padding(.vertical, 6)
                            .background(Color.black.opacity(0.5))
                            .clipShape(Capsule())
                            .padding(.top, 52)
                        Spacer()
                    }
                    .allowsHitTesting(false)
                }

                HStack(spacing: 0) {
                    Color.clear
                        .frame(width: geometry.size.width * 0.40)
                        .contentShape(Rectangle())
                        .gesture(joystickGesture)
                    Color.clear
                        .contentShape(Rectangle())
                        .gesture(lookGesture)
                }
                .ignoresSafeArea()
                .zIndex(1)

                VStack {
                    Spacer()
                    HStack(alignment: .bottom) {
                        joystickVisual
                            .allowsHitTesting(false)
                        Button { session.isCrouching.toggle() } label: {
                            controlButton(session.isCrouching ? "EM PÉ" : "BAIXO", diameter: 52, active: session.isCrouching)
                        }
                        .padding(.leading, 6)
                        .padding(.bottom, 30)
                        Button { session.jumpTrigger += 1 } label: {
                            controlButton("PULO", diameter: 52)
                        }
                        .padding(.leading, 6)
                        .padding(.bottom, 30)
                        Spacer()
                        controls
                            .zIndex(3)
                    }
                    .padding(.horizontal, 22)
                    .padding(.bottom, 16)
                }
                .zIndex(2)

                if session.isDead {
                    deathCard
                        .zIndex(8)
                }
            }
            .background(Color.black)
            .preferredColorScheme(.dark)
            .onChange(of: session.hitTick) { _ in
                showHit = true
                let tick = session.hitTick
                DispatchQueue.main.asyncAfter(deadline: .now() + 0.16) {
                    if session.hitTick == tick { showHit = false }
                }
            }
        }
    }

    private var crosshair: some View {
        let gap = session.spread
        return ZStack {
            Rectangle().fill(Color.white.opacity(0.9)).frame(width: 10, height: 1.6).offset(x: -(gap + 5))
            Rectangle().fill(Color.white.opacity(0.9)).frame(width: 10, height: 1.6).offset(x: gap + 5)
            Rectangle().fill(Color.white.opacity(0.9)).frame(width: 1.6, height: 10).offset(y: -(gap + 5))
            Rectangle().fill(Color.white.opacity(0.9)).frame(width: 1.6, height: 10).offset(y: gap + 5)
            if session.isAiming {
                Circle().stroke(Color.cyan.opacity(0.52), lineWidth: 1).frame(width: 34, height: 34)
            }
            Circle()
                .fill(Color.white)
                .frame(width: 2.2, height: 2.2)
                .overlay(Circle().stroke(Color.black.opacity(0.72), lineWidth: 0.7))
        }
    }

    private var hitMarker: some View {
        VStack(spacing: 4) {
            ZStack {
                Rectangle()
                    .fill(session.hitWasHead ? Color.yellow : Color.white)
                    .frame(width: 16, height: 2)
                    .rotationEffect(.degrees(45))
                Rectangle()
                    .fill(session.hitWasHead ? Color.yellow : Color.white)
                    .frame(width: 16, height: 2)
                    .rotationEffect(.degrees(-45))
            }
            if session.hitWasHead {
                Text("HEADSHOT")
                    .font(.system(size: 11, weight: .black, design: .rounded))
                    .foregroundStyle(.yellow)
            }
        }
        .offset(y: -34)
    }

    private var topHUD: some View {
        HStack(alignment: .top, spacing: 8) {
            VStack(alignment: .leading, spacing: 3) {
                Text("NEXUS STRIKE").font(.system(size: 13, weight: .black, design: .rounded))
                Text("TREINO • DESERTO").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundStyle(.white.opacity(0.66))
                HStack(spacing: 5) {
                    Circle().fill(Color.green).frame(width: 5, height: 5)
                    Text("WAVE \(session.wave)  •  KILLS \(session.kills)")
                        .font(.system(size: 10, weight: .bold, design: .monospaced))
                }
                .padding(.top, 4)
            }
            .foregroundStyle(.white)
            .padding(10)
            .background(hudPanel)

            Spacer(minLength: 4)

            HStack(alignment: .top, spacing: 8) {
                VStack(alignment: .trailing, spacing: 3) {
                    Text(timeString(session.elapsedSeconds))
                        .font(.system(size: 17, weight: .bold, design: .monospaced))
                    Text("FPS TRAINING")
                        .font(.system(size: 8, weight: .bold, design: .monospaced))
                        .foregroundStyle(.white.opacity(0.6))
                }
                .foregroundStyle(.white)
                .padding(10)
                .background(hudPanel)
                radar
            }
        }
    }

    private var hudPanel: some View {
        RoundedRectangle(cornerRadius: 12, style: .continuous)
            .fill(Color.black.opacity(0.48))
            .overlay(
                RoundedRectangle(cornerRadius: 12, style: .continuous)
                    .stroke(Color.white.opacity(0.13), lineWidth: 1)
            )
    }

    private var radar: some View {
        ZStack {
            Circle().fill(Color.black.opacity(0.64)).frame(width: 68, height: 68)
            Circle().stroke(Color.cyan.opacity(0.62), lineWidth: 1).frame(width: 62, height: 62)
            Rectangle().fill(Color.cyan.opacity(0.20)).frame(width: 54, height: 1)
            Rectangle().fill(Color.cyan.opacity(0.20)).frame(width: 1, height: 54)
            Circle().fill(Color.cyan).frame(width: 5, height: 5)
            ForEach(Array(session.blips.enumerated()), id: \.offset) { _, blip in
                Circle().fill(Color.orange).frame(width: 5, height: 5)
                    .offset(x: blip.x * 24, y: blip.y * 24)
            }
        }
        .padding(.leading, 12)
    }

    private var bottomHUD: some View {
        HStack(alignment: .bottom, spacing: 8) {
            VStack(alignment: .leading, spacing: 5) {
                Text("HP  \(session.health)").font(.system(size: 12, weight: .bold, design: .monospaced))
                GeometryReader { proxy in
                    ZStack(alignment: .leading) {
                        Capsule().fill(.white.opacity(0.22))
                        Capsule().fill(session.health > 30 ? Color.green : Color.red)
                            .frame(width: proxy.size.width * CGFloat(max(0, session.health)) / 100)
                    }
                }
                .frame(width: 104, height: 5)
                Text("ARMOR  \(session.armor)").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundStyle(.white.opacity(0.75))
            }
            .foregroundStyle(.white)
            .padding(10)
            .background(hudPanel)

            Spacer(minLength: 8)

            VStack(alignment: .trailing, spacing: 3) {
                Text(String(format: "%02d", session.ammo))
                    .font(.system(size: 27, weight: .black, design: .rounded))
                    .foregroundStyle(session.ammo <= 8 ? Color.orange : Color.white)
                Text(session.reloading ? "RECARREGANDO" : "/ \(session.reserveAmmo)  •  \(session.selectedWeapon == 1 ? "9MM" : (session.selectedWeapon == 2 ? "FACA" : "5.56 MM"))")
                    .font(.system(size: 9, weight: .bold, design: .monospaced))
                    .foregroundStyle(.white.opacity(0.82))
                    .lineLimit(1)
                    .minimumScaleFactor(0.8)
                ZStack(alignment: .leading) {
                    Capsule().fill(Color.white.opacity(0.18))
                    Capsule().fill(Color.orange)
                        .frame(width: 78 * CGFloat(session.reloading ? session.reloadProgress : 0))
                }
                .frame(width: 78, height: 4)
                .opacity(session.reloading ? 1 : 0)
            }
            .foregroundStyle(.white)
            .padding(10)
            .background(hudPanel)
        }
        .padding(.bottom, 118)
    }

    private var joystickVisual: some View {
        ZStack {
            Circle().fill(.black.opacity(0.42)).frame(width: 112, height: 112)
                .overlay(Circle().stroke(Color.cyan.opacity(0.48), lineWidth: 1))
            Circle().fill(.white.opacity(0.24)).frame(width: 46, height: 46)
                .overlay(Circle().stroke(Color.white.opacity(0.78), lineWidth: 1))
                .offset(x: session.joystick.width * 30, y: session.joystick.height * 30)
        }
    }

    private var controls: some View {
        HStack(alignment: .center, spacing: 5) {
            Button { session.weaponCycleTrigger += 1 } label: {
                controlButton("ARMA", diameter: 42, active: session.selectedWeapon != 0)
            }
            Button { session.grenadeTrigger += 1 } label: {
                controlButton("HE", diameter: 42, accent: true)
            }
            Button { session.isAiming.toggle() } label: {
                controlButton(session.isAiming ? "AIM ON" : "MIRA", diameter: 46, active: session.isAiming)
            }
            FireHoldButton(
                onPress: {
                    session.fireTrigger += 1
                    session.isFiring = true
                },
                onRelease: {
                    session.isFiring = false
                }
            )
            .frame(width: 66, height: 66)
            .zIndex(20)
            .accessibilityLabel("Segurar para atirar")
            Button { session.reloadTrigger += 1 } label: {
                controlButton("RELOAD", diameter: 44)
            }
        }
        .buttonStyle(.plain)
    }

    private var deathCard: some View {
        ZStack {
            Color.black.opacity(0.55).ignoresSafeArea()
            VStack(spacing: 10) {
                Text("ELIMINADO")
                    .font(.system(size: 28, weight: .black, design: .rounded))
                Text("WAVE \(session.wave)   •   \(session.kills) KILLS")
                    .font(.system(size: 12, weight: .bold, design: .monospaced))
                    .foregroundStyle(.white.opacity(0.75))
                Button {
                    session.isFiring = false
                    session.isAiming = false
                    session.isCrouching = false
                    session.restartToken += 1
                } label: {
                    Text("DE NOVO")
                        .font(.system(size: 14, weight: .black, design: .rounded))
                        .foregroundStyle(.black)
                        .padding(.horizontal, 22)
                        .padding(.vertical, 10)
                        .background(Color.orange)
                        .clipShape(Capsule())
                }
                .buttonStyle(.plain)
                .padding(.top, 6)
            }
            .foregroundStyle(.white)
            .padding(22)
            .background(Color.black.opacity(0.72))
            .overlay(RoundedRectangle(cornerRadius: 16).stroke(Color.cyan.opacity(0.42), lineWidth: 1))
            .clipShape(RoundedRectangle(cornerRadius: 16))
        }
    }

    private func controlButton(_ title: String, diameter: CGFloat, accent: Bool = false, active: Bool = false) -> some View {
        Text(title)
            .font(.system(size: accent ? 12 : 9, weight: .black, design: .rounded))
            .foregroundStyle(.white)
            .frame(width: diameter, height: diameter)
            .background(accent || active ? Color.orange.opacity(0.88) : Color.black.opacity(0.66))
            .overlay(Circle().stroke(active ? Color.orange : Color.cyan.opacity(0.58), lineWidth: 1))
            .clipShape(Circle())
    }

    private var joystickGesture: some Gesture {
        DragGesture(minimumDistance: 0)
            .onChanged { value in
                let vector = value.translation
                let length = sqrt(vector.width * vector.width + vector.height * vector.height)
                let scale = length > 42 ? 42 / length : 1
                session.joystick = CGSize(width: vector.width * scale / 42, height: vector.height * scale / 42)
            }
            .onEnded { _ in session.joystick = .zero }
    }

    private var lookGesture: some Gesture {
        DragGesture(minimumDistance: 0)
            .onChanged { value in session.lookTranslation = value.translation }
            .onEnded { _ in session.lookTranslation = .zero }
    }

    private func timeString(_ seconds: Int) -> String {
        String(format: "%02d:%02d", seconds / 60, seconds % 60)
    }
}

private struct GameControllerRepresentable: UIViewControllerRepresentable {
    let session: GameSession

    func makeUIViewController(context: Context) -> GameViewController {
        GameViewController(session: session)
    }

    func updateUIViewController(_ controller: GameViewController, context: Context) {}

    static func dismantleUIViewController(_ controller: GameViewController, coordinator: ()) {
        controller.shutdown()
    }
}


/// UIKit control with explicit touch-down/up events so the automatic-fire state
/// cannot be lost when SwiftUI gesture recognizers compete with the look joystick.
private struct FireHoldButton: UIViewRepresentable {
    let onPress: () -> Void
    let onRelease: () -> Void

    func makeCoordinator() -> Coordinator {
        Coordinator(onPress: onPress, onRelease: onRelease)
    }

    func makeUIView(context: Context) -> UIButton {
        let button = UIButton(type: .custom)
        button.setTitle("FIRE", for: .normal)
        button.titleLabel?.font = .systemFont(ofSize: 12, weight: .black)
        button.setTitleColor(.white, for: .normal)
        button.backgroundColor = UIColor(red: 1, green: 0.48, blue: 0.12, alpha: 0.86)
        button.layer.borderColor = UIColor.white.withAlphaComponent(0.72).cgColor
        button.layer.borderWidth = 1
        button.layer.cornerRadius = 33
        button.clipsToBounds = true
        button.addTarget(context.coordinator, action: #selector(Coordinator.press), for: .touchDown)
        button.addTarget(context.coordinator, action: #selector(Coordinator.endPress), for: [.touchUpInside, .touchUpOutside, .touchCancel])
        button.addTarget(context.coordinator, action: #selector(Coordinator.press), for: .touchDragEnter)
        button.addTarget(context.coordinator, action: #selector(Coordinator.endPress), for: .touchDragExit)
        return button
    }

    func updateUIView(_ uiView: UIButton, context: Context) {
        context.coordinator.onPress = onPress
        context.coordinator.onRelease = onRelease
    }

    static func dismantleUIView(_ uiView: UIButton, coordinator: Coordinator) {
        coordinator.endPress()
    }

    final class Coordinator: NSObject {
        var onPress: () -> Void
        var onRelease: () -> Void
        private var isPressed = false

        init(onPress: @escaping () -> Void, onRelease: @escaping () -> Void) {
            self.onPress = onPress
            self.onRelease = onRelease
        }

        @objc func press() {
            guard !isPressed else { return }
            isPressed = true
            onPress()
        }

        @objc func endPress() {
            guard isPressed else { return }
            isPressed = false
            onRelease()
        }
    }
}
