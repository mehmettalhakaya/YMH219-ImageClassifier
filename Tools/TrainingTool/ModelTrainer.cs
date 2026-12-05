using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ImageClassifier.Core;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace ImageClassifier.Training
{
    public static class ModelTrainer
    {
        public static void Train(string projectDirectory)
        {
            string root = Path.GetFullPath(projectDirectory);
            string data = Path.Combine(root, "Data");
            string[] lines = File.ReadAllLines(Path.Combine(data, "manifest.tsv"), Encoding.UTF8).Skip(1).Where(l => l.Length > 0).ToArray();
            var hashes = new HashSet<string>();
            var rows = new Dictionary<string, List<ModelInput>>
            {
                ["train"] = new List<ModelInput>(), ["validation"] = new List<ModelInput>(), ["test"] = new List<ModelInput>()
            };
            foreach (string line in lines)
            {
                string[] fields = line.Split('\t');
                if (fields.Length != 5 || !rows.ContainsKey(fields[0]) || !hashes.Add(fields[4]))
                    throw new InvalidDataException("Veri listesi geçersiz veya tekrarlanan bir görüntü var.");
                string file = Path.GetFullPath(Path.Combine(data, fields[2]));
                if (!file.StartsWith(data + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Veri yolu Data klasörünün dışında.");
                if (Hash(file) != fields[4]) throw new InvalidDataException("Görüntü özeti doğrulanamadı: " + fields[2]);
                rows[fields[0]].Add(new ModelInput { Label = fields[1], Pixels = ImageFeatures.Read(file) });
            }
            if (rows.Any(p => p.Value.Count == 0) || rows["train"].Select(r => r.Label).Distinct().Count() < 2)
                throw new InvalidDataException("En az iki etiket ve dolu eğitim/doğrulama/test bölümleri gerekli.");

            var ml = new MLContext(seed: 42);
            var trainData = ml.Data.LoadFromEnumerable(rows["train"]);
            var pipeline = ml.Transforms.Conversion.MapValueToKey("Label", nameof(ModelInput.Label))
                .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy(new SdcaMaximumEntropyMulticlassTrainer.Options
                {
                    LabelColumnName = "Label", FeatureColumnName = nameof(ModelInput.Pixels),
                    MaximumNumberOfIterations = 100, NumberOfThreads = 1, L2Regularization = 0.001f
                }))
                .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabelText", "PredictedLabel"));
            var timer = Stopwatch.StartNew();
            var model = pipeline.Fit(trainData);
            timer.Stop();
            var validation = ml.MulticlassClassification.Evaluate(model.Transform(ml.Data.LoadFromEnumerable(rows["validation"])));
            var test = ml.MulticlassClassification.Evaluate(model.Transform(ml.Data.LoadFromEnumerable(rows["test"])));
            string models = Path.Combine(root, "Models"), reports = Path.Combine(root, "Reports");
            Directory.CreateDirectory(models);
            Directory.CreateDirectory(reports);
            string modelPath = Path.Combine(models, "shape-classifier.zip");
            string temporary = modelPath + ".tmp";
            try
            {
                ml.Model.Save(model, trainData.Schema, temporary);
                using (var service = new ClassifierService(temporary))
                using (var preview = ImageFeatures.LoadPreview(Path.Combine(data, "test", "Daire", "daire-000.png")))
                    Console.WriteLine("Kaydedilen model ilk tahmini: " + service.Predict(preview).Label);
                if (File.Exists(modelPath)) File.Replace(temporary, modelPath, null); else File.Move(temporary, modelPath);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            var invariant = CultureInfo.InvariantCulture;
            string report = "# Eğitim ve değerlendirme\n\n" +
                "- Eğitim: " + rows["train"].Count + " görüntü; doğrulama: " + rows["validation"].Count + "; test: " + rows["test"].Count + ".\n" +
                "- Sınıflar: Daire, Kare, Üçgen.\n- Veri tohumu: 20261205; ML.NET tohumu: 42.\n" +
                "- Model: 32×32 gri piksel (1024 özellik), SDCA Maximum Entropy, 100 iterasyon, L2=0.001, tek eğitim iş parçacığı.\n" +
                "- Ortam: Windows x64, .NET Framework 4.7.2, CPU; GPU kullanılmadı. Mantıksal işlemci sayısı: " + Environment.ProcessorCount + ".\n" +
                "- ML.NET NuGet paketi: Microsoft.ML 4.0.3 (assembly sürümü: " + typeof(MLContext).Assembly.GetName().Version + ").\n" +
                "- Fit süresi: " + timer.Elapsed.TotalSeconds.ToString("F3", invariant) + " saniye (görüntü hazırlığı hariç).\n" +
                "- Doğrulama MicroAccuracy: " + validation.MicroAccuracy.ToString("F6", invariant) + ".\n" +
                "- Doğrulama MacroAccuracy: " + validation.MacroAccuracy.ToString("F6", invariant) + ".\n" +
                "- Test MicroAccuracy: " + test.MicroAccuracy.ToString("F6", invariant) + ".\n" +
                "- Test MacroAccuracy: " + test.MacroAccuracy.ToString("F6", invariant) + ".\n" +
                "- Test LogLoss: " + test.LogLoss.ToString("F6", invariant) + ".\n" +
                "- Model SHA256: `" + Hash(modelPath) + "`.\n\n" +
                "Yalnız eğitim bölümü Fit için kullanılır. Doğrulama ve test görüntüleri eğitime verilmez. " +
                "Bu sonuçlar yalnız bu sentetik geometrik veri setini ölçer; gerçek dünya fotoğraflarına genellenemez.\n";
            File.WriteAllText(Path.Combine(reports, "training.md"), report, new UTF8Encoding(false));
            using (var writer = new StreamWriter(Path.Combine(reports, "test-confusion.tsv"), false, new UTF8Encoding(false)))
            {
                writer.WriteLine("Gerçek\\Tahmin\tDaire\tKare\tÜçgen");
                string[] labels = { "Daire", "Kare", "Üçgen" };
                for (int i = 0; i < 3; i++) writer.WriteLine(labels[i] + "\t" + string.Join("\t", test.ConfusionMatrix.Counts[i].Select(n => n.ToString(invariant))));
            }
            Console.WriteLine(report);
        }

        private static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
