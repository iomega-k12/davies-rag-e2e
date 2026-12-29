namespace Rag.Api.Data;

/// <summary>A row of dbo.Preferences. Null means "not set".</summary>
internal sealed class PreferenceRow
{
    public required string UserId { get; init; }
    public string? DisplayName { get; set; }
    public string? HomeCity { get; set; }
    public string? TemperatureUnit { get; set; }
    public string? ResponseStyle { get; set; }
    public string? Languages { get; set; }
    public string? Food { get; set; }
    public string? Travel { get; set; }
    public string? Stay { get; set; }
}
