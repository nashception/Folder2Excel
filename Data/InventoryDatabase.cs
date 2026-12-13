using Folder2Excel.Models;
using Microsoft.Data.Sqlite;

namespace Folder2Excel.Data;

public sealed class InventoryDatabase
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _categoryLock = new(1, 1);

    public InventoryDatabase(string databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        }.ToString();
    }

    public async Task<long> CountSearchFilesAsync(
        string? searchText,
        Guid? categoryId = null,
        string? driveName = null)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT COUNT(*)
                              FROM file_entries f
                              JOIN drive_entries d ON d.id = f.drive_id
                              WHERE ($categoryId IS NULL OR d.category_id = $categoryId)
                                AND ($driveName IS NULL OR d.name = $driveName)
                                AND ($search IS NULL OR f.path LIKE $search);
                              """;

        command.Parameters.AddWithValue(
            "$categoryId",
            categoryId.HasValue ? categoryId.Value.ToByteArray() : DBNull.Value);

        command.Parameters.AddWithValue(
            "$driveName",
            driveName is null ? DBNull.Value : driveName);

        command.Parameters.AddWithValue(
            "$search",
            string.IsNullOrWhiteSpace(searchText) ? DBNull.Value : $"%{searchText}%");

        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task InitializeAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();

        command.CommandText = """
                              CREATE TABLE IF NOT EXISTS file_categories
                              (
                                  id   BLOB NOT NULL PRIMARY KEY,
                                  name TEXT NOT NULL
                              );

                              CREATE TABLE IF NOT EXISTS drive_entries
                              (
                                  id              BLOB NOT NULL PRIMARY KEY,
                                  category_id     BLOB NOT NULL REFERENCES file_categories,
                                  name            TEXT NOT NULL,
                                  available_space BIGINT DEFAULT 0 NOT NULL,
                                  insertion_time  TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL
                              );

                              CREATE TABLE IF NOT EXISTS file_entries
                              (
                                  id       BLOB NOT NULL PRIMARY KEY,
                                  drive_id BLOB NOT NULL REFERENCES drive_entries
                                      ON DELETE CASCADE,
                                  path     TEXT COLLATE NOCASE NOT NULL,
                                  weight   BIGINT NOT NULL
                              );

                              CREATE TABLE IF NOT EXISTS settings
                              (
                                  key   TEXT PRIMARY KEY,
                                  value TEXT
                              );
                              """;

        await command.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<FileCategory>> GetCategoriesAsync()
    {
        var categories = new List<FileCategory>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT id, name
                              FROM file_categories
                              ORDER BY name COLLATE NOCASE;
                              """;

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            categories.Add(new FileCategory(
                new Guid((byte[])reader["id"]),
                reader.GetString(1)));
        }

        return categories;
    }

    public async Task<IReadOnlyList<string>> GetDriveNamesAsync(
        Guid? categoryId = null)
    {
        var drives = new List<string>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT DISTINCT name
                              FROM drive_entries
                              WHERE ($categoryId IS NULL OR category_id = $categoryId)
                              ORDER BY name COLLATE NOCASE;
                              """;

        command.Parameters.AddWithValue(
            "$categoryId",
            categoryId.HasValue
                ? categoryId.Value.ToByteArray()
                : DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            drives.Add(reader.GetString(0));
        }

        return drives;
    }

    public async Task<IReadOnlyList<FileCategory>> GetCategoriesForDriveAsync(
        string driveName)
    {
        var categories = new List<FileCategory>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT DISTINCT c.id, c.name
                              FROM file_categories c
                              JOIN drive_entries d ON d.category_id = c.id
                              WHERE d.name = $driveName
                              ORDER BY c.name COLLATE NOCASE;
                              """;

        command.Parameters.AddWithValue("$driveName", driveName);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            categories.Add(new FileCategory(
                new Guid((byte[])reader["id"]),
                reader.GetString(1)));
        }

        return categories;
    }

    public async Task<IReadOnlyList<string>> GetDriveNamesAsync()
    {
        var drives = new List<string>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT DISTINCT name
                              FROM drive_entries
                              ORDER BY name COLLATE NOCASE;
                              """;

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            drives.Add(reader.GetString(0));
        }

        return drives;
    }

    public async Task<Guid> GetOrCreateCategoryAsync(string name)
    {
        await _categoryLock.WaitAsync();

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var selectCommand = connection.CreateCommand();
            selectCommand.CommandText = """
                                        SELECT id
                                        FROM file_categories
                                        WHERE name = $name COLLATE NOCASE;
                                        """;
            selectCommand.Parameters.AddWithValue("$name", name);

            var existingId = await selectCommand.ExecuteScalarAsync();

            if (existingId is byte[] bytes)
                return new Guid(bytes);

            var id = Guid.NewGuid();

            var insertCommand = connection.CreateCommand();
            insertCommand.CommandText = """
                                        INSERT INTO file_categories (id, name)
                                        VALUES ($id, $name);
                                        """;
            insertCommand.Parameters.AddWithValue("$id", id.ToByteArray());
            insertCommand.Parameters.AddWithValue("$name", name);

            await insertCommand.ExecuteNonQueryAsync();

            return id;
        }
        finally
        {
            _categoryLock.Release();
        }
    }

    public async Task<Guid> GetOrCreateDriveEntryAsync(
        Guid categoryId,
        string driveName,
        long availableSpace)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var selectCommand = connection.CreateCommand();
        selectCommand.CommandText = """
                                    SELECT id
                                    FROM drive_entries
                                    WHERE category_id = $categoryId
                                      AND name = $name;
                                    """;
        selectCommand.Parameters.AddWithValue("$categoryId", categoryId.ToByteArray());
        selectCommand.Parameters.AddWithValue("$name", driveName);

        var existingId = await selectCommand.ExecuteScalarAsync();

        if (existingId is byte[] bytes)
            return new Guid(bytes);

        var id = Guid.NewGuid();

        var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = """
                                    INSERT INTO drive_entries (id, category_id, name, available_space)
                                    VALUES ($id, $categoryId, $name, $availableSpace);
                                    """;
        insertCommand.Parameters.AddWithValue("$id", id.ToByteArray());
        insertCommand.Parameters.AddWithValue("$categoryId", categoryId.ToByteArray());
        insertCommand.Parameters.AddWithValue("$name", driveName);
        insertCommand.Parameters.AddWithValue("$availableSpace", availableSpace);

        await insertCommand.ExecuteNonQueryAsync();

        return id;
    }

    public async Task ReplaceFileEntriesAsync(
        Guid driveEntryId,
        long availableSpace,
        IReadOnlyCollection<FileRecord> files,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(
            cancellationToken);

        var updateCommand = connection.CreateCommand();
        updateCommand.Transaction = (SqliteTransaction)transaction;
        updateCommand.CommandText = """
                                    UPDATE drive_entries
                                    SET available_space = $availableSpace,
                                        insertion_time = CURRENT_TIMESTAMP
                                    WHERE id = $driveId;
                                    """;
        updateCommand.Parameters.AddWithValue("$availableSpace", availableSpace);
        updateCommand.Parameters.AddWithValue("$driveId", driveEntryId.ToByteArray());

        await updateCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteCommand = connection.CreateCommand();
        deleteCommand.Transaction = (SqliteTransaction)transaction;
        deleteCommand.CommandText = """
                                    DELETE FROM file_entries
                                    WHERE drive_id = $driveId;
                                    """;
        deleteCommand.Parameters.AddWithValue("$driveId", driveEntryId.ToByteArray());

        await deleteCommand.ExecuteNonQueryAsync(cancellationToken);

        var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = (SqliteTransaction)transaction;
        insertCommand.CommandText = """
                                    INSERT INTO file_entries (id, drive_id, path, weight)
                                    VALUES ($id, $driveId, $path, $weight);
                                    """;

        var idParameter = insertCommand.Parameters.Add("$id", SqliteType.Blob);
        var driveIdParameter = insertCommand.Parameters.Add("$driveId", SqliteType.Blob);
        var pathParameter = insertCommand.Parameters.Add("$path", SqliteType.Text);
        var weightParameter = insertCommand.Parameters.Add("$weight", SqliteType.Integer);

        await insertCommand.PrepareAsync(cancellationToken);

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            idParameter.Value = Guid.NewGuid().ToByteArray();
            driveIdParameter.Value = driveEntryId.ToByteArray();
            pathParameter.Value = Path.Combine(file.RelativePath, file.Name);
            weightParameter.Value = file.SizeBytes;

            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryFile>> SearchFilesAsync(
        string? searchText,
        Guid? categoryId = null,
        string? driveName = null,
        int limit = 100,
        int offset = 0)
    {
        var files = new List<InventoryFile>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT f.path, f.weight, d.name, c.name
                              FROM file_entries f
                              JOIN drive_entries d ON d.id = f.drive_id
                              JOIN file_categories c ON c.id = d.category_id
                              WHERE ($categoryId IS NULL OR d.category_id = $categoryId)
                                AND ($driveName IS NULL OR d.name = $driveName)
                                AND ($search IS NULL OR f.path LIKE $search)
                              LIMIT $limit OFFSET $offset;
                              """;

        command.Parameters.AddWithValue(
            "$categoryId",
            categoryId.HasValue ? categoryId.Value.ToByteArray() : DBNull.Value);

        command.Parameters.AddWithValue(
            "$driveName",
            driveName is null ? DBNull.Value : driveName);

        command.Parameters.AddWithValue(
            "$search",
            string.IsNullOrWhiteSpace(searchText) ? DBNull.Value : $"%{searchText}%");

        command.Parameters.AddWithValue("$limit", limit);
        command.Parameters.AddWithValue("$offset", offset);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var path = reader.GetString(0);

            files.Add(new InventoryFile(
                reader.GetString(3),
                reader.GetString(2),
                Path.GetDirectoryName(path) ?? "",
                Path.GetFileName(path),
                reader.GetInt64(1)));
        }

        return files;
    }
}