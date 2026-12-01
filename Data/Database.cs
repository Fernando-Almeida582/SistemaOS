using System.Data;
using Microsoft.Data.Sqlite;
using SistemaOS.Models;
using SistemaOS.Services;

namespace SistemaOS.Data;

public static class Database
{
    public static string AppFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SistemaOS");
    public static string DataFolder => Path.Combine(AppFolder, "Data");
    public static string BackupFolder => Path.Combine(AppFolder, "Backups");
    public static string DbPath => Path.Combine(DataFolder, "sistema_os.db");
    private static string ConnectionString => $"Data Source={DbPath};Cache=Shared";

    public static void Initialize()
    {
        Directory.CreateDirectory(DataFolder);
        Directory.CreateDirectory(BackupFolder);
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = @"
PRAGMA foreign_keys=ON;
PRAGMA journal_mode=WAL;

CREATE TABLE IF NOT EXISTS users(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 name TEXT NOT NULL,
 login TEXT NOT NULL UNIQUE,
 password_hash TEXT NOT NULL,
 role TEXT NOT NULL DEFAULT 'Administrador',
 active INTEGER NOT NULL DEFAULT 1,
 created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS clients(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 name TEXT NOT NULL,
 corporate_name TEXT,
 document TEXT,
 phone TEXT,
 email TEXT,
 address TEXT,
 city TEXT,
 notes TEXT,
 active INTEGER NOT NULL DEFAULT 1,
 created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS technicians(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 name TEXT NOT NULL,
 phone TEXT,
 email TEXT,
 active INTEGER NOT NULL DEFAULT 1,
 created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS equipment(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 client_id INTEGER NOT NULL,
 description TEXT NOT NULL,
 brand TEXT,
 model TEXT,
 serial_number TEXT,
 asset_tag TEXT,
 notes TEXT,
 active INTEGER NOT NULL DEFAULT 1,
 created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
 FOREIGN KEY(client_id) REFERENCES clients(id)
);

CREATE TABLE IF NOT EXISTS work_orders(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 number TEXT NOT NULL UNIQUE,
 client_id INTEGER NOT NULL,
 equipment_id INTEGER,
 technician_id INTEGER,
 opened_at TEXT NOT NULL,
 started_at TEXT,
 finished_at TEXT,
 status TEXT NOT NULL DEFAULT 'Aberta',
 priority TEXT NOT NULL DEFAULT 'Normal',
 reported_issue TEXT,
 diagnosis TEXT,
 work_performed TEXT,
 notes TEXT,
 labor_value REAL NOT NULL DEFAULT 0,
 parts_value REAL NOT NULL DEFAULT 0,
 total_value REAL NOT NULL DEFAULT 0,
 created_by INTEGER,
 updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
 FOREIGN KEY(client_id) REFERENCES clients(id),
 FOREIGN KEY(equipment_id) REFERENCES equipment(id),
 FOREIGN KEY(technician_id) REFERENCES technicians(id),
 FOREIGN KEY(created_by) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS work_order_items(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 work_order_id INTEGER NOT NULL,
 item_type TEXT NOT NULL,
 description TEXT NOT NULL,
 quantity REAL NOT NULL DEFAULT 1,
 unit_value REAL NOT NULL DEFAULT 0,
 total_value REAL NOT NULL DEFAULT 0,
 FOREIGN KEY(work_order_id) REFERENCES work_orders(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS work_order_history(
 id INTEGER PRIMARY KEY AUTOINCREMENT,
 work_order_id INTEGER NOT NULL,
 user_id INTEGER,
 happened_at TEXT NOT NULL,
 action TEXT NOT NULL,
 description TEXT,
 FOREIGN KEY(work_order_id) REFERENCES work_orders(id) ON DELETE CASCADE,
 FOREIGN KEY(user_id) REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS settings(
 key TEXT PRIMARY KEY,
 value TEXT
);

CREATE INDEX IF NOT EXISTS idx_wo_status ON work_orders(status);
CREATE INDEX IF NOT EXISTS idx_wo_opened ON work_orders(opened_at);
CREATE INDEX IF NOT EXISTS idx_clients_name ON clients(name);
CREATE INDEX IF NOT EXISTS idx_equipment_client ON equipment(client_id);
";
        cmd.ExecuteNonQuery();

        SeedSetting("company_name", "Minha Empresa");
        SeedSetting("company_document", "");
        SeedSetting("company_phone", "");
        SeedSetting("company_email", "");
        SeedSetting("company_address", "");
    }

    private static void SeedSetting(string key, string value) => Execute("INSERT OR IGNORE INTO settings(key,value) VALUES(@k,@v)", ("@k", key), ("@v", value));

    public static SqliteConnection Open()
    {
        var cn = new SqliteConnection(ConnectionString);
        cn.Open();
        using var pragma = cn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys=ON;";
        pragma.ExecuteNonQuery();
        return cn;
    }

    public static int Execute(string sql, params (string Name, object? Value)[] p)
    {
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        return cmd.ExecuteNonQuery();
    }

    public static long Insert(string sql, params (string Name, object? Value)[] p)
    {
        using var cn = Open();
        using var tx = cn.BeginTransaction();
        using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        cmd.CommandText = "SELECT last_insert_rowid();";
        cmd.Parameters.Clear();
        var id = (long)(cmd.ExecuteScalar() ?? 0L);
        tx.Commit();
        return id;
    }

    public static long ScalarLong(string sql, params (string Name, object? Value)[] p)
    {
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        return Convert.ToInt64(cmd.ExecuteScalar() ?? 0);
    }

    public static object? Scalar(string sql, params (string Name, object? Value)[] p)
    {
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        return cmd.ExecuteScalar();
    }

    public static DataTable Query(string sql, params (string Name, object? Value)[] p)
    {
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        using var rd = cmd.ExecuteReader();
        var table = new DataTable();
        table.Load(rd);
        return table;
    }

    public static UserSession? Authenticate(string login, string password)
    {
        if (SecurityService.IsLegacyDefault(password)) return null;

        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT id,name,login,password_hash,role FROM users WHERE login=@l AND active=1 LIMIT 1";
        cmd.Parameters.AddWithValue("@l", login.Trim());
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;
        var hash = rd.GetString(3);
        if (!SecurityService.VerifyPassword(password, hash)) return null;
        return new UserSession(rd.GetInt64(0), rd.GetString(1), rd.GetString(2), rd.GetString(4));
    }

    internal static bool NeedsFirstAdministrator() => ScalarLong("SELECT COUNT(*) FROM users") == 0;

    internal static string? GetLegacyAdministratorHash()
    {
        var hash = Scalar("SELECT password_hash FROM users WHERE login='admin' AND role='Administrador' AND active=1") as string;
        return hash is not null && SecurityService.VerifyPassword("admin123", hash) ? hash : null;
    }

    internal static void SetFirstAdministratorPassword(string password, string? legacyHash)
    {
        var hash = SecurityService.HashPassword(password);
        if (legacyHash is null)
        {
            Execute("INSERT INTO users(name,login,password_hash,role,active) SELECT 'Administrador','admin',@hash,'Administrador',1 WHERE NOT EXISTS (SELECT 1 FROM users)",
                ("@hash", hash));
            return;
        }

        Execute("UPDATE users SET password_hash=@hash WHERE login='admin' AND role='Administrador' AND active=1 AND password_hash=@legacy",
            ("@hash", hash), ("@legacy", legacyHash));
    }

    public static List<LookupItem> Lookup(string sql, params (string Name, object? Value)[] p)
    {
        var result = new List<LookupItem>();
        using var cn = Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var x in p) cmd.Parameters.AddWithValue(x.Name, x.Value ?? DBNull.Value);
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) result.Add(new LookupItem(rd.GetInt64(0), rd.GetString(1)));
        return result;
    }

    public static string NextWorkOrderNumber()
    {
        var year = DateTime.Now.Year;
        var prefix = year + "/";
        var last = Scalar("SELECT number FROM work_orders WHERE number LIKE @p ORDER BY id DESC LIMIT 1", ("@p", prefix + "%"))?.ToString();
        var next = 1;
        if (!string.IsNullOrWhiteSpace(last))
        {
            var parts = last.Split('/');
            if (parts.Length == 2 && int.TryParse(parts[1], out var n)) next = n + 1;
        }
        return $"{year}/{next:000000}";
    }

    public static void AddHistory(long workOrderId, string action, string description)
    {
        Execute(@"INSERT INTO work_order_history(work_order_id,user_id,happened_at,action,description)
VALUES(@wo,@u,@d,@a,@desc)",
            ("@wo", workOrderId), ("@u", SessionService.CurrentUser?.Id), ("@d", DateTime.Now.ToString("s")), ("@a", action), ("@desc", description));
    }

    public static string GetSetting(string key) => Scalar("SELECT value FROM settings WHERE key=@k", ("@k", key))?.ToString() ?? "";
    public static void SetSetting(string key, string value) => Execute("INSERT INTO settings(key,value) VALUES(@k,@v) ON CONFLICT(key) DO UPDATE SET value=excluded.value", ("@k", key), ("@v", value));

    public static string Backup()
    {
        Directory.CreateDirectory(BackupFolder);
        var destination = Path.Combine(BackupFolder, $"sistema_os_{DateTime.Now:yyyy-MM-dd_HHmmss}.db");
        using var source = Open();
        using var target = new SqliteConnection($"Data Source={destination}");
        target.Open();
        source.BackupDatabase(target);
        return destination;
    }
}
