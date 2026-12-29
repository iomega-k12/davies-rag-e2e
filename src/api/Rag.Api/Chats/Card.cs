using System.Text.Json.Serialization;
using Rag.Api.Users;

namespace Rag.Api.Chats;

/// <summary>A result that the UI shows as a card. "kind" says which one it is.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(WeatherCard), "weather")]
[JsonDerivedType(typeof(TimeCard), "time")]
[JsonDerivedType(typeof(PreferenceCard), "preference")]
[JsonDerivedType(typeof(RecordsCard), "records")]
public abstract record Card;

public sealed record WeatherCard(string City, int Temperature, string Unit, string Condition, int Humidity, DateTimeOffset LocalTime) : Card;

public sealed record TimeCard(string City, DateTimeOffset LocalTime) : Card;

/// <param name="Value">Null if the preference was cleared.</param>
public sealed record PreferenceCard(PreferenceName Name, string? Value) : Card;

/// <summary>Rows from the customer database.</summary>
/// <param name="Source">The number of the source that they belong to.</param>
/// <param name="IsCut">There are more rows than these.</param>
public sealed record RecordsCard(int Source, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, bool IsCut) : Card;
