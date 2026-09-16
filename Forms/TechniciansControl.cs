using SistemaOS.Data;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class TechniciansControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _search = Ui.TextBox();
    public TechniciansControl()
    {
        Padding = new Padding(18);
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55 };
        _search.Width = 300; _search.PlaceholderText = "Buscar técnico"; _search.TextChanged += (_, _) => LoadData();
        top.Controls.Add(_search); top.Controls.Add(Ui.Button("Novo técnico", (_, _) => Edit(null), 130)); top.Controls.Add(Ui.Button("Editar", (_, _) => EditSelected())); top.Controls.Add(Ui.Button("Excluir", (_, _) => DeleteSelected()));
        _grid.CellDoubleClick += (_, _) => EditSelected(); Controls.Add(_grid); Controls.Add(top); LoadData();
    }
    private void LoadData() { var q = "%" + _search.Text.Trim() + "%"; var table = Database.Query("SELECT id AS Id,name AS Nome,phone AS Telefone,email AS [E-mail],CASE active WHEN 1 THEN 'Sim' ELSE 'Não' END AS Ativo FROM technicians WHERE name LIKE @q ORDER BY name", ("@q", q)); Ui.BindTable(_grid, table, "Id"); }
    private long? SelectedId() => _grid.CurrentRow?.Cells["Id"].Value is null ? null : Convert.ToInt64(_grid.CurrentRow.Cells["Id"].Value);
    private void EditSelected() { var id = SelectedId(); if (id.HasValue) Edit(id); }
    private void Edit(long? id) { using var f = new TechnicianEditForm(id); if (f.ShowDialog() == DialogResult.OK) LoadData(); }
    private void DeleteSelected() { var id = SelectedId(); if (!id.HasValue || !Ui.Confirm("Excluir este técnico?")) return; try { Database.Execute("DELETE FROM technicians WHERE id=@id", ("@id", id.Value)); LoadData(); } catch { Ui.Error("O técnico possui vínculos. Desative-o em vez de excluir."); } }
}

internal sealed class TechnicianEditForm : Form
{
    private readonly long? _id; private readonly TextBox _name = Ui.TextBox(), _phone = Ui.TextBox(), _email = Ui.TextBox(); private readonly CheckBox _active = new() { Text = "Ativo", Checked = true, AutoSize = true };
    public TechnicianEditForm(long? id) { _id = id; Text = id.HasValue ? "Editar técnico" : "Novo técnico"; StartPosition = FormStartPosition.CenterParent; Width = 520; Height = 360; Font = Ui.DefaultFont; var p = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2 }; p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120)); p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); Add(p,"Nome *",_name); Add(p,"Telefone",_phone); Add(p,"E-mail",_email); Add(p,"",_active); var b = new FlowLayoutPanel { AutoSize=true }; b.Controls.Add(Ui.Button("Salvar",(_,_)=>Save())); b.Controls.Add(Ui.Button("Cancelar",(_,_)=>DialogResult=DialogResult.Cancel)); Add(p,"",b); Controls.Add(p); if(id.HasValue)LoadItem(); }
    private static void Add(TableLayoutPanel p,string l,Control c){p.Controls.Add(Ui.Label(l,true)); c.Dock=DockStyle.Top; c.Margin=new Padding(3,5,3,8); p.Controls.Add(c);}
    private void LoadItem(){var t=Database.Query("SELECT * FROM technicians WHERE id=@id",("@id",_id!.Value)); if(t.Rows.Count==0)return;var r=t.Rows[0];_name.Text=r["name"].ToString();_phone.Text=r["phone"].ToString();_email.Text=r["email"].ToString();_active.Checked=Convert.ToInt32(r["active"])==1;}
    private void Save(){if(string.IsNullOrWhiteSpace(_name.Text)){Ui.Error("Informe o nome.");return;} if(_id.HasValue) Database.Execute("UPDATE technicians SET name=@n,phone=@p,email=@e,active=@a WHERE id=@id",("@n",_name.Text.Trim()),("@p",_phone.Text.Trim()),("@e",_email.Text.Trim()),("@a",_active.Checked?1:0),("@id",_id.Value)); else Database.Insert("INSERT INTO technicians(name,phone,email,active) VALUES(@n,@p,@e,@a)",("@n",_name.Text.Trim()),("@p",_phone.Text.Trim()),("@e",_email.Text.Trim()),("@a",_active.Checked?1:0)); DialogResult=DialogResult.OK;}
}
