using System.Globalization;
using System.Text;
using System.Text.Json;
using DawatiHub.Application;
using DawatiHub.Domain;
using Microsoft.Data.Sqlite;

namespace DawatiHub.Infrastructure;

/// <summary>
/// Local-first SQLite store. One writer, explicit transactions, foreign keys on.
/// The database file is never opened by the legacy engine and never placed on a share.
/// </summary>
public sealed class SqliteDataStore : IDataStore
{
    private const int SchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString;

    static SqliteDataStore()
    {
        // Needed for the CP1256 legacy unload files.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public SqliteDataStore(string databasePath)
    {
        DatabasePath = Path.GetFullPath(databasePath);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Default,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
    }

    public string DatabasePath { get; }

    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var connection = CreateConnection();
        var current = await ScalarLongAsync(connection, "PRAGMA user_version;", cancellationToken);
        if (current >= SchemaVersion)
        {
            return;
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        foreach (var statement in SchemaStatements)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = statement;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var version = connection.CreateCommand())
        {
            version.Transaction = (SqliteTransaction)transaction;
            version.CommandText = $"PRAGMA user_version={SchemaVersion};";
            await version.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    // ------------------------------------------------------------------ statistics

    public async Task<StoreStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        var categories = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM categories WHERE is_archived=0;", cancellationToken);
        var families = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM families WHERE is_archived=0;", cancellationToken);
        var names = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM names WHERE is_archived=0;", cancellationToken);
        var selected = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM names WHERE is_archived=0 AND is_selected=1;", cancellationToken);
        var archivedFamilies = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM families WHERE is_archived=1;", cancellationToken);
        var archivedNames = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM names WHERE is_archived=1;", cancellationToken);

        return new StoreStatistics((int)categories, (int)families, (int)names, (int)selected, (int)archivedFamilies, (int)archivedNames);
    }

    public async Task<StoreIntegrity> CheckIntegrityAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        var integrity = await ScalarStringAsync(connection, "PRAGMA integrity_check;", cancellationToken);
        var foreignKeyProblems = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM pragma_foreign_key_check;", cancellationToken);
        var ok = string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase) && foreignKeyProblems == 0;
        return new StoreIntegrity(ok, $"integrity_check={integrity}; foreign_key_violations={foreignKeyProblems}");
    }

    // ------------------------------------------------------------------ categories

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, code, name, search_key, is_archived, created_at, updated_at
            FROM categories
            WHERE ($include = 1 OR is_archived = 0)
            ORDER BY code;
            """;
        command.Parameters.AddWithValue("$include", includeArchived ? 1 : 0);

        var result = new List<Category>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(ReadCategory(reader));
        }

        return result;
    }

    public async Task<Category?> FindCategoryAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, code, name, search_key, is_archived, created_at, updated_at
            FROM categories WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCategory(reader) : null;
    }

    public async Task<Category?> FindCategoryByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, code, name, search_key, is_archived, created_at, updated_at
            FROM categories WHERE code = $code COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$code", code);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCategory(reader) : null;
    }

    public async Task InsertCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO categories (id, code, name, search_key, is_archived, created_at, updated_at)
            VALUES ($id, $code, $name, $search, $archived, $created, $updated);
            """;
        AddCategoryParameters(command, category);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE categories
            SET code = $code, name = $name, search_key = $search, is_archived = $archived, updated_at = $updated
            WHERE id = $id;
            """;
        AddCategoryParameters(command, category);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetCategoryArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE categories SET is_archived = $archived, updated_at = $updated WHERE id = $id;";
        command.Parameters.AddWithValue("$archived", archived ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task<int> CountFamiliesAsync(string categoryId, CancellationToken cancellationToken = default)
        => ScalarIntAsync(
            "SELECT COUNT(*) FROM families WHERE category_id = $id AND is_archived = 0;",
            cancellationToken,
            ("$id", categoryId));

    public Task<int> CountNamesInCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
        => ScalarIntAsync(
            """
            SELECT COUNT(*) FROM names n
            JOIN families f ON f.id = n.family_id
            WHERE f.category_id = $id AND n.is_archived = 0;
            """,
            cancellationToken,
            ("$id", categoryId));

    // ------------------------------------------------------------------ families

    public async Task<IReadOnlyList<FamilyWithCounts>> GetFamiliesAsync(
        string? categoryId = null,
        bool includeArchived = false,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT f.id, f.category_id, f.code, f.search_key, f.serial, f.introduced_by, f.recommended_by,
                   f.introduced_on, f.is_archived, f.created_at, f.updated_at, f.legacy_key,
                   c.id, c.code, c.name, c.search_key, c.is_archived, c.created_at, c.updated_at,
                   (SELECT COUNT(*) FROM names n WHERE n.family_id = f.id AND n.is_archived = 0),
                   (SELECT COUNT(*) FROM names n WHERE n.family_id = f.id AND n.is_archived = 0 AND n.is_selected = 1)
            FROM families f
            JOIN categories c ON c.id = f.category_id
            WHERE ($cat IS NULL OR f.category_id = $cat)
              AND ($include = 1 OR f.is_archived = 0)
              AND ($search IS NULL OR f.search_key LIKE '%' || $search || '%')
            ORDER BY c.code, f.serial, f.code;
            """;
        command.Parameters.AddWithValue("$cat", (object?)categoryId ?? DBNull.Value);
        command.Parameters.AddWithValue("$include", includeArchived ? 1 : 0);
        command.Parameters.AddWithValue("$search", (object?)search ?? DBNull.Value);

        var result = new List<FamilyWithCounts>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var family = ReadFamily(reader, 0);
            var category = ReadCategory(reader, 12);
            result.Add(new FamilyWithCounts(family, category, reader.GetInt32(19), reader.GetInt32(20)));
        }

        return result;
    }

    public async Task<Family?> FindFamilyAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, category_id, code, search_key, serial, introduced_by, recommended_by,
                   introduced_on, is_archived, created_at, updated_at, legacy_key
            FROM families WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadFamily(reader, 0) : null;
    }

    public async Task<Family?> FindFamilyByCodeAsync(string categoryId, string code, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, category_id, code, search_key, serial, introduced_by, recommended_by,
                   introduced_on, is_archived, created_at, updated_at, legacy_key
            FROM families WHERE category_id = $cat AND code = $code;
            """;
        command.Parameters.AddWithValue("$cat", categoryId);
        command.Parameters.AddWithValue("$code", code);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadFamily(reader, 0) : null;
    }

    public async Task InsertFamilyAsync(Family family, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO families (id, category_id, code, search_key, serial, introduced_by, recommended_by,
                                  introduced_on, is_archived, created_at, updated_at, legacy_key)
            VALUES ($id, $cat, $code, $search, $serial, $introBy, $recomBy, $introOn, $archived, $created, $updated, $legacy);
            """;
        AddFamilyParameters(command, family);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateFamilyAsync(Family family, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE families
            SET code = $code, search_key = $search, serial = $serial, introduced_by = $introBy,
                recommended_by = $recomBy, introduced_on = $introOn, is_archived = $archived,
                updated_at = $updated, legacy_key = $legacy
            WHERE id = $id;
            """;
        AddFamilyParameters(command, family);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetFamilyArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE families SET is_archived = $archived, updated_at = $updated WHERE id = $id;";
        command.Parameters.AddWithValue("$archived", archived ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task<int> CountNamesAsync(string familyId, CancellationToken cancellationToken = default)
        => ScalarIntAsync(
            "SELECT COUNT(*) FROM names WHERE family_id = $id AND is_archived = 0;",
            cancellationToken,
            ("$id", familyId));

    // ------------------------------------------------------------------ names

    public async Task<IReadOnlyList<NameRecord>> GetNamesAsync(
        string? familyId = null,
        bool includeArchived = false,
        bool selectedOnly = false,
        string? search = null,
        int limit = 1000,
        CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, family_id, full_name, part1, part2, part3, part4, part5,
                   honorific_prefix, honorific_suffix, search_key, is_selected, is_archived,
                   created_at, updated_at, legacy_key
            FROM names
            WHERE ($family IS NULL OR family_id = $family)
              AND ($include = 1 OR is_archived = 0)
              AND ($selected = 0 OR is_selected = 1)
              AND ($search IS NULL OR search_key LIKE '%' || $search || '%')
            ORDER BY full_name
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$family", (object?)familyId ?? DBNull.Value);
        command.Parameters.AddWithValue("$include", includeArchived ? 1 : 0);
        command.Parameters.AddWithValue("$selected", selectedOnly ? 1 : 0);
        command.Parameters.AddWithValue("$search", (object?)search ?? DBNull.Value);
        command.Parameters.AddWithValue("$limit", limit);

        var result = new List<NameRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(ReadName(reader));
        }

        return result;
    }

    public async Task<NameRecord?> FindNameAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, family_id, full_name, part1, part2, part3, part4, part5,
                   honorific_prefix, honorific_suffix, search_key, is_selected, is_archived,
                   created_at, updated_at, legacy_key
            FROM names WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadName(reader) : null;
    }

    public async Task InsertNameAsync(NameRecord name, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO names (id, family_id, full_name, part1, part2, part3, part4, part5,
                               honorific_prefix, honorific_suffix, search_key, is_selected, is_archived,
                               created_at, updated_at, legacy_key)
            VALUES ($id, $family, $full, $p1, $p2, $p3, $p4, $p5, $prefix, $suffix, $search,
                    $selected, $archived, $created, $updated, $legacy);
            """;
        AddNameParameters(command, name);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateNameAsync(NameRecord name, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE names
            SET family_id = $family, full_name = $full, part1 = $p1, part2 = $p2, part3 = $p3,
                part4 = $p4, part5 = $p5, honorific_prefix = $prefix, honorific_suffix = $suffix,
                search_key = $search, is_selected = $selected, is_archived = $archived,
                updated_at = $updated, legacy_key = $legacy
            WHERE id = $id;
            """;
        AddNameParameters(command, name);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetNameArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE names SET is_archived = $archived, updated_at = $updated WHERE id = $id;";
        command.Parameters.AddWithValue("$archived", archived ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetNameSelectedAsync(string id, bool selected, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE names SET is_selected = $selected, updated_at = $updated WHERE id = $id;";
        command.Parameters.AddWithValue("$selected", selected ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NameSearchResult>> SearchNamesAsync(string query, int limit = 200, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT n.id, n.family_id, n.full_name, n.part1, n.part2, n.part3, n.part4, n.part5,
                   n.honorific_prefix, n.honorific_suffix, n.search_key, n.is_selected, n.is_archived,
                   n.created_at, n.updated_at, n.legacy_key,
                   f.id, f.category_id, f.code, f.search_key, f.serial, f.introduced_by, f.recommended_by,
                   f.introduced_on, f.is_archived, f.created_at, f.updated_at, f.legacy_key,
                   c.id, c.code, c.name, c.search_key, c.is_archived, c.created_at, c.updated_at
            FROM names n
            JOIN families f ON f.id = n.family_id
            JOIN categories c ON c.id = f.category_id
            WHERE n.is_archived = 0 AND n.search_key LIKE '%' || $q || '%'
            ORDER BY n.full_name
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$q", query);
        command.Parameters.AddWithValue("$limit", limit);

        var result = new List<NameSearchResult>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var name = ReadName(reader, 0);
            var family = ReadFamily(reader, 16);
            var category = ReadCategory(reader, 28);
            result.Add(new NameSearchResult(name, family, category));
        }

        return result;
    }

    // ------------------------------------------------------------------ selection

    public async Task<int> SetSelectionForCategoryAsync(string categoryId, bool selected, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE names SET is_selected = $selected, updated_at = $updated
            WHERE is_archived = 0
              AND family_id IN (SELECT id FROM families WHERE category_id = $cat);
            """;
        command.Parameters.AddWithValue("$selected", selected ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$cat", categoryId);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> SetSelectionForFamilyAsync(string familyId, bool selected, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE names SET is_selected = $selected, updated_at = $updated
            WHERE is_archived = 0 AND family_id = $family;
            """;
        command.Parameters.AddWithValue("$selected", selected ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$family", familyId);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> SetSelectionForRangeAsync(string categoryId, double from, double to, bool selected, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        if (selected)
        {
            // The legacy range command replaced the whole selection; Dawati scopes that
            // replace to the chosen category so other categories are untouched.
            await using var clear = connection.CreateCommand();
            clear.Transaction = transaction;
            clear.CommandText = """
                UPDATE names SET is_selected = 0, updated_at = $updated
                WHERE family_id IN (SELECT id FROM families WHERE category_id = $cat);
                """;
            clear.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
            clear.Parameters.AddWithValue("$cat", categoryId);
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE names SET is_selected = $selected, updated_at = $updated
            WHERE is_archived = 0
              AND family_id IN (
                  SELECT id FROM families
                  WHERE category_id = $cat AND serial >= $from AND serial <= $to);
            """;
        command.Parameters.AddWithValue("$selected", selected ? 1 : 0);
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        command.Parameters.AddWithValue("$cat", categoryId);
        command.Parameters.AddWithValue("$from", from);
        command.Parameters.AddWithValue("$to", to);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (selected)
        {
            await using var count = connection.CreateCommand();
            count.CommandText = """
                SELECT COUNT(*) FROM names n JOIN families f ON f.id = n.family_id
                WHERE f.category_id = $cat AND n.is_selected = 1 AND n.is_archived = 0;
                """;
            count.Parameters.AddWithValue("$cat", categoryId);
            return (int)await ScalarLongAsync(count, cancellationToken);
        }

        return affected;
    }

    public async Task<int> ClearSelectionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE names SET is_selected = 0, updated_at = $updated WHERE is_selected = 1;";
        command.Parameters.AddWithValue("$updated", FormatTimestamp(DateTimeOffset.UtcNow));
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task<int> CountSelectedAsync(CancellationToken cancellationToken = default)
        => ScalarIntAsync("SELECT COUNT(*) FROM names WHERE is_selected = 1 AND is_archived = 0;", cancellationToken);

    public async Task<IReadOnlyList<NameSearchResult>> GetSelectedAsync(int limit = 2000, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT n.id, n.family_id, n.full_name, n.part1, n.part2, n.part3, n.part4, n.part5,
                   n.honorific_prefix, n.honorific_suffix, n.search_key, n.is_selected, n.is_archived,
                   n.created_at, n.updated_at, n.legacy_key,
                   f.id, f.category_id, f.code, f.search_key, f.serial, f.introduced_by, f.recommended_by,
                   f.introduced_on, f.is_archived, f.created_at, f.updated_at, f.legacy_key,
                   c.id, c.code, c.name, c.search_key, c.is_archived, c.created_at, c.updated_at
            FROM names n
            JOIN families f ON f.id = n.family_id
            JOIN categories c ON c.id = f.category_id
            WHERE n.is_selected = 1 AND n.is_archived = 0
            ORDER BY c.code, f.serial, n.full_name
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);

        var result = new List<NameSearchResult>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new NameSearchResult(ReadName(reader, 0), ReadFamily(reader, 16), ReadCategory(reader, 28)));
        }

        return result;
    }

    public async Task<IReadOnlyList<NameSearchResult>> GetAllSelectedAsync(
        int pageSize = 2000,
        CancellationToken cancellationToken = default)
    {
        if (pageSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        await using var connection = CreateConnection();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var total = await ScalarLongAsync(
            connection,
            "SELECT COUNT(*) FROM names WHERE is_selected = 1 AND is_archived = 0;",
            cancellationToken,
            transaction);

        var result = new List<NameSearchResult>((int)Math.Min(total, int.MaxValue));
        for (var offset = 0; offset < total; offset += pageSize)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                SELECT n.id, n.family_id, n.full_name, n.part1, n.part2, n.part3, n.part4, n.part5,
                       n.honorific_prefix, n.honorific_suffix, n.search_key, n.is_selected, n.is_archived,
                       n.created_at, n.updated_at, n.legacy_key,
                       f.id, f.category_id, f.code, f.search_key, f.serial, f.introduced_by, f.recommended_by,
                       f.introduced_on, f.is_archived, f.created_at, f.updated_at, f.legacy_key,
                       c.id, c.code, c.name, c.search_key, c.is_archived, c.created_at, c.updated_at
                FROM names n
                JOIN families f ON f.id = n.family_id
                JOIN categories c ON c.id = f.category_id
                WHERE n.is_selected = 1 AND n.is_archived = 0
                ORDER BY f.serial, c.code, f.code, n.full_name, n.id
                LIMIT $limit OFFSET $offset;
                """;
            command.Parameters.AddWithValue("$limit", pageSize);
            command.Parameters.AddWithValue("$offset", offset);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(new NameSearchResult(ReadName(reader, 0), ReadFamily(reader, 16), ReadCategory(reader, 28)));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    // ------------------------------------------------------------------ renumbering

    public async Task ApplyRenumberAsync(string categoryId, RenumberBatch batch, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO renumber_batches (id, category_id, created_at, changes_json, is_undone)
                VALUES ($id, $cat, $created, $changes, 0);
                """;
            insert.Parameters.AddWithValue("$id", batch.Id);
            insert.Parameters.AddWithValue("$cat", categoryId);
            insert.Parameters.AddWithValue("$created", FormatTimestamp(batch.CreatedAt));
            insert.Parameters.AddWithValue("$changes", JsonSerializer.Serialize(batch.Changes, JsonOptions));
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        var updated = FormatTimestamp(DateTimeOffset.UtcNow);
        foreach (var change in batch.Changes)
        {
            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE families SET serial = $serial, updated_at = $updated
                WHERE id = $id AND category_id = $cat;
                """;
            update.Parameters.AddWithValue("$serial", change.NewSerial);
            update.Parameters.AddWithValue("$updated", updated);
            update.Parameters.AddWithValue("$id", change.FamilyId);
            update.Parameters.AddWithValue("$cat", categoryId);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<RenumberBatch?> GetLastRenumberBatchAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, category_id, created_at, changes_json, is_undone
            FROM renumber_batches WHERE is_undone = 0
            ORDER BY created_at DESC LIMIT 1;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadBatch(reader) : null;
    }

    public async Task<RenumberBatch?> GetRenumberBatchAsync(string batchId, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, category_id, created_at, changes_json, is_undone
            FROM renumber_batches WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", batchId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadBatch(reader) : null;
    }

    public async Task MarkRenumberBatchUndoneAsync(string batchId, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE renumber_batches SET is_undone = 1 WHERE id = $id;";
        command.Parameters.AddWithValue("$id", batchId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ------------------------------------------------------------------ audit

    public async Task InsertAuditAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO audit_entries (id, occurred_at, action, entity_type, entity_id, summary, detail_json)
            VALUES ($id, $at, $action, $type, $entity, $summary, $detail);
            """;
        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$at", FormatTimestamp(entry.OccurredAt));
        command.Parameters.AddWithValue("$action", entry.Action);
        command.Parameters.AddWithValue("$type", (object?)entry.EntityType ?? DBNull.Value);
        command.Parameters.AddWithValue("$entity", (object?)entry.EntityId ?? DBNull.Value);
        command.Parameters.AddWithValue("$summary", entry.Summary);
        command.Parameters.AddWithValue("$detail", (object?)entry.DetailJson ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditEntry>> GetAuditAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, occurred_at, action, entity_type, entity_id, summary, detail_json
            FROM audit_entries ORDER BY occurred_at DESC LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);

        var result = new List<AuditEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new AuditEntry
            {
                Id = reader.GetString(0),
                OccurredAt = ParseTimestamp(reader.GetString(1)),
                Action = reader.GetString(2),
                EntityType = reader.IsDBNull(3) ? null : reader.GetString(3),
                EntityId = reader.IsDBNull(4) ? null : reader.GetString(4),
                Summary = reader.GetString(5),
                DetailJson = reader.IsDBNull(6) ? null : reader.GetString(6)
            });
        }

        return result;
    }

    // ------------------------------------------------------------------ legacy staging

    public async Task<string> CreateLegacyBatchAsync(string sourceName, string sourceSha256, string encoding, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString("N");
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO legacy_batches (id, source_name, source_sha256, encoding, imported_at, row_count, notes)
            VALUES ($id, $source, $sha, $enc, $at, 0, NULL);
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$source", sourceName);
        command.Parameters.AddWithValue("$sha", sourceSha256);
        command.Parameters.AddWithValue("$enc", encoding);
        command.Parameters.AddWithValue("$at", FormatTimestamp(DateTimeOffset.UtcNow));
        await command.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    public async Task AddLegacyRowAsync(string batchId, string tableName, int rowOrdinal, string rawJson, string rowSha256, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO legacy_rows (batch_id, table_name, row_ordinal, raw_json, row_sha256)
            VALUES ($batch, $table, $ordinal, $raw, $sha);
            """;
        command.Parameters.AddWithValue("$batch", batchId);
        command.Parameters.AddWithValue("$table", tableName);
        command.Parameters.AddWithValue("$ordinal", rowOrdinal);
        command.Parameters.AddWithValue("$raw", rawJson);
        command.Parameters.AddWithValue("$sha", rowSha256);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CompleteLegacyBatchAsync(string batchId, int rowCount, string? notes, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE legacy_batches SET row_count = $count, notes = $notes WHERE id = $id;";
        command.Parameters.AddWithValue("$count", rowCount);
        command.Parameters.AddWithValue("$notes", (object?)notes ?? DBNull.Value);
        command.Parameters.AddWithValue("$id", batchId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<int> ScalarIntAsync(string sql, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (int)await ScalarLongAsync(command, cancellationToken);
    }

    private static async Task<long> ScalarLongAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await ScalarLongAsync(command, cancellationToken);
    }

    private static async Task<long> ScalarLongAsync(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken,
        SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return await ScalarLongAsync(command, cancellationToken);
    }

    private static async Task<long> ScalarLongAsync(SqliteCommand command, CancellationToken cancellationToken)
    {
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null or DBNull ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static async Task<string> ScalarStringAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null or DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static Category ReadCategory(SqliteDataReader reader, int offset = 0) => new()
    {
        Id = reader.GetString(offset + 0),
        Code = reader.GetString(offset + 1),
        Name = reader.GetString(offset + 2),
        SearchKey = reader.GetString(offset + 3),
        IsArchived = reader.GetInt32(offset + 4) == 1,
        CreatedAt = ParseTimestamp(reader.GetString(offset + 5)),
        UpdatedAt = ParseTimestamp(reader.GetString(offset + 6))
    };

    private static Family ReadFamily(SqliteDataReader reader, int offset = 0) => new()
    {
        Id = reader.GetString(offset + 0),
        CategoryId = reader.GetString(offset + 1),
        Code = reader.GetString(offset + 2),
        SearchKey = reader.GetString(offset + 3),
        Serial = reader.GetDouble(offset + 4),
        IntroducedBy = reader.IsDBNull(offset + 5) ? null : reader.GetString(offset + 5),
        RecommendedBy = reader.IsDBNull(offset + 6) ? null : reader.GetString(offset + 6),
        IntroducedOn = reader.IsDBNull(offset + 7) ? null : DateOnly.ParseExact(reader.GetString(offset + 7), "yyyy-MM-dd", CultureInfo.InvariantCulture),
        IsArchived = reader.GetInt32(offset + 8) == 1,
        CreatedAt = ParseTimestamp(reader.GetString(offset + 9)),
        UpdatedAt = ParseTimestamp(reader.GetString(offset + 10)),
        LegacyKey = reader.IsDBNull(offset + 11) ? null : reader.GetString(offset + 11)
    };

    private static NameRecord ReadName(SqliteDataReader reader, int offset = 0) => new()
    {
        Id = reader.GetString(offset + 0),
        FamilyId = reader.GetString(offset + 1),
        FullName = reader.GetString(offset + 2),
        Part1 = reader.IsDBNull(offset + 3) ? null : reader.GetString(offset + 3),
        Part2 = reader.IsDBNull(offset + 4) ? null : reader.GetString(offset + 4),
        Part3 = reader.IsDBNull(offset + 5) ? null : reader.GetString(offset + 5),
        Part4 = reader.IsDBNull(offset + 6) ? null : reader.GetString(offset + 6),
        Part5 = reader.IsDBNull(offset + 7) ? null : reader.GetString(offset + 7),
        HonorificPrefix = reader.GetString(offset + 8),
        HonorificSuffix = reader.GetString(offset + 9),
        SearchKey = reader.GetString(offset + 10),
        IsSelected = reader.GetInt32(offset + 11) == 1,
        IsArchived = reader.GetInt32(offset + 12) == 1,
        CreatedAt = ParseTimestamp(reader.GetString(offset + 13)),
        UpdatedAt = ParseTimestamp(reader.GetString(offset + 14)),
        LegacyKey = reader.IsDBNull(offset + 15) ? null : reader.GetString(offset + 15)
    };

    private static RenumberBatch ReadBatch(SqliteDataReader reader)
    {
        var changes = JsonSerializer.Deserialize<List<SerialChange>>(reader.GetString(3), JsonOptions) ?? new List<SerialChange>();
        return new RenumberBatch(
            reader.GetString(0),
            reader.GetString(1),
            ParseTimestamp(reader.GetString(2)),
            changes,
            reader.GetInt32(4) == 1);
    }

    private static void AddCategoryParameters(SqliteCommand command, Category category)
    {
        command.Parameters.AddWithValue("$id", category.Id);
        command.Parameters.AddWithValue("$code", category.Code);
        command.Parameters.AddWithValue("$name", category.Name);
        command.Parameters.AddWithValue("$search", category.SearchKey);
        command.Parameters.AddWithValue("$archived", category.IsArchived ? 1 : 0);
        command.Parameters.AddWithValue("$created", FormatTimestamp(category.CreatedAt));
        command.Parameters.AddWithValue("$updated", FormatTimestamp(category.UpdatedAt));
    }

    private static void AddFamilyParameters(SqliteCommand command, Family family)
    {
        command.Parameters.AddWithValue("$id", family.Id);
        command.Parameters.AddWithValue("$cat", family.CategoryId);
        command.Parameters.AddWithValue("$code", family.Code);
        command.Parameters.AddWithValue("$search", family.SearchKey);
        command.Parameters.AddWithValue("$serial", family.Serial);
        command.Parameters.AddWithValue("$introBy", (object?)family.IntroducedBy ?? DBNull.Value);
        command.Parameters.AddWithValue("$recomBy", (object?)family.RecommendedBy ?? DBNull.Value);
        command.Parameters.AddWithValue("$introOn", family.IntroducedOn is null ? DBNull.Value : family.IntroducedOn.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$archived", family.IsArchived ? 1 : 0);
        command.Parameters.AddWithValue("$created", FormatTimestamp(family.CreatedAt));
        command.Parameters.AddWithValue("$updated", FormatTimestamp(family.UpdatedAt));
        command.Parameters.AddWithValue("$legacy", (object?)family.LegacyKey ?? DBNull.Value);
    }

    private static void AddNameParameters(SqliteCommand command, NameRecord name)
    {
        command.Parameters.AddWithValue("$id", name.Id);
        command.Parameters.AddWithValue("$family", name.FamilyId);
        command.Parameters.AddWithValue("$full", name.FullName);
        command.Parameters.AddWithValue("$p1", (object?)name.Part1 ?? DBNull.Value);
        command.Parameters.AddWithValue("$p2", (object?)name.Part2 ?? DBNull.Value);
        command.Parameters.AddWithValue("$p3", (object?)name.Part3 ?? DBNull.Value);
        command.Parameters.AddWithValue("$p4", (object?)name.Part4 ?? DBNull.Value);
        command.Parameters.AddWithValue("$p5", (object?)name.Part5 ?? DBNull.Value);
        command.Parameters.AddWithValue("$prefix", name.HonorificPrefix);
        command.Parameters.AddWithValue("$suffix", name.HonorificSuffix);
        command.Parameters.AddWithValue("$search", name.SearchKey);
        command.Parameters.AddWithValue("$selected", name.IsSelected ? 1 : 0);
        command.Parameters.AddWithValue("$archived", name.IsArchived ? 1 : 0);
        command.Parameters.AddWithValue("$created", FormatTimestamp(name.CreatedAt));
        command.Parameters.AddWithValue("$updated", FormatTimestamp(name.UpdatedAt));
        command.Parameters.AddWithValue("$legacy", (object?)name.LegacyKey ?? DBNull.Value);
    }

    private static string FormatTimestamp(DateTimeOffset value) => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset ParseTimestamp(string value)
        => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static readonly string[] SchemaStatements =
    {
        """
        CREATE TABLE categories (
            id          TEXT PRIMARY KEY,
            code        TEXT NOT NULL COLLATE NOCASE UNIQUE,
            name        TEXT NOT NULL,
            search_key  TEXT NOT NULL DEFAULT '',
            is_archived INTEGER NOT NULL DEFAULT 0,
            created_at  TEXT NOT NULL,
            updated_at  TEXT NOT NULL
        );
        """,
        """
        CREATE TABLE families (
            id             TEXT PRIMARY KEY,
            category_id    TEXT NOT NULL REFERENCES categories(id) ON DELETE RESTRICT,
            code           TEXT NOT NULL,
            search_key     TEXT NOT NULL DEFAULT '',
            serial         REAL NOT NULL,
            introduced_by  TEXT NULL,
            recommended_by TEXT NULL,
            introduced_on  TEXT NULL,
            is_archived    INTEGER NOT NULL DEFAULT 0,
            created_at     TEXT NOT NULL,
            updated_at     TEXT NOT NULL,
            legacy_key     TEXT NULL,
            UNIQUE (category_id, code)
        );
        """,
        "CREATE INDEX ix_families_category_serial ON families(category_id, serial);",
        "CREATE INDEX ix_families_search ON families(search_key);",
        """
        CREATE TABLE names (
            id               TEXT PRIMARY KEY,
            family_id        TEXT NOT NULL REFERENCES families(id) ON DELETE RESTRICT,
            full_name        TEXT NOT NULL,
            part1            TEXT NULL,
            part2            TEXT NULL,
            part3            TEXT NULL,
            part4            TEXT NULL,
            part5            TEXT NULL,
            honorific_prefix TEXT NOT NULL,
            honorific_suffix TEXT NOT NULL,
            search_key       TEXT NOT NULL DEFAULT '',
            is_selected      INTEGER NOT NULL DEFAULT 0,
            is_archived      INTEGER NOT NULL DEFAULT 0,
            created_at       TEXT NOT NULL,
            updated_at       TEXT NOT NULL,
            legacy_key       TEXT NULL,
            UNIQUE (family_id, full_name)
        );
        """,
        "CREATE INDEX ix_names_family ON names(family_id);",
        "CREATE INDEX ix_names_selected ON names(is_selected);",
        "CREATE INDEX ix_names_search ON names(search_key);",
        """
        CREATE TABLE audit_entries (
            id          TEXT PRIMARY KEY,
            occurred_at TEXT NOT NULL,
            action      TEXT NOT NULL,
            entity_type TEXT NULL,
            entity_id   TEXT NULL,
            summary     TEXT NOT NULL,
            detail_json TEXT NULL
        );
        """,
        "CREATE INDEX ix_audit_occurred ON audit_entries(occurred_at);",
        """
        CREATE TABLE renumber_batches (
            id           TEXT PRIMARY KEY,
            category_id  TEXT NOT NULL,
            created_at   TEXT NOT NULL,
            changes_json TEXT NOT NULL,
            is_undone    INTEGER NOT NULL DEFAULT 0
        );
        """,
        """
        CREATE TABLE legacy_batches (
            id            TEXT PRIMARY KEY,
            source_name   TEXT NOT NULL,
            source_sha256 TEXT NOT NULL,
            encoding      TEXT NOT NULL,
            imported_at   TEXT NOT NULL,
            row_count     INTEGER NOT NULL DEFAULT 0,
            notes         TEXT NULL
        );
        """,
        """
        CREATE TABLE legacy_rows (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            batch_id    TEXT NOT NULL REFERENCES legacy_batches(id) ON DELETE CASCADE,
            table_name  TEXT NOT NULL,
            row_ordinal INTEGER NOT NULL,
            raw_json    TEXT NOT NULL,
            row_sha256  TEXT NOT NULL
        );
        """,
        "CREATE INDEX ix_legacy_rows_batch ON legacy_rows(batch_id, table_name, row_ordinal);",
        "CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);"
    };
}
