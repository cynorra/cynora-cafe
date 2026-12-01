# Tarla & Kafe — Unity 2D Projesi

Gerçek 2D FarmVille + Cozy Kafe dünyası için hazırlanmış eksiksiz Unity 6 / 2022.3 LTS C# proje iskeleti.

## Hızlı Başlangıç (3 Adım)
1. **Unity Hub** üzerinden `Unity 6000.0 LTS` (veya `2022.3 LTS`) sürümünü **Android Build Support** modülü ile kurun (~15 GB boş disk alanı gerekir).
2. Unity Hub'da **Add → Add project from disk** seçip bu klasörü açın:
   `d:\android-projeler\tarla-cafe-app\unity`
3. Unity Editor açıldığında üst menüden tek tıkla 2D sahneyi oluşturun:
   **`Tarla & Kafe → Create 2D Farm & Cafe Scene`**
   Ardından **Play** tuşuna basın!

## İçerik
- **2D Sanat Varlıkları (`Assets/Art/`):**
  - `farm_background.jpg` — Güneşli pastel 2D tarla çayırı arka planı.
  - `cafe_interior.jpg` — Üstten 3/4 pastel ahşap kafe iç mekânı.
- **2D Oyun Dünyası (`Assets/Scripts/World/`):**
  - `FarmPlot2D.cs` — Parsellere doğrudan dokunarak ekim, sulama (`-%25`), aşamalı büyüme, rüzgârda sallanma ve hasat animasyonu.
  - `CustomerAgent2D.cs` — Kapıdan yürüyerek gelip masaya oturan, başının üstünde hafıza diyaloglu konuşma balonu açan ve servis edilince sevinerek ayrılan kalıcı müşteriler.
  - `CafeWorldController.cs` — Tarla ↔ Kafe arası yumuşak kamera geçişi ve müşteri yönetimi.
- **Çekirdek Ekonomi & Hafıza (`Assets/Scripts/Core/`):**
  - `EconomyCatalog.cs`, `CharacterCatalog.cs`, `GameState.cs` (CRC32 JSON kayıt), `GameManager.cs`.
- **Servis Köprüleri (`Assets/Scripts/Services/`):**
  - `AdMobBridge.cs` (`GOOGLE_MOBILE_ADS` define ile canlıya geçer) ve `FirebaseBridge.cs` (`FIREBASE_ENABLED` define ile canlıya geçer).
