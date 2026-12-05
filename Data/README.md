# Etiketli geometrik görüntü veri seti

Bu proje için C# / System.Drawing ile üretilmiş 540 adet 256×256 PNG kullanılır: Daire, Kare ve Üçgen sınıflarında 180'er görüntü.

Her sınıf için 120 eğitim, 30 doğrulama ve 30 test görüntüsü vardır. Konum, boyut, dönüş, koyu dolgu rengi ve açık arka plan değişir. Rastgelelik tohumu 20261205'tir; bölümlerin tohum aralıkları ayrıdır. Her sınıf aynı görüntüleme parametresi dağılımını kullanır.

`manifest.tsv`, etiketleri, göreli yolları, bölümleri, tohumları ve dosya SHA-256 değerlerini içerir. Test ve doğrulama görüntüleri eğitim verisine eklenmez. Dosya adları modele özellik olarak verilmez; model yalnızca görüntüden çıkarılan 32×32 gri piksel değerlerini alır.

Veri seti gerçek dünya fotoğraflarını temsil etmez. Modelin kapsamı açık arka plandaki tek, dolu geometrik şekillerdir.

`Tools/TrainingTool` projesi derlendikten sonra `TrainingTool.exe generate <boş-proje-klasörü>` ile yeniden üretilebilir. Mevcut görüntülerin üzerine yazılmaz.
