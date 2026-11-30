plugins {
    alias(libs.plugins.kotlin.jvm)
}

kotlin {
    jvmToolchain(17)
}

dependencies {
    api(libs.gdx.core)
    api(libs.gdx.freetype)

    testImplementation(libs.junit)
}
