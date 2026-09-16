using System.Data;

namespace SistemaOS.Utils;

public static class Ui
{
    public static readonly Font DefaultFont = new("Segoe UI", 10F);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 20F);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 12F);

    public static Button Button(string text, EventHandler? click = null, int width = 120)
    {
        var b = new Button
        {
            Text = text,
            Width = width,
            Height = 36,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(6),
            Font = DefaultFont
        };
        if (click != null) b.Click += click;
        return b;
    }

    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window,
            BorderStyle = BorderStyle.Fixed3D,
            Font = DefaultFont,
            RowHeadersVisible = false,
            AutoGenerateColumns = false
        };
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F);
        g.DataError += (_, e) =>
        {
            // Evita que erros de formatação do WinForms exibam a caixa padrão de exceção.
            // As grades deste sistema usam apenas colunas de texto criadas em BindTable.
            e.ThrowException = false;
        };
        return g;
    }

    public static void BindTable(DataGridView grid, DataTable table, params string[] hiddenColumns)
    {
        var hidden = new HashSet<string>(hiddenColumns, StringComparer.OrdinalIgnoreCase);

        grid.SuspendLayout();
        try
        {
            grid.DataSource = null;
            grid.AutoGenerateColumns = false;
            grid.Columns.Clear();

            foreach (DataColumn column in table.Columns)
            {
                var gridColumn = new DataGridViewTextBoxColumn
                {
                    Name = column.ColumnName,
                    HeaderText = column.ColumnName,
                    DataPropertyName = column.ColumnName,
                    ReadOnly = true,
                    Visible = !hidden.Contains(column.ColumnName),
                    SortMode = DataGridViewColumnSortMode.Automatic,
                    DefaultCellStyle = new DataGridViewCellStyle
                    {
                        NullValue = string.Empty
                    }
                };

                grid.Columns.Add(gridColumn);
            }

            grid.DataSource = table;
        }
        finally
        {
            grid.ResumeLayout();
        }
    }

    public static Label Label(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Font = bold ? new Font("Segoe UI Semibold", 10F) : DefaultFont,
        Margin = new Padding(3, 8, 3, 3)
    };

    public static TextBox TextBox(bool multiline = false)
    {
        return new TextBox
        {
            Font = DefaultFont,
            Width = 320,
            Multiline = multiline,
            Height = multiline ? 90 : 30,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
        };
    }

    public static void Error(string text) => MessageBox.Show(text, "Sistema OS", MessageBoxButtons.OK, MessageBoxIcon.Error);
    public static void Info(string text) => MessageBox.Show(text, "Sistema OS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static bool Confirm(string text) => MessageBox.Show(text, "Sistema OS", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
