<p align="center">
  <img src="store/icon/app_icon_1024.png" width="160" alt="Strawberry Ice Cream World app icon">
</p>

<h1 align="center">Strawberry Ice Cream World</h1>

<p align="center"><b>Make yummy 3D ice cream treats: no ads, no internet, just play!</b></p>

<p align="center">
  <a href="https://sameer348.github.io/Strawberry-Ice-Cream-Puzzle/privacy.html">Privacy Policy</a> ·
  <a href="docs/STORE_LISTING.md">Store listing</a> ·
  <a href="store/README.md">Store assets</a> ·
  <a href="https://github.com/Sameer348/Strawberry-Ice-Cream-Puzzle/issues">Support</a>
</p>

| | |
|---|---|
| **Category** | Games › Educational (primary), Games › Casual (secondary), Kids |
| **Price** | Free, no in-app purchases, no ads |
| **Platforms** | iPhone, iPad, Android phones & tablets (portrait) |
| **Privacy** | No data collected, no accounts, works fully offline ([audit](docs/PRIVACY_AUDIT.md)) |
| **Privacy policy URL** | https://sameer348.github.io/Strawberry-Ice-Cream-Puzzle/privacy.html |

## Description

Welcome to Strawberry Ice Cream World, a happy 3D kitchen where little chefs
make their own frozen treats!

Pick ripe strawberries, wash and slice them, blend, churn and freeze your very
own ice cream. Then scoop it into a crunchy cone or a cute cup and decorate it
with sprinkles, syrup, cherries and more.

**Six fun places to play**
- Strawberry Lab: make ice cream from fresh fruit, step by step
- Cone Studio: stack scoops on waffle, chocolate and sugar cones
- Cup Studio: build colourful cup creations
- Sundae Studio: sauces, cream, nuts and a cherry on top
- Popsicle Factory: pour, freeze and dip your own ice pops
- Gelato Corner + Ice Cream Truck: serve smiling customers their orders

**Collect and unlock**
- 30 levels with stars for every treat
- A recipe book that fills up as you play
- New flavors, toppings, cones, cups, shop decorations and truck decorations

**Made for kids and parents**
- No ads and no in-app purchases
- No accounts, no chat, no links out of the game
- Works fully offline, and progress stays on the device
- Big, easy buttons and gentle hints, and every finished treat earns stars

## Screenshots

Captioned store screenshots are in [`store/screenshots_captioned/`](store/screenshots_captioned/)
and the plain captures in [`store/screenshots/`](store/screenshots/).

### iPhone (6.9", 1320×2868)
<table><tr><td><img src="store/screenshots_captioned/iphone/01_home.png" width="190" alt="home"></td><td><img src="store/screenshots_captioned/iphone/02_pick_strawberries.png" width="190" alt="pick strawberries"></td><td><img src="store/screenshots_captioned/iphone/03_wash.png" width="190" alt="wash"></td><td><img src="store/screenshots_captioned/iphone/04_chop.png" width="190" alt="chop"></td></tr></table>
<table><tr><td><img src="store/screenshots_captioned/iphone/05_blender.png" width="190" alt="blender"></td><td><img src="store/screenshots_captioned/iphone/06_decorate.png" width="190" alt="decorate"></td><td><img src="store/screenshots_captioned/iphone/07_level_complete.png" width="190" alt="level complete"></td><td><img src="store/screenshots_captioned/iphone/08_game_modes.png" width="190" alt="game modes"></td></tr></table>

### iPad (13", 2064×2752)
<table><tr><td><img src="store/screenshots_captioned/ipad/01_home.png" width="200" alt="home"></td><td><img src="store/screenshots_captioned/ipad/02_pick_strawberries.png" width="200" alt="pick strawberries"></td><td><img src="store/screenshots_captioned/ipad/03_wash.png" width="200" alt="wash"></td><td><img src="store/screenshots_captioned/ipad/04_chop.png" width="200" alt="chop"></td></tr></table>
<table><tr><td><img src="store/screenshots_captioned/ipad/05_blender.png" width="200" alt="blender"></td><td><img src="store/screenshots_captioned/ipad/06_level_complete.png" width="200" alt="level complete"></td><td><img src="store/screenshots_captioned/ipad/07_game_modes.png" width="200" alt="game modes"></td><td><img src="store/screenshots_captioned/ipad/08_cone_decorate.png" width="200" alt="cone decorate"></td></tr></table>

### Android (1080×2160)
<table><tr><td><img src="store/screenshots_captioned/android/01_home.png" width="230" alt="home"></td><td><img src="store/screenshots_captioned/android/02_pick_strawberries.png" width="230" alt="pick strawberries"></td><td><img src="store/screenshots_captioned/android/03_slice.png" width="230" alt="slice"></td></tr></table>
<table><tr><td><img src="store/screenshots_captioned/android/04_choose_cone_or_cup.png" width="230" alt="choose cone or cup"></td><td><img src="store/screenshots_captioned/android/05_decorate.png" width="230" alt="decorate"></td><td><img src="store/screenshots_captioned/android/06_well_done.png" width="230" alt="well done"></td></tr></table>

### Feature graphic (Google Play)
<img src="store/feature_graphic_1024x500.png" width="600" alt="Feature graphic">

---

## About the project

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
