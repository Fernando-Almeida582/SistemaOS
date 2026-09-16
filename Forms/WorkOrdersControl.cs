using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Data.Sqlite;
using SistemaOS.Data;
using SistemaOS.Models;
using SistemaOS.Services;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class WorkOrdersControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _search = Ui.TextBox();
    private readonly ComboBox _status = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Font = Ui.DefaultFont };

    public WorkOrdersControl()
    {
        Padding = new Padding(18);
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, WrapContents = false };
        _search.Width = 280; _search.PlaceholderText = "Buscar OS, cliente ou equipamento"; _search.TextChanged += (_, _) => LoadData();
        _status.Items.AddRange(new object[] { "Todos", "Aberta", "Em andamento", "Aguardando peça", "Aguardando cliente", "Finalizada", "Cancelada" });
        _status.SelectedIndex = 0; _status.SelectedIndexChanged += (_, _) => LoadData();
        top.Controls.Add(_search); top.Controls.Add(_status);
        top.Controls.Add(Ui.Button("Nova OS", (_, _) => Edit(null), 110));
        top.Controls.Add(Ui.Button("Editar", (_, _) => EditSelected()));
        top.Controls.Add(Ui.Button("Imprimir", (_, _) => PrintSelected()));
        top.Controls.Add(Ui.Button("Atualizar", (_, _) => LoadData()));
        _grid.CellDoubleClick += (_, _) => EditSelected();
        Controls.Add(_grid); Controls.Add(top); LoadData();
    }

    private void LoadData()
    {
        var q = "%" + _search.Text.Trim() + "%";
        var status = _status.SelectedItem?.ToString() ?? "Todos";
        var table = Database.Query(@"
SELECT w.id AS Id,w.number AS [OS],c.name AS Cliente,COALESCE(e.description,'') AS Equipamento,
COALESCE(t.name,'') AS Técnico,w.status AS Status,w.priority AS Prioridade,
replace(substr(w.opened_at,1,16),'T',' ') AS Abertura,printf('R$ %.2f',w.total_value) AS Total
FROM work_orders w
JOIN clients c ON c.id=w.client_id
LEFT JOIN equipment e ON e.id=w.equipment_id
LEFT JOIN technicians t ON t.id=w.technician_id
WHERE (w.number LIKE @q OR c.name LIKE @q OR COALESCE(e.description,'') LIKE @q)
  AND (@s='Todos' OR w.status=@s)
ORDER BY w.id DESC", ("@q", q), ("@s", status));
        Ui.BindTable(_grid, table, "Id");
    }

    private long? SelectedId() => _grid.CurrentRow?.Cells["Id"].Value is null ? null : Convert.ToInt64(_grid.CurrentRow.Cells["Id"].Value);
    private void EditSelected() { var id = SelectedId(); if (id.HasValue) Edit(id); }
    private void Edit(long? id) { using var f = new WorkOrderEditForm(id); if (f.ShowDialog() == DialogResult.OK) LoadData(); }
    private void PrintSelected() { var id = SelectedId(); if (id.HasValue) WorkOrderPrinter.OpenPrintable(id.Value); }
}

internal sealed class WorkOrderEditForm : Form
{
    private readonly long? _id;
    private readonly Label _number = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 18F) };
    private readonly ComboBox _client = Combo(), _equipment = Combo(), _technician = Combo(), _status = Combo(), _priority = Combo();
    private readonly DateTimePicker _opened = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", Width = 200 };
    private readonly TextBox _reported = Ui.TextBox(true), _diagnosis = Ui.TextBox(true), _work = Ui.TextBox(true), _notes = Ui.TextBox(true), _labor = Ui.TextBox();
    private readonly DataGridView _items = new();
    private readonly Label _partsTotal = new() { AutoSize = true, Font = Ui.SectionFont }, _grandTotal = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 14F) };
    private readonly DataGridView _history = Ui.Grid();

    private static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Ui.DefaultFont, Width = 320 };

    public WorkOrderEditForm(long? id)
    {
        _id = id;
        Text = id.HasValue ? "Editar Ordem de Serviço" : "Nova Ordem de Serviço";
        StartPosition = FormStartPosition.CenterParent;
        Width = 1050; Height = 820; MinimumSize = new Size(900, 700); Font = Ui.DefaultFont;

        _client.DataSource = Database.Lookup("SELECT id,name FROM clients WHERE active=1 ORDER BY name");
        _technician.DataSource = Database.Lookup("SELECT id,name FROM technicians WHERE active=1 ORDER BY name");
        _technician.SelectedIndex = -1;
        _status.Items.AddRange(new object[] { "Aberta", "Em andamento", "Aguardando peça", "Aguardando cliente", "Finalizada", "Cancelada" }); _status.SelectedIndex = 0;
        _priority.Items.AddRange(new object[] { "Baixa", "Normal", "Alta", "Urgente" }); _priority.SelectedItem = "Normal";
        _client.SelectedIndexChanged += (_, _) => LoadEquipment();
        _labor.Text = "0,00"; _labor.TextChanged += (_, _) => Recalculate();

        ConfigureItemsGrid();

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var dataTab = new TabPage("Dados da OS") { Padding = new Padding(12), AutoScroll = true };
        var histTab = new TabPage("Histórico") { Padding = new Padding(12) };
        histTab.Controls.Add(_history);
        tabs.TabPages.Add(dataTab); tabs.TabPages.Add(histTab);

        var root = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(5) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddRow(root, "Número", _number, "Abertura", _opened);
        AddRow(root, "Cliente *", _client, "Equipamento", _equipment);
        AddRow(root, "Técnico", _technician, "Prioridade", _priority);
        AddRow(root, "Status", _status, "Mão de obra", _labor);
        AddWide(root, "Defeito relatado", _reported);
        AddWide(root, "Diagnóstico", _diagnosis);
        AddWide(root, "Serviço executado", _work);
        AddWide(root, "Observações", _notes);

        var itemTitle = new Label { Text = "Peças / materiais / serviços", Font = Ui.SectionFont, AutoSize = true, Margin = new Padding(3, 14, 3, 6) };
        root.Controls.Add(itemTitle, 0, root.RowCount); root.SetColumnSpan(itemTitle, 4); root.RowCount++;
        var itemPanel = new Panel { Height = 220, Dock = DockStyle.Top };
        var itemButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45 };
        itemButtons.Controls.Add(Ui.Button("Adicionar item", (_, _) => { _items.Rows.Add("Peça", "", 1, 0, 0); }, 130));
        itemButtons.Controls.Add(Ui.Button("Remover item", (_, _) => { if (_items.CurrentRow != null && !_items.CurrentRow.IsNewRow) _items.Rows.Remove(_items.CurrentRow); Recalculate(); }, 130));
        itemPanel.Controls.Add(_items); itemPanel.Controls.Add(itemButtons); _items.Dock = DockStyle.Fill; _items.BringToFront();
        root.Controls.Add(itemPanel, 0, root.RowCount); root.SetColumnSpan(itemPanel, 4); root.RowCount++;

        var totals = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, Padding = new Padding(0, 8, 10, 8) };
        totals.Controls.Add(_grandTotal); totals.Controls.Add(new Label { Text = "     ", AutoSize = true }); totals.Controls.Add(_partsTotal);
        root.Controls.Add(totals, 0, root.RowCount); root.SetColumnSpan(totals, 4); root.RowCount++;

        dataTab.Controls.Add(root);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10) };
        bottom.Controls.Add(Ui.Button("Cancelar", (_, _) => DialogResult = DialogResult.Cancel));
        bottom.Controls.Add(Ui.Button("Salvar", (_, _) => Save(), 130));
        if (id.HasValue) bottom.Controls.Add(Ui.Button("Imprimir", (_, _) => WorkOrderPrinter.OpenPrintable(id.Value), 130));
        Controls.Add(tabs); Controls.Add(bottom);

        if (id.HasValue) LoadItem(); else { _number.Text = Database.NextWorkOrderNumber(); LoadEquipment(); }
        LoadHistory(); Recalculate();
    }

    private void ConfigureItemsGrid()
    {
        _items.AllowUserToAddRows = false; _items.RowHeadersVisible = false; _items.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; _items.BackgroundColor = Color.White; _items.Font = Ui.DefaultFont;
        var type = new DataGridViewComboBoxColumn { Name = "Tipo", HeaderText = "Tipo", FillWeight = 18 };
        type.Items.AddRange("Peça", "Material", "Serviço");
        _items.Columns.Add(type);
        _items.Columns.Add(new DataGridViewTextBoxColumn { Name = "Descricao", HeaderText = "Descrição", FillWeight = 42 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantidade", HeaderText = "Qtd.", FillWeight = 12 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { Name = "ValorUnitario", HeaderText = "Valor unit.", FillWeight = 14 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { Name = "Total", HeaderText = "Total", ReadOnly = true, FillWeight = 14 });
        _items.CellEndEdit += (_, _) => Recalculate(); _items.RowsRemoved += (_, _) => Recalculate();
    }

    private static void AddRow(TableLayoutPanel p, string l1, Control c1, string l2, Control c2)
    {
        var r = p.RowCount++; p.RowStyles.Add(new RowStyle(SizeType.AutoSize)); p.Controls.Add(Ui.Label(l1, true), 0, r); c1.Dock = DockStyle.Top; c1.Margin = new Padding(3, 5, 10, 8); p.Controls.Add(c1, 1, r); p.Controls.Add(Ui.Label(l2, true), 2, r); c2.Dock = DockStyle.Top; c2.Margin = new Padding(3, 5, 3, 8); p.Controls.Add(c2, 3, r);
    }
    private static void AddWide(TableLayoutPanel p, string label, Control c)
    {
        var r = p.RowCount++; p.RowStyles.Add(new RowStyle(SizeType.AutoSize)); p.Controls.Add(Ui.Label(label, true), 0, r); c.Dock = DockStyle.Top; c.Margin = new Padding(3, 5, 3, 8); p.Controls.Add(c, 1, r); p.SetColumnSpan(c, 3);
    }

    private void LoadEquipment(long? selected = null)
    {
        if (_client.SelectedItem is not LookupItem c) { _equipment.DataSource = null; return; }
        var list = Database.Lookup("SELECT id, description || CASE WHEN COALESCE(model,'')<>'' THEN ' - '||model ELSE '' END FROM equipment WHERE client_id=@c AND active=1 ORDER BY description", ("@c", c.Id));
        _equipment.DataSource = list; _equipment.SelectedIndex = list.Count > 0 ? 0 : -1;
        if (selected.HasValue) for (var i = 0; i < list.Count; i++) if (list[i].Id == selected.Value) { _equipment.SelectedIndex = i; break; }
    }

    private void LoadItem()
    {
        var t = Database.Query("SELECT * FROM work_orders WHERE id=@id", ("@id", _id!.Value)); if (t.Rows.Count == 0) return; var r = t.Rows[0];
        _number.Text = r["number"].ToString();
        SelectLookup(_client, Convert.ToInt64(r["client_id"]));
        long? eq = r["equipment_id"] == DBNull.Value ? null : Convert.ToInt64(r["equipment_id"]); LoadEquipment(eq);
        if (r["technician_id"] != DBNull.Value) SelectLookup(_technician, Convert.ToInt64(r["technician_id"])); else _technician.SelectedIndex = -1;
        if (DateTime.TryParse(r["opened_at"].ToString(), out var d)) _opened.Value = d;
        _status.SelectedItem = r["status"].ToString(); _priority.SelectedItem = r["priority"].ToString();
        _reported.Text = r["reported_issue"].ToString(); _diagnosis.Text = r["diagnosis"].ToString(); _work.Text = r["work_performed"].ToString(); _notes.Text = r["notes"].ToString(); _labor.Text = Convert.ToDecimal(r["labor_value"]).ToString("N2");
        var items = Database.Query("SELECT item_type,description,quantity,unit_value,total_value FROM work_order_items WHERE work_order_id=@id ORDER BY id", ("@id", _id.Value));
        foreach (DataRow x in items.Rows) _items.Rows.Add(x["item_type"], x["description"], x["quantity"], Convert.ToDecimal(x["unit_value"]).ToString("N2"), Convert.ToDecimal(x["total_value"]).ToString("N2"));
    }

    private static void SelectLookup(ComboBox combo, long id) { for (var i = 0; i < combo.Items.Count; i++) if (combo.Items[i] is LookupItem x && x.Id == id) { combo.SelectedIndex = i; return; } }

    private decimal ParseMoney(object? value)
    {
        var s = value?.ToString()?.Trim() ?? "0";
        if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var d)) return d;
        if (decimal.TryParse(s.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) return d;
        return 0;
    }

    private void Recalculate()
    {
        decimal items = 0;
        foreach (DataGridViewRow row in _items.Rows)
        {
            if (row.IsNewRow) continue;
            var qty = ParseMoney(row.Cells["Quantidade"].Value); if (qty <= 0) qty = 1;
            var unit = ParseMoney(row.Cells["ValorUnitario"].Value); var total = qty * unit; row.Cells["Total"].Value = total.ToString("N2"); items += total;
        }
        var labor = ParseMoney(_labor.Text); _partsTotal.Text = $"Itens: R$ {items:N2}"; _grandTotal.Text = $"TOTAL: R$ {items + labor:N2}";
    }

    private void Save()
    {
        if (_client.SelectedItem is not LookupItem client) { Ui.Error("Selecione um cliente."); return; }
        var equipmentId = (_equipment.SelectedItem as LookupItem)?.Id; var technicianId = (_technician.SelectedItem as LookupItem)?.Id;
        var status = _status.SelectedItem?.ToString() ?? "Aberta"; var priority = _priority.SelectedItem?.ToString() ?? "Normal";
        var labor = ParseMoney(_labor.Text); decimal itemTotal = 0;
        foreach (DataGridViewRow row in _items.Rows) if (!row.IsNewRow) itemTotal += ParseMoney(row.Cells["Total"].Value);
        var total = labor + itemTotal;

        try
        {
            using var cn = Database.Open(); using var tx = cn.BeginTransaction();
            long id;
            if (_id.HasValue)
            {
                id = _id.Value;
                using var cmd = cn.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = @"UPDATE work_orders SET client_id=@c,equipment_id=@e,technician_id=@t,opened_at=@o,status=@s,priority=@p,reported_issue=@r,diagnosis=@d,work_performed=@w,notes=@n,labor_value=@l,parts_value=@pv,total_value=@tv,started_at=CASE WHEN @s='Em andamento' AND started_at IS NULL THEN @now ELSE started_at END,finished_at=CASE WHEN @s='Finalizada' THEN COALESCE(finished_at,@now) WHEN @s<>'Finalizada' THEN NULL ELSE finished_at END,updated_at=@now WHERE id=@id";
                AddParameters(cmd, client.Id, equipmentId, technicianId, status, priority, labor, itemTotal, total); cmd.Parameters.AddWithValue("@id", id); cmd.ExecuteNonQuery();
                using var del = cn.CreateCommand(); del.Transaction = tx; del.CommandText = "DELETE FROM work_order_items WHERE work_order_id=@id"; del.Parameters.AddWithValue("@id", id); del.ExecuteNonQuery();
            }
            else
            {
                var number = Database.NextWorkOrderNumber();
                using var cmd = cn.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = @"INSERT INTO work_orders(number,client_id,equipment_id,technician_id,opened_at,status,priority,reported_issue,diagnosis,work_performed,notes,labor_value,parts_value,total_value,created_by,started_at,finished_at,updated_at) VALUES(@number,@c,@e,@t,@o,@s,@p,@r,@d,@w,@n,@l,@pv,@tv,@user,CASE WHEN @s='Em andamento' THEN @now ELSE NULL END,CASE WHEN @s='Finalizada' THEN @now ELSE NULL END,@now); SELECT last_insert_rowid();";
                AddParameters(cmd, client.Id, equipmentId, technicianId, status, priority, labor, itemTotal, total); cmd.Parameters.AddWithValue("@number", number); cmd.Parameters.AddWithValue("@user", (object?)SessionService.CurrentUser?.Id ?? DBNull.Value); id = (long)(cmd.ExecuteScalar() ?? 0L); _number.Text = number;
            }

            foreach (DataGridViewRow row in _items.Rows)
            {
                if (row.IsNewRow) continue; var desc = row.Cells["Descricao"].Value?.ToString()?.Trim() ?? ""; if (desc.Length == 0) continue;
                var qty = ParseMoney(row.Cells["Quantidade"].Value); if (qty <= 0) qty = 1; var unit = ParseMoney(row.Cells["ValorUnitario"].Value); var line = qty * unit;
                using var cmd = cn.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = "INSERT INTO work_order_items(work_order_id,item_type,description,quantity,unit_value,total_value) VALUES(@wo,@type,@desc,@q,@u,@total)"; cmd.Parameters.AddWithValue("@wo", id); cmd.Parameters.AddWithValue("@type", row.Cells["Tipo"].Value?.ToString() ?? "Peça"); cmd.Parameters.AddWithValue("@desc", desc); cmd.Parameters.AddWithValue("@q", qty); cmd.Parameters.AddWithValue("@u", unit); cmd.Parameters.AddWithValue("@total", line); cmd.ExecuteNonQuery();
            }

            using var hist = cn.CreateCommand(); hist.Transaction = tx; hist.CommandText = "INSERT INTO work_order_history(work_order_id,user_id,happened_at,action,description) VALUES(@wo,@u,@d,@a,@desc)"; hist.Parameters.AddWithValue("@wo", id); hist.Parameters.AddWithValue("@u", (object?)SessionService.CurrentUser?.Id ?? DBNull.Value); hist.Parameters.AddWithValue("@d", DateTime.Now.ToString("s")); hist.Parameters.AddWithValue("@a", _id.HasValue ? "Alteração" : "Criação"); hist.Parameters.AddWithValue("@desc", _id.HasValue ? $"OS atualizada. Status: {status}." : "Ordem de serviço criada."); hist.ExecuteNonQuery();
            tx.Commit(); DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { Ui.Error("Erro ao salvar a OS.\n" + ex.Message); }
    }

    private void AddParameters(SqliteCommand cmd, long clientId, long? equipmentId, long? technicianId, string status, string priority, decimal labor, decimal itemTotal, decimal total)
    {
        cmd.Parameters.AddWithValue("@c", clientId); cmd.Parameters.AddWithValue("@e", equipmentId ?? (object)DBNull.Value); cmd.Parameters.AddWithValue("@t", technicianId ?? (object)DBNull.Value); cmd.Parameters.AddWithValue("@o", _opened.Value.ToString("s")); cmd.Parameters.AddWithValue("@s", status); cmd.Parameters.AddWithValue("@p", priority); cmd.Parameters.AddWithValue("@r", _reported.Text.Trim()); cmd.Parameters.AddWithValue("@d", _diagnosis.Text.Trim()); cmd.Parameters.AddWithValue("@w", _work.Text.Trim()); cmd.Parameters.AddWithValue("@n", _notes.Text.Trim()); cmd.Parameters.AddWithValue("@l", labor); cmd.Parameters.AddWithValue("@pv", itemTotal); cmd.Parameters.AddWithValue("@tv", total); cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("s"));
    }

    private void LoadHistory()
    {
        if (!_id.HasValue) { Ui.BindTable(_history, new DataTable()); return; }
        var table = Database.Query(@"SELECT replace(substr(h.happened_at,1,16),'T',' ') AS Data,COALESCE(u.name,'Sistema') AS Usuário,h.action AS Ação,h.description AS Descrição FROM work_order_history h LEFT JOIN users u ON u.id=h.user_id WHERE h.work_order_id=@id ORDER BY h.id DESC", ("@id", _id.Value));
        Ui.BindTable(_history, table);
    }
}

