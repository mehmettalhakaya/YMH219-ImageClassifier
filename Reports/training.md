# Eğitim ve değerlendirme

- Eğitim: 360 görüntü; doğrulama: 90; test: 90.
- Sınıflar: Daire, Kare, Üçgen.
- Veri tohumu: 20261205; ML.NET tohumu: 42.
- Model: 32×32 gri piksel (1024 özellik), SDCA Maximum Entropy, 100 iterasyon, L2=0.001, tek eğitim iş parçacığı.
- Ortam: Windows x64, .NET Framework 4.7.2, CPU; GPU kullanılmadı. Mantıksal işlemci sayısı: 16.
- ML.NET NuGet paketi: Microsoft.ML 4.0.3 (assembly sürümü: 1.0.0.0).
- Fit süresi: 1.186 saniye (görüntü hazırlığı hariç).
- Doğrulama MicroAccuracy: 1.000000.
- Doğrulama MacroAccuracy: 1.000000.
- Test MicroAccuracy: 1.000000.
- Test MacroAccuracy: 1.000000.
- Test LogLoss: 0.021851.
- Model SHA256: `c0f155182eb48aa554b069e84327b54a7823e1b2c9bca689de61c5b0d8537bfe`.

Yalnız eğitim bölümü Fit için kullanılır. Doğrulama ve test görüntüleri eğitime verilmez. Bu sonuçlar yalnız bu sentetik geometrik veri setini ölçer; gerçek dünya fotoğraflarına genellenemez.
