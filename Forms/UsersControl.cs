using SistemaOS.Data;
using SistemaOS.Services;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class UsersControl:UserControl
{
    private readonly DataGridView _grid=Ui.Grid();
    public UsersControl(){Padding=new Padding(18);var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=55};top.Controls.Add(Ui.Button("Novo usuário",(_,_)=>Edit(null),140));top.Controls.Add(Ui.Button("Editar",(_,_)=>EditSelected()));top.Controls.Add(Ui.Button("Redefinir senha",(_,_)=>ResetPassword(),150));Controls.Add(_grid);Controls.Add(top);_grid.CellDoubleClick+=(_,_)=>EditSelected();LoadData();}
    private void LoadData(){var table=Database.Query("SELECT id AS Id,name AS Nome,login AS Usuário,role AS Perfil,CASE active WHEN 1 THEN 'Sim' ELSE 'Não' END AS Ativo FROM users ORDER BY name");Ui.BindTable(_grid,table,"Id");}
    private long? SelectedId()=>_grid.CurrentRow?.Cells["Id"].Value is null?null:Convert.ToInt64(_grid.CurrentRow.Cells["Id"].Value);private void EditSelected(){var id=SelectedId();if(id.HasValue)Edit(id);}private void Edit(long? id){using var f=new UserEditForm(id);if(f.ShowDialog()==DialogResult.OK)LoadData();}
    private void ResetPassword()
    {
        var id = SelectedId();
        if (!id.HasValue || !Ui.Confirm("Gerar uma nova senha para este usuário?")) return;
        var password = SecurityService.GenerateTemporaryPassword();
        if (Database.Execute("UPDATE users SET password_hash=@p WHERE id=@id",
            ("@p", SecurityService.HashPassword(password)), ("@id", id.Value)) == 1)
        {
            Ui.Info($"Nova senha: {password}\n\nEntregue-a diretamente ao usuário e oriente-o a alterá-la nas Configurações.");
        }
    }
}

internal sealed class UserEditForm:Form
{
    private readonly long? _id;private readonly TextBox _name=Ui.TextBox(),_login=Ui.TextBox(),_password=Ui.TextBox();private readonly ComboBox _role=new(){DropDownStyle=ComboBoxStyle.DropDownList,Font=Ui.DefaultFont};private readonly CheckBox _active=new(){Text="Ativo",Checked=true,AutoSize=true};
    public UserEditForm(long? id){_id=id;Text=id.HasValue?"Editar usuário":"Novo usuário";StartPosition=FormStartPosition.CenterParent;Width=550;Height=450;_password.UseSystemPasswordChar=true;_role.Items.AddRange(new object[]{"Administrador","Atendente","Técnico"});_role.SelectedIndex=0;var p=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),ColumnCount=2};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Add(p,"Nome *",_name);Add(p,"Usuário *",_login);if(!id.HasValue)Add(p,"Senha *",_password);Add(p,"Perfil",_role);Add(p,"",_active);var b=new FlowLayoutPanel{AutoSize=true};b.Controls.Add(Ui.Button("Salvar",(_,_)=>Save()));b.Controls.Add(Ui.Button("Cancelar",(_,_)=>DialogResult=DialogResult.Cancel));Add(p,"",b);Controls.Add(p);if(id.HasValue)LoadItem();}
    private static void Add(TableLayoutPanel p,string l,Control c){p.Controls.Add(Ui.Label(l,true));c.Dock=DockStyle.Top;c.Margin=new Padding(3,5,3,9);p.Controls.Add(c);}private void LoadItem(){var t=Database.Query("SELECT * FROM users WHERE id=@id",("@id",_id!.Value));if(t.Rows.Count==0)return;var r=t.Rows[0];_name.Text=r["name"].ToString();_login.Text=r["login"].ToString();_role.SelectedItem=r["role"].ToString();_active.Checked=Convert.ToInt32(r["active"])==1;}
    private void Save(){if(string.IsNullOrWhiteSpace(_name.Text)||string.IsNullOrWhiteSpace(_login.Text)){Ui.Error("Informe nome e usuário.");return;}try{if(_id.HasValue)Database.Execute("UPDATE users SET name=@n,login=@l,role=@r,active=@a WHERE id=@id",("@n",_name.Text.Trim()),("@l",_login.Text.Trim()),("@r",_role.SelectedItem?.ToString()??"Atendente"),("@a",_active.Checked?1:0),("@id",_id.Value));else{if(_password.Text.Length<SecurityService.MinimumPasswordLength){Ui.Error($"A senha deve ter pelo menos {SecurityService.MinimumPasswordLength} caracteres.");return;}Database.Insert("INSERT INTO users(name,login,password_hash,role,active) VALUES(@n,@l,@p,@r,@a)",("@n",_name.Text.Trim()),("@l",_login.Text.Trim()),("@p",SecurityService.HashPassword(_password.Text)),("@r",_role.SelectedItem?.ToString()??"Atendente"),("@a",_active.Checked?1:0));}DialogResult=DialogResult.OK;}catch(Exception ex){Ui.Error(ex.Message.Contains("UNIQUE")?"Este nome de usuário já existe.":"Erro ao salvar usuário.\n"+ex.Message);}}
}
