# Keep PocketDeck Kotlinx Serialization models
-keepattributes *Annotation*, InnerClasses
-dontnote kotlinx.serialization.AnnotationsKt
-keepclassmembers class kotlinx.serialization.json.** {
    *** Companion;
}
-keepclasseswithmembers class kotlinx.serialization.json.** {
    kotlinx.serialization.KSerializer serializer(...);
}
-keep,includedescriptorclasses class com.pocketdeck.app.model.**$$serializer { *; }
-keepclassmembers class com.pocketdeck.app.model.** {
    *** Companion;
}
-keepclasseswithmembers class com.pocketdeck.app.model.** {
    kotlinx.serialization.KSerializer serializer(...);
}

# OkHttp / Okio optional platform classes
-dontwarn okhttp3.**
-dontwarn okio.**
-dontwarn org.conscrypt.**
-dontwarn org.bouncycastle.**
-dontwarn org.openjsse.**

# ZXing Embedded
-keep class com.journeyapps.barcodescanner.** { *; }
-keep class com.google.zxing.** { *; }
