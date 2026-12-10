using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace MyHttpServer;

internal class Server
{
    private const int _PORT = 8082;
    private const string _HOST = "localhost";

    private record Car(string Brand, string Model, int Year, string Price, string Image, string Description);

    private static readonly Dictionary<string, Car> _cars = new()
    {
        ["1"] = new Car("BMW", "M5 Competition", 2024, "$115,000", "/images/bmw.png", "Потужний спортивний седан із двигуном V8 Twin-Turbo."),
        ["2"] = new Car("Mercedes-Benz", "AMG GT", 2024, "$135,000", "/images/mercedes.png", "Розкішне спортивне купе з бездоганною керованістю."),
        ["3"] = new Car("Tesla", "Model S Plaid", 2024, "$95,000", "/images/tesla.png", "Електричний ліфтбек із розгоном до 100 км/год за 2.1 секунди.")
    };

    static async Task Main(string[] args)
    {
        try
        {
            HttpListener server = new HttpListener();
            server.Prefixes.Add($"http://{_HOST}:{_PORT}/");
            server.Start();
            Console.WriteLine($"Server has been started on port {_PORT}");

            string wwwRoot = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "www");

            while (true)
            {
                HttpListenerContext ctx = await server.GetContextAsync();
                HttpListenerRequest request = ctx.Request;
                HttpListenerResponse response = ctx.Response;

                if (request.HttpMethod == "GET" && request.Url != null)
                {
                    string path = request.Url.AbsolutePath.Trim('/');
                    string? id = request.QueryString["id"];

                    // Якщо запит на головну сторінку і передано параметр ?id=...
                    if (string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(id))
                    {
                        if (_cars.TryGetValue(id, out Car? car))
                        {
                            string html = BuildCarPageHtml(car);
                            byte[] buffer = Encoding.UTF8.GetBytes(html);
                            response.ContentLength64 = buffer.Length;
                            response.ContentType = "text/html; charset=utf-8";
                            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                        }
                        else
                        {
                            response.StatusCode = 404;
                        }
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(path))
                        {
                            path = "index.html";
                        }

                        string fullPath = Path.Combine(wwwRoot, path);
                        string contentType = GetTypeContent(Path.GetExtension(fullPath));

                        if (File.Exists(fullPath) && !string.IsNullOrEmpty(contentType))
                        {
                            byte[] content = await File.ReadAllBytesAsync(fullPath);
                            response.ContentLength64 = content.Length;
                            response.ContentType = contentType;
                            await response.OutputStream.WriteAsync(content, 0, content.Length);
                        }
                        else
                        {
                            response.StatusCode = 404;
                        }
                    }
                }
                else
                {
                    response.StatusCode = 404;
                }

                response.OutputStream.Close();
                response.Close();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static string BuildCarPageHtml(Car car)
    {
        return $@"<!DOCTYPE html>
<html lang=""uk"">
<head>
    <meta charset=""UTF-8"">
    <title>{car.Brand} {car.Model}</title>
    <link rel=""stylesheet"" href=""/styles/style.css"">
</head>
<body>
    <div class=""car-details"">
        <h1>{car.Brand} {car.Model} ({car.Year})</h1>
        <img src=""{car.Image}"" alt=""{car.Brand}"" style=""max-width: 450px;"">
        <p><strong>Ціна:</strong> {car.Price}</p>
        <p>{car.Description}</p>
        <a href=""/"">← Повернутися до списку</a>
    </div>
</body>
</html>";
    }

    static string GetTypeContent(string ext)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".css":
                return "text/css; charset=utf-8";
            case ".png":
                return "image/png";
            case ".html":
                return "text/html; charset=utf-8";
            default:
                return string.Empty;
        }
    }
}