package com.tarlakafe.app

import android.os.Bundle
import com.badlogic.gdx.backends.android.AndroidApplication
import com.badlogic.gdx.backends.android.AndroidApplicationConfiguration
import com.tarlakafe.app.services.AndroidPlatformServices
import com.tarlakafe.game.TarlaKafeGame

class AndroidLauncher : AndroidApplication() {

    private lateinit var platformServices: AndroidPlatformServices

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        platformServices = AndroidPlatformServices(this)
        platformServices.initialize()

        val config = AndroidApplicationConfiguration().apply {
            useAccelerometer = false
            useCompass = false
            useGyroscope = false
        }

        initialize(TarlaKafeGame(platformServices), config)
    }
}
