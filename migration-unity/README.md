# NEXUS STRIKE

Native iPhone FPS built with **Swift, SwiftUI and RealityKit**.

- Bundle ID: `com.nexusstrike.game`
- iOS deployment target: 16.0
- Rendering and gameplay scene: RealityKit / Metal (non-AR)
- Build: Codemagic with XcodeGen
- Distribution artifact: unsigned IPA for AltStore sideloading

## Build

Codemagic installs XcodeGen, compiles the native iOS app in Release configuration with code signing disabled, and packages an unsigned IPA. Import the IPA into AltStore and sign it with your Apple ID.

## Play

Desert training range. Drag the left side to move, the right side to look.

- **FIRE** shoots. Hip-fire spreads; **MIRA** tightens the sight and slows you down.
- **BAIXO** crouches behind crates. Stand to shoot over low cover, crouch to break line of sight.
- **RELOAD** swaps the magazine (also automatic when the mag runs dry).
- Headshots drop a bot in one hit. Body shots take three.
- Bots move, aim, strafe and shoot back. Clear the wave, then the next one comes in harder.
- When you drop, tap **DE NOVO**.

## Procedural characters and animation

The lobby operator and combat enemies are built at runtime in Swift using RealityKit primitives. A named transform hierarchy provides articulated pivots for the hips, spine, head, arms, hands, fingers, legs, knees and feet. The same procedural rig drives idle breathing, walking/running gait, aiming, crouch and death poses.

The current implementation is a segmented rigid-part rig: each body segment follows its parent pivot. It does not yet use a single continuous mesh with weighted vertex skinning. This keeps character creation self-contained in the iOS project and removes the Dropbox FBX/character conversion steps from the build.

The first-person rifle can use the committed `AssaultRifle.usdz`; the weapon rig has a procedural fallback. No character model or animation downloads are required at build time.

## Materials and arena

The desert arena is assembled with native RealityKit geometry and PBR materials. The Codemagic workflow prepares optimized 1K material maps for concrete, wood and plaster. The simulation uses native Swift vector math for movement, line-of-sight, arena collision, enemy targeting, bullet impacts and grenade damage. No AR camera session or SceneKit renderer is used.

This is still a training prototype with no online match. Performance and gameplay balance should be checked on the iPhone used for testing.

## Platform folders

- `iOS/`: organization notes for the native Swift/SwiftUI/RealityKit app. The build-critical files remain in `Sources/` so the existing Codemagic/XcodeGen workflow keeps working.
- `Android/`: reserved for the future Unity-based Android implementation. The Unity project has not been created yet.

Platform-specific code and build pipelines remain separate.
