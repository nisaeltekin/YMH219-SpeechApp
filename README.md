# YMH219 - Speech-to-Text ve Text-to-Speech Uygulaması

Nesne Tabanlı Programlama (YMH 219) dersi için C# ve Windows Forms ile geliştirilmiş, ses ve metin arasında çift yönlü dönüşüm yapan bir masaüstü uygulamasıdır. Kullanıcı yazdığı metni **Türkçe sesle okutabilir**, mikrofondan konuşarak **Türkçe konuşmasını yazıya çevirebilir**.

## Kullanılan Teknolojiler ve NuGet Paketleri
| Teknoloji | Kullanım amacı |
|---|---|
| C# / .NET 10, Windows Forms | Uygulama ve arayüz |
| `Windows.Media.SpeechSynthesis` (Windows Speech API) | Metni sese dönüştürme (Microsoft Tolga - Türkçe ses) |
| `Windows.Media.Playback` (MediaPlayer) | Sesi çalma, duraklatma, durdurma |
| **Vosk** (NuGet 0.3.38) | İnternetsiz Türkçe konuşma tanıma |
| **NAudio** (NuGet 2.2.1) | Mikrofondan 16 kHz ses alma |
| `vosk-model-small-tr-0.3` | Türkçe konuşma modeli ([alphacephei.com/vosk/models](https://alphacephei.com/vosk/models), Apache 2.0 lisansı) |

> **Neden Vosk?** Windows'un yerleşik konuşma tanıma altyapısı Türkçeyi desteklemediği için, internet bağlantısı gerektirmeyen ve Türkçe modeli bulunan Vosk kütüphanesi tercih edilmiştir. Model depoya dahil edildiği için proje ek indirme yapmadan çalışır.

## Kurulum ve Çalıştırma
1. Depoyu klonlayın: `git clone https://github.com/nisaeltekin/YMH219-SpeechApp.git`
2. `YMH219-SpeechApp.slnx` dosyasını Visual Studio ile açın (NuGet paketleri otomatik yüklenir).
3. **F5** ile çalıştırın.
4. Konuşma tanıma için mikrofonun bağlı olması ve *Ayarlar > Gizlilik ve güvenlik > Mikrofon* bölümünden masaüstü uygulamalarına izin verilmiş olması gerekir.
5. Metin okuma için Windows'ta bir okuma sesi kurulu olmalıdır (Türkçe Windows'ta "Microsoft Tolga" varsayılan olarak bulunur).

## Temel Özellikler
**Text-to-Speech (Metni Sese Dönüştür)**
- RichTextBox'taki metni sesli okuma
- **Oku / Duraklat - Devam Et / Durdur / Temizle** düğmeleri
- Okuma ilerleme çubuğu
- **Ses seçimi** ve **okuma hızı** ayarı (0.5x - 3.0x), ses düzeyi ayarı
- Okunan metni **.wav ses dosyası** olarak kaydetme

**Speech-to-Text (Sesi Metne Dönüştür)**
- Mikrofondan alınan Türkçe konuşmanın metin alanına aktarılması
- **Dinlemeyi Başlat / Durdur / Temizle / Kaydet** düğmeleri
- Konuşma sürerken anlık tahmin ("Duyulan: ...") ve canlı mikrofon seviyesi göstergesi
- Tanınan cümlelerin **zaman damgasıyla listelenmesi**
- Dönüştürülen metnin **.txt dosyasına kaydedilmesi**

**Kullanıcı geri bildirimi ve hata yönetimi**
- Başlıkta hangi işlemin aktif olduğunu gösteren gösterge: HAZIR / OKUNUYOR / OKUMA DURAKLATILDI / DİNLENİYOR
- O an kullanılamayan düğmeler gri ve pasif görünür
- Mikrofon bulunamadığında, mikrofona erişim izni olmadığında, konuşma modeli eksik olduğunda veya okuma sesi kurulu olmadığında anlaşılır hata mesajı; uygulama çökmez
- Ağır işlemler (model yükleme, ses üretme) async/await ile arka planda yapılır, arayüz donmaz

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `TextToSpeechService` | Metni sese dönüştürme, okuma durumu (Idle/Speaking/Paused), hız, ses seçimi, WAV kaydetme |
| `SpeechToTextService` | Mikrofon kaydı (NAudio) ve Vosk ile konuşma tanıma; olaylarla (event) sonuç bildirme |
| `SpeechServiceException` | Ses servislerindeki hataları kullanıcıya anlaşılır mesajla taşıyan özel istisna sınıfı |
| `RecognitionEntry` | Zaman damgalı tek bir tanıma sonucu |
| `TranscriptFile` | Dönüştürülen metni ve zaman damgalı sonuçları .txt dosyasına yazma |
| `Form1` | Arayüz ve olay yönetimi |

## Ekran Görüntüleri

### 1. Ana Ekran
![Ana ekran](screenshots/01-ana-ekran.png)

### 2. Metin Okunuyor (hız ayarı ve aktif işlem göstergesi)
![Okunuyor](screenshots/02-okunuyor.png)

### 3. Okuma Duraklatıldı
![Duraklatıldı](screenshots/03-duraklatildi.png)

### 4. Mikrofon Dinleniyor (anlık tahmin ve mikrofon seviyesi)
![Dinleniyor](screenshots/04-dinleniyor.png)

### 5. Tanıma Sonuçları ve Zaman Damgalı Liste
![Tanıma sonuçları](screenshots/05-tanima-sonuclari.png)

### 6. Kaydedilen .txt Dosyası
![TXT dosyası](screenshots/06-txt-dosyasi.png)

### 7. Okunan Metnin WAV Olarak Kaydedilmesi
![WAV kaydedildi](screenshots/07-wav-kaydedildi.png)

### 8. Mikrofon Bulunamadığında Hata Mesajı
![Hata mesajı](screenshots/08-hata-mesaji.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Küçük Türkçe model (~59 MB) kullanıldığı için tanıma doğruluğu ortam gürültüsüne ve konuşma hızına bağlıdır; noktalama işareti üretmez (cümle sonuna uygulama nokta ekler).
- Okuma sesleri Windows'ta kurulu seslerle sınırlıdır.
- Uygulama yalnızca Windows 10 (1809) ve üzerinde çalışır.

## Öğrenci Bilgileri
- **Ad Soyad:** Nisanur Eltekin
- **Öğrenci No:** 250541100