import UIKit
import QuartzCore
import SwiftUI

final class GameSession: ObservableObject {
    @Published var health = 100
    @Published var armor = 100
    @Published var ammo = 30
    @Published var reserveAmmo = 90
    @Published var wave = 1
    @Published var kills = 0
    @Published var elapsedSeconds = 0
    @Published var joystick = CGSize.zero
    @Published var lookTranslation = CGSize.zero
    @Published var lookSensitivity: CGFloat = {
        let stored = UserDefaults.standard.double(forKey: "nexus.lookSensitivity")
        return stored == 0 ? 1.0 : CGFloat(stored)
    }()
    @Published var isAiming = false
    @Published var isCrouching = false
    @Published var fireTrigger = 0
    @Published var isFiring = false
    @Published var reloadTrigger = 0
    @Published var jumpTrigger = 0
    @Published var weaponCycleTrigger = 0
    @Published var grenadeTrigger = 0
    @Published var selectedWeapon = 0
    @Published var sensitivityADS: CGFloat = 0.72
    @Published var gyroEnabled = false
    @Published var pain: Double = 0
    @Published var spread: CGFloat = 8
    @Published var blips: [CGPoint] = []
    @Published var reloading = false
    @Published var reloadProgress: Double = 0
    @Published var toast = "ONDA 1"
    @Published var hitTick = 0
    @Published var hitWasHead = false
    @Published var isDead = false
    var restartToken = 0
}

final class GameViewController: UIViewController {
    private let session: GameSession
    private var gameScene: FPSGameScene?
    private var realityKitHost: RealityKitSceneHost?
    private var displayLink: CADisplayLink?
    private var preparationTask: Task<Void, Never>?
    private let loadingIndicator = UIActivityIndicatorView(style: .large)
    private let loadingLabel = UILabel()
    private var warmupFramesRemaining = 0
    private var lastWeaponAmmo = -1
    private var lastWeaponFireTrigger = -1

    init(session: GameSession) {
        self.session = session
        super.init(nibName: nil, bundle: nil)
    }

    required init?(coder: NSCoder) {
        return nil
    }

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = .black

        // Show feedback immediately, then warm shared RealityKit resources
        // before constructing the arena and starting the frame loop.
        loadingIndicator.translatesAutoresizingMaskIntoConstraints = false
        loadingIndicator.color = .white
        loadingIndicator.startAnimating()
        loadingLabel.translatesAutoresizingMaskIntoConstraints = false
        loadingLabel.text = "CARREGANDO ARENA..."
        loadingLabel.textColor = .white
        loadingLabel.font = .systemFont(ofSize: 14, weight: .bold)
        loadingLabel.textAlignment = .center
        loadingLabel.accessibilityIdentifier = "arena-loading-label"
        view.addSubview(loadingIndicator)
        view.addSubview(loadingLabel)
        NSLayoutConstraint.activate([
            loadingIndicator.centerXAnchor.constraint(equalTo: view.centerXAnchor),
            loadingIndicator.centerYAnchor.constraint(equalTo: view.centerYAnchor, constant: -18),
            loadingLabel.centerXAnchor.constraint(equalTo: view.centerXAnchor),
            loadingLabel.topAnchor.constraint(equalTo: loadingIndicator.bottomAnchor, constant: 14)
        ])

        preparationTask = Task { @MainActor [weak self] in
            guard let self else { return }

            // Put the non-AR RealityKit view on screen immediately. Its sky background
            // remains visible while textures and models decode asynchronously.
            let simulation = FPSGameScene(session: self.session)
            let host = RealityKitSceneHost(frame: self.view.bounds)
            host.view.autoresizingMask = [.flexibleWidth, .flexibleHeight]
            host.view.backgroundColor = UIColor(red: 0.18, green: 0.22, blue: 0.25, alpha: 1)
            self.view.insertSubview(host.view, belowSubview: self.loadingIndicator)
            self.realityKitHost = host
            self.gameScene = simulation

            async let textureWarmup: Void = RealityKitResourceCache.prewarm()
            async let weaponLoad = RealityKitAssetLoader.loadWeaponModels()
            let weaponTemplates = await weaponLoad
            await textureWarmup
            guard !Task.isCancelled else { return }

            host.refreshMaterialsFromCache()
            host.setWeaponTemplates(weaponTemplates)
            await host.prepare(initialEnemies: simulation.enemyRenderSnapshots())
            guard !Task.isCancelled, self.viewIfLoaded?.window != nil else { return }

            // Keep the overlay for two rendered frames so RealityKit can compile
            // its first-use pipelines before the player sees the arena.
            self.warmupFramesRemaining = 2
            self.preparationTask = nil
            self.startRenderLoop()
        }
    }

    override func viewWillAppear(_ animated: Bool) {
        super.viewWillAppear(animated)
        if gameScene != nil { startRenderLoop() }
    }

    override func viewWillDisappear(_ animated: Bool) {
        super.viewWillDisappear(animated)
        stopRenderLoop()
    }

    private func startRenderLoop() {
        guard displayLink == nil else { return }
        let link = CADisplayLink(target: self, selector: #selector(renderFrame(_:)))
        link.preferredFramesPerSecond = 60
        link.add(to: .main, forMode: .common)
        displayLink = link
    }

    private func stopRenderLoop() {
        displayLink?.invalidate()
        displayLink = nil
    }

    @objc private func renderFrame(_ link: CADisplayLink) {
        guard let gameScene, let host = realityKitHost else { return }
        gameScene.updateFrame(at: link.timestamp)
        let deltaTime = Float(min(max(link.duration, 1.0 / 120.0), 1.0 / 20.0))
        host.synchronizeCamera(from: gameScene.cameraSnapshot())
        host.synchronizeEnemies(gameScene.enemyRenderSnapshots(), deltaTime: deltaTime)

        let moving = hypot(session.joystick.width, session.joystick.height) > 0.12
        let fired = session.fireTrigger != lastWeaponFireTrigger || session.ammo < lastWeaponAmmo
        lastWeaponFireTrigger = session.fireTrigger
        lastWeaponAmmo = session.ammo
        host.synchronizeWeapon(
            deltaTime: deltaTime,
            moving: moving && !session.isDead,
            aiming: session.isAiming && !session.isDead,
            crouched: session.isCrouching && !session.isDead,
            dead: session.isDead,
            reloadProgress: session.reloading ? Float(session.reloadProgress) : -1,
            selectedSlot: session.selectedWeapon,
            fired: fired
        )

        if warmupFramesRemaining > 0 {
            warmupFramesRemaining -= 1
            if warmupFramesRemaining == 0 {
                loadingIndicator.stopAnimating()
                loadingIndicator.removeFromSuperview()
                loadingLabel.removeFromSuperview()
            }
        }
    }

    func shutdown() {
        preparationTask?.cancel()
        preparationTask = nil
        loadingIndicator.stopAnimating()
        loadingIndicator.removeFromSuperview()
        loadingLabel.removeFromSuperview()
        warmupFramesRemaining = 0
        stopRenderLoop()
        realityKitHost?.view.removeFromSuperview()
        realityKitHost = nil
        gameScene = nil
    }

    override var prefersStatusBarHidden: Bool { true }
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .landscape }

    deinit {
        displayLink?.invalidate()
        realityKitHost?.view.removeFromSuperview()
        realityKitHost = nil
        gameScene = nil
    }
}
