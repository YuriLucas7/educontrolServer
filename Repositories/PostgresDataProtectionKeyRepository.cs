using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class PostgresDataProtectionKeyRepository(NpgsqlDataSource dataSource) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var connection = dataSource.OpenConnection();
        EnsureTable(connection);
        using var command = new NpgsqlCommand(
            "SELECT xml FROM data_protection_keys ORDER BY created_at;",
            connection);
        using var reader = command.ExecuteReader();
        var elements = new List<XElement>();

        while (reader.Read())
        {
            elements.Add(XElement.Parse(reader.GetString(0)));
        }

        return elements;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var connection = dataSource.OpenConnection();
        EnsureTable(connection);
        using var command = new NpgsqlCommand(
            """
            INSERT INTO data_protection_keys (friendly_name, xml)
            VALUES (@friendlyName, @xml)
            ON CONFLICT (friendly_name) DO UPDATE SET xml = EXCLUDED.xml;
            """,
            connection);
        command.Parameters.AddWithValue("friendlyName", friendlyName);
        command.Parameters.AddWithValue("xml", element.ToString(SaveOptions.DisableFormatting));
        command.ExecuteNonQuery();
    }

    private static void EnsureTable(NpgsqlConnection connection)
    {
        using var command = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS data_protection_keys
            (
                friendly_name varchar(200) PRIMARY KEY,
                xml text NOT NULL,
                created_at timestamptz NOT NULL DEFAULT now()
            );
            """,
            connection);
        command.ExecuteNonQuery();
    }
}
