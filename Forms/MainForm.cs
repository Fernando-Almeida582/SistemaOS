using SistemaOS.Data;
using SistemaOS.Services;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(245, 247, 250) };
    private readonly Label _sectionTitle = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 14F), ForeColor = Color.FromArgb(30, 41, 59) };

    public MainForm()
    {
        Text = "Sistema de Ordens de Serviço";
        WindowState = FormWindowState.Maximized;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ShowIcon = true;
        MinimumSize = new Size(1100, 700);
        Font = Ui.DefaultFont;

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Color.FromArgb(30, 41, 59) };
        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(24, 18, 20, 10) };
        header.Controls.Add(_sectionTitle);

        var brand = new Label
        {
            Text = "SISTEMA OS",
            Dock = DockStyle.Top,
            Height = 80,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 18F)
        };

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 8, 0, 0)
        };

        AddMenu(menu, "Dashboard", () => ShowPage("Dashboard", new DashboardControl()));
        AddMenu(menu, "Ordens de Serviço", () => ShowPage("Ordens de Serviço", new WorkOrdersControl()));
        AddMenu(menu, "Clientes", () => ShowPage("Clientes", new ClientsControl()));
        AddMenu(menu, "Equipamentos", () => ShowPage("Equipamentos", new EquipmentControl()));
        AddMenu(menu, "Técnicos", () => ShowPage("Técnicos", new TechniciansControl()));
        if (SessionService.CurrentUser?.Role == "Administrador")
        {
            AddMenu(menu, "Usuários", () => ShowPage("Usuários", new UsersControl()));
            AddMenu(menu, "Configurações", () => ShowPage("Configurações", new SettingsControl()));
        }
        else
        {
            AddMenu(menu, "Minha senha", () => ShowPage("Minha senha", new SettingsControl(false)));
        }

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 112 };
        var user = new Label
        {
            Dock = DockStyle.Fill,
            Text = SessionService.CurrentUser is null ? "" : $"  {SessionService.CurrentUser.Name}\n  {SessionService.CurrentUser.Role}",
            ForeColor = Color.Gainsboro,
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var backup = new Button
        {
            Dock = DockStyle.Top,
            Height = 44,
            Text = "Fazer backup agora",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(51, 65, 85),
            FlatAppearance = { BorderSize = 0 }
        };
        backup.Click += (_, _) => DoBackup();
        footer.Controls.Add(user);
        footer.Controls.Add(backup);

        sidebar.Controls.Add(menu);
        sidebar.Controls.Add(footer);
        sidebar.Controls.Add(brand);

        Controls.Add(_content);
        Controls.Add(header);
        Controls.Add(sidebar);
        ShowPage("Dashboard", new DashboardControl());

        FormClosing += (_, _) => AutoBackup();
    }

    private static void AddMenu(FlowLayoutPanel menu, string text, Action action)
    {
        var b = new Button
        {
            Text = text,
            Width = 214,
            Height = 48,
            Margin = new Padding(0),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(30, 41, 59),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 0, 0),
            Font = new Font("Segoe UI", 10F),
            FlatAppearance = { BorderSize = 0, MouseOverBackColor = Color.FromArgb(51, 65, 85) }
        };
        b.Click += (_, _) => action();
        menu.Controls.Add(b);
    }

    private void ShowPage(string title, Control page)
    {
        _sectionTitle.Text = title;
        _content.Controls.Clear();
        page.Dock = DockStyle.Fill;
        _content.Controls.Add(page);
    }

    private void DoBackup()
    {
        try
        {
            var file = Database.Backup();
            Ui.Info($"Backup criado com sucesso:\n\n{file}");
        }
        catch (Exception ex) { Ui.Error("Não foi possível criar o backup.\n" + ex.Message); }
    }

    private static void AutoBackup()
    {
        try
        {
            Database.Backup();
            foreach (var file in Directory.GetFiles(Database.BackupFolder, "sistema_os_*.db"))
                if (File.GetCreationTime(file) < DateTime.Now.AddDays(-30)) File.Delete(file);
        }
        catch { /* o encerramento do sistema não deve ser bloqueado por falha de backup */ }
    }
}
