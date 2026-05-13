using System;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Xml.Linq;
using System.Collections.Generic;

public interface INewApi
{
    string ProcessRequest(string jsonRequest);
}

public class LegacyLibrary
{
    public string ProcessXml(string xmlData)
    {
        XElement request = XElement.Parse(xmlData);

        string name = request.Element("name")?.Value ?? "Unknown";
        string amount = request.Element("amount")?.Value ?? "0";
        int qty = int.Parse(amount);

        XElement response = new XElement("response",
            new XElement("status", "success"),
            new XElement("message", $"Обработано: {name}"),
            new XElement("result", qty * 2),
            new XElement("processedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
        );

        return response.ToString();
    }
}

public class LegacyApiAdapter : INewApi
{
    private readonly LegacyLibrary _legacy;

    public LegacyApiAdapter(LegacyLibrary legacy)
    {
        _legacy = legacy ?? throw new ArgumentNullException(nameof(legacy));
    }

    public string ProcessRequest(string jsonRequest)
    {
        try
        {
            string xmlRequest = ConvertJsonToXml(jsonRequest);
            string xmlResponse = _legacy.ProcessXml(xmlRequest);
            string jsonResponse = ConvertXmlToJson(xmlResponse);
            return jsonResponse;
        }
        catch (JsonException ex)
        {
            return BuildErrorJson("Ошибка разбора JSON", ex.Message);
        }
        catch (System.Xml.XmlException ex)
        {
            return BuildErrorJson("Ошибка разбора XML", ex.Message);
        }
        catch (FormatException ex)
        {
            return BuildErrorJson("Ошибка формата данных", ex.Message);
        }
        catch (Exception ex)
        {
            return BuildErrorJson("Неизвестная ошибка", ex.Message);
        }
    }

    private static string ConvertJsonToXml(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        XElement root = new XElement("request");

        foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
        {
            root.Add(new XElement(prop.Name, prop.Value.ToString()));
        }

        return root.ToString();
    }

    private static string ConvertXmlToJson(string xml)
    {
        XElement element = XElement.Parse(xml);
        var dict = new Dictionary<string, string>();

        foreach (XElement child in element.Elements())
        {
            dict[child.Name.LocalName] = child.Value;
        }

        return JsonSerializer.Serialize(dict,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
    }

    private static string BuildErrorJson(string error, string details)
    {
        return JsonSerializer.Serialize(
            new { error, details },
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
    }
}

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Запуск программы...\n");

        LegacyLibrary legacy = new LegacyLibrary();
        INewApi api = new LegacyApiAdapter(legacy);

        Console.WriteLine("Отправляю первый запрос:");

        string jsonRequest = JsonSerializer.Serialize(
            new { name = "ProductA", amount = 10 },
            new JsonSerializerOptions { WriteIndented = true });

        Console.WriteLine(jsonRequest);

        string jsonResponse = api.ProcessRequest(jsonRequest);
        Console.WriteLine("Ответ получен:");
        Console.WriteLine(jsonResponse);

        Console.WriteLine("Отправляю второй запрос:");

        string jsonRequest2 = JsonSerializer.Serialize(
            new { name = "ServiceB", amount = 7 },
            new JsonSerializerOptions { WriteIndented = true });

        Console.WriteLine(jsonRequest2);

        string jsonResponse2 = api.ProcessRequest(jsonRequest2);
        Console.WriteLine("Ответ получен:");
        Console.WriteLine(jsonResponse2);

        Console.WriteLine("Проверяю обработку ошибок, передаю неверный JSON:");

        string badRequest = "{ неверный json }";
        Console.WriteLine($"Входные данные: {badRequest}");

        string errorResponse = api.ProcessRequest(badRequest);
        Console.WriteLine("Ответ:");
        Console.WriteLine(errorResponse);

        Console.WriteLine("\nПрограмма завершена.");
    }
}