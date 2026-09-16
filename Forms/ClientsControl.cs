using SistemaOS.Data;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class ClientsControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _search = Ui.TextBox();

    public ClientsControl()
    {
        Padding = new Padding(18);
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _search.Width = 300;
        _search.PlaceholderText = "Buscar por nome, documento ou telefone";
        _search.TextChanged += (_, _) => LoadData();
        top.Controls.Add(_search);
        top.Controls.Add(Ui.Button("Novo cliente", (_, _) => Edit(null), 130));
        top.Controls.Add(Ui.Button("Editar", (_, _) => EditSelected()));
        top.Controls.Add(Ui.Button("Excluir", (_, _) => DeleteSelected()));
        _grid.CellDoubleClick += (_, _) => EditSelected();
        Controls.Add(_grid);
        Controls.Add(top);
        LoadData();
    }

    private void LoadData()
    {
        var q = "%" + _search.Text.Trim() + "%";
        var table = Database.Query(@"
SELECT id AS Id, name AS Nome, document AS [CPF/CNPJ], phone AS Telefone, email AS [E-mail], city AS Cidade,
       CASE active WHEN 1 THEN 'Sim' ELSE 'Não' END AS Ativo
FROM clients WHERE name LIKE @q OR COALESCE(document,'') LIKE @q OR COALESCE(phone,'') LIKE @q
ORDER BY name", ("@q", q));
        Ui.BindTable(_grid, table, "Id");
    }

    private long? SelectedId() => _grid.CurrentRow?.Cells["Id"].Value is null ? null : Convert.ToInt64(_grid.CurrentRow.Cells["Id"].Value);
    private void EditSelected() { var id = SelectedId(); if (id.HasValue) Edit(id); }
    private void Edit(long? id)
    {
        using var f = new ClientEditForm(id);
        if (f.ShowDialog() == DialogResult.OK) LoadData();
    }
    private void DeleteSelected()
    {
        var id = SelectedId();
        if (!id.HasValue || !Ui.Confirm("Excluir este cliente?")) return;
        try { Database.Execute("DELETE FROM clients WHERE id=@id", ("@id", id.Value)); LoadData(); }
        catch { Ui.Error("O cliente possui vínculos. Desative-o em vez de excluir."); }
    }
}

internal sealed class ClientEditForm : Form
{
    private readonly long? _id;
    private readonly TextBox _name = Ui.TextBox(), _corporate = Ui.TextBox(), _document = Ui.TextBox(), _phone = Ui.TextBox(), _email = Ui.TextBox(), _address = Ui.TextBox(), _city = Ui.TextBox(), _notes = Ui.TextBox(true);
    private readonly CheckBox _active = new() { Text = "Ativo", Checked = true, AutoSize = true };

    public ClientEditForm(long? id)
    {
        _id = id;
        Text = id.HasValue ? "Editar cliente" : "Novo cliente";
        StartPosition = FormStartPosition.CenterParent;
        Width = 620; Height = 720; Font = Ui.DefaultFont;
        var form = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), AutoScroll = true, ColumnCount = 2 };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Add(form, "Nome *", _name); Add(form, "Razão social", _corporate); Add(form, "CPF/CNPJ", _document); Add(form, "Telefone", _phone); Add(form, "E-mail", _email); Add(form, "Endereço", _address); Add(form, "Cidade", _city); Add(form, "Observações", _notes); Add(form, "", _active);
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        buttons.Controls.Add(Ui.Button("Salvar", (_, _) => Save()));
        buttons.Controls.Add(Ui.Button("Cancelar", (_, _) => DialogResult = DialogResult.Cancel));
        Add(form, "", buttons);
        Controls.Add(form);
        if (id.HasValue) LoadItem();
    }

    private static void Add(TableLayoutPanel p, string label, Control c) { p.RowStyles.Add(new RowStyle(SizeType.AutoSize)); p.Controls.Add(Ui.Label(label, true)); c.Dock = DockStyle.Top; c.Margin = new Padding(3, 5, 3, 8); p.Controls.Add(c); }
    private void LoadItem()
    {
        var t = Database.Query("SELECT * FROM clients WHERE id=@id", ("@id", _id!.Value)); if (t.Rows.Count == 0) return; var r = t.Rows[0];
        _name.Text = r["name"].ToString(); _corporate.Text = r["corporate_name"].ToString(); _document.Text = r["document"].ToString(); _phone.Text = r["phone"].ToString(); _email.Text = r["email"].ToString(); _address.Text = r["address"].ToString(); _city.Text = r["city"].ToString(); _notes.Text = r["notes"].ToString(); _active.Checked = Convert.ToInt32(r["active"]) == 1;
    }
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { Ui.Error("Informe o nome do cliente."); return; }
        if (_id.HasValue)
            Database.Execute(@"UPDATE clients SET name=@n,corporate_name=@c,document=@d,phone=@p,email=@e,address=@a,city=@city,notes=@notes,active=@active WHERE id=@id",
                ("@n", _name.Text.Trim()), ("@c", _corporate.Text.Trim()), ("@d", _document.Text.Trim()), ("@p", _phone.Text.Trim()), ("@e", _email.Text.Trim()), ("@a", _address.Text.Trim()), ("@city", _city.Text.Trim()), ("@notes", _notes.Text.Trim()), ("@active", _active.Checked ? 1 : 0), ("@id", _id.Value));
        else
            Database.Insert(@"INSERT INTO clients(name,corporate_name,document,phone,email,address,city,notes,active) VALUES(@n,@c,@d,@p,@e,@a,@city,@notes,@active)",
                ("@n", _name.Text.Trim()), ("@c", _corporate.Text.Trim()), ("@d", _document.Text.Trim()), ("@p", _phone.Text.Trim()), ("@e", _email.Text.Trim()), ("@a", _address.Text.Trim()), ("@city", _city.Text.Trim()), ("@notes", _notes.Text.Trim()), ("@active", _active.Checked ? 1 : 0));
        DialogResult = DialogResult.OK;
    }
}
