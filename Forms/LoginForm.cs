using SistemaOS.Data;
using SistemaOS.Services;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _login = Ui.TextBox();
    private readonly TextBox _password = Ui.TextBox();

    public LoginForm()
    {
        Text = "Sistema OS - Login";
        StartPosition = FormStartPosition.CenterScreen;

        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        ShowIcon = true;
        Width = 550;
        Height = 500;

        MinimumSize = new Size(420, 340);

        Font = Ui.DefaultFont;
        BackColor = Color.White;

        // =========================================================
        // CAMPOS
        // =========================================================

        _login.Text = "admin";
        _login.Width = 320;
        _login.Anchor = AnchorStyles.None;

        _password.Width = 320;
        _password.UseSystemPasswordChar = true;
        _password.Anchor = AnchorStyles.None;

        // =========================================================
        // TÍTULO
        // =========================================================

        var title = new Label
        {
            Text = "Sistema de Ordens de Serviço",
            Font = Ui.TitleFont,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.None,
            Margin = new Padding(3, 0, 3, 8)
        };

        // =========================================================
        // SUBTÍTULO
        // =========================================================

        var subtitle = new Label
        {
            Text = "Acesso ao sistema",
            Font = Ui.SectionFont,
            AutoSize = true,
            ForeColor = Color.DimGray,
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.None,
            Margin = new Padding(3, 0, 3, 25)
        };

        // =========================================================
        // LABEL USUÁRIO
        // =========================================================

        var lblUsuario = Ui.Label("Usuário", true);

        lblUsuario.AutoSize = true;
        lblUsuario.Anchor = AnchorStyles.None;
        lblUsuario.TextAlign = ContentAlignment.MiddleCenter;
        lblUsuario.Margin = new Padding(3, 0, 3, 5);

        // =========================================================
        // LABEL SENHA
        // =========================================================

        var lblSenha = Ui.Label("Senha", true);

        lblSenha.AutoSize = true;
        lblSenha.Anchor = AnchorStyles.None;
        lblSenha.TextAlign = ContentAlignment.MiddleCenter;
        lblSenha.Margin = new Padding(3, 15, 3, 5);

        // =========================================================
        // BOTÃO ENTRAR
        // =========================================================

        var enter = Ui.Button(
            "Entrar",
            (_, _) => Login(),
            320
        );

        enter.Width = 320;
        enter.Height = 42;

        enter.Anchor = AnchorStyles.None;

        enter.Margin = new Padding(
            3,
            20,
            3,
            3
        );

        // =========================================================
        // PRIMEIRO ACESSO
        // =========================================================

        var firstAccess = new Label
        {
            Text = "Use a senha definida para a sua conta.",
            AutoSize = true,
            ForeColor = Color.Gray,

            TextAlign = ContentAlignment.MiddleCenter,

            Anchor = AnchorStyles.None,

            Margin = new Padding(
                3,
                16,
                3,
                3
            )
        };

        // =========================================================
        // PAINEL INTERNO
        // =========================================================

        var loginPanel = new TableLayoutPanel
        {
            AutoSize = true,

            AutoSizeMode = AutoSizeMode.GrowAndShrink,

            ColumnCount = 1,

            RowCount = 8,

            Anchor = AnchorStyles.None,

            BackColor = Color.White
        };

        loginPanel.ColumnStyles.Add(
            new ColumnStyle(
                SizeType.Absolute,
                340
            )
        );

        for (var i = 0; i < 8; i++)
        {
            loginPanel.RowStyles.Add(
                new RowStyle(SizeType.AutoSize)
            );
        }

        // =========================================================
        // ADICIONA COMPONENTES
        // =========================================================

        loginPanel.Controls.Add(
            title,
            0,
            0
        );

        loginPanel.Controls.Add(
            subtitle,
            0,
            1
        );

        loginPanel.Controls.Add(
            lblUsuario,
            0,
            2
        );

        loginPanel.Controls.Add(
            _login,
            0,
            3
        );

        loginPanel.Controls.Add(
            lblSenha,
            0,
            4
        );

        loginPanel.Controls.Add(
            _password,
            0,
            5
        );

        loginPanel.Controls.Add(
            enter,
            0,
            6
        );

        loginPanel.Controls.Add(
            firstAccess,
            0,
            7
        );

        // =========================================================
        // PAINEL EXTERNO
        // RESPONSÁVEL POR CENTRALIZAR TUDO
        // =========================================================

        var centerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,

            ColumnCount = 1,
            RowCount = 1,

            BackColor = Color.White
        };

        centerPanel.ColumnStyles.Add(
            new ColumnStyle(
                SizeType.Percent,
                100F
            )
        );

        centerPanel.RowStyles.Add(
            new RowStyle(
                SizeType.Percent,
                100F
            )
        );

        centerPanel.Controls.Add(
            loginPanel,
            0,
            0
        );

        // Esse é o ponto principal.
        // Faz o painel de login ficar no centro da célula.
        loginPanel.Anchor = AnchorStyles.None;

        Controls.Add(centerPanel);

        // Enter do teclado executa Login()
        AcceptButton = enter;

        // Começa com o cursor no usuário
        Shown += (_, _) =>
        {
            _login.Focus();
            _login.SelectAll();
        };
    }

    private void Login()
    {
        var user = Database.Authenticate(
            _login.Text,
            _password.Text
        );

        if (user is null)
        {
            Ui.Error(
                "Usuário ou senha inválidos."
            );

            _password.SelectAll();
            _password.Focus();

            return;
        }

        SessionService.CurrentUser = user;

        Hide();

        using var main = new MainForm();

        main.ShowDialog();

        Close();
    }
}
