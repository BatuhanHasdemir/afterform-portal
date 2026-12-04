using MySql.Data.MySqlClient;

namespace Afterform.Web.Data;

public static class DatabaseConnection
{
    public static string Read(IConfiguration configuration, bool allowPrivateNetworkTls)
    {
        var section = configuration.GetSection("Database");
        var host = Required(section, "Host");
        var name = Required(section, "Name");
        var user = Required(section, "User");
        var passwordPath = Required(section, "PasswordFile");
        if (!Path.IsPathFullyQualified(passwordPath))
            throw new FoundationConfigurationException("Database:PasswordFile must be an absolute path.");

        string password;
        try
        {
            password = File.ReadAllText(passwordPath).TrimEnd('\r', '\n');
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new FoundationConfigurationException("Database:PasswordFile must be a readable secret file.");
        }
        if (string.IsNullOrWhiteSpace(password))
            throw new FoundationConfigurationException("Database:PasswordFile contains no credential.");

        var port = section.GetValue<int?>("Port") ?? 3306;
        if (port is < 1 or > 65535)
            throw new FoundationConfigurationException("Database:Port must be between 1 and 65535.");

        var tlsMode = section["TlsMode"] ?? "VerifyFull";
        if (tlsMode != "VerifyFull" && !(allowPrivateNetworkTls && tlsMode == "Required"))
            throw new FoundationConfigurationException("Database:TLS requires VerifyFull outside the private Local profile.");

        var connection = new MySqlConnectionStringBuilder
        {
            Server = host,
            Port = (uint)port,
            Database = name,
            UserID = user,
            Password = password,
            SslMode = Enum.Parse<MySqlSslMode>(tlsMode),
            ConnectionTimeout = 5,
            DefaultCommandTimeout = 15,
            CharacterSet = "utf8mb4",
            PersistSecurityInfo = false
        };
        if (section["TlsCaFile"] is { Length: > 0 } caFile)
            connection.SslCa = caFile;
        return connection.ConnectionString;
    }

    private static string Required(IConfigurationSection section, string name)
    {
        var value = section[name];
        return !string.IsNullOrWhiteSpace(value) ? value
            : throw new FoundationConfigurationException($"Database:{name} is required.");
    }
}
