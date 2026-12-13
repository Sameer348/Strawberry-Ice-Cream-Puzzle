# Store assets: Strawberry Ice Cream World

Everything needed to fill in the App Store Connect and Google Play Console
listings. Nothing here has been submitted, and store review results can't be
known in advance.

| What | File / value |
|---|---|
| App name | Strawberry Ice Cream World |
| Subtitle (iOS, ≤ 30) | Make yummy 3D ice cream |
| Short description (Play, ≤ 80) | Make yummy 3D ice cream treats: no ads, no internet, just play! |
| Full description | [`../docs/STORE_LISTING.md`](../docs/STORE_LISTING.md#full-description) |
| Keywords (iOS) | ice cream,kids,cooking,dessert,strawberry,popsicle,sundae,gelato,chef,toddler |
| Primary category | Games › Educational (App Store) / Educational (Google Play) |
| Secondary category | Games › Casual (App Store) |
| Audience | Kids (App Store Kids category: ages 6–8 suggested; Play: Designed for Families, ages 5 & under / 6–8) |
| Privacy policy URL | https://sameer348.github.io/Strawberry-Ice-Cream-Puzzle/privacy.html |
| Support URL | https://github.com/Sameer348/Strawberry-Ice-Cream-Puzzle/issues |
| Price | Free, no in-app purchases, no ads |
| Bundle id / package | iOS `com.libaasmahal.strawberryicecream` (Libaas Mahal team) · Android `com.qurat.strawberryicecream` |

## Icons
- `icon/app_icon_1024.png`: App Store icon (1024×1024, no transparency)
- `icon/play_store_icon_512.png`: Google Play hi-res icon (512×512)
- `feature_graphic_1024x500.png`: Google Play feature graphic

## Screenshots
| Folder | Size | Device used | Store slot |
|---|---|---|---|
| `screenshots/iphone/` | 1320×2868 | iPhone 17 Pro Max simulator | App Store iPhone 6.9" |
| `screenshots/ipad/` | 2064×2752 | iPad Pro 13-inch (M5) simulator | App Store iPad 13" |
| `screenshots/android/` | 1080×2160 | Android emulator (API 35, Pixel 7 profile, cropped to 2:1) | Google Play phone |

`screenshots_captioned/` has the same screenshots, same sizes, with a caption
on top. Upload these to the stores. They are made from the raw captures with
`python3 tools/make_captioned_screenshots.py`. Captions can be edited in that script.

All screenshots are real captures of the app. None are mock-ups. The Android
set was captured before a few small visual fixes (the chef's smile and the knife
leaving after chopping), so a fresh capture from a release build would match
the iOS shots better.

## Data safety / App Privacy answers
See [`../docs/PRIVACY_AUDIT.md`](../docs/PRIVACY_AUDIT.md). Fill in the store
questionnaires only after re-checking the final signed release build.
