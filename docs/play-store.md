# Farm Cafe — Play Console

Title: **Farm Game: Cozy Cafe Cooking**. Package: `com.cynora.cozyfarm` (unchanged).
The web pages stay under `/cozy-farm/` so links already in builds keep working.

Default listing language: **en-US**.

## Listing
- Text (87 locales, CSV import): `scripts/store-listing/play_listing.csv`
- Graphics: `store/en-US/` (icon 512, feature graphic 1024x500, 4 phone screenshots 1080x1920). Rebuild: `python store/graphics.py`
- Category: Game > Simulation
- Contact e-mail: developer account e-mail
- Website: https://cynorra.github.io/cozy-farm/ (`app-ads.txt` is at the domain root)
- Privacy policy: https://cynorra.github.io/cozy-farm/privacy-policy.html

## App content
- Privacy policy: the URL above
- Ads: **Yes**
- App access: all features available without login
- Advertising ID: **Yes** — advertising, analytics, fraud prevention
- Target audience: **13 and over** (not directed at children)
- Content rating questionnaire: game; no violence, sex, language, drugs, gambling, user interaction or purchases. Ads: banner, interstitial, rewarded.
- News / government / financial / health features: No
- In-app purchases: none

## Data safety
- Collects or shares data: **Yes** (through Google AdMob)
- Encrypted in transit: **Yes**
- Account creation: **none**
- Way to request deletion (optional): https://cynorra.github.io/cozy-farm/delete-account.html

| Data type | Collected | Shared | Purposes |
|---|---|---|---|
| Location > Approximate location (from IP) | Yes | Yes | Advertising, analytics, fraud prevention |
| App activity > App interactions | Yes | Yes | Advertising, analytics, fraud prevention |
| App info and performance > Diagnostics | Yes | Yes | Advertising, analytics, fraud prevention |
| Device or other IDs | Yes | Yes | Advertising, analytics, fraud prevention |

Not processed ephemerally; collection is required (not optional). Based on Google's data
disclosure for the Mobile Ads SDK: https://developers.google.com/admob/android/privacy/play-data-disclosure
Check it again when the SDK is updated.

## Before production
1. AdMob ids are set for both platforms (`AdMobBridge.cs`). Real units only in builds run with
   `real_ads` (Android and iOS); other builds, the closed test AAB included, show test ads.
2. Publish a consent message in AdMob > Privacy & messaging (EEA/UK), or the form never appears.
3. Test on a real phone.
4. Run the "Unity Android Build" workflow with **build_aab** (add **real_ads** for
   the production release only) and upload the `.aab`.
