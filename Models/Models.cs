namespace SistemaOS.Models;

public record LookupItem(long Id, string Name)
{
    public override string ToString() => Name;
}

public record UserSession(long Id, string Name, string Login, string Role);
