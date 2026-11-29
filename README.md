# YMH219-ChatApp

**Ad Soyad:** Mehmet Fatih Şık  
**Öğrenci No:** 220541021

Nesne Tabanlı Programlama (YMH 219) dersi kapsamında geliştirilen, TCP/IP üzerinden çalışan istemci-sunucu sohbet uygulamasıdır. Bir sunucu uygulaması ve birden fazla istemci uygulaması aynı bilgisayarda veya aynı yerel ağda birbirleriyle mesajlaşabilir.

## Kullanılan Teknolojiler

- C# / .NET 8 (`net8.0-windows`, ortak kütüphane `net8.0`)
- Windows Forms
- `TcpListener`, `TcpClient`, `NetworkStream`
- `StreamReader` / `StreamWriter` ile satır tabanlı iletişim
- `async` / `await` ile asenkron bağlantı ve mesaj işlemleri
- `System.Text.Json` ile mesajların JSON formatında taşınması
- Harici NuGet paketi kullanılmamıştır.

## Proje Yapısı

```
YMH219-ChatApp.sln
ChatApp.Shared/            Ortak sınıf kütüphanesi
  ChatMessage.cs           Mesaj modeli ve mesaj türleri (Join, Message, Private, ...)
  MessageChannel.cs        TcpClient üzerinde mesaj gönderme/alma
  ChatHistoryFile.cs       Mesaj geçmişinin dosyaya kaydedilmesi
ChatApp.Server/            Sunucu uygulaması
  ChatServer.cs            İstemci kabulü, mesaj dağıtımı, kullanıcı listesi
  ClientSession.cs         Bağlı istemci bilgileri
  ServerForm.cs            Sunucu arayüzü
ChatApp.Client/            İstemci uygulaması
  ChatClient.cs            Sunucuya bağlanma, mesaj gönderme/alma
  ClientForm.cs            İstemci arayüzü
```

### İletişim Protokolü

Her mesaj JSON'a çevrilir ve tek satır olarak gönderilir. Örnek:

```json
{"Type":"Message","From":"Ahmet","Text":"Merhaba","Time":"2026-11-28T20:42:32"}
```

| Tür | Açıklama |
| --- | --- |
| `Join` | İstemcinin kullanıcı adı ile katılma isteği |
| `Message` | Odadaki herkese gönderilen mesaj |
| `Private` | Yalnızca seçilen kullanıcıya gönderilen özel mesaj |
| `Leave` | İstemcinin ayrılma bildirimi |
| `System` | Sunucu bilgilendirme mesajı (katıldı, ayrıldı, duyuru) |
| `UserList` | Çevrimiçi kullanıcı listesi |
| `Error` | Hata bildirimi (ör. kullanıcı adı kullanımda) |

## Nesne Tabanlı Tasarım

- **Ortak kütüphane:** Mesaj modeli (`ChatMessage`) ve ağ iletişimi (`MessageChannel`) `ChatApp.Shared` projesinde bulunur; sunucu ve istemci aynı sınıfları kullanır.
- **Kapsülleme:** `MessageChannel`, `TcpClient` ve akış nesnelerini dışarıya açmadan yalnızca `SendAsync` ve `ReceiveAsync` metotlarını sunar.
- **İş mantığı ve arayüzün ayrılması:** Ağ işlemleri `ChatServer` ve `ChatClient` sınıflarında yapılır; formlar yalnızca bu sınıfların olaylarını dinler.
- **Olaylar (event):** `ChatServer` ve `ChatClient`, gelen mesaj, kullanıcı listesi ve bağlantı durumunu olaylarla arayüze bildirir.

## Kurulum ve Çalıştırma

1. .NET 8 SDK veya Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü) kurulu olmalıdır.
2. Depo klonlanır:
   ```
   git clone https://github.com/MehmetFatihSk/YMH219-ChatApp.git
   ```
3. Visual Studio ile `YMH219-ChatApp.sln` açılır. Çözüm özelliklerinden **Birden çok başlangıç projesi** seçilerek `ChatApp.Server` ve `ChatApp.Client` birlikte başlatılabilir.
4. Komut satırından çalıştırmak için (ayrı terminallerde):
   ```
   dotnet run --project ChatApp.Server
   dotnet run --project ChatApp.Client
   dotnet run --project ChatApp.Client
   ```
5. Sunucu penceresinde port seçilip **Sunucuyu Başlat** butonuna basılır (varsayılan 5000).
6. İstemcide sunucu adresi (aynı bilgisayar için `127.0.0.1`), port ve kullanıcı adı girilip **Bağlan** butonuna basılır.

> Yerel ağdaki başka bir bilgisayardan bağlanmak için sunucu bilgisayarın IP adresi kullanılmalı ve Windows Güvenlik Duvarı'nda ilgili porta izin verilmelidir.

## Temel Özellikler

**Sunucu**
- Belirtilen portta dinleme başlatma / durdurma
- Bağlı istemcilerin kullanıcı adı, IP:port adresi, bağlanma zamanı ve mesaj sayısı listesi
- Tüm bağlantı ve mesaj olaylarının zaman bilgisiyle günlüğe yazılması
- Tüm istemcilere duyuru gönderme
- Seçili istemcinin bağlantısını kesme
- Günlüğü `.txt` dosyasına kaydetme
- Aynı kullanıcı adıyla ikinci bağlantının reddedilmesi

**İstemci**
- Kullanıcı adı ile bağlanma, mesaj gönderme ve bağlantıyı kesme
- Gönderilen ve alınan mesajların zaman bilgisiyle renkli gösterimi
- Çevrimiçi kullanıcı listesi ve seçili kullanıcıya özel mesaj (isteğe bağlı geliştirme)
- Birden fazla istemcinin aynı odada sohbet etmesi (isteğe bağlı geliştirme)
- Mesaj geçmişini `.txt` dosyasına kaydetme (isteğe bağlı geliştirme)
- Sunucuya ulaşılamadığında veya bağlantı koptuğunda uygulama kapanmadan kullanıcıya bildirim

## Ekran Görüntüleri

**Sunucu**

![Sunucu ekranı](docs/screenshots/01-sunucu.png)

| İstemci (Ahmet) | İstemci (Zeynep) |
| --- | --- |
| ![İstemci Ahmet](docs/screenshots/02-istemci-ahmet.png) | ![İstemci Zeynep](docs/screenshots/03-istemci-zeynep.png) |

## Bilinen Sınırlamalar / Geliştirme Notları

- Mesajlar şifrelenmeden gönderilmektedir; uygulama yalnızca yerel ağda eğitim amaçlı kullanılmalıdır.
- Tek bir sohbet odası bulunmaktadır.
- Mesaj geçmişi sunucuda kalıcı olarak saklanmaz; yeni bağlanan istemci önceki mesajları göremez.
