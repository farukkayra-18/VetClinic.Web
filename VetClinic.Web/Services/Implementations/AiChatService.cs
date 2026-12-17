using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using VetClinic.Web.Models.ViewModels;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Services.Implementations;

public class AiChatService : IAiChatService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;

    public AiChatService(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    public async Task<AiChatResponseViewModel> SendMessageAsync(
        AiChatRequestViewModel request,
        string mcpEndpoint,
        string? authCookieHeader,
        CancellationToken ct = default)
    {
        var apiKey = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Gemini API anahtarı bulunamadı. Manage User Secrets içine Gemini:ApiKey ekleyin.");

        var model = _config["Gemini:Model"] ?? "gemini-3.5-flash-lite";
        var usedTools = new List<string>();

        // 1. Kendi /mcp sunucumuza gerçek MCP Client ile bağlan
        var headers = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(authCookieHeader))
            headers["Cookie"] = authCookieHeader;

        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(mcpEndpoint),
            AdditionalHeaders = headers
        });

        await using var mcpClient = await McpClient.CreateAsync(transport, cancellationToken: ct);
        var mcpTools = await mcpClient.ListToolsAsync(cancellationToken: ct);

        // 2. MCP araç şemalarını Gemini functionDeclarations formatına çevir
        var functionDeclarations = new JsonArray();
        foreach (var tool in mcpTools)
        {
            var decl = new JsonObject
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description ?? string.Empty
            };

            if (tool.JsonSchema.ValueKind == JsonValueKind.Object)
                decl["parameters"] = CleanSchemaForGemini(tool.JsonSchema);

            functionDeclarations.Add(decl);
        }

        // 3. Sohbet geçmişini Gemini contents formatına hazırla
        var contents = new JsonArray();
        foreach (var turn in request.History.TakeLast(12))
        {
            if (string.IsNullOrWhiteSpace(turn.Text)) continue;
            contents.Add(new JsonObject
            {
                ["role"] = turn.Role == "model" ? "model" : "user",
                ["parts"] = new JsonArray { new JsonObject { ["text"] = turn.Text } }
            });
        }

        contents.Add(new JsonObject
        {
            ["role"] = "user",
            ["parts"] = new JsonArray { new JsonObject { ["text"] = request.Message } }
        });

        var systemText =
            $"Sen PatiVet Veteriner Kliniği'nin yapay zeka asistanısın. Bugünün tarihi: {DateTime.Today:yyyy-MM-dd}. " +
            "Kullanıcıya her zaman nazik, kısa ve anlaşılır Türkçe ile yanıt ver. " +
            "Aşı takvimi, uygun randevu saatleri veya randevu oluşturma sorularında mutlaka sana verilen MCP araçlarını kullan. " +
            "Randevu oluşturmadan önce eksik bilgi (hayvan adı, hizmet, hekim, tarih/saat) varsa kullanıcıya sor.";

        var http = _httpClientFactory.CreateClient();
        var geminiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";

        // 4. Gemini <-> MCP araç çağırma döngüsü (en fazla 5 adım)
        for (int step = 0; step < 5; step++)
        {
            var payload = new JsonObject
            {
                ["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray { new JsonObject { ["text"] = systemText } }
                },
                ["contents"] = JsonNode.Parse(contents.ToJsonString()),
                ["tools"] = new JsonArray
                {
                    new JsonObject { ["functionDeclarations"] = JsonNode.Parse(functionDeclarations.ToJsonString()) }
                }
            };

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, geminiUrl);
            httpReq.Headers.Add("x-goog-api-key", apiKey);
            httpReq.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");

            using var httpRes = await http.SendAsync(httpReq, ct);
            var rawJson = await httpRes.Content.ReadAsStringAsync(ct);

            if (!httpRes.IsSuccessStatusCode)
                throw new InvalidOperationException($"Gemini API hatası ({(int)httpRes.StatusCode}): {rawJson}");

            var doc = JsonNode.Parse(rawJson);
            var modelContent = doc?["candidates"]?[0]?["content"]?.AsObject();
            var parts = modelContent?["parts"]?.AsArray();

            if (modelContent is null || parts is null || parts.Count == 0)
                return new AiChatResponseViewModel { Reply = "Yanıt üretilemedi, lütfen tekrar deneyin.", UsedTools = usedTools };

            // Gemini bir veya daha fazla MCP aracı çağırmak istiyor mu?
            var functionCalls = parts
                .Where(p => p?["functionCall"] is not null)
                .Select(p => p!["functionCall"]!.AsObject())
                .ToList();

            if (functionCalls.Count == 0)
            {
                var finalText = string.Join("\n", parts
                    .Select(p => p?["text"]?.GetValue<string>())
                    .Where(t => !string.IsNullOrWhiteSpace(t)));

                return new AiChatResponseViewModel
                {
                    Reply = string.IsNullOrWhiteSpace(finalText) ? "İşlem tamamlandı." : finalText,
                    UsedTools = usedTools.Distinct().ToList()
                };
            }

            // Modelin yanıtını olduğu gibi geçmişe ekle (Gemini 3+ thoughtSignature korunur)
            contents.Add(JsonNode.Parse(modelContent.ToJsonString()));

            var responseParts = new JsonArray();
            foreach (var fc in functionCalls)
            {
                var toolName = fc["name"]?.GetValue<string>() ?? string.Empty;
                usedTools.Add(toolName);

                var argsDict = new Dictionary<string, object?>();
                if (fc["args"] is JsonObject argsObj)
                {
                    foreach (var kv in argsObj)
                        argsDict[kv.Key] = ConvertJsonNode(kv.Value);
                }

                var toolResult = await mcpClient.CallToolAsync(toolName, argsDict, cancellationToken: ct);
                var resultText = string.Join("\n", toolResult.Content
                    .OfType<TextContentBlock>()
                    .Select(b => b.Text));

                if (string.IsNullOrWhiteSpace(resultText))
                    resultText = JsonSerializer.Serialize(toolResult.Content);

                responseParts.Add(new JsonObject
                {
                    ["functionResponse"] = new JsonObject
                    {
                        ["name"] = toolName,
                        ["response"] = new JsonObject { ["result"] = resultText }
                    }
                });
            }

            contents.Add(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = responseParts
            });
        }

        return new AiChatResponseViewModel
        {
            Reply = "İşlem çok fazla adım gerektirdi, lütfen isteğinizi daha net yazın.",
            UsedTools = usedTools.Distinct().ToList()
        };
    }

    // Gemini'nin kabul etmediği JSON Schema alanlarını temizler
    private static JsonObject CleanSchemaForGemini(JsonElement element)
    {
        var obj = new JsonObject();

        foreach (var prop in element.EnumerateObject())
        {
            if (prop.Name is "$schema" or "additionalProperties" or "$defs" or "default" or "title")
                continue;

            if (prop.Name == "type" && prop.Value.ValueKind == JsonValueKind.Array)
            {
                var types = prop.Value.EnumerateArray().Select(e => e.GetString()).Where(s => s != null).ToList();
                var nonNull = types.FirstOrDefault(t => t != "null") ?? "string";
                obj["type"] = nonNull;
                if (types.Contains("null"))
                    obj["nullable"] = true;
                continue;
            }

            if (prop.Name == "properties" && prop.Value.ValueKind == JsonValueKind.Object)
            {
                var propsObj = new JsonObject();
                foreach (var p in prop.Value.EnumerateObject())
                    propsObj[p.Name] = CleanSchemaForGemini(p.Value);
                obj["properties"] = propsObj;
                continue;
            }

            if (prop.Name == "items" && prop.Value.ValueKind == JsonValueKind.Object)
            {
                obj["items"] = CleanSchemaForGemini(prop.Value);
                continue;
            }

            obj[prop.Name] = JsonNode.Parse(prop.Value.GetRawText());
        }

        if (!obj.ContainsKey("type"))
            obj["type"] = "object";

        return obj;
    }

    private static object? ConvertJsonNode(JsonNode? node)
    {
        if (node is null) return null;
        if (node is JsonValue val)
        {
            if (val.TryGetValue<int>(out var i)) return i;
            if (val.TryGetValue<long>(out var l)) return l;
            if (val.TryGetValue<double>(out var d)) return d;
            if (val.TryGetValue<bool>(out var b)) return b;
            if (val.TryGetValue<string>(out var s)) return s;
        }
        return JsonSerializer.Deserialize<object>(node.ToJsonString());
    }
}