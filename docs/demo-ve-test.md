# Canlı demo ve doğrulama

## Demo akışı

1. [Ornek-Verileri-Ac.cmd](../Ornek-Verileri-Ac.cmd) ile demo oturumunu aç. Paneldeki 432 öğrenci, altı aylık tahsilat ve filo doluluğunu göster.
2. Öğrenciler ekranında numaraya göre filtrele. **Öğrenci Atamaları** ekranında 63-1036 numaralı öğrenciyi Akbayır 07.10 seferine ve Akbayır Parkı durağına ata. Araç kapasitesini doluluğun altına indirmeyi dene ve uyarıyı göster.
3. **Aylık Borçlar** ekranında bir sonraki ayı ve aynı ayın 15’ini vade olarak seçip borçları oluştur. Aynı ayı yeniden çalıştır ve ek kayıt oluşmadığını göster.
4. Açık borçlar filtresini işaretle. Bir borca 125,10 TL tahsilat işle, kalan tutarı göster ve kalan tutarı aşan bir ödeme dene. **Tahsilatlar ve Makbuzlar** ekranında makbuz PDF'i oluştur.
5. Bir yakıt gideri ekle. **Aylık Finans Özeti** ekranında ayı seç ve Excel çıktısını aç.
6. **Akıllı Servis Asistanı** ekranında borçlu öğrencileri yerelde görüntüle. Sağlayıcı yapılandırıldıysa aynı dönemin tahsilat ve giderlerini özetlet ve bir hatırlatma taslağı iste.
7. Sunumda `MainForm → Operations → ServiceDb` akışını, ER ilişkilerini ve `Collect` metodundaki tahsilat doğrulamasını göster.

## Büyük veri seti kontrolü

Demo tekrar açıldığında kayıtlar korunur. İlk oluşturulan veritabanında 2.592 borç satırı, 420 açık atama ve 12 atama bekleyen öğrenci vardır. SQLite dış anahtar kontrolü ve Excel satır sayısı doğrulandı. Aşağıdaki iki öğrencili küçük veri kümesi yalnızca izole otomatik testte kullanılır.

## Çalıştırılan doğrulamalar

| Senaryo | Beklenti |
|---|---|
| Yönetici girişi | Doğru parola kabul edilir ve yanlış parola reddedilir. |
| Örnek kayıtlar | İki öğrenci ve örnek sefer oluşturulur. |
| Araç kapasitesi | Doluluk kapasiteye ulaştığında ek atama reddedilir. Kapasite aktif atamalardan aşağı indirilemez. |
| Atama benzersizliği | Aynı öğrenciye ikinci açık atama reddedilir. |
| Aylık borç | İlk işlem iki borç oluşturur. Aynı ay yeniden işlendiğinde yeni borç oluşmaz. |
| Ödeme | Kısmi ödemede kalan kuruş hassasiyetinde hesaplanır. Fazla ödeme reddedilir. Tam ödemede bakiye sıfırdır. |
| Gider ve aylık toplam | Kaydedilen gider ile tahsilatlar doğru aylık tutarlara yansır. |
| Excel ve makbuz | DevExpress Excel dosyası ve XtraReport PDF makbuzu üretir. |
| Asistan ayarı | API ayarı yoksa uygulama Türkçe bir yapılandırma uyarısı verir. |

## Canlı asistan kontrolü

Kurgusal Aralık 2026 verileriyle yapılan canlı sorguda 945.425 TL tahsilat, 270.266 TL gider ve 675.159 TL net gelir doğrulandı. Yerel listede 152 açık borç görüldü. Filo toplamı 516 koltuk, dolu koltuk sayısı 420 ve doluluk oranı %81,40 çıktı. Uygulama araçları doluluk oranına göre karşılaştırarak en yüksek oranı paylaşan üç aracı asistana iletti. Canlı yanıt bu üç aracı %95 dolulukla gösterdi.

Otomatik testler yerel ayar hatalarını denetler. Canlı kontrol için yapılandırılmış bir API hesabı gerekir.
