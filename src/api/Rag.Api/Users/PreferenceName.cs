using System.Text.Json.Serialization;

namespace Rag.Api.Users;

[JsonConverter(typeof(JsonStringEnumConverter<PreferenceName>))]
public enum PreferenceName
{
    DisplayName,
    HomeCity,
    TemperatureUnit,
    ResponseStyle,
    Languages,
    Food,
    Travel,
    Stay,
}
