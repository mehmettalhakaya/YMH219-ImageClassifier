using System;
namespace ImageClassifier.Training
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                if (args.Length != 2 || args[0] != "generate")
                    throw new ArgumentException("Kullanım: TrainingTool.exe generate <proje-klasörü>");
                DatasetBuilder.Generate(args[1]);
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }
    }
}
