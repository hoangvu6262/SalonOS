using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;

try
{
    var connectionString = Environment.GetEnvironmentVariable(MigrationSettings.ConnectionVariable)
        ?? throw new InvalidOperationException(MigrationSettings.MissingConnection);
    var folder = Path.GetFullPath(Environment.GetEnvironmentVariable(MigrationSettings.FolderVariable)
        ?? MigrationSettings.DefaultFolder);
    var files = Directory.GetFiles(folder, MigrationSettings.FilePattern)
        .OrderBy(Path.GetFileName, StringComparer.Ordinal).ToArray();
    if (files.Length == 0 || Path.GetFileName(files[0]) != MigrationSettings.InitialMigration)
        throw new InvalidOperationException(MigrationSettings.InvalidInitial);
    if (files.Any(file => !Regex.IsMatch(Path.GetFileName(file), MigrationSettings.NamePattern)))
        throw new InvalidOperationException(MigrationSettings.InvalidName);

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    // Session lock covers history validation and every migration, not just one file.
    await using (var gate = new NpgsqlCommand(MigrationSql.Lock, connection))
    {
        gate.Parameters.AddWithValue("key", MigrationSettings.LockKey);
        await gate.ExecuteNonQueryAsync();
    }

    var history = new Dictionary<string, string>(StringComparer.Ordinal);
    await using (var exists = new NpgsqlCommand(MigrationSql.HistoryExists, connection))
    {
        if ((bool)(await exists.ExecuteScalarAsync())!)
        {
            await using var query = new NpgsqlCommand(MigrationSql.ReadHistory, connection);
            await using var reader = await query.ExecuteReaderAsync();
            while (await reader.ReadAsync()) history.Add(reader.GetString(0), reader.GetString(1));
            if (!history.ContainsKey(MigrationSettings.InitialMigration))
                throw new InvalidOperationException(MigrationSettings.InvalidHistory);
        }
    }

    var fileNames = files.Select(file => Path.GetFileName(file)!).ToHashSet(StringComparer.Ordinal);
    if (history.Keys.Any(name => !fileNames.Contains(name)))
        throw new InvalidOperationException(MigrationSettings.MissingHistoryFile);
    var lastApplied = history.Keys.Order(StringComparer.Ordinal).LastOrDefault();
    // Validate the entire batch before applying any new SQL.
    var migrations = new List<(string Name, string Sql, string Checksum)>();
    foreach (var file in files)
    {
        var name = Path.GetFileName(file);
        var bytes = await File.ReadAllBytesAsync(file);
        var checksum = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (history.TryGetValue(name, out var stored))
        {
            if (stored != checksum) throw new InvalidOperationException($"Applied migration changed: {name}");
            Console.WriteLine($"SKIP  {name}");
            continue;
        }
        if (lastApplied is not null && StringComparer.Ordinal.Compare(name, lastApplied) < 0)
            throw new InvalidOperationException($"Out-of-order migration: {name}");
        migrations.Add((name, Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), checksum));
    }

    foreach (var migration in migrations)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        var timer = Stopwatch.StartNew();
        await using (var apply = new NpgsqlCommand(migration.Sql, connection, transaction))
            await apply.ExecuteNonQueryAsync();
        await using var record = new NpgsqlCommand(MigrationSql.RecordHistory, connection, transaction);
        record.Parameters.AddWithValue("name", migration.Name);
        record.Parameters.AddWithValue("checksum", migration.Checksum);
        record.Parameters.AddWithValue("duration", timer.ElapsedMilliseconds);
        await record.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"APPLY {migration.Name}");
    }
    return 0;
}
catch (Exception error)
{
    // Do not print SQL, connection strings or database exception details containing data.
    var message = error is InvalidOperationException
        ? error.Message
        : $"Migration failed ({error.GetType().Name}). Validate configuration and migration history.";
    Console.Error.WriteLine(message);
    return 1;
}

internal static class MigrationSettings
{
    public const string ConnectionVariable = "SALONOS_MIGRATION_CONNECTION";
    public const string FolderVariable = "SALONOS_MIGRATIONS_PATH";
    public const string DefaultFolder = "database/migrations";
    public const string InitialMigration = "202612151500_create_schema_history.sql";
    public const string FilePattern = "*.sql";
    public const string NamePattern = @"^\d{12}_[a-z0-9_]+\.sql$";
    public const long LockKey = 202612151500;
    public const string MissingConnection = "Configure SALONOS_MIGRATION_CONNECTION.";
    public const string InvalidInitial = "The foundation SQL migration must be present and first.";
    public const string InvalidName = "Migration filenames must use YYYYMMDDHHMM_description.sql.";
    public const string InvalidHistory = "Existing history has no registered foundation migration.";
    public const string MissingHistoryFile = "An applied migration is missing from the source folder.";
}

internal static class MigrationSql
{
    public const string Lock = "SELECT pg_advisory_lock(@key)";
    public const string HistoryExists = "SELECT to_regclass('salonos_migrations.schema_history') IS NOT NULL";
    public const string ReadHistory = "SELECT file_name, checksum FROM salonos_migrations.schema_history";
    public const string RecordHistory = """
        INSERT INTO salonos_migrations.schema_history (file_name, checksum, duration_ms)
        VALUES (@name, @checksum, @duration)
        """;
}
