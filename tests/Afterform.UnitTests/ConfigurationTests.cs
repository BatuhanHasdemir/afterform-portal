using Afterform.Web;
using Afterform.Web.Data;
using Afterform.Web.Storage;
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

namespace Afterform.UnitTests;

public sealed class ConfigurationTests : IDisposable
{
    private readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("afterform-unit-");

    [Fact]
    public void RequiresAnExplicitDatabaseHost()
    {
        var error = Assert.Throws<FoundationConfigurationException>(() =>
            DatabaseConnection.Read(Settings([]), false));
        Assert.Equal("Database:Host is required.", error.Message);
    }

    [Fact]
    public void SecretFileIsRequiredAndErrorsDoNotIncludeItsPath()
    {
        var settings = DatabaseSettings(Path.Combine(scratch.FullName, "missing.txt"));
        var error = Assert.Throws<FoundationConfigurationException>(() => DatabaseConnection.Read(settings, false));
        Assert.Equal("Database:PasswordFile must be a readable secret file.", error.Message);
    }

    [Fact]
    public void OutsideLocalTheDatabaseRequiresFullTlsVerification()
    {
        var path = Path.Combine(scratch.FullName, "test-secret");
        File.WriteAllText(path, Guid.NewGuid().ToString("N"));
        Assert.Throws<FoundationConfigurationException>(() => DatabaseConnection.Read(DatabaseSettings(path, "Required"), false));

        var connection = new MySqlConnectionStringBuilder(DatabaseConnection.Read(DatabaseSettings(path), false));
        Assert.Equal(MySqlSslMode.VerifyFull, connection.SslMode);
        Assert.False(connection.PersistSecurityInfo);
    }

    [Fact]
    public void RefusesStorageOverlappingPublicFilesOrTheKeyRing()
    {
        var web = Path.Combine(scratch.FullName, "wwwroot");
        var privateDir = Path.Combine(scratch.FullName, "private");
        var underWeb = Settings(new Dictionary<string, string?>
        {
            ["Storage:RootPath"] = Path.Combine(web, "files"),
            ["Storage:DataProtectionKeysPath"] = privateDir
        });
        Assert.Throws<FoundationConfigurationException>(() => PrivateStorage.Initialize(underWeb, web));
        Assert.False(Directory.Exists(web));

        var nestedKeys = Settings(new Dictionary<string, string?>
        {
            ["Storage:RootPath"] = privateDir,
            ["Storage:DataProtectionKeysPath"] = Path.Combine(privateDir, "keys")
        });
        Assert.Throws<FoundationConfigurationException>(() => PrivateStorage.Initialize(nestedKeys, web));
    }

    [Fact]
    public void StagingAndCommittedFilesAreUnderTheSamePrivateRoot()
    {
        var result = PrivateStorage.Initialize(Settings(new Dictionary<string, string?>
        {
            ["Storage:RootPath"] = Path.Combine(scratch.FullName, "private"),
            ["Storage:DataProtectionKeysPath"] = Path.Combine(scratch.FullName, "keyring")
        }), Path.Combine(scratch.FullName, "wwwroot"));

        Assert.Equal(result.Root, Path.GetDirectoryName(result.Staging));
        Assert.Equal(result.Root, Path.GetDirectoryName(result.Files));
        Assert.True(Directory.Exists(result.Keys));
        Assert.Empty(Directory.EnumerateFileSystemEntries(result.Staging));
    }

    private static IConfiguration Settings(IEnumerable<KeyValuePair<string, string?>> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static IConfiguration DatabaseSettings(string file, string tls = "VerifyFull") =>
        Settings(new Dictionary<string, string?>
        {
            ["Database:Host"] = "database.test",
            ["Database:Name"] = "afterform",
            ["Database:User"] = "phase2",
            ["Database:PasswordFile"] = file,
            ["Database:TlsMode"] = tls
        });

    public void Dispose() => scratch.Delete(recursive: true);
}
