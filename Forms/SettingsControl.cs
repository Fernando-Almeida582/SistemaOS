using System.Diagnostics;
using SistemaOS.Data;
using SistemaOS.Services;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class SettingsControl : UserControl
{
    private readonly TextBox _name=Ui.TextBox(),_document=Ui.TextBox(),_phone=Ui.TextBox(),_email=Ui.TextBox(),_address=Ui.TextBox();
    private readonly TextBox _current=Ui.TextBox(),_newPass=Ui.TextBox(),_confirm=Ui.TextBox();
    public SettingsControl(bool adminMode = true)
    {
        Padding=new Padding(18);
        var tabs=new TabControl{Dock=DockStyle.Fill};
        var company=new TabPage("Empresa"){Padding=new Padding(18)};var security=new TabPage("Segurança"){Padding=new Padding(18)};var backup=new TabPage("Backup"){Padding=new Padding(18)};
        if (adminMode) tabs.TabPages.Add(company);
        tabs.TabPages.Add(security);
        if (adminMode) tabs.TabPages.Add(backup);
        Controls.Add(tabs);

        var p=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,430));Add(p,"Nome da empresa",_name);Add(p,"CNPJ/CPF",_document);Add(p,"Telefone",_phone);Add(p,"E-mail",_email);Add(p,"Endereço",_address);Add(p,"",Ui.Button("Salvar configurações",(_,_)=>SaveCompany(),180));company.Controls.Add(p);

        _current.UseSystemPasswordChar=_newPass.UseSystemPasswordChar=_confirm.UseSystemPasswordChar=true;
        var s=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2};s.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,160));s.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,430));Add(s,"Senha atual",_current);Add(s,"Nova senha",_newPass);Add(s,"Confirmar senha",_confirm);Add(s,"",Ui.Button("Alterar minha senha",(_,_)=>ChangePassword(),180));security.Controls.Add(s);

        var info=new Label{Dock=DockStyle.Top,Height=110,Font=Ui.DefaultFont,Text=$"Banco de dados:\n{Database.DbPath}\n\nPasta padrão de backups:\n{Database.BackupFolder}"};
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Top,Height=55};buttons.Controls.Add(Ui.Button("Criar backup",(_,_)=>CreateBackup(),140));buttons.Controls.Add(Ui.Button("Abrir pasta",(_,_)=>OpenBackup(),140));backup.Controls.Add(buttons);backup.Controls.Add(info);
        LoadCompany();
    }
    private static void Add(TableLayoutPanel p,string l,Control c){p.Controls.Add(Ui.Label(l,true));c.Dock=DockStyle.Top;c.Margin=new Padding(3,5,3,9);p.Controls.Add(c);}
    private void LoadCompany(){_name.Text=Database.GetSetting("company_name");_document.Text=Database.GetSetting("company_document");_phone.Text=Database.GetSetting("company_phone");_email.Text=Database.GetSetting("company_email");_address.Text=Database.GetSetting("company_address");}
    private void SaveCompany(){Database.SetSetting("company_name",_name.Text.Trim());Database.SetSetting("company_document",_document.Text.Trim());Database.SetSetting("company_phone",_phone.Text.Trim());Database.SetSetting("company_email",_email.Text.Trim());Database.SetSetting("company_address",_address.Text.Trim());Ui.Info("Configurações salvas.");}
    private void ChangePassword(){var user=SessionService.CurrentUser;if(user is null)return;if(_newPass.Text.Length<SecurityService.MinimumPasswordLength){Ui.Error($"A nova senha deve ter pelo menos {SecurityService.MinimumPasswordLength} caracteres.");return;}if(_newPass.Text!=_confirm.Text){Ui.Error("A confirmação da senha não confere.");return;}var authenticated=Database.Authenticate(user.Login,_current.Text);if(authenticated is null){Ui.Error("Senha atual incorreta.");return;}Database.Execute("UPDATE users SET password_hash=@p WHERE id=@id",("@p",SecurityService.HashPassword(_newPass.Text)),("@id",user.Id));_current.Clear();_newPass.Clear();_confirm.Clear();Ui.Info("Senha alterada com sucesso.");}
    private void CreateBackup(){try{var file=Database.Backup();Ui.Info("Backup criado:\n\n"+file);}catch(Exception ex){Ui.Error("Falha ao criar backup.\n"+ex.Message);}}
    private void OpenBackup(){Directory.CreateDirectory(Database.BackupFolder);Process.Start(new ProcessStartInfo(Database.BackupFolder){UseShellExecute=true});}
}
