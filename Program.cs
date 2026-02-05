using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;

public class IpInfoResponse
{
    [JsonProperty("ip")] public string? Ip { get; set; }
    [JsonProperty("city")] public string? City { get; set; }
    [JsonProperty("region")] public string? Region { get; set; }
    [JsonProperty("country")] public string? Country { get; set; }
    [JsonProperty("org")] public string? Org { get; set; }
}

public class IpData
{
    public string Ip { get; set; } = "";
    public string Country { get; set; } = "";
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? Org { get; set; }
}

class Program
{
    private static readonly HttpClient http = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    static async Task Main(string[] args)
    {
        string filePath = args.Length > 0 ? args[0] : "IPs.txt";

        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Файл не найден: {filePath}");
            return;
        }

        var ips = File.ReadAllLines(filePath)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .Distinct()
            .ToList();

        if (ips.Count == 0)
        {
            Console.WriteLine("В файле нет IP адресов.");
            return;
        }

        var tasks = ips.Select(GetIpDataSafe).ToArray();
        var results = await Task.WhenAll(tasks);

        var data = results
            .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Country))
            .Select(x => x!) 
            .ToList();

        if (data.Count == 0)
        {
            Console.WriteLine("Не удалось получить данные по IP.");
            return;
        }

        Console.WriteLine("Страны и количество IP:");
        var byCountry = data
            .GroupBy(x => x.Country) 
            .Select(g => new { Country = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Country)
            .ToList();

        foreach (var row in byCountry)
            Console.WriteLine($"{row.Country}: {row.Count}");

        var top = byCountry.First();
        Console.WriteLine();
        Console.WriteLine($"Страна с максимумом IP: {top.Country}");
        Console.WriteLine("Города:");

        var cities = data
            .Where(x => x.Country == top.Country)
            .Select(x => x.City)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!) 
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        if (cities.Count == 0)
            Console.WriteLine("(нет данных)");
        else
            Console.WriteLine(string.Join(", ", cities));
    }

    static async Task<IpData?> GetIpDataSafe(string ip)
    {
        try
        {
            return await GetIpData(ip);
        }
        catch
        {
            return null;
        }
    }

    static async Task<IpData?> GetIpData(string ip)
    {
        var url = $"https://ipinfo.io/{ip}/json";
        var json = await http.GetStringAsync(url);

        var dto = JsonConvert.DeserializeObject<IpInfoResponse>(json);
        if (dto == null) return null;

        if (string.IsNullOrWhiteSpace(dto.Country)) return null;

        return new IpData
        {
            Ip = dto.Ip ?? ip,
            Country = dto.Country,
            City = dto.City,
            Region = dto.Region,
            Org = dto.Org
        };
    }
}
