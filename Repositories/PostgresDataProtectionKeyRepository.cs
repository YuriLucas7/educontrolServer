using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class PostgresDataProtectionKeyRepository : IXmlRepository
{
    private const string EncryptedPrefix = "enc:v1:";
    private readonly NpgsqlDataSource _dataSource;
    private readonly byte[] _encryptionKey;

    public PostgresDataProtectionKeyRepository(NpgsqlDataSource dataSource, IConfiguration configuration)
    {
        _dataSource = dataSource;
        var configuredKey = configuration["DataProtection:EncryptionKey"];
        _encryptionKey = string.IsNullOrWhiteSpace(configuredKey)
            ? SHA256.HashData(Encoding.UTF8.GetBytes(dataSource.ConnectionString))
            : SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
    }

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var connection = _dataSource.OpenConnection();
        EnsureTable(connection);
        using var command = new NpgsqlCommand(
            "SELECT friendly_name, xml FROM data_protection_keys ORDER BY created_at;",
            connection);
        using var reader = command.ExecuteReader();
        var elements = new List<XElement>();
        var legacyElements = new List<(string Name, XElement Element)>();

        while (reader.Read())
        {
            var storedValue = reader.GetString(1);
            var element = XElement.Parse(Decrypt(storedValue));
            elements.Add(element);

            if (!storedValue.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
                legacyElements.Add((reader.GetString(0), element));
        }
        reader.Close();

        foreach (var legacy in legacyElements) StoreElement(legacy.Element, legacy.Name);

        return elements;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var connection = _dataSource.OpenConnection();
        EnsureTable(connection);
        using var command = new NpgsqlCommand(
            """
            INSERT INTO data_protection_keys (friendly_name, xml)
            VALUES (@friendlyName, @xml)
            ON CONFLICT (friendly_name) DO UPDATE SET xml = EXCLUDED.xml;
            """,
            connection);
        command.Parameters.AddWithValue("friendlyName", friendlyName);
        command.Parameters.AddWithValue("xml", Encrypt(element.ToString(SaveOptions.DisableFormatting)));
        command.ExecuteNonQuery();
    }

    private string Encrypt(string value)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plaintext = Encoding.UTF8.GetBytes(value);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(_encryptionKey, tag.Length);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        return string.Join(':', EncryptedPrefix.TrimEnd(':'), Convert.ToBase64String(nonce),
            Convert.ToBase64String(ciphertext), Convert.ToBase64String(tag));
    }

    private string Decrypt(string value)
    {
        if (!value.StartsWith(EncryptedPrefix, StringComparison.Ordinal)) return value;
        var parts = value.Split(':');

        if (parts.Length != 5) throw new CryptographicException("Formato de chave de proteção inválido.");
        var nonce = Convert.FromBase64String(parts[2]);
        var ciphertext = Convert.FromBase64String(parts[3]);
        var tag = Convert.FromBase64String(parts[4]);
        var plaintext = new byte[ciphertext.Length];
        using var aes = new AesGcm(_encryptionKey, tag.Length);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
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
