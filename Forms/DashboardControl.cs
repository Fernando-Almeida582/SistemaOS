using SistemaOS.Data;
using SistemaOS.Utils;

namespace SistemaOS.Forms;

public sealed class DashboardControl : UserControl
{
    private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 135, Padding = new Padding(12), WrapContents = false };
    private readonly DataGridView _grid = Ui.Grid();

    public DashboardControl()
    {
        Padding = new Padding(18);
        var title = new Label { Text = "Visão geral", Font = Ui.TitleFont, AutoSize = true, Dock = DockStyle.Top, Height = 42 };
        var latest = new Label { Text = "Ordens recentes", Font = Ui.SectionFont, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 8, 0, 8), Height = 40 };
        Controls.Add(_grid);
        Controls.Add(latest);
        Controls.Add(_cards);
        Controls.Add(title);
        LoadData();
    }

    private void LoadData()
    {
        _cards.Controls.Clear();
        AddCard("OS abertas", Database.ScalarLong("SELECT COUNT(*) FROM work_orders WHERE status='Aberta'").ToString());
        AddCard("Em andamento", Database.ScalarLong("SELECT COUNT(*) FROM work_orders WHERE status='Em andamento'").ToString());
        AddCard("Aguardando", Database.ScalarLong("SELECT COUNT(*) FROM work_orders WHERE status LIKE 'Aguardando%'").ToString());
        AddCard("Finalizadas no mês", Database.ScalarLong("SELECT COUNT(*) FROM work_orders WHERE status='Finalizada' AND substr(finished_at,1,7)=@m", ("@m", DateTime.Now.ToString("yyyy-MM"))).ToString());
        AddCard("Total no mês", "R$ " + Convert.ToDecimal(Database.Scalar("SELECT COALESCE(SUM(total_value),0) FROM work_orders WHERE status='Finalizada' AND substr(finished_at,1,7)=@m", ("@m", DateTime.Now.ToString("yyyy-MM"))) ?? 0).ToString("N2"));

        var table = Database.Query(@"
SELECT w.id AS Id, w.number AS [OS], c.name AS Cliente,
       COALESCE(t.name,'') AS Técnico, w.status AS Status,
       replace(substr(w.opened_at,1,16),'T',' ') AS Abertura,
       printf('R$ %.2f', w.total_value) AS Total
FROM work_orders w
JOIN clients c ON c.id=w.client_id
LEFT JOIN technicians t ON t.id=w.technician_id
ORDER BY w.id DESC LIMIT 15");
        Ui.BindTable(_grid, table, "Id");
    }

    private void AddCard(string title, string value)
    {
        var p = new Panel { Width = 190, Height = 92, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(14) };
        var l1 = new Label { Text = title, Dock = DockStyle.Top, Height = 25, ForeColor = Color.DimGray };
        var l2 = new Label { Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 20F), ForeColor = Color.FromArgb(30, 41, 59) };
        p.Controls.Add(l2);
        p.Controls.Add(l1);
        _cards.Controls.Add(p);
    }
}
