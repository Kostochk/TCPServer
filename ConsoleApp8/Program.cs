using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    // Список цитат (можеш замінити/додати свої)
    static readonly string[] Quotes =
    {
        "Дисципліна важливіша за мотивацію.",
        "Малі кроки щодня дають великі результати.",
        "Помилка — це дані для наступної спроби.",
        "Код має бути простим, щоб його можна було підтримувати.",
        "Не оптимізуй раніше часу — спочатку зроби, щоб працювало."
    };

    static readonly Random Rng = new Random();
    static readonly object RngLock = new object();

    static async Task Main()
    {
        int port = 5003;
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();

        Console.WriteLine($"[SERVER] Quote Generator started on port {port}");
        Console.WriteLine("[SERVER] Commands from clients: GET, QUIT");

        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();
            _ = Task.Run(() => HandleClientAsync(client));
        }
    }

    static async Task HandleClientAsync(TcpClient client)
    {
        string remote = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
        DateTime connectedAt = DateTime.Now;

        Log($"CONNECTED  {remote}  at {connectedAt:yyyy-MM-dd HH:mm:ss}");

        try
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true))
            using (var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
            {
                await writer.WriteLineAsync("INFO|Connected to Quote Generator. Send GET for a quote or QUIT to exit.");

                while (true)
                {
                    string? line = await reader.ReadLineAsync();
                    if (line == null) break;

                    line = line.Trim();

                    if (line.Equals("GET", StringComparison.OrdinalIgnoreCase))
                    {
                        string q = GetRandomQuote();
                        await writer.WriteLineAsync("QUOTE|" + q);
                    }
                    else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("BYE");
                        break;
                    }
                    else
                    {
                        await writer.WriteLineAsync("ERROR|Unknown command. Use GET or QUIT.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log($"ERROR      {remote}  {ex.Message}");
        }
        finally
        {
            DateTime disconnectedAt = DateTime.Now;
            Log($"DISCONNECT {remote}  at {disconnectedAt:yyyy-MM-dd HH:mm:ss}  (session {(disconnectedAt - connectedAt).TotalSeconds:F0}s)");
        }
    }

    static string GetRandomQuote()
    {
        lock (RngLock)
        {
            return Quotes[Rng.Next(Quotes.Length)];
        }
    }

    static void Log(string msg)
    {
        Console.WriteLine(msg);
        // Якщо треба в файл:
        // File.AppendAllText("server.log", msg + Environment.NewLine);
    }
}
