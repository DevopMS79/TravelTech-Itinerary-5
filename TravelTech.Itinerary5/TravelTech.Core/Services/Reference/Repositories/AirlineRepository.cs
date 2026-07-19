using Microsoft.Data.Sqlite;
using TravelTech.Shared.Models.Reference;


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

        return airlines;
    }

    public string GetAirlineName(string code)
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

        if (result == null)
            return code;

        return result.ToString()!;
    }
}