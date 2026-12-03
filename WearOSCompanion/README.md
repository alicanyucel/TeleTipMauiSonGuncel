# TeleTip Galaxy Watch Companion

Saat uygulaması, Health Services `ExerciseClient` ile kullanıcının açıkça başlattığı yürüyüş seansında Galaxy Watch nabız sensörünü okur. Ölçümler Google Play Services Wearable Data Layer üzerinden eşlenmiş Android telefondaki MAUI uygulamasına aktarılır. Uygulama yalnızca nabız izni ister; ölçüm, saatteki "Canlı nabzı başlat" düğmesiyle başlar ve "Ölçümü durdur" düğmesiyle sonlanır.

## Derleme ve yükleme

1. Android Studio/Gradle ve Android SDK Platform 36 kurulu olmalı.
2. Telefon MAUI uygulamasını Visual Studio'dan Android cihazına yükleyin.
3. Bu dizinde `gradlew.bat :app:assembleDebug` çalıştırın.
4. Oluşan `app\build\outputs\apk\debug\app-debug.apk` dosyasını eşlenmiş Galaxy Watch 8'e yükleyin. Geliştirme sırasında aynı uygulama kimliği (`com.companyname.teletipmaui`) ve aynı imzalama anahtarı telefonda ve saatte kullanılmalıdır; Data Layer eşlemesi bu kimliklere dayanır.
5. Saatte TeleTip'i açın, nabız ve bildirim izinlerini verip canlı ölçümü başlatın. Telefonda sağlık özeti açıkken nabız kartı saat verisi ulaştıkça güncellenir.

Saat uygulaması API 36'yı hedefler. Telefonda MAUI Android hedefi `net10.0-android36.0`'dır. Sleep, tansiyon ve geçmiş ölçümler telefonda Health Connect'ten okunur; Samsung Health'in bu kayıtları Health Connect'e eşitlemesi gerekir.

## EKG ve ritim bildirimi

Saat ekranındaki **Samsung Health'i aç** düğmesi Samsung Health uygulamasını açar; EKG kaydı ve düzensiz kalp ritmi bildirimleri Samsung Health'in kendi ekranında, desteklenen cihaz/bölge ve kullanıcının izinlerine bağlı olarak kullanılabilir. Bu uygulama bunları algıladığını veya tıbbi EKG dalga formunu okuduğunu iddia etmez.

Samsung Health Data SDK, düzensiz ritim bildirimlerini okuma türü olarak listeler; ancak SDK kullanım süreci Samsung onayı ve SDK erişimi gerektirir. O SDK/izin erişimi olmadan TeleTip içine bildirimleri çekmek mümkün değil. Wear OS Health Services API de EKG dalga formunu sağlamaz.

## Kapsam ve sınırlar

- Canlı nabız yalnızca saat uygulamasında kullanıcı tarafından başlatılmış Health Services egzersiz oturumunda alınır. Wear OS sensörleri örnekleme hızını/bulunabilirliğini yönetir; bu klinik sürekli izleme garantisi değildir.
- Uyku evreleri, tansiyon ve gün toplamı Health Connect/Samsung Health eşitlemesine bağlıdır; bu companion doğrudan EKG veya tansiyon sensörü verisi üretmez.
- Health Services/Data Layer erişimi için iki uygulamanın aynı package ID ve imza ile kurulması gerekir. Gerçek cihazda eşleme ve izinler ayrıca doğrulanmalıdır.
