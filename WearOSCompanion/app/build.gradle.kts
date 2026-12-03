plugins {
	id("com.android.application")
	id("org.jetbrains.kotlin.android")
}

android {
	namespace = "com.companyname.teletipmaui"
	compileSdk = 36

	defaultConfig {
		applicationId = "com.companyname.teletipmaui"
		minSdk = 30
		targetSdk = 36
		versionCode = 1
		versionName = "1.0"
	}

	compileOptions {
		sourceCompatibility = JavaVersion.VERSION_17
		targetCompatibility = JavaVersion.VERSION_17
	}
}

kotlin {
	compilerOptions {
		jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17)
	}
}

dependencies {
	implementation("androidx.health:health-services-client:1.1.0")
	implementation("com.google.guava:guava:33.3.1-android")
	implementation("com.google.android.gms:play-services-wearable:19.0.0")
	implementation("androidx.core:core-ktx:1.15.0")
}
