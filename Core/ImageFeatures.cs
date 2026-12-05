using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace ImageClassifier.Core
{
    // Eğitim ve tahmin aynı piksel dönüşümünü kullanır.
    public static class ImageFeatures
    {
        public const int Size = 32;
        public const int FeatureCount = Size * Size;

        public static Bitmap LoadPreview(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Bir görüntü dosyası seçin.");
            if (!File.Exists(path)) throw new FileNotFoundException("Görüntü dosyası bulunamadı.", path);
            using (var stream = File.OpenRead(path))
            using (var source = Image.FromStream(stream, true, true))
            {
                if (source.Width > 8000 || source.Height > 8000 || (long)source.Width * source.Height > 32000000)
                    throw new ArgumentException("En fazla 32 megapiksel ve 8000 piksel kenar uzunluğu desteklenir.");
                // Dosyayı kilitli tutmadan bağımsız bir önizleme oluşturur.
                return new Bitmap(source);
            }
        }

        public static float[] Read(string path)
        {
            using (var image = LoadPreview(path)) return Extract(image);
        }

        public static float[] Extract(Bitmap source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            using (var small = new Bitmap(Size, Size))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(source, new Rectangle(0, 0, Size, Size));
                }
                var pixels = new float[FeatureCount];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color c = small.GetPixel(x, y);
                    pixels[y * Size + x] = 1f - (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;
                }
                return pixels;
            }
        }
    }
}
