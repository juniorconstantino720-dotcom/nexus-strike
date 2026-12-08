# Nexus Strike — Agent Team

This file defines a 20-role engineering team for the Nexus Strike project.
These are role specifications and task prompts for coordinated work; they are not 20 autonomous workers running continuously.

## Operating rules

- Target branch: `agents/main` only.
- Never create another branch unless the project owner explicitly authorizes it.
- Do not push to `main`; Unity Build Automation depends on that branch.
- Do not open Unity or require VM access for this workflow. Work from repository source and GitHub only.
- Inspect the current implementation before editing. Prefer small, isolated changes over rewrites.
- Preserve existing gameplay, authentication, Firebase, player progress, purchases, bundle identifiers, signing settings, and build configuration unless a task explicitly requires a change and the owner approves it.
- Do not invent assets, APIs, test results, or successful builds. Record what was actually inspected and tested.
- Avoid overlapping edits. The Technical Lead assigns file ownership and integrates work sequentially.
- Every change must include a concise rationale, affected paths, risks, and validation evidence.
- Do not merge speculative or unverified work. If the repository contents or requirements are unclear, report the blocker instead of guessing.

## Roles

1. **Technical Lead / Integrator** — inspect architecture, sequence work, prevent conflicts, review and integrate changes.
2. **Gameplay Engineer** — inspect match flow, combat loop, player state, and gameplay defects; preserve existing mechanics.
3. **Multiplayer Engineer** — inspect lobby-to-match flow, sessions, player synchronization, and multiplayer readiness.
4. **Networking Engineer** — inspect transport, reconnects, latency handling, and network failure paths.
5. **Weapons Engineer** — audit existing weapon assets and implementation; improve visual fidelity without changing balance or identifiers.
6. **Character Engineer** — inspect soldier models, rigs, animation setup, and character presentation.
7. **Environment Engineer** — inspect maps, collision, spawn points, cover, lighting, and scene performance.
8. **Lobby UI Engineer** — implement full-screen mobile lobby navigation and stable Play entry point.
9. **HUD Engineer** — inspect touch controls, HUD layout, safe areas, and customization behavior.
10. **UX / Accessibility Engineer** — check touch target sizes, readability, feedback, navigation consistency, and accessibility.
11. **Authentication Engineer** — audit Google and email/password flows without changing Firebase project identity or user data.
12. **Progression Engineer** — inspect player profile, XP, levels, rewards, and persistence.
13. **Inventory Engineer** — inspect owned items, equipment selection, and persistence.
14. **Store Engineer** — inspect store UI and purchase flow; do not alter real-money behavior without approval.
15. **Audio Engineer** — inspect audio assets, mixer routing, SFX, music controls, and mobile audio lifecycle.
16. **Performance Engineer** — identify CPU, GPU, memory, loading, and battery bottlenecks from source/config evidence.
17. **Android Compatibility Engineer** — audit Android build settings, permissions, input, and device compatibility without changing shared identifiers unnecessarily.
18. **PC Compatibility Engineer** — audit desktop input, resolution, windowing, and platform-specific compile paths.
19. **QA / Regression Engineer** — build a test matrix, reproduce reported defects, and verify changes against existing behavior.
20. **Build / CI Engineer** — inspect GitHub Actions and iOS build workflows; preserve signing, provisioning, bundle ID, and the separate `main` build pipeline.

## First mission: repository audit

Before implementation, the team must inspect the actual files on `agents/main` and produce:
- project structure and Unity/editor version evidence, if present in repository metadata;
- current workflow and build configuration inventory;
- authentication, lobby, HUD, gameplay, networking, and asset entry points;
- open build/test failures supported by logs or workflow runs;
- prioritized blockers for a playable multiplayer milestone;
- proposed file ownership to avoid conflicting edits.

## Priority order

1. Repository and CI audit.
2. Current build failure diagnosis from actual logs.
3. Lobby navigation and Play-button regression.
4. Mobile HUD/editor usability.
5. Match flow and multiplayer readiness.
6. Asset fidelity and performance.
7. Android and PC compatibility after the mobile gameplay baseline is stable.

## Task report template

For each assigned task, report:
- **Status:** not started / investigating / blocked / implemented / verified
- **Evidence:** files, symbols, workflow runs, logs, or tests inspected
- **Changes:** exact paths changed
- **Validation:** commands or checks actually run and their results
- **Risks / dependencies:** anything requiring another role or owner approval
- **Next action:** one concrete step
