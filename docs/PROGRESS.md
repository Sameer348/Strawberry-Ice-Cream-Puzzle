# Strawberry Ice Cream World: progress checklist

Only items that were actually executed are ticked. "Verified" means a command or
test ran and its output was checked; nothing here claims store approval.

## Milestone 1: project setup
- [x] Tooling check (Flutter 3.47.0, Xcode 27.0, Android SDK, NDK r27c + 28.2)
- [x] Integration package: `flutter_embed_unity` 2.2.1 (Unity package `com.learntoflutter.flutter_embed_unity_6000_0` #v2.2.1)
- [x] Flutter project `com.qurat.strawberryicecream`, Android + iOS, portrait
- [x] Event protocol (`docs/EVENT_PROTOCOL.md`) with validation, dedupe, queueing, timeout
- [x] Local-only progress store with corrupt-save recovery
- [x] Unity 6000.3.30f1 installed (Android + OpenJDK + iOS modules), Personal licence
- [x] Unity project configures and compiles in batch mode (`BuildConfigurator.Configure`)
- [x] Unity package manifest kept minimal; lock file checked: no analytics, purchasing, ads or services packages

## Milestone 2: Flutter screens
- [x] Home, modes, levels, recipes, rewards, level complete, settings, game screen (HUD, pause, error)
- [x] 40 Flutter tests passed (earlier session); `flutter analyze` clean

## Milestone 3: Unity game content
- [x] Procedural toon meshes, CandyToon URP shader, particle shader, chef + 6 customers
- [x] Step-based gameplay: Strawberry Lab (16 steps), Cone, Cup, Sundae, Popsicle, Gelato + Truck
- [x] 30 levels, owned items change decor and choices
- [x] Unity EditMode tests: 5/5 passed
- [x] Unity PlayMode playthrough of all 30 levels through the bridge: 30/30 passed (3 stars each, auto-pilot)

## Milestone 4: Android integration
- [x] Export to `android/unityLibrary` (`tools/export_unity.sh android`, arm64-v8a + armeabi-v7a)
  - Unity 6000.3 cannot parse cmdline-tools 23 output; the export uses a symlinked
    SDK view (`~/Library/Android/unity-sdk-view`) with cmdline-tools 16.0
  - compileSdk/targetSdk 36 (AGP 9.1 limit), minSdk 25 (Unity requirement)
  - Graphics: OpenGLES3 first, Vulkan fallback (Vulkan drew only the clear colour on the emulator)
- [x] Emulator (API 35, arm64): home, Play opens Unity, 3D scene visible, full
      Strawberry Lab level 1 played by hand, `levelCompleted` saved stars and
      unlocked the next level (checked after force-stop + relaunch)
- [x] `flutter build appbundle --release` (95.9 MB) and `flutter build apk --release` (179.8 MB) succeeded
- [x] Release APK permissions checked with `aapt2`: no INTERNET or other dangerous permissions
- [ ] Signed upload build (owner's keystore via `android/key.properties`)

## Milestone 5: iOS integration
- [x] Export to `ios/unityLibrary` (`tools/export_unity.sh ios-sim`), `tools/link_unity_ios.rb`
      links the workspace, embeds UnityFramework, fixes the scheme
- [x] Simulator build with `xcodebuild` (workspace, Debug, arm64) succeeded
- [ ] `flutter build ios --simulator` still fails to link UnityFramework (use xcodebuild, see README)
- [x] iPhone 17 Pro Max simulator: full Strawberry Lab level 1 played by hand, level complete, progress saved
- [x] iPad Pro 13" simulator: Strawberry Lab level 1 and Cone Studio level 1 played by hand
- [x] MSAA disabled (iOS simulator rendered a black scene with MSAA 4×)
- [ ] Device/App Store build (`tools/export_unity.sh ios`, owner's Apple team + signing)

## Milestone 6: polish and fixes from manual play
- [x] App icon (all sizes), adaptive Android icon, launch screens (iOS + Android)
- [x] Gentler star rules: only real stuck steps and wrong orders cost stars
- [x] Fixed: faucet hid the fruit, white sugar on white counter, knife stayed on screen,
      Done button scrolled off, chef smile looked like a frown
- [x] Option bar uses bigger tiles and stays centred on tablets
- [x] Overlapping wiggle/squash tweens share one resting scale (one strawberry was
      once left tiny on iPad); not yet re-checked on a device
- [x] Unity tests after all fixes: EditMode 5/5, PlayMode 30/30 passed
- [x] `flutter analyze lib` clean, `flutter test` 40/40 passed

## Milestone 7: privacy
- [x] Static audit + release APK audit: see `PRIVACY_AUDIT.md`
- [ ] Runtime traffic capture on a real device (not done)

## Milestone 8: store material
- [x] Store texts (`docs/STORE_LISTING.md`), listing summary (`store/README.md`)
- [x] Privacy policy (`docs/privacy.html`, GitHub Pages)
- [x] Screenshots: iPhone 6.9" (8), iPad 13" (8), Android phone (6), each also with captions in `store/screenshots_captioned/`; feature graphic, icons
- [ ] Store submission (owner action; approval can't be known in advance)
