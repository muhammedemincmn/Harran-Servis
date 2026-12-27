# Öğrenci Servis Takip ve Yönetim Otomasyonu

**Ders** Nesne Tabanlı Programlama
**Ad soyad** [Öğrenci dolduracak]

**Öğrenci numarası** [Öğrenci dolduracak]

## Özet ve amaç

Uygulama okul servisi işletmesinin öğrenci, planlama ve muhasebe kayıtlarını tek bir masaüstü arayüzünde tutar. Kullanıcı güzergâh ve durakları tanımlar, öğrenciyi bir sefere atar, dönemlik servis borcu oluşturur, tahsilat alır ve kalan tutarı izler. Aylık görünüm gelir, gider ve araçların doluluğunu gösterir.

## Kullanılan teknolojiler

Visual Studio 2017 Professional ve C# 7.3 ile .NET Framework 4.7.2 hedeflendi. Windows Forms arayüzü DevExpress 18.1, veri erişimi EF Core 3.1.32 ve SQLite, makbuzlar DevExpress XtraReports kullanır. Yapay zekâ asistanı `HttpClient` ile yapılandırılan Chat Completions uç noktasına istek gönderir.

## Veritabanı tasarımı

```mermaid
erDiagram
    Guardian ||--o{ Student : velisi
    School ||--o{ Student : okulu
    Route ||--o{ Stop : duraklari
    Route ||--o{ Trip : guzergahi
    Vehicle ||--o{ Trip : araci
    Driver ||--o{ Trip : soforu
    Trip ||--o{ Assignment : atamalari
    Stop ||--o{ Assignment : binis
    Student ||--o{ Assignment : atamalari
    Student ||--o{ Debt : borclari
    Debt ||--o{ Payment : odemeleri
    User ||--o{ Payment : kaydeder
    User ||--o{ Expense : kaydeder
    Vehicle o|--o{ Expense : iliskili
```

Her tabloda birincil anahtar olarak `Id` vardır. Öğrenci numarası, normalize plaka ve kullanıcı adı benzersizdir. Durak sırası güzergâh içinde benzersizdir. Öğrenci başına yalnızca bir açık atama ve her ay için en fazla bir borç kaydı olabilir. Dış anahtarlar referanslı kayıtların silinmesini engeller. Tutarlar tam sayı kuruş olarak saklanır. Bakiye tahakkuktan ödeme toplamı çıkarılarak hesaplanır. İlk şema `EnsureCreated` ile kurulur.

## Sınıf yapısı ve OOP

```mermaid
classDiagram
    class Record {
        <<abstract>>
        +Id
        +Label
    }
    class Debt {
        +Period
        +Due
        +Amount
    }
    class ServiceDb {
        +OnModelCreating()
    }
    class Operations {
        +Save~T~()
        +CreateDebts()
        +Collect()
        +Summary()
    }
    class IServiceAssistant {
        <<interface>>
        +AskAsync()
    }
    Record <|-- Student
    Record <|-- Vehicle
    Record <|-- Assignment
    Record <|-- Debt
    IServiceAssistant <|.. HttpServiceAssistant
    MainForm --> Operations
    Operations --> ServiceDb
    HttpServiceAssistant --> Operations
```

- **Entities** Ortak soyut `Record` sınıfı her kayda kimlik sağlar. Alt sınıflar `Label` özelliğini kendi ekran gösterimlerine göre uygular. `Debt` tutar ve dönem alanlarının doğrudan değiştirilmesini engeller.
- **DataAccess** `ServiceDb` varlıkları ve ilişkileri eşler. Veritabanı dosyasını ve dış anahtar kısıtlarını yapılandırır.
- **Business** `Operations` generic kayıt işlemlerini, kapasiteyi, dönem borcunu ve tahsilatı yönetir. Tahsilat ve borç oluşturma iş kuralları yazma işlemiyle aynı transaction içindedir. Borç/ödeme grupları ve liste görünümleri `Dictionary` ve `List` koleksiyonlarıyla taşınır. `IServiceAssistant` arayüzü API istemcisi sözleşmesini tanımlar.
- **UI** `MainForm` gezinmeyi, `TablePage` listeleme ve dışa aktarmayı, `EditorForm` veri girişini yönetir. Doğrulama istisnaları Türkçe uyarılara dönüştürülür.

## Ekran ve asistan

![Kurgusal kayıtlarla kontrol paneli](images/genel-bakis.png)

Demo oturumu 12 okula kayıtlı 432 öğrenciyi, 360 veliyi, 24 aracı ve 420 aktif atamayı içerir. İlk açılışta son altı aya ait 2.592 borç, 2.827 ödeme ve 192 gider üretilir. Finans bölümünde tam, kısmi ve henüz ödenmemiş borçlar incelenebilir.

![Borç ve tahsilat ekranı](images/borclar.png)

Sol menü kayıt, planlama ve finans ekranlarına ulaşır. GridControl ve GridView listeleme, arama ve filtre sunar. Düzenleme pencerelerinde LayoutControl, TextEdit, LookUpEdit ve DateEdit kullanılır. ChartControl genel görünümde aylık tutarları ve araç kapasitesini gösterir. XtraReport tahsilat makbuzunu üretir.

Asistan seçili ay için tahsilat, gider, borç ve anonim araç doluluğu özetini alır. Borçlu öğrenci adları yalnızca yerel görünümde gösterilir. Hatırlatma metinleri yer tutuculu taslak olarak istenir. Asistanın veritabanına kayıt yazan bir işlemi yoktur.

## Karşılaşılan zorluklar ve çözümler

- Kurulu DevExpress 18.1 ve Visual Studio 2017 ile uyum için klasik .NET Framework çözümü ve EF Core 3.1 kullanıldı. Bu tercih föydeki Visual Studio 2026 şartını karşılamıyor.
- Visual Studio 2017'nin NuGet hattı SQLite paketinin native DLL dosyalarını uygulama çıktısına taşımadı. MSBuild hedefi x86 ve x64 dosyalarını çalışma zamanı klasörlerine kopyalıyor.
- DevExpress 18.1'de ChartControl için `XtraCharts.UI` derlemesi eklendi.
- Aynı dönem için çift borcu ve fazla tahsilatı önlemek amacıyla veritabanı benzersizliği ile işlem içi doğrulama birlikte uygulandı.

## Sonuç, depo ve kaynaklar

Yerel derlemede giriş, kurgusal kayıtlar, kapasite, dönemlik borç, kısmi ve tam ödeme, aylık finans özeti, Excel ve PDF makbuzu doğrulandı. Canlı yapay zekâ çağrısı bir sağlayıcı ayarı ve gerekiyorsa erişim anahtarı gerektirir.

Geliştirme sırasında tasarım, kod ve doğrulama için yapay zekâ desteği kullanıldı. Uygulama içindeki servis asistanı ayrıca yapılandırılabilir bir yapay zekâ API'sine bağlanır.

[GitHub deposu](https://github.com/muhammedemincmn/Harran-Servis)

- Nesne Tabanlı Programlama Dönem Projesi Föyü, sayfa 1–4.
- [DevExpress WinForms sistem gereksinimleri](https://docs.devexpress.com/WindowsForms/8092/prerequisites)
- [EF Core platform uyumluluğu](https://learn.microsoft.com/en-us/ef/core/platforms/index)
- [EF Core SQLite sağlayıcısı](https://learn.microsoft.com/en-us/ef/core/providers/sqlite)
