using System;
using TravelTech.Connector.Services;

Console.WriteLine("======================================");
Console.WriteLine(" TravelTech SDK Test");
Console.WriteLine("======================================");
Console.WriteLine();

Console.Write("Enter PNR: ");
string? pnr = Console.ReadLine();

if (string.IsNullOrWhiteSpace(pnr))
{
    Console.WriteLine("No PNR entered.");
    return;
}

try
{
    ConnectorTestRunner.RunLive(pnr.Trim().ToUpper());

    Console.WriteLine();
    Console.WriteLine("SUCCESS!");
    Console.WriteLine("Booking exported successfully.");
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine("FAILED");
    Console.WriteLine("--------------------------------------");
    Console.WriteLine(ex.ToString());
}

Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();