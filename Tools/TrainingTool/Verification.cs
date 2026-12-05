using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ImageClassifier.Core;
using Microsoft.ML;

namespace ImageClassifier.Training
{
    public static class Verification
    {
        public static void Run(string projectDirectory)
        {
            string root = Path.GetFullPath(projectDirectory);
            string model = Path.Combine(root, "Models", "shape-classifier.zip");
            string temp = Path.Combine(Path.GetTempPath(), "ImageClassifier-check-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            var checks = new List<string>();
            Action<string, Action> check = (name, action) => { action(); checks.Add(name); Console.WriteLine("PASS " + name); };
            string[] labels = { "Daire", "Kare", "Üçgen" }, folders = { "Daire", "Kare", "Ucgen" };
            var files = folders.Select(f => Path.Combine(root, "Data", "test", f, f.ToLowerInvariant() + "-000.png")).ToArray();
            using (var service = new ClassifierService(model))
            {
                for (int i = 0; i < labels.Length; i++)
                {
                    int index = i;
                    check("Ayrı test görseli: " + labels[i], () =>
                    {
                        using (var image = ImageFeatures.LoadPreview(files[index]))
                        {
                            var result = service.Predict(image);
                            Assert(result.Label == labels[index] && result.Scores.Count == 3 && Math.Abs(result.Scores.Sum(s => s.Score) - 1) < 0.001);
                        }
                    });
                }
                check("Dosya adı etiketi tahmini etkilemiyor", () =>
                {
                    string renamed = Path.Combine(temp, "ucgen.png"); File.Copy(files[0], renamed);
                    using (var image = ImageFeatures.LoadPreview(renamed)) Assert(service.Predict(image).Label == "Daire");
                });
                check("Yeniden yüklenen model aynı sonucu veriyor", () =>
                {
                    using (var again = new ClassifierService(model))
                    using (var image = ImageFeatures.LoadPreview(files[1]))
                        Assert(Math.Abs(again.Predict(image).Confidence - service.Predict(image).Confidence) < 0.000001);
                });
                check("Eşzamanlı tahminler", () => Task.WaitAll(Enumerable.Range(0, 12).Select(i => Task.Run(() =>
                {
                    using (var image = ImageFeatures.LoadPreview(files[i % 3])) Assert(service.Predict(image).Label == labels[i % 3]);
                })).ToArray()));
            }
            check("Eksik model", () => Throws<FileNotFoundException>(() => new ClassifierService(Path.Combine(temp, "missing.zip"))));
            check("Bozuk model", () =>
            {
                string bad = Path.Combine(temp, "bad.zip"); File.WriteAllText(bad, "model değil");
                Throws<InvalidDataException>(() => new ClassifierService(bad));
            });
            check("Uyumsuz model şeması", () =>
            {
                var ml = new MLContext(seed: 42);
                var data = ml.Data.LoadFromEnumerable(new[] { new OnlyLabel { Label = "test" } });
                var other = ml.Transforms.CopyColumns("Other", "Label").Fit(data);
                string bad = Path.Combine(temp, "wrong.zip"); ml.Model.Save(other, data.Schema, bad);
                Throws<InvalidDataException>(() => new ClassifierService(bad));
            });
            check("Eksik görüntü", () => Throws<FileNotFoundException>(() => ImageFeatures.LoadPreview(Path.Combine(temp, "missing.png"))));
            check("Geçersiz görüntü", () =>
            {
                string bad = Path.Combine(temp, "bad.png"); File.WriteAllText(bad, "görüntü değil");
                Throws<ArgumentException>(() => ImageFeatures.LoadPreview(bad));
            });
            check("Önizleme görüntü dosyasını kilitlemiyor", () =>
            {
                string copy = Path.Combine(temp, "unlock.png"); File.Copy(files[0], copy);
                using (var image = ImageFeatures.LoadPreview(copy))
                using (var stream = new FileStream(copy, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Assert(image.Width == 256);
            });
            check("Kapatılan servis kullanılamıyor", () =>
            {
                var closed = new ClassifierService(model); closed.Dispose();
                using (var image = ImageFeatures.LoadPreview(files[0])) Throws<ObjectDisposedException>(() => closed.Predict(image));
            });
            check("Mevcut veri seti üzerine yazılmıyor", () => Throws<InvalidOperationException>(() => DatasetBuilder.Generate(root)));
            string report = "# Davranış kontrolleri\n\n" + checks.Count + " kontrol geçti.\n\n" + string.Join("\n", checks.Select(c => "- PASS: " + c)) +
                "\n\nGerçek kaydedilmiş ML.NET modeli ve eğitimde kullanılmamış görüntüler kullanılır. Grafik arayüz ayrıca kontrol edilir.\n";
            File.WriteAllText(Path.Combine(root, "Reports", "verification.md"), report, new UTF8Encoding(false));
            Console.WriteLine(checks.Count + " kontrol geçti.");
        }
        public sealed class OnlyLabel { public string Label { get; set; } }
        private static void Assert(bool value) { if (!value) throw new InvalidOperationException("Kontrol başarısız."); }
        private static void Throws<T>(Action action) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new InvalidOperationException(typeof(T).Name + " bekleniyordu.");
        }
    }
}
