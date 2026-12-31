# Harran Servis | Öğrenci Servis Takip ve Yönetim Otomasyonu

Şanlıurfa'da çalışan kurgusal bir servis işletmesi için geliştirilen Windows masaüstü uygulaması. Öğrenci ve veli kayıtlarını, araç atamalarını, aylık borçları ve tahsilatları tek ekrandan yönetir. Nesne Tabanlı Programlama dersi için hazırlanmıştır.

**[Proje raporu ve diyagramlar (PDF)](docs/Harran-Servis-Raporu.pdf)**

[Canlı demo ve test senaryoları](docs/demo-ve-test.md) · [Örnek veriler](samples/)

![Harran Servis panelinde aylık gelir, gider ve araç doluluğu](docs/images/genel-bakis.png)

## Kurulum ve ilk çalıştırma

Windows üzerinde Visual Studio 2017 Professional 15.9, .NET masaüstü geliştirme iş yükü, .NET Framework 4.7.2 veya uyumlu çalışma zamanı ve DevExpress WinForms ile Reporting 18.1 gerekir. İlk derlemede NuGet paketleri geri yüklenir. DevExpress bileşenleri yerel kurulumdan alınır. Varsayılan klasör `%ProgramFiles(x86)%\DevExpress 18.1\Components\Bin\Framework` dışında bir konum kullanıyorsanız `DevExpressDir` ortam değişkenini DLL klasörüne ayarlayın.

1. Depoyu Windows'a indirin. ZIP kullandıysanız tüm içeriği bir klasöre çıkartın.
2. [Ornek-Verileri-Ac.cmd](Ornek-Verileri-Ac.cmd) dosyasına çift tıklayın. İlk çalıştırmada betik Release sürümünü derler ve demo oturumunu açar.
3. **Aylık Borçlar** ekranında **Açık borçlar** filtresini seçin. Bir öğrenci için kısmi ödeme alın ve **Tahsilatlar ve Makbuzlar** üzerinden PDF makbuzunu oluşturun.

Visual Studio ile geliştirmek için [OgrenciServis.sln](OgrenciServis.sln) dosyasını açın. Başlangıç projesini **UI** seçin. Yönetici oturumu için F5 ile çalıştırın ve ilk girişte en az 10 karakterli bir parola belirleyin.

## Depo yapısı

| Klasör | İçerik |
|---|---|
| [src/Entities](src/Entities/) | Öğrenci, veli, sefer, borç ve ödeme gibi varlıklar |
| [src/DataAccess](src/DataAccess/) | EF Core bağlamı, SQLite ilişkileri ve benzersizlik kuralları |
| [src/Business](src/Business/) | Kapasite, borç, tahsilat, demo verisi ve asistan servisleri |
| [src/UI](src/UI/) | DevExpress formları, işlem ekranları, grafikler ve makbuz |
| [tests](tests/) | UI projesine bağlı uçtan uca test kodu |
| [scripts](scripts/) | Release derlemesi ve test komutları |
| [samples](samples/) | Şanlıurfa demo verilerinin CSV ve Excel kopyaları |
| [docs](docs/) | [Markdown raporu ve diyagramlar](docs/rapor.md), demo senaryosu ve ekran görüntüleri |

## Veritabanı ve demo

EF Core ilk açılışta SQLite tablolarını oluşturur. Yönetici kayıtları `%LOCALAPPDATA%\OgrenciServis\servis.sqlite`, demo kayıtları aynı klasördeki `sanliurfa-63.sqlite` dosyasında saklanır. Demo ekranında yapılan değişiklikler sonraki oturuma taşınır.

Karaköprü, Haliliye ve Eyyübiye için hazırlanan kurgusal veri setinde 432 öğrenci, 360 veli, 12 okul, 24 araç, 24 şoför, 12 güzergâh, 72 durak ve 24 sefer bulunur. 420 öğrenci bir sefere atanmıştır. Telefonların iki hanesi maskelidir.

İlk açılışta altı aylık 2.592 borç, 2.827 ödeme ve 192 gider oluşturulur. [12 ilişkili CSV tablosunda](samples/Servis-Veri-Seti.zip) tutarlar kuruş, [Excel borç raporunda](samples/Aylik-Borclar.xlsx) Türk lirası olarak gösterilir. Bu dosyalar örnek bir oturumun dışa aktarılan kopyalarıdır. Uygulama yeni demo verilerini [DemoData.cs](src/Business/DemoData.cs) ile üretir.

![Aylık borç listesi ve kısmi ödeme bakiyeleri](docs/images/borclar.png)

## Derleme ve test

Proje kökünde PowerShell ile çalıştırın. İlk komut uygulamayı derler. İkinci komut derlemeyi yenileyip testleri başlatır.

```powershell
.\scripts\build.cmd
.\scripts\test.cmd
```

Testler ayrı SQLite dosyalarıyla giriş, kapasite, öğrenci ataması, borç, tahsilat, gider, PDF, Excel ve eksik API ayarını kontrol eder. Sonuçlar `TestResults/self-test.txt` dosyasına yazılır. Başarılı çalışmada çıkış kodu sıfırdır.

C# 7.3 ve EF Core 3.1.32 kullanılan bu sürüm Visual Studio 2017 ile doğrulanmıştır. Föyde Visual Studio 2026 belirtilmiştir. EF Core 3.1'in destek süresi dolmuştur.

## Akıllı Servis Asistanı

1. Proje kökünde [.env.example](.env.example) dosyasının bir kopyasını `.env` adıyla kaydedin. Mevcut bir `.env` varsa doğrudan onu açın.
2. API anahtarını `SERVIS_AI_KEY=` satırında eşittir işaretinden sonra yapıştırın. Örnek OpenAI ayarları içerir. Başka bir Chat Completions uyumlu sağlayıcı için `SERVIS_AI_ENDPOINT` ve `SERVIS_AI_MODEL` değerlerini de değiştirin.
3. Dosyayı kaydedin ve **Akıllı Servis Asistanı** ekranından bir soru gönderin. Uygulama her soruda ayarları yeniden okur.

Git yalnızca boş anahtarlı şablonu izler. Çözüm klasörünün dışında dağıtılan uygulama, çalıştırılabilir dosyanın yanındaki `.env` dosyasını kullanır. Dosya yoksa üç ayarı Windows ortam değişkenlerinden okur.

`SERVIS_AI_KEY` gerekiyorsa Bearer anahtarı olarak kullanılır. HTTPS adresleri ve yerel HTTP adresleri kabul edilir. Dönem toplamları ve plakasız doluluk özetleri iş katmanında hesaplanır. **Borçluları yerel görüntüle** işlemi API çağrısı yapmadan seçili ayın öğrenci borçlarını gösterir. Soru metni API'ye iletilir. Kişisel bilgileri soru metnine eklemeyin.
