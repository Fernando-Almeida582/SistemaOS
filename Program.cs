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
        var legacyHash = Database.GetLegacyAdministratorHash();
        if (legacyHash is not null || Database.NeedsFirstAdministrator())
        {
            using var setup = new AdministratorSetupForm();
            if (setup.ShowDialog() != DialogResult.OK) return;
            Database.SetFirstAdministratorPassword(setup.Password, legacyHash);
        }

        Application.Run(new LoginForm());
    }
}
