# libGDX keep rules
-keep class com.badlogic.gdx.** { *; }
-dontwarn com.badlogic.gdx.**

# Game save/model classes serialized with libGDX Json
-keep class com.tarlakafe.game.model.** { *; }
