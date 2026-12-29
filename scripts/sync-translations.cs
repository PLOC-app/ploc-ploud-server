#:property PublishAot=false

using System.Text.Encodings.Web;
using System.Text.Json;

const string Url = "https://api.PLOC.co/v1/ploud/translations/";
string[] languages = ["fr", "en", "es", "de", "it", "pt"];

string scripts = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
string output = Path.GetFullPath(Path.Combine(scripts, "..", "Ploc.Ploud.Api", "Resources", "Translations"));

try
{
    using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    using JsonDocument response = JsonDocument.Parse(await client.GetStringAsync(Url));

    Dictionary<string, JsonElement> translations = Read(response.RootElement);

    Directory.CreateDirectory(output);
    await Save(translations);

    foreach ((string language, JsonElement texts) in translations)
    {
        Console.WriteLine($"{language}: {texts.EnumerateObject().Count()} texts");
    }

    Console.WriteLine($"Translations saved in {output}");
    return 0;
}
catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Translations not synchronized: {exception.Message}");
    return 1;
}

Dictionary<string, JsonElement> Read(JsonElement root)
{
    if (root.ValueKind != JsonValueKind.Object
        || !root.TryGetProperty("Status", out JsonElement status)
        || status.ValueKind != JsonValueKind.String
        || status.GetString() != "Success"
        || !root.TryGetProperty("Translations", out JsonElement all)
        || all.ValueKind != JsonValueKind.Object)
    {
        throw new InvalidDataException("unexpected response from PLOC");
    }

    Dictionary<string, JsonElement> translations = new Dictionary<string, JsonElement>();
    HashSet<string>? expectedKeys = null;

    foreach (string language in languages)
    {
        if (!all.TryGetProperty(language, out JsonElement texts)
            || texts.ValueKind != JsonValueKind.Object
            || !texts.EnumerateObject().Any()
            || texts.EnumerateObject().Any(text => text.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(text.Value.GetString())))
        {
            throw new InvalidDataException($"missing or empty texts for '{language}'");
        }

        HashSet<string> keys = texts.EnumerateObject().Select(text => text.Name).ToHashSet();
        expectedKeys ??= keys;

        if (!expectedKeys.SetEquals(keys))
        {
            throw new InvalidDataException($"'{language}' and '{languages[0]}' do not have the same keys");
        }

        translations.Add(language, texts);
    }

    return translations;
}

async Task Save(Dictionary<string, JsonElement> translations)
{
    try
    {
        foreach ((string language, JsonElement texts) in translations)
        {
            await File.WriteAllBytesAsync(TemporaryPath(language), Format(texts));
        }

        foreach (string language in translations.Keys)
        {
            File.Move(TemporaryPath(language), Path.Combine(output, $"{language}.json"), overwrite: true);
        }
    }
    finally
    {
        foreach (string language in translations.Keys)
        {
            File.Delete(TemporaryPath(language));
        }
    }
}

string TemporaryPath(string language)
{
    return Path.Combine(output, $"{language}.json.tmp");
}

byte[] Format(JsonElement texts)
{
    using MemoryStream stream = new MemoryStream();

    using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
    {
        texts.WriteTo(writer);
    }

    return stream.ToArray();
}
