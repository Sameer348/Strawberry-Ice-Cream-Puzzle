# Strawberry Ice Cream World

A cheerful, fully offline 3D ice cream making game for young children.
Flutter (menus, progress, rewards) with an embedded Unity 6 game (3D kitchen,
characters and step-by-step making), for Android and iOS, portrait only.

- 6 game modes: Strawberry Lab, Cone Studio, Cup Studio, Sundae Studio,
  Popsicle Factory, Gelato Corner + Ice Cream Truck
- 30 levels, 1–3 stars, recipe book, badges and unlockable flavors, toppings,
  cones, cups, shop decor and truck decor
- No ads, no in-app purchases, no accounts, no analytics, no network use;
  progress is saved only on the device

The title is set in one place: `lib/core/constants/app_config.dart`
(`appTitle`); the store/launcher label is in `AndroidManifest.xml`
(`android:label`) and `ios/Runner/Info.plist` (`CFBundleDisplayName`).

## Layout

| Path | What |
| --- | --- |
| `lib/` | Flutter app: screens, progress store, rewards, Unity bridge |
| `unity_project/` | Unity 6000.3 project (URP). All 3D content is procedural and original |
| `docs/EVENT_PROTOCOL.md` | Flutter ⇄ Unity message protocol |
| `docs/PROGRESS.md` | Milestone checklist (only verified items are ticked) |
| `docs/PRIVACY_AUDIT.md` | What was checked for privacy and how |
| `docs/privacy.html` | Privacy policy (served by GitHub Pages) |
| `docs/STORE_LISTING.md` | Draft store texts |
| `store/` | Icon, feature graphic, iPhone / iPad / Android screenshots, listing summary |
| `tools/` | Export, icon and Xcode link scripts |

## Requirements

- Flutter 3.47+ (stable)
- Unity **6000.3.30f1** with Android (+ OpenJDK) and iOS modules
- Android SDK with NDK **27.2.12479018** (Unity) and cmdline-tools **16.0**
  (Unity 6000.3 cannot read the output of newer cmdline-tools; the export script
  builds a symlinked SDK view at `~/Library/Android/unity-sdk-view`)
- Xcode 26+ and CocoaPods for iOS

The Unity exports (`android/unityLibrary`, `ios/unityLibrary`) are generated
and not committed. Create them before building the app.

## Build

```bash
# Android
tools/export_unity.sh android
flutter build appbundle --release      # needs your signing config, see below

# iOS simulator (Apple silicon)
tools/export_unity.sh ios-sim
ruby tools/link_unity_ios.rb
flutter build ios --simulator --debug --config-only
cd ios && xcodebuild -workspace Runner.xcworkspace -scheme Runner \
  -configuration Debug -sdk iphonesimulator \
  -destination 'generic/platform=iOS Simulator' \
  -derivedDataPath ../build/ios_dd ARCHS=arm64 build
# (plain `flutter build ios --simulator` currently fails to link
#  UnityFramework; building through the workspace with xcodebuild works)

# iOS device / App Store
tools/export_unity.sh ios
ruby tools/link_unity_ios.rb
flutter build ipa                       # needs your Apple team + signing
```

Tests:

```bash
flutter test
tools/export_unity.sh test   # Unity EditMode + PlayMode (plays all 30 levels)
```

## Release signing (owner action)

Signing keys are not in this repo and must never be committed.

- **Android:** create an upload keystore (`keytool -genkey -v -keystore
  upload-keystore.jks -keyalg RSA -keysize 2048 -validity 10000 -alias upload`),
  then add `android/key.properties` with `storeFile`, `storePassword`,
  `keyAlias` and `keyPassword`. `android/app/build.gradle.kts` picks it up
  automatically; without it, release builds are signed with the debug key
  (fine for testing, not for upload). The keystore and `key.properties` are
  git-ignored.
- **iOS:** open `ios/Runner.xcworkspace`, set your Team for Runner and
  UnityFramework, then archive.

## Privacy

See [docs/PRIVACY_AUDIT.md](docs/PRIVACY_AUDIT.md) for what has been verified.
The policy text is in [docs/privacy.html](docs/privacy.html).
