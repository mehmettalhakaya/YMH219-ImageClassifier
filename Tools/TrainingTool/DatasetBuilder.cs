using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using ImageClassifier.Core;

namespace ImageClassifier.Training
{
    public static class DatasetBuilder
    {
        public const int Seed = 20261205;
        public static void Generate(string projectDirectory)
        {
            string data = Path.Combine(Path.GetFullPath(projectDirectory), "Data");
            string manifest = Path.Combine(data, "manifest.tsv");
            if (Directory.Exists(data) && Directory.GetFiles(data, "*.png", SearchOption.AllDirectories).Length > 0)
                throw new InvalidOperationException("Veri seti zaten var. Yeniden üretmek için farklı, boş bir çıktı klasörü seçin.");
            Directory.CreateDirectory(data);
            using (var writer = new StreamWriter(manifest, false, new UTF8Encoding(false)))
            {
                writer.WriteLine("Split\tLabel\tPath\tSeed\tSHA256");
                string[] labels = { "Daire", "Kare", "Ucgen" };
                string[] splits = { "train", "validation", "test" };
                int[] counts = { 120, 30, 30 };
                for (int split = 0; split < splits.Length; split++)
                for (int category = 0; category < labels.Length; category++)
                for (int i = 0; i < counts[split]; i++)
                {
                    // Sınıflar aynı dağılımdan boyut/konum/renk alır; renk etiketi ele vermez.
                    int seed = Seed + split * 10000 + i;
                    string relative = splits[split] + "/" + labels[category] + "/" + labels[category].ToLowerInvariant() + "-" + i.ToString("D3") + ".png";
                    string path = Path.Combine(data, relative.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    Draw(path, category, seed);
                    if (ImageFeatures.Read(path).Length != ImageFeatures.FeatureCount) throw new InvalidDataException("Piksel dönüşümü başarısız.");
                    string label = category == 2 ? "Üçgen" : labels[category];
                    writer.WriteLine(string.Join("\t", splits[split], label, relative, seed.ToString(CultureInfo.InvariantCulture), Hash(path)));
                }
            }
            Console.WriteLine("540 etiketli PNG oluşturuldu: eğitim 360, doğrulama 90, test 90.");
        }

        private static void Draw(string path, int category, int seed)
        {
            var r = new Random(seed);
            int background = r.Next(238, 256);
            Color ink = Color.FromArgb(r.Next(20, 95), r.Next(20, 95), r.Next(20, 95));
            float x = 128 + r.Next(-8, 9), y = 128 + r.Next(-8, 9);
            float radius = r.Next(62, 82);
            float angle = (float)(r.NextDouble() * 26 - 13);
            using (var image = new Bitmap(256, 256))
            using (Graphics g = Graphics.FromImage(image))
            using (var brush = new SolidBrush(ink))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(background, background, background));
                g.TranslateTransform(x, y);
                g.RotateTransform(angle);
                if (category == 0) g.FillEllipse(brush, -radius, -radius, radius * 2, radius * 2);
                else if (category == 1) g.FillRectangle(brush, -radius, -radius, radius * 2, radius * 2);
                else g.FillPolygon(brush, new[] { new PointF(0, -radius), new PointF(radius, radius), new PointF(-radius, radius) });
                image.Save(path, ImageFormat.Png);
            }
        }

        private static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var file = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
        }
    }
}
