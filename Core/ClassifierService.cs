using System;
using System.Drawing;
using System.IO;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Core
{
    public sealed class ClassifierService : IDisposable
    {
        private readonly object gate = new object();
        private PredictionEngine<ModelInput, ModelOutput> engine;
        private readonly string[] labels;
        public string ModelPath { get; private set; }

        public ClassifierService(string modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath)) throw new ArgumentException("Bir model dosyası seçin.");
            ModelPath = Path.GetFullPath(modelPath);
            if (!File.Exists(ModelPath)) throw new FileNotFoundException("Model dosyası bulunamadı. Models klasörünü uygulamanın yanında tutun.", ModelPath);
            try
            {
                var ml = new MLContext(seed: 42);
                var model = ml.Model.Load(ModelPath, out DataViewSchema inputSchema);
                DataViewSchema.Column? column = inputSchema.GetColumnOrNull(nameof(ModelInput.Pixels));
                var vector = column.HasValue ? column.Value.Type as VectorDataViewType : null;
                if (vector == null || vector.Size != ImageFeatures.FeatureCount || vector.ItemType != NumberDataViewType.Single)
                    throw new InvalidDataException("Model 32×32 gri piksel girdisini desteklemiyor.");
                var outputSchema = model.GetOutputSchema(inputSchema);
                var names = default(VBuffer<ReadOnlyMemory<char>>);
                outputSchema["Score"].Annotations.GetValue("SlotNames", ref names);
                labels = names.DenseValues().Select(n => n.ToString()).ToArray();
                if (labels.Length != 3 || !labels.OrderBy(x => x).SequenceEqual(new[] { "Daire", "Kare", "Üçgen" }.OrderBy(x => x)))
                    throw new InvalidDataException("Modelin sınıfları Daire, Kare ve Üçgen olmalıdır.");
                engine = ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
            }
            catch (Exception error)
            {
                engine?.Dispose();
                throw new InvalidDataException("Model yüklenemedi veya bu uygulamayla uyumlu değil.", error);
            }
        }

        public PredictionResult Predict(Bitmap image)
        {
            float[] pixels = ImageFeatures.Extract(image);
            lock (gate)
            {
                if (engine == null) throw new ObjectDisposedException(nameof(ClassifierService));
                ModelOutput output = engine.Predict(new ModelInput { Pixels = pixels });
                if (output.Score == null || output.Score.Length != labels.Length || !labels.Contains(output.Label) ||
                    output.Score.Any(s => float.IsNaN(s) || float.IsInfinity(s) || s < 0 || s > 1) || Math.Abs(output.Score.Sum() - 1f) > 0.01f)
                    throw new InvalidDataException("Model geçerli sınıf skorları üretmedi.");
                return new PredictionResult(output.Label, labels.Select((label, i) => new ClassScore(label, output.Score[i])));
            }
        }

        public void Dispose() { lock (gate) { engine?.Dispose(); engine = null; } }
    }
}
