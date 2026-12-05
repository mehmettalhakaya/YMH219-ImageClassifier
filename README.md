# MTK Image Classifier

ML.NET ile **daire, kare ve üçgen** görüntülerini sınıflandıran C# Windows Forms uygulaması. Görüntü seçilir, PictureBox üzerinde önizlenir ve eğitilmiş modelin tahmini ile üç sınıfın skorları gösterilir.

**Mehmet Talha Kaya · 250542009**

[GitHub](https://github.com/mehmettalhakaya) · [mtkaya.me](https://mtkaya.me)

![Uygulama kullanımı](docs/images/kullanim.gif)

## İndir ve çalıştır

1. [v1.0.0 Windows x64 paketini indir](https://github.com/mehmettalhakaya/YMH219-ImageClassifier/releases/download/v1.0.0/ImageClassifier-v1.0.0-Windows-x64.zip).
2. ZIP dosyasının **tamamını** bir klasöre çıkar.
3. `ImageClassifier.exe` dosyasını çalıştır. Yanındaki DLL dosyalarını, `Models` ve `Examples` klasörlerini koru.

64 bit Windows ve .NET Framework **4.7.2 veya üstü** gerekir. Visual Studio kurulmadan çalıştırılabilir. Eğitimli model pakete dahildir; uygulama çalışırken internet veya GPU gerekmez.

## Kullanılan teknolojiler / NuGet paketleri

| Bileşen | Kullanım |
| --- | --- |
| C# 7.3 / .NET Framework 4.7.2, x64 | Uygulama ve eğitim aracı |
| Windows Forms | Form, PictureBox, ListView, dosya iletişim kutuları, Timer |
| Microsoft.ML **4.0.3** | SDCA Maximum Entropy çok sınıflı modelinin eğitimi ve tahmini |
| System.Drawing | Sentetik veri üretimi ve ortak 32×32 gri piksel dönüşümü |

Doğrudan NuGet bağımlılığı `Microsoft.ML` paketidir. ML.DataView, ML.CpuMath ve diğer geçişli bağımlılıkların kesin sürümleri [packages.lock.json](packages.lock.json) dosyasındadır. Lisans metinleri [ThirdParty](ThirdParty) klasöründedir.

## Kaynak koddan kurulum ve çalıştırma

Visual Studio'da **.NET masaüstü geliştirme** iş yükü ve **.NET Framework 4.7.2 targeting pack** kurulu olmalıdır.

1. Depoyu klonla: `git clone https://github.com/mehmettalhakaya/YMH219-ImageClassifier.git`
2. Visual Studio'da `ImageClassifier.csproj` dosyasını aç. Visual Studio 2026 kullanıyorsan iki projeyi içeren `ImageClassifier.slnx` dosyasını da açabilirsin.
3. NuGet paketlerini geri yükle; Release yapılandırmasıyla derle ve çalıştır. Proje x64 hedefler.

Alternatif olarak **Developer PowerShell for Visual Studio** içinde, depo kökünde:

```powershell
msbuild ImageClassifier.csproj /restore /p:Configuration=Release /p:RestoreLockedMode=true
.\bin\Release\ImageClassifier.exe
```

`Models/shape-classifier.zip` ve örnek görüntüler derleme çıktısına otomatik kopyalanır.

## Temel özellikler ve kullanım

- **Görsel Seç:** PNG, JPG/JPEG veya BMP dosyasını açar. Dosya doğrulanır ve bağımsız önizleme oluşturulur.
- **Tahmin Et:** Modeli çağırır; kategori, en yüksek skor ve tüm sınıfların skorlarını gösterir.
- **Örneği Aç:** Birlikte gelen üç test görüntüsünden seçileni açar. Ardından Tahmin Et'e basılır.
- **Sonucu Kaydet:** Dosya adı, zaman, tahmin ve tüm skorları UTF-8 TXT dosyasına kaydeder.
- **Model Yükle:** Aynı giriş/çıkış yapısına sahip alternatif ML.NET ZIP modelini yükler. Bozuk veya uyumsuz model reddedilir; mevcut çalışan model korunur.
- **Temizle:** Görüntüyü ve önceki sonucu temizler.
- Model yükleme ve tahmin sırasında kontroller geçici olarak devre dışı bırakılır. Hatalar ileti kutusunda gösterilir.
- Özel form ikonu, GitHub bağlantı metni ve sürekli renk değiştiren `mtkaya.me` imzası bulunur.

## Veri seti ve eğitim ortamı

Bu proje için C# ile üretilmiş, **256×256 piksel 540 PNG** kullanılır. Dışarıdan fotoğraf alınmamıştır. Konum, boyut, dönüş, koyu dolgu rengi ve açık arka plan değiştirilir.

| Kategori | Eğitim | Doğrulama | Test | Toplam |
| --- | ---: | ---: | ---: | ---: |
| Daire | 120 | 30 | 30 | 180 |
| Kare | 120 | 30 | 30 | 180 |
| Üçgen | 120 | 30 | 30 | 180 |
| **Toplam** | **360** | **90** | **90** | **540** |

Veri seti depoya dahildir. Etiket, bölüm, tohum ve SHA-256 değerleri [Data/manifest.tsv](Data/manifest.tsv) içinde bulunur. 540 dosyanın özeti birbirinden farklıdır. Eğitim, doğrulama ve test bölümlerinde aynı dosya bulunmaz. Arayüz örnekleri test bölümünden alınmıştır.

Eğitim **CPU** üzerinde, AMD Ryzen 7 7435HS / 16 mantıksal işlemcili Windows x64 bilgisayarda yapıldı. Eğitici tek iş parçacığı kullanır; **GPU kullanılmadı**. Veri tohumu `20261205`, ML.NET tohumu `42`'dir.

Her görüntü ortak `ImageFeatures` sınıfıyla 32×32 gri piksele, ardından 1024 sayısal özelliğe dönüştürülür. Dosya adı veya klasör adı modele özellik olarak verilmez. Etiketler ML.NET anahtarlarına çevrilir ve `SdcaMaximumEntropy` ile öğrenilir: 100 iterasyon, L2 düzenlileştirme 0.001. Yalnızca **360 eğitim görüntüsü** `Fit` işlemine verilir.

| Ölçüm | Sonuç |
| --- | ---: |
| Fit süresi (görüntü hazırlığı hariç) | 1.186 saniye |
| Doğrulama Micro / Macro Accuracy | %100 / %100 |
| Ayrı test Micro / Macro Accuracy | %100 / %100 (90/90) |
| Test LogLoss | 0.021851 |

Bu sonuçlar **yalnızca dar kapsamlı sentetik veri setini** ölçer. Gerçek dünya fotoğraflarına başarı garantisi vermez. Ayrıntılar: [eğitim raporu](Reports/training.md), [karışıklık matrisi](Reports/test-confusion.tsv), [veri seti açıklaması](Data/README.md).

## Modeli yeniden eğitme ve kontroller

Depo kökünde Developer PowerShell ile:

```powershell
msbuild Tools\TrainingTool\TrainingTool.csproj /restore /p:Configuration=Release /p:RestoreLockedMode=true
.\Tools\TrainingTool\bin\Release\TrainingTool.exe train .
.\Tools\TrainingTool\bin\Release\TrainingTool.exe verify .
```

`train`, mevcut etiketli veri setinden modeli öğrenir; model ZIP dosyasını ve eğitim raporunu yeniler. Uygulamanın yeni modeli alması için ana projeyi tekrar derle. **Kullanım için yeniden eğitim zorunlu değildir.**

Veri setini sıfırdan üretmek istersen `TrainingTool.exe generate <boş-proje-klasörü>` kullanılır. Mevcut veri görüntülerinin üzerine yazılması engellenir. Üretim ve eğitim kodu depodadır; Model Builder kurulumu gerekmez.

Gerçek kaydedilmiş modelle yapılan **14 davranış kontrolü**; üç ayrı sınıfı, dosya adından bağımsız tahmini, modelin yeniden yüklenmesini, eşzamanlı tahminleri, geçersiz/eksik model ve görüntüleri kapsar. [Kontrol raporu](Reports/verification.md) · [Arayüz denemeleri](Reports/ui-checks.md).

## Ekran görüntüleri

### Daire tahmini ve sınıf skorları

![Daire görüntüsü tahmini](docs/images/daire.png)

### Üçgen tahmini ve sınıf skorları

![Üçgen görüntüsü tahmini](docs/images/ucgen.png)

GIF ve ekran görüntüleri çalışan uygulamadan alınmıştır; fare imleci içermez.

## Kod düzeni

| Dosya / sınıf | Sorumluluk |
| --- | --- |
| `Form1` / `Form1.Designer.cs` | Kullanıcı işlemleri ve form tasarımı |
| `ImageFeatures` | Dosya doğrulama, önizleme ve ortak piksel dönüşümü |
| `ClassifierService : IDisposable` | Model uyumluluğu, tahmin ve kaynakların kapatılması |
| `ModelInput`, `ModelOutput`, `PredictionResult` | Model girdisi ve tahmin verisi |
| `DatasetBuilder` | Etiketli görüntülerin tekrar üretilebilir şekilde oluşturulması |
| `ModelTrainer` | Eğitim, ayrı veriyle değerlendirme ve model kaydı |
| `Verification` | Gerçek modelle davranış kontrolleri |

Akış: **dosya → önizleme → 32×32 piksel özellikleri → eğitilmiş ML.NET modeli → etiket ve skorlar → form / TXT**.

## Bilinen sınırlamalar / geliştirme notları

- Model, açık arka plan üzerindeki tek ve dolu geometrik şekiller için eğitildi. Genel fotoğraflar, birden çok nesne, çizgiyle çizilmiş şekiller ve büyük konum/açı farkları kapsam dışındadır.
- Model her girdiyi üç sınıftan birine atar. “Bilinmiyor” sınıfı bulunmaz; kapsam dışı bir fotoğrafa da yüksek skor verebilir. Skor, doğruluk garantisi değildir.
- En fazla 8000 piksel kenar uzunluğu ve 32 megapiksel görüntü kabul edilir.
- Alternatif modelin `Pixels` girdisi 1024 `float`, sınıfları Daire/Kare/Üçgen ve çıktıları uygulamadaki sözleşmeyle uyumlu olmalıdır.
- Eğitim komut satırı aracındadır. Form içinde eğitim ve toplu klasör tahmini bulunmaz.
- Farklı bir fiziksel bilgisayardaki çalıştırma denemesi ayrıca yapılmalıdır. Bu depodaki kayıtlar yerel geliştirme ve test ortamını gösterir.

Geliştirme aşamaları [commit geçmişinde](https://github.com/mehmettalhakaya/YMH219-ImageClassifier/commits/main/) sırayla tutulur. Classroom teslimi için [GitHub profil bağlantısı](https://github.com/mehmettalhakaya) kullanılabilir.
