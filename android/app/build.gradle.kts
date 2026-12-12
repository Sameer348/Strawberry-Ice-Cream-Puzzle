import java.util.Properties

plugins {
    id("com.android.application")
    // The Flutter Gradle Plugin must be applied after the Android and Kotlin Gradle plugins.
    id("dev.flutter.flutter-gradle-plugin")
}

// Release signing: create android/key.properties (never committed) with
// storeFile, storePassword, keyAlias, keyPassword. Without it, release builds
// fall back to the debug key so they still build locally (not uploadable).
val keyProperties = Properties().apply {
    val f = rootProject.file("key.properties")
    if (f.exists()) f.inputStream().use { load(it) }
}

android {
    namespace = "com.qurat.strawberryicecream"
    compileSdk = flutter.compileSdkVersion
    // Unity 6000.x needs r27c+; Flutter plugins need 28.2 (backward compatible).
    ndkVersion = "28.2.13676358"

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    defaultConfig {
        applicationId = "com.qurat.strawberryicecream"
        // You can update the following values to match your application needs.
        // For more information, see: https://flutter.dev/to/review-gradle-config.
        // Unity 6000.x supports API 23+.
        minSdk = maxOf(25, flutter.minSdkVersion)
        targetSdk = flutter.targetSdkVersion
        // Uses the version code from pubspec.yaml. When using split APKs, 1000 * ABI_VERSION
        // is added automatically by Flutter. (https://developer.android.com/studio/build/configure-apk-splits#configure-APK-versions)
        // You can force using the value of versionCode by specifying the `-P force-version-code-ignoring-abi=true`
        // flag during build.
        versionCode = flutter.versionCode
        versionName = flutter.versionName
    }

    signingConfigs {
        if (keyProperties.containsKey("storeFile")) {
            create("release") {
                storeFile = file(keyProperties.getProperty("storeFile"))
                storePassword = keyProperties.getProperty("storePassword")
                keyAlias = keyProperties.getProperty("keyAlias")
                keyPassword = keyProperties.getProperty("keyPassword")
            }
        }
    }

    buildTypes {
        release {
            signingConfig = signingConfigs.findByName("release")
                ?: signingConfigs.getByName("debug")
        }
    }
}

kotlin {
    compilerOptions {
        jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
    }
}

flutter {
    source = "../.."
}

// The Unity export lives in android/unityLibrary (created by
// Unity: Flutter Embed -> Export project to Flutter app -> android).
// It is only linked when present so the Flutter shell still builds without it.
val unityLibraryDir = rootProject.file("unityLibrary")
if (unityLibraryDir.exists()) {
    dependencies {
        implementation(project(":unityLibrary"))
    }
    android {
        androidResources {
            val unityStreamingAssetsList =
                (project.findProperty("unityStreamingAssets") as? String)
                    ?.split(",")
                    ?.map { it.trim() }
                    ?.filter { it.isNotEmpty() }
                    ?: emptyList()
            noCompress += listOf(
                ".unity3d", ".ress", ".resource", ".obb", ".bundle", ".unityexp",
            ) + unityStreamingAssetsList
            ignoreAssetsPattern =
                "!.svn:!.git:!.ds_store:!*.scc:!CVS:!thumbs.db:!picasa.ini:!*~"
        }
    }
}
