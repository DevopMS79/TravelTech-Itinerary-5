using System;

namespace TravelTech.SDKHost
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine(" TravelTech SDK Host");
            Console.WriteLine("========================================");
            Console.WriteLine();

            try
            {
                var exporter = new LiveBookingExporter();

                exporter.Export();

                Console.WriteLine();
                Console.WriteLine("Completed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("FAILED");
                Console.WriteLine("--------------------------------");
                Console.WriteLine(ex);
            }

            Console.WriteLine();
            Console.WriteLine("Press any key...");
            Console.ReadKey();
        }
    }
}