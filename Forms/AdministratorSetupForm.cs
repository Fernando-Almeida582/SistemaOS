using SistemaOS.Services;

namespace SistemaOS.Forms;

internal sealed class AdministratorSetupForm : Form
{
    private readonly TextBox _password = new() { UseSystemPasswordChar = true, Dock = DockStyle.Top };
    private readonly TextBox _confirmation = new() { UseSystemPasswordChar = true, Dock = DockStyle.Top };

    internal string Password => _password.Text;

    internal AdministratorSetupForm()
    {
        Text = "Configurar administrador";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(480, 255);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1 };
        fields.Controls.Add(new Label { AutoSize = true, Text = "Defina a senha da conta local admin." });
        fields.Controls.Add(new Label { AutoSize = true, Text = $"Nova senha (pelo menos {SecurityService.MinimumPasswordLength} caracteres)" });
        fields.Controls.Add(_password);
        fields.Controls.Add(new Label { AutoSize = true, Text = "Confirme a senha" });
        fields.Controls.Add(_confirmation);

        var actions = new FlowLayoutPanel { AutoSize = true };
        var save = new Button { AutoSize = true, Text = "Salvar" };
        var cancel = new Button { AutoSize = true, Text = "Cancelar", DialogResult = DialogResult.Cancel };
        save.Click += (_, _) =>
        {
            if (Password.Length < SecurityService.MinimumPasswordLength || Password != _confirmation.Text)
            {
                MessageBox.Show(this, "Confira o tamanho mínimo e se as senhas são iguais.", Text);
                return;
            }
            DialogResult = DialogResult.OK;
        };
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        fields.Controls.Add(actions);
        Controls.Add(fields);
        AcceptButton = save;
        CancelButton = cancel;
    }
}
