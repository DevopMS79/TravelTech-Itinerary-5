using System;
using Travelport.TravelData.Factory;

namespace TravelTech.SDKHost
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("Creating GalileoDesktopFactory...");

                var factory = new GalileoDesktopFactory();

                Console.WriteLine("SUCCESS");
                Console.WriteLine("--------------------------------");

                Console.WriteLine($"Factory Type : {factory.GetType().FullName}");
                Console.WriteLine($"Name         : {factory.Name}");
                Console.WriteLine($"Connection   : {factory.ConnectionName}");
                Console.WriteLine($"PCC          : {factory.Pcc}");

                Console.WriteLine();
                Console.WriteLine("Factory created successfully.");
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