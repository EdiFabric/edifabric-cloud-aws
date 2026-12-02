using System.Text;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using EdiFabric.Api.AWS.DotNet;
using EdiFabric.Api.DotNet;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.Json.JsonSerializer))]

/// <summary>
/// One Lambda for every operation of EdiNation InHouse: POST /{standard}/{operation}, where standard is x12, edifact, hl7,
/// ncpdp or vda, and operation is read, write, validate or ack (x12 and edifact). The query parameters and the JSON are
/// the same as EdiNation's, so a client only changes the URL.
/// </summary>
public class EdiFunctions
{
    static EdiFunctions()
    {
        if (string.IsNullOrEmpty(Configuration.ApiKey))
            throw new Exception("No ApiKey configuration.");

        //  The template class libraries in the templates folder, if there are any, then the template packages, and the license.
        var templates = string.IsNullOrWhiteSpace(Configuration.TemplatesPath)
            ? Path.Combine(AppContext.BaseDirectory, "templates")
            : Configuration.TemplatesPath;
        EdiServices.Init(Configuration.ApiKey, templates);
    }

    public async Task<APIGatewayProxyResponse> HandleAsync(APIGatewayProxyRequest request, ILambdaContext context)
    {
        string? standard = null;
        string? operation = null;
        request.PathParameters?.TryGetValue("standard", out standard);
        request.PathParameters?.TryGetValue("operation", out operation);

        // The body arrives as a string, base64 when API Gateway treats the media type as binary.
        var body = request.Body == null
            ? Array.Empty<byte>()
            : request.IsBase64Encoded ? Convert.FromBase64String(request.Body) : Encoding.UTF8.GetBytes(request.Body);

        using var input = new MemoryStream(body);
        var query = request.QueryStringParameters?.Select(p => new KeyValuePair<string, string?>(p.Key, p.Value));
        var response = await EdiServices.RunAsync(standard, operation, input, query);

        if (response.StatusCode >= 400)
            context.Logger.LogError($"{standard}/{operation}: {response.StatusCode} {Encoding.UTF8.GetString(response.Body)}");

        return new APIGatewayProxyResponse
        {
            StatusCode = response.StatusCode,
            Body = Decode(response),
            Headers = new Dictionary<string, string> { { "Content-Type", response.ContentType } },
        };
    }

    // The EDI of write is in the charSet of the request; JSON is UTF-8.
    private static string Decode(EdiResponse response)
    {
        var charSet = response.ContentType.Split("charset=", 2, StringSplitOptions.TrimEntries).ElementAtOrDefault(1);
        try
        {
            return string.IsNullOrEmpty(charSet) ? Encoding.UTF8.GetString(response.Body) : Encoding.GetEncoding(charSet).GetString(response.Body);
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8.GetString(response.Body);
        }
    }
}
