# Berry Acre (Berry Acre: Farm Cooking Game) — Unity projesi

İzometrik kameralı düşük poligonlu 3D. Dünya ve arayüz çalışırken koddan kurulur.

## Durum
- Unity 6000.4.5f1 ile Windows önizleme derlemesi alınıp ekran görüntüleriyle kontrol edildi (2:3 ve telefon oranı).
- Android cihazda henüz denenmedi; Android Build Support kurulu değilse APK alınamaz.

## Görsel yapı
- Yazılar: Baloo 2 ExtraBold (başlık, sayı, düğme) ve Nunito ExtraBold (metin), OFL lisansları `Resources/Fonts/` içinde.
- `UI/UiKit.cs` renkler, boyutlar ve bileşenler; `UI/IconFactory.cs` kodla çizilen ikonlar.
- `Resources/Shaders/TarlaToon.shader` çizgi film ışığı; `World/Scenery.cs` ahır, değirmen, gölet, zemin dokuları.
- Önizleme: `TarlaKafe.exe -previewShots klasör` ekran görüntülerini kaydedip kapanır (kayıt dosyasını değiştirir).

## Çalıştırma
1. Projeyi Unity Hub ile açın (`unity` klasörü).
2. Menüden **Berry Acre → Create Main Scene**.
3. **Play**.

## Oynanış
Tarlada tohum seç → parsele dokun (ek / sula / hasat et) → Kafeye Git → tarif düğmesiyle pişir → müşteriye veya balonuna dokunup servis et.

## Model eklemek
Prefab ya da model dosyasını `Assets/Resources/Models/` içine aşağıdaki adla koyun; kod değişmez.
Pivot tabanın ortasında olmalı, 1 birim = 1 metre.

| Ad | Ne |
|---|---|
| `Crop_{Wheat,Tomato,...}_{0,1,2}` | Ürünün büyüme aşamaları |
| `Customer_{Selin,KemalUsta,Defne,Bora,NineSukran}` | Müşteriler |
| `Cafe_Counter`, `Cafe_CoffeeMachine`, `Cafe_Table`, `Cafe_Chair` | Kafe |
| `Farm_Fence`, `Farm_Barn` | Tarla süsleri |

Müşteri iskelet animasyonları henüz bağlı değil; yürüme/sevinme kodla zıplatılır.

## Yapı
- `Assets/Scripts/Core/` — ekonomi, karakterler, kayıt (atomik yazma + yedek), oyun kuralları.
- `Assets/Scripts/World/` — açılış (`GameBootstrap`), tarla, kafe, müşteri, kamera, model yükleme.
- `Assets/Scripts/UI/` — arayüz.
- `Assets/Scripts/Services/` — AdMob (bağlı, test reklam kimlikleriyle), paylaşım ve Firebase köprüsü (Firebase SDK bağlı değil).

## GitHub ile APK / AAB
`.github/workflows/unity-android.yml`, `unity/` değişince çalışır; "Run workflow" ile elle de başlatılır (AAB seçeneği orada).

Depo ayarlarında (Settings > Secrets and variables > Actions) şunlar olmalı; yoksa derleme atlanır ve uyarı verilir:

| Secret | İçerik |
|---|---|
| `UNITY_EMAIL`, `UNITY_PASSWORD` | Unity hesabı |
| `UNITY_LICENSE` | `.ulf` lisans dosyasının tüm içeriği (ya da Pro için `UNITY_SERIAL`) |
| `COZYFARM_KEYSTORE_BASE64`, `COZYFARM_KEYSTORE_PASSWORD`, `COZYFARM_KEY_ALIAS`, `COZYFARM_KEY_PASSWORD` | Cozy Farm imza anahtarı (dördü birlikte). Yoksa `ANDROID_*` anahtarı kullanılır. |

## Yayından önce
- `Editor/AndroidBuild.cs` içindeki AdMob uygulama kimliği ve `Services/AdMobBridge.cs` içindeki reklam birimi hâlâ Google'ın test değerleri.
- Oyun `https://cynorra.github.io/cozy-farm/` altındaki gizlilik ve veri silme sayfalarına bağlanıyor (`cynorra.github.io` deposu).
