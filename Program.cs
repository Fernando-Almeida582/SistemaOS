using SistemaOS.Data;
using SistemaOS.Forms;

namespace SistemaOS;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Database.Initialize();
        Application.Run(new LoginForm());
    }
}
