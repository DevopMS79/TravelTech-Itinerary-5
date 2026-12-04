using Microsoft.Data.Sqlite;
using TravelTech.Shared.Models.Reference;
using TravelTech.Core.Services;


namespace TravelTech.Core.Services.Reference.Repositories;

public sealed class AirlineRepository
{
    private readonly string _databasePath;

    public AirlineRepository(string databasePath)
    {
        _databasePath = databasePath;
    }

    public void Initialize()
    {
        ApplicationLogger.Information(
            "Reference database initialization started.");

        try
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(_databasePath)!);

            using var connection =
                new SqliteConnection($"Data Source={_databasePath}");

            connection.Open();

            CreateAirlinesTable(connection);
            CreateAirportsTable(connection);
            CreateCountriesTable(connection);
            CreateAircraftTable(connection);
            SeedTestData(connection);

            ApplicationLogger.Information(
                "Reference database initialized successfully.");
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Reference database initialization failed.", ex);

            throw;
        }
    }

    private static void CreateAirlinesTable(SqliteConnection connection)
    {
        const string sql =
        """
        CREATE TABLE IF NOT EXISTS Airlines
        (
            Code TEXT PRIMARY KEY,
            Name TEXT NOT NULL,
            ICAO TEXT,
            Country TEXT
        );
        """;

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        command.ExecuteNonQuery();
    }

    private static void CreateAirportsTable(SqliteConnection connection)
    {
        const string sql =
        """
        CREATE TABLE IF NOT EXISTS Airports
        (
            Code TEXT PRIMARY KEY,
            Name TEXT NOT NULL,
            City TEXT,
            Country TEXT
        );
        """;

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        command.ExecuteNonQuery();
    }

    private static void CreateCountriesTable(SqliteConnection connection)
    {
        const string sql =
        """
        CREATE TABLE IF NOT EXISTS Countries
        (
            Code TEXT PRIMARY KEY,
            Name TEXT NOT NULL
        );
        """;

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        command.ExecuteNonQuery();
    }

    private static void CreateAircraftTable(SqliteConnection connection)
    {
        const string sql =
        """
        CREATE TABLE IF NOT EXISTS Aircraft
        (
            Code TEXT PRIMARY KEY,
            Name TEXT NOT NULL,
            Manufacturer TEXT
        );
        """;

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        command.ExecuteNonQuery();
    }

    private static void SeedTestData(SqliteConnection connection)
    {
        //using var connection =
            //new SqliteConnection($"Data Source={_databasePath}");

        //connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
        """
        INSERT OR IGNORE INTO Airlines
        (
            Code,
            Name,
            ICAO,
            Country
        )
        VALUES
        (
            'KU',
            'Kuwait Airways',
            'KAC',
            'KW'
        );
        """;

        command.ExecuteNonQuery();
    }

    public List<AirlineReferenceModel> GetAirlines()
    {
        ApplicationLogger.Debug(
            "Airline reference list retrieval started.");

        try
        {
            var airlines = new List<AirlineReferenceModel>();

            using var connection =
                new SqliteConnection($"Data Source={_databasePath}");

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText =
            """
        SELECT
            Code,
            Name,
            ICAO,
            Country
        FROM Airlines
        ORDER BY Code;
        """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                airlines.Add(
                    new AirlineReferenceModel
                    {
                        Code = reader.GetString(0),
                        Name = reader.GetString(1),
                        ICAO = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        Country = reader.IsDBNull(3) ? "" : reader.GetString(3)
                    });
            }

            ApplicationLogger.Information(
                $"Airline reference list retrieved. Count: {airlines.Count}.");

            return airlines;
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Airline reference list retrieval failed.", ex);

            throw;
        }
    }

    public string GetAirlineName(string code)
    {
        ApplicationLogger.Debug(
            "Airline name lookup started.");

        try
        {
            using var connection =
                new SqliteConnection($"Data Source={_databasePath}");

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText =
            """
            SELECT Name
            FROM Airlines
            WHERE Code = $Code;
            """;

            command.Parameters.AddWithValue("$Code", code);

            var result = command.ExecuteScalar();

            var airlineName = result?.ToString() ?? code;

            ApplicationLogger.Debug(
                $"Airline name lookup completed. Found: {result != null}.");

            return airlineName;
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Airline name lookup failed.", ex);

            throw;
        }
    }
}