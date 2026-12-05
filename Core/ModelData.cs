using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML.Data;

namespace ImageClassifier.Core
{
    public sealed class ModelInput
    {
        [VectorType(ImageFeatures.FeatureCount)]
        public float[] Pixels { get; set; }
        public string Label { get; set; } = "";
    }

    public sealed class ModelOutput
    {
        [ColumnName("PredictedLabelText")]
        public string Label { get; set; }
        public float[] Score { get; set; }
    }

    public sealed class ClassScore
    {
        public string Label { get; private set; }
        public float Score { get; private set; }
        public ClassScore(string label, float score) { Label = label; Score = score; }
    }

    public sealed class PredictionResult
    {
        public string Label { get; private set; }
        public float Confidence { get; private set; }
        public IReadOnlyList<ClassScore> Scores { get; private set; }
        public DateTime Time { get; private set; }
        public PredictionResult(string label, IEnumerable<ClassScore> scores)
        {
            Label = label;
            Scores = scores.OrderByDescending(s => s.Score).ToList().AsReadOnly();
            Confidence = Scores.First(s => s.Label == label).Score;
            Time = DateTime.Now;
        }
    }
}
