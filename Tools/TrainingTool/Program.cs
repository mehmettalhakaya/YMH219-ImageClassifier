using System;
namespace ImageClassifier.Training
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                if (args.Length != 2 || (args[0] != "generate" && args[0] != "train" && args[0] != "verify"))
                    throw new ArgumentException("Kullanım: TrainingTool.exe generate|train|verify <proje-klasörü>");
                if (args[0] == "generate") DatasetBuilder.Generate(args[1]);
                else if (args[0] == "train") ModelTrainer.Train(args[1]);
                else Verification.Run(args[1]);
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }
    }
}
