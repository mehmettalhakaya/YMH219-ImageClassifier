# Arayüz denemeleri

Windows x64 üzerinde Release derlemesiyle yapılan elle kontroller:

- PASS: Açılışta birlikte verilen model yükleniyor; görüntü yokken Tahmin Et kapalı.
- PASS: Görsel Seç iletişim kutusundan daire PNG dosyası seçilip PictureBox'ta önizlendi.
- PASS: Daire tahmini: %95.52; üç sınıfın skorları listelendi.
- PASS: Örnek seçimiyle kare açılıp Kare tahmini alındı: %99.55.
- PASS: Örnek seçimiyle üçgen açılıp Üçgen tahmini alındı: %99.12.
- PASS: Yeni görüntü seçilince önceki tahmin temizlendi.
- PASS: Sonuç gerçek dosya iletişim kutusuyla UTF-8 TXT olarak kaydedildi; etiket ve tüm skorlar dosyadan kontrol edildi.
- PASS: Geçersiz ZIP model seçilince anlaşılır hata gösterildi. Mevcut model ve görüntü korundu; uyarı kapatıldıktan sonra tekrar Daire tahmini alındı.
- PASS: GitHub ve mtkaya.me yazıları, renk değişimi ve özel form ikonu görüntülendi.

README görselleri çalışan formun kendisini gösterir. GIF sekiz kare / 8.2 saniyedir; fare imleci içermez.

Diğer model/dosya hata durumları ve yeniden yükleme kontrolleri [verification.md](verification.md) dosyasındadır. Bu denemeler başka bir fiziksel bilgisayarda çalıştırma yerine geçmez.
