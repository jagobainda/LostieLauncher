namespace LostieLauncher.Models;

public class SpecialVersionConfig
{
    public string Sha256 { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public Guid JuegoPrincipal { get; init; }
    public string Version { get; init; } = string.Empty;
    public string Archivo { get; init; } = string.Empty;
}
