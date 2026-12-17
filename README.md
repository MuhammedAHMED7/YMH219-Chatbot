# Kıvılcım Chat — YMH219 Chatbot

Nesne Tabanlı Programlama dersi Ek Ödev 9 için hazırlanan Windows Forms sohbet uygulaması. Yerel Ollama modeliyle konuşur, istekleri asenkron gönderir ve önceki mesajları bağlam olarak sohbete ekler.

**Öğrenci:** Muhammed AHMED<br>
**Öğrenci numarası:** 250541604<br>
**Depo:** [YMH219-Chatbot](https://github.com/MuhammedAHMED7/YMH219-Chatbot)

## Ekran görüntüleri

İlk görsel, uygulamanın açılmış gerçek masaüstü görüntüsüdür. İkinci görsel, aynı görüntüdeki örnek istemler ve yazma alanının ayrıntı kırpımıdır.

| Karşılama ekranı | Örnek istemler ve mesaj alanı |
| --- | --- |
| ![Kıvılcım Chat karşılama ekranı](docs/screenshots/01-karsilama-ekrani.png) | ![Mesaj yazma alanının kırpılmış görünümü](docs/screenshots/02-mesaj-alani-detayi.png) |

## Kullanılan teknoloji

- C# 14 ve .NET 10
- Windows Forms
- `HttpClient`, `async/await` ve `System.Text.Json`
- Ollama yerel HTTP API: [`/api/chat`](https://docs.ollama.com/api/chat) ve [`/api/tags`](https://docs.ollama.com/api/tags)
- Harici NuGet paketi yoktur.

## Özellikler

- Kullanıcı mesajını Ollama'ya JSON `POST` isteğiyle asenkron gönderir; yanıtı sohbet görünümünde gösterir.
- İsteklerde sistem mesajı ile son 80 kullanıcı/asistan mesajını bağlam olarak iletir.
- Genel, ders asistanı ve kod rehberi sistem rolleri; kullanıcı Ollama'da yüklü modeller arasından model seçebilir.
- Ollama bağlantı durumunu ve yüklü model listesini gösterir; liste elle yenilenebilir.
- Bağlantı, eksik model, zaman aşımı, geçersiz yanıt ve HTTP hatalarını anlaşılır Türkçe mesajlarla bildirir.
- İstek sürerken **Durdur** düğmesi ve `Ctrl + Enter` ile mesaj gönderimi.
- Son sohbeti yerel JSON dosyasına kaydeder; **Yeni sohbet** geçmişi temizler.
- Yerel Ollama adresi ayarlardan değiştirilebilir. Özel uygulama simgesi ve pencere boyutuna uyumlu yerleşim içerir.

## Kurulum ve çalıştırma

### 1. Ollama'yı ve bir modeli kurun

Ollama'nın [resmî Windows indirme sayfasından](https://ollama.com/download/windows) Ollama'yı yükleyin. PowerShell'de uygulamanın varsayılan modeli olan `llama3.2:3b` modelini indirin:

```powershell
ollama pull llama3.2:3b
```

Model indirme işlemi yaklaşık 2 GB veri gerektirebilir; model boyutu etikete göre değişebilir. Ollama arka planda çalışır ve uygulamanın varsayılan adresi `http://localhost:11434` olur. İndirilen yerel modellerin listesi Ollama'nın [`/api/tags`](https://docs.ollama.com/api/tags) uç noktasından okunur.

### 2. Depoyu klonlayıp kaynak koddan açın

Kaynak koddan çalıştırmak için Windows 10/11 ve [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir.

```powershell
git clone https://github.com/MuhammedAHMED7/YMH219-Chatbot.git
cd YMH219-Chatbot
dotnet run --project .\YMH219.Chatbot.csproj
```

**Visual Studio** ile `YMH219.Chatbot.csproj` dosyasını açıp `F5` tuşuna basabilirsiniz.

### 3. İsteğe bağlı: bağımsız Windows paketi oluşturun

```powershell
dotnet publish .\YMH219.Chatbot.csproj -c Release -r win-x64 --self-contained true -o .\publish
```

`publish` klasöründeki `YMH219.Chatbot.exe` dosyasını açın. Bu paket .NET çalışma zamanını içerir; Ollama ve seçtiğiniz model yine ayrıca kurulmalıdır.

## Kullanım

1. Ollama'yı açın. İlk kurulumda PowerShell'den `ollama pull llama3.2:3b` komutunu bir kez çalıştırın.
2. Kıvılcım Chat'te bağlantı durumunun **Bağlı** olduğunu görün ve bir model seçin.
3. Genel, ders asistanı veya kod rehberi rolünü belirleyin; mesajınızı yazıp **Gönder** düğmesine tıklayın. `Ctrl + Enter` da kullanılabilir.
4. Yeni bir konuşma başlatmak için **Temizle** veya **Yeni sohbet** düğmesini kullanın. Onaydan sonra mevcut yerel sohbet geçmişi silinir.

## Veri ve gizlilik

Varsayılan olarak mesajlar `localhost` adresindeki Ollama'ya gönderilir ve ağdaki bir bulut API'sine aktarılmaz. Ayarlarda farklı bir sunucu adresi seçilirse mesajlar o adrese iletilir. Son sohbet ve uygulama ayarları `%LOCALAPPDATA%\FiratAI\KivilcimChat\` altında JSON dosyalarında tutulur. Sohbet geçmişi uygulamanın **Yeni sohbet** komutuyla silinebilir. Depoda API anahtarı, model ağırlığı veya kişisel sohbet verisi bulunmaz.

Varsayılan `llama3.2:3b` modeli Ollama kataloğunda ayrı lisans ve kullanım koşullarıyla yayımlanır. Model ağırlıkları bu depoya eklenmez; farklı amaçlarla dağıtmadan önce [model sayfasındaki lisansı](https://ollama.com/library/llama3.2) ve ilgili şartları kontrol edin.

## Test ve bilinen sınırlamalar

- Son kaynak kodu .NET 10 ile Release kipinde derlendi.
- Ollama bulunmadığında uygulamanın açıldığı ve kullanıcıya bağlantı/model kurulum yönergesi veren hata durumunun arayüzde gösterildiği görüldü.
- Yerel deneme API'siyle model listesini alma, sistem mesajı ile konuşma geçmişini JSON isteğine ekleme, `stream=false` gönderme ve yanıt metnini ayrıştırma doğrulandı. Bu deneme gerçek bir LLM yanıtı değildir.
- Ollama bu bilgisayarda kurulu olmadığından gerçek modelle sohbet yanıtı doğrulanamadı.
- Uygulama yanıtları parçalı akışla göstermez; tek mesaj 12.000 karakterle sınırlıdır. Model, donanımına göre yavaş yanıt verebilir ve yanlış bilgi üretebilir.
- GitHub Actions, Windows üzerinde Release derlemesi ve uygulama açılış denetimi yapar.

## Öğrenci / teslim

- **Ad soyad:** Muhammed AHMED
- **Öğrenci numarası:** 250541604
- **GitHub profili:** [MuhammedAHMED7](https://github.com/MuhammedAHMED7)
- **Depo:** [YMH219-Chatbot](https://github.com/MuhammedAHMED7/YMH219-Chatbot)

Ek Ödev 9 föyü, profil bağlantısının Google Classroom'a eklenmesini de ister; bu son teslim adımını öğrenci kendi hesabından yapmalıdır.
