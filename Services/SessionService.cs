using SistemaOS.Models;

namespace SistemaOS.Services;

public static class SessionService
{
    public static UserSession? CurrentUser { get; set; }
}
