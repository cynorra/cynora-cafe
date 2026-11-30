# Tarla & Kafe (Farm & Cafe)

libGDX (Kotlin) + yerel Android + Firebase Spark planı ile geliştirilen, tarla-kafe bağlı ekonomisine sahip cozy mobil tycoon oyunu.

## Mimari
- `:core` — Saf Kotlin libGDX oyun mantığı, ekonomi/karakter kataloğu, çevrimdışı öncelikli CRC32 sağlamalı JSON kayıt ve Scene2D arayüzü.
- `:android` — `AndroidLauncher` (`compileSdk 36`, `targetSdk 36`, `minSdk 24`), Google Mobile Ads ödüllü reklam köprüsü ve Firebase Spark (Auth, Firestore, Remote Config, Analytics, Crashlytics) köprüsü.
- `assets/` — Ortak oyun varlıkları ve 12 renkli pastel stil paleti.

## Teknik Sürümler (Kapı 1)
- **libGDX:** `1.14.2`
- **AGP / Gradle:** `8.13.0` / `8.13` (Java 17, API 36 destekli)
- **Firebase BoM:** `35.2.0`
- **Google Mobile Ads:** `25.5.0`

## Derleme ve Test
```bash
# Birim testleri (:core)
./gradlew :core:test

# Debug APK derlemesi (:android)
./gradlew :android:assembleDebug
```

## Firebase Etkinleştirme
Firebase Console üzerinden oluşturduğunuz `google-services.json` dosyasını `android/google-services.json` konumuna kopyalayın; Gradle eklentileri (`google-services` ve `crashlytics`) otomatik olarak devreye girer.
