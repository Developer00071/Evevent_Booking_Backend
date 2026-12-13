using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text;

namespace Infrastructure.Email;

/// <summary>
/// Renders HTML email templates embedded in the assembly (Email/Templates/*.html).
/// Every value is HTML-encoded, so user input (names, event titles) cannot inject markup;
/// only fragments built by the code itself are inserted as raw HTML.
/// </summary>
public sealed class EmailTemplateRenderer
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    public string Render(string templateName, string subject, string preheader,
        IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? rawHtml = null)
    {
        var content = Fill(Load(templateName), values, rawHtml);
        return Fill(Load("Layout"),
            new Dictionary<string, string> { ["Subject"] = subject, ["Preheader"] = preheader },
            new Dictionary<string, string> { ["Content"] = content });
    }

    public static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string Fill(string template, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? rawHtml)
    {
        var builder = new StringBuilder(template);
        foreach (var (key, value) in values)
        {
            builder.Replace("{{" + key + "}}", Encode(value));
        }
        if (rawHtml is not null)
        {
            foreach (var (key, value) in rawHtml)
            {
                builder.Replace("{{" + key + "}}", value);
            }
        }

        return builder.ToString();
    }

    private static string Load(string name) => Cache.GetOrAdd(name, static templateName =>
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames()
            .SingleOrDefault(resourceName => resourceName.EndsWith($".Email.Templates.{templateName}.html", StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Email template '{templateName}' is not embedded.");
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    });
}
