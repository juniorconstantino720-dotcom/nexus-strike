# NEXUS STRIKE — Unity project

This directory is the shared Unity project for iOS and Android. The directory name is retained for repository compatibility; it is no longer Android-only.

## Identity and upgrade compatibility

- Required application identifier on iOS: `com.nexusstrike.game`.
- Required application identifier on Android: `com.nexusstrike.game`.
- `Assets/Editor/NexusBundleIdentifier.cs` enforces the identifiers when the Unity Editor loads and before a build.
- For an iOS update to install over the existing App Store app, the Apple Developer Team, signing/provisioning, and distribution channel must also match. A matching bundle ID alone does not guarantee an in-place update.

## Project

- Unity Editor baseline: 2022.3 LTS.
- Input System package: 1.7.0.
- Gameplay scripts: `Assets/Scripts`.
- Shared platform-neutral art should be placed in `Assets/Art` (models, textures, animation and audio).
- iOS and Android builds must be produced from this same Unity project, with platform-specific settings kept in Player Settings.

## Current migration state

The Unity gameplay scripts are being consolidated here. The project still requires scene/prefab wiring, asset import validation, and an actual Unity Editor build before it can replace the existing iOS implementation. The previous Swift/RealityKit implementation is retained outside this directory as a recovery reference until the Unity build is validated.

## Build identity checklist

1. Open this directory in Unity Hub using Unity 2022.3 LTS.
2. Allow Package Manager to resolve packages.
3. Confirm the NEXUS STRIKE menu reports `com.nexusstrike.game`.
4. Configure the existing Apple Developer Team and provisioning profile.
5. Build and test an upgrade over the currently installed app before release.
