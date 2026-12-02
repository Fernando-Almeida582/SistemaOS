let schema = """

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

"""
