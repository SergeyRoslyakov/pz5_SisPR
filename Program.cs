namespace pz5_SisPR
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Практическое занятие 5: Блокировка и возобновление потоков ===");

            GeometricProgressionProcessor processor = new GeometricProgressionProcessor();
            processor.StartProcessing();

            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}