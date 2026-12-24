using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CountryDocumentSubmission.Tests;

public static class JsonExtensions
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadAsAsync<T>(this HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(Options);
        Assert.NotNull(value);
        return value;
    }
}
