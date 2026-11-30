using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

// NEXUS STRIKE - servidor de deathmatch online (UDP, sem dependencias).
// Uso: dotnet run --project NexusNetServer.csproj -- [porta]

internal sealed class Player
{
    public uint Id;
    public string Name = "OPERADOR";
    public IPEndPoint EndPoint;
    public float X;
    public float Y;
    public float Z;
    public float Yaw;
    public int Health = 100;
    public string Weapon = "ARMA";
    public int Kills;
    public int Deaths;
    public DateTime LastSeen = DateTime.UtcNow;
}

internal static class Program
{
    private static readonly object Gate = new object();
    private static readonly Dictionary<IPEndPoint, Player> Players = new Dictionary<IPEndPoint, Player>();
    private static UdpClient listener;
    private static uint nextId = 1;
    private static int port = 7777;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static void Main(string[] args)
    {
        if (args.Length > 0 && int.TryParse(args[0], out int parsed) && parsed > 0 && parsed < 65535)
            port = parsed;

        listener = new UdpClient(port);
        Console.WriteLine($"[NEXUS STRIKE] Servidor UDP ouvindo na porta {port}");
        Console.WriteLine("[NEXUS STRIKE] Compartilhe o IP desta maquina com os jogadores.");
        Console.WriteLine("[NEXUS STRIKE] Ctrl+C para encerrar.");

        _ = Task.Run(BroadcastLoop);

        while (true)
        {
            try
            {
                IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                byte[] bytes = listener.Receive(ref from);
                string message = Encoding.UTF8.GetString(bytes);
                Handle(from, message);
            }
            catch (SocketException ex)
            {
                Console.WriteLine("[ERRO UDP] " + ex.Message);
            }
        }
    }

    private static void Handle(IPEndPoint from, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;
        string[] parts = message.Split('|');
        if (parts.Length == 0)
            return;

        lock (Gate)
        {
            if (!Players.TryGetValue(from, out Player player))
            {
                if (parts[0] != "J")
                    return;
                player = new Player
                {
                    Id = nextId++,
                    EndPoint = from,
                    Name = Sanitize(parts.Length > 1 ? parts[1] : "OPERADOR")
                };
                Players[from] = player;
                Send(from, "W|" + player.Id);
                Console.WriteLine($"[ENTROU] {player.Name} (#{player.Id}) de {from.Address}");
            }
            player.LastSeen = DateTime.UtcNow;

            switch (parts[0])
            {
                case "J":
                    player.Name = Sanitize(parts.Length > 1 ? parts[1] : player.Name);
                    break;

                case "S":
                    if (parts.Length >= 7)
                    {
                        player.X = (float)Num(parts[1]);
                        player.Y = (float)Num(parts[2]);
                        player.Z = (float)Num(parts[3]);
                        player.Yaw = (float)Num(parts[4]);
                        player.Health = Math.Clamp(Math.Round(Num(parts[6])), 0, 100).Int();
                        player.Weapon = Sanitize(parts[7] ?? player.Weapon);
                    }
                    break;

                case "H":
                    if (parts.Length >= 4 && uint.TryParse(parts[1], out uint targetId))
                    {
                        int damage = Math.Clamp(Math.Round(Num(parts[2])), 0, 200).Int();
                        bool headshot = parts[3] == "1";
                        string weapon = Sanitize(parts.Length > 4 ? parts[4] : player.Weapon);
                        Player target = Players.Values.FirstOrDefault(p => p.Id == targetId);
                        if (target != null && target.Id != player.Id)
                        {
                            target.Health = Math.Max(0, target.Health - damage);
                            Send(target.EndPoint, "D|" + damage);
                            Broadcast("K|" + player.Kills);
                            if (target.Health <= 0)
                            {
                                player.Kills++;
                                target.Deaths++;
                                target.Health = 100;
                                Broadcast($"F|{Sanitize(player.Name)}|{Sanitize(target.Name)}|{weapon}|{(headshot ? 1 : 0)}");
                                Broadcast("K|" + player.Kills);
                                Console.WriteLine($"[KILL] {player.Name} -> {target.Name} ({weapon})");
                            }
                        }
                    }
                    break;

                case "X":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int deaths))
                        player.Deaths = Math.Max(player.Deaths, deaths);
                    break;

                case "P":
                    if (parts.Length > 1)
                        Send(from, "P|" + parts[1]);
                    break;
            }
        }
    }

    private static async Task BroadcastLoop()
    {
        while (true)
        {
            await Task.Delay(50);
            lock (Gate)
            {
                DateTime threshold = DateTime.UtcNow.AddSeconds(-10);
                List<IPEndPoint> dead = Players.Values.Where(p => p.LastSeen < threshold)
                    .Select(p => p.EndPoint).ToList();
                foreach (IPEndPoint endPoint in dead)
                {
                    if (Players.TryGetValue(endPoint, out Player gone))
                    {
                        Console.WriteLine($"[SAIU] {gone.Name}");
                        Players.Remove(endPoint);
                    }
                }

                if (Players.Count == 0)
                    continue;

                StringBuilder sb = new StringBuilder("Y|");
                bool first = true;
                foreach (Player p in Players.Values)
                {
                    if (!first)
                        sb.Append('|');
                    first = false;
                    sb.Append(p.Id).Append(';')
                      .Append(Sanitize(p.Name)).Append(';')
                      .Append(Num(p.X)).Append(';')
                      .Append(Num(p.Y)).Append(';')
                      .Append(Num(p.Z)).Append(';')
                      .Append(Num(p.Yaw)).Append(';')
                      .Append(p.Health).Append(';')
                      .Append(Sanitize(p.Weapon)).Append(';')
                      .Append(p.Kills).Append(';')
                      .Append(p.Deaths);
                }
                Broadcast(sb.ToString());
            }
        }
    }

    private static void Broadcast(string message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        foreach (Player p in Players.Values)
        {
            try { listener.Send(bytes, bytes.Length, p.EndPoint); }
            catch (Exception) { }
        }
    }

    private static void Send(IPEndPoint to, string message)
    {
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            listener.Send(bytes, bytes.Length, to);
        }
        catch (Exception) { }
    }

    private static double Num(string text)
    {
        double value;
        double.TryParse(text, NumberStyles.Float, Inv, out value);
        return value;
    }

    private static string Num(double value)
    {
        return value.ToString("0.###", Inv);
    }

    private static string Sanitize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "-";
        return text.Replace("|", "/").Replace(";", "/").Replace("\n", " ").Replace("\r", " ");
    }

    private static int Int(this double value)
    {
        return (int)Math.Round(value);
    }
}
