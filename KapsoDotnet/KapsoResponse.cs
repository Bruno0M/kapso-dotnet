using System.Text.Json.Serialization;

namespace KapsoDotnet;

/// <summary>
/// Envelope used by the Platform API, which wraps every payload in <c>data</c>. The WhatsApp API
/// returns Meta's shapes unwrapped, so it does not use this type.
/// </summary>
/// <typeparam name="T">Payload type carried in <c>data</c>.</typeparam>
/// <param name="Data">The payload.</param>
/// <param name="Meta">Pagination metadata, present on list endpoints.</param>
public sealed record KapsoResponse<T>(
    [property: JsonPropertyName("data")] T Data,
    [property: JsonPropertyName("meta")] KapsoResponseMeta? Meta = null);

/// <summary>
/// Pagination metadata returned alongside list results.
/// </summary>
/// <param name="CurrentPage">1-based index of the page returned.</param>
/// <param name="TotalPages">Number of pages available.</param>
/// <param name="TotalCount">Number of records across all pages.</param>
public sealed record KapsoResponseMeta(
    [property: JsonPropertyName("current_page")] int? CurrentPage,
    [property: JsonPropertyName("total_pages")] int? TotalPages,
    [property: JsonPropertyName("total_count")] int? TotalCount)
{
    /// <summary>
    /// Alias of <see cref="CurrentPage"/>: Kapso's documentation uses both <c>page</c> and
    /// <c>current_page</c>, so either one is read.
    /// </summary>
    [JsonPropertyName("page")]
    public int? Page
    {
        get => CurrentPage;
        init => CurrentPage = value ?? CurrentPage;
    }
}