internal static class WorkOrderPrinter
{
    public static void OpenPrintable(long id)
    {
        try
        {
            var t = Database.Query(@"SELECT w.*,c.name client_name,c.document client_document,c.phone client_phone,c.email client_email,c.address client_address,c.city client_city,e.description equipment_description,e.brand,e.model,e.serial_number,e.asset_tag,t.name technician_name FROM work_orders w JOIN clients c ON c.id=w.client_id LEFT JOIN equipment e ON e.id=w.equipment_id LEFT JOIN technicians t ON t.id=w.technician_id WHERE w.id=@id", ("@id", id));
            if (t.Rows.Count == 0) { Ui.Error("OS não encontrada."); return; }
            var r = t.Rows[0]; var items = Database.Query("SELECT item_type,description,quantity,unit_value,total_value FROM work_order_items WHERE work_order_id=@id ORDER BY id", ("@id", id));
            var company = WebUtility.HtmlEncode(Database.GetSetting("company_name"));
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html><head><meta charset='utf-8'><title>OS ").Append(E(r,"number")).Append("</title><style>body{font-family:Arial,sans-serif;color:#222;margin:35px}h1{margin:0}.top{display:flex;justify-content:space-between;border-bottom:2px solid #222;padding-bottom:14px}.box{border:1px solid #bbb;padding:12px;margin-top:14px}.grid{display:grid;grid-template-columns:1fr 1fr;gap:8px}table{width:100%;border-collapse:collapse;margin-top:10px}th,td{border:1px solid #bbb;padding:7px;text-align:left}th{background:#eee}.right{text-align:right}.sign{margin-top:60px;display:flex;justify-content:space-between}.line{width:42%;border-top:1px solid #333;text-align:center;padding-top:6px}@media print{button{display:none}body{margin:10mm}}</style></head><body>");
            sb.Append("<button onclick='window.print()'>Imprimir / Salvar em PDF</button><div class='top'><div><h1>").Append(company).Append("</h1><div>").Append(E(Database.GetSetting("company_document"))).Append(" ").Append(E(Database.GetSetting("company_phone"))).Append("</div></div><div><h2>ORDEM DE SERVIÇO</h2><strong>Nº ").Append(E(r,"number")).Append("</strong></div></div>");
            sb.Append("<div class='box grid'><div><b>Cliente:</b> ").Append(E(r,"client_name")).Append("</div><div><b>CPF/CNPJ:</b> ").Append(E(r,"client_document")).Append("</div><div><b>Telefone:</b> ").Append(E(r,"client_phone")).Append("</div><div><b>Abertura:</b> ").Append(FormatDate(r["opened_at"])).Append("</div><div><b>Equipamento:</b> ").Append(E(r,"equipment_description")).Append("</div><div><b>Modelo:</b> ").Append(E(r,"model")).Append("</div><div><b>Série:</b> ").Append(E(r,"serial_number")).Append("</div><div><b>Patrimônio:</b> ").Append(E(r,"asset_tag")).Append("</div><div><b>Técnico:</b> ").Append(E(r,"technician_name")).Append("</div><div><b>Status:</b> ").Append(E(r,"status")).Append("</div></div>");
            Section(sb,"Defeito relatado",E(r,"reported_issue")); Section(sb,"Diagnóstico",E(r,"diagnosis")); Section(sb,"Serviço executado",E(r,"work_performed"));
            sb.Append("<div class='box'><b>Itens</b><table><tr><th>Tipo</th><th>Descrição</th><th>Qtd.</th><th>Valor unit.</th><th>Total</th></tr>");
            foreach (DataRow x in items.Rows) sb.Append("<tr><td>").Append(E(x,"item_type")).Append("</td><td>").Append(E(x,"description")).Append("</td><td>").Append(Convert.ToDecimal(x["quantity"]).ToString("N2")).Append("</td><td class='right'>R$ ").Append(Convert.ToDecimal(x["unit_value"]).ToString("N2")).Append("</td><td class='right'>R$ ").Append(Convert.ToDecimal(x["total_value"]).ToString("N2")).Append("</td></tr>");
            sb.Append("</table><p class='right'>Mão de obra: <b>R$ ").Append(Convert.ToDecimal(r["labor_value"]).ToString("N2")).Append("</b><br>Itens: <b>R$ ").Append(Convert.ToDecimal(r["parts_value"]).ToString("N2")).Append("</b><br><span style='font-size:20px'>TOTAL: <b>R$ ").Append(Convert.ToDecimal(r["total_value"]).ToString("N2")).Append("</b></span></p></div>");
            if (!string.IsNullOrWhiteSpace(r["notes"].ToString())) Section(sb,"Observações",E(r,"notes"));
            sb.Append("<div class='sign'><div class='line'>Técnico</div><div class='line'>Cliente</div></div></body></html>");
            var dir = Path.Combine(Database.AppFolder, "Relatorios"); Directory.CreateDirectory(dir); var safe = r["number"].ToString()!.Replace('/','-'); var file = Path.Combine(dir, $"OS-{safe}.html"); File.WriteAllText(file, sb.ToString(), Encoding.UTF8); Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
        }
        catch (Exception ex) { Ui.Error("Não foi possível gerar a impressão.\n" + ex.Message); }
    }
    private static string E(DataRow r,string col)=>WebUtility.HtmlEncode(r[col]?.ToString()??"");
    private static string E(object? value)=>WebUtility.HtmlEncode(value?.ToString()??"");
    private static string FormatDate(object x)=>DateTime.TryParse(x?.ToString(),out var d)?d.ToString("dd/MM/yyyy HH:mm"):"";
    private static void Section(StringBuilder sb,string title,string text)=>sb.Append("<div class='box'><b>").Append(WebUtility.HtmlEncode(title)).Append("</b><p style='white-space:pre-wrap'>").Append(text).Append("</p></div>");
}
