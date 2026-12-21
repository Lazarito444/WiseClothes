# WiseClothes mobile (Flutter)

Android + iOS client for the WiseClothes API. Same five sections as web:
Closet, Outfits, Calendar, Community, Profile. UI strings and API codes are
localized in `lib/core/app_strings.dart` (en-US, es, pt-BR).

## Run

The API must be reachable and CORS-free for native clients:

```powershell
# Android emulator reaches the host machine at 10.0.2.2
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5199

# iOS simulator / desktop can use the default
flutter run
```

Plain-HTTP development is already allowed for local testing: the debug
Android manifest sets `usesCleartextTraffic` (release builds keep cleartext
blocked) and iOS `Info.plist` sets `NSAllowsLocalNetworking`.

## Gates

```powershell
flutter analyze   # lint gate (errors on unused imports, missing docs, var-over-final, relative imports)
flutter test
```

## Release signing (Android)

`android/key.properties` is git-ignored and read by `android/app/build.gradle.kts`:

1. Create a keystore once:
   `keytool -genkey -v -keystore upload-keystore.jks -keyalg RSA -keysize 2048 -validity 10000 -alias upload`
2. Copy `android/key.properties.example` to `android/key.properties` and fill it in.
3. `flutter build appbundle --release`

Without `key.properties`, release builds fall back to debug signing (local only).
iOS signing requires an Apple developer account and Xcode (not available on Windows).
