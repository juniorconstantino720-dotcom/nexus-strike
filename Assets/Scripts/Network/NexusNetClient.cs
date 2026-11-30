using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Lightweight UDP deathmatch client. Keeps the account/login layer untouched:
/// the display name comes from the signed-in Nexus account, but no credentials
/// are sent to the game server.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusNetClient : MonoBehaviour
{
    public static NexusNetClient Instance { get; private set; }

    private sealed class RemotePlayer
    {
        public uint id;
        public string name;
        public GameObject avatar;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public string weapon;
        public int health;
        public int kills;
        public int deaths;
        public float lastSeen;
        public float nextShotAt;
    }

    [Header("Server")]
    [SerializeField] private string host = "woody-breach.tun.ply.gg";
    [SerializeField] private int port = 26482;
    [SerializeField] private float sendRate = 0.05f;
    [SerializeField] private float avatarHeight = 1.8f;

    private UdpClient socket;
    private IPEndPoint endpoint;
    private Thread receiveThread;
    private readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
    private readonly Dictionary<uint, RemotePlayer> remotes = new Dictionary<uint, RemotePlayer>();
    private volatile bool receiving;
    private string displayName = "OPERADOR";
    private uint localId;
    private bool connected;
    private bool connecting;
    private float lastSendAt;
    private float lastPingAt;
    private int pingMs = -1;
    private string lastError = "";
    private int kills;
    private int deaths;
    private float matchEndsAt;

    private Camera viewCamera;
    private Transform localPlayer;
    private FPSWeapon localWeapon;
    private NexusPlayerHealth localHealth;
    private GUIStyle tagStyle;

    public bool IsConnected => connected;
    public bool IsConnecting => connecting;
    public int Kills => kills;
    public int Deaths => deaths;
    public int RemoteCount => remotes.Count;
    public int Ping => pingMs;
    public string Error => lastError;
    public float TimeLeft => connected ? Mathf.Max(0f, matchEndsAt - Time.unscaledTime) : 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        ResolveLocal();
    }

    private void ResolveLocal()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;
        if (localPlayer == null)
        {
            FPSPlayerController controller = FindObjectOfType<FPSPlayerController>();
            if (controller != null)
                localPlayer = controller.transform;
        }
        if (localWeapon == null)
            localWeapon = FindObjectOfType<FPSWeapon>();
        if (localHealth == null)
            localHealth = FindObjectOfType<NexusPlayerHealth>();

        if (localWeapon != null)
        {
            localWeapon.ShotFired -= OnLocalShot;
            localWeapon.ShotFired += OnLocalShot;
        }
        if (localHealth != null)
        {
            localHealth.Died -= OnLocalDeath;
            localHealth.Died += OnLocalDeath;
        }
    }

    private void OnDestroy()
    {
        if (localWeapon != null)
            localWeapon.ShotFired -= OnLocalShot;
        if (localHealth != null)
            localHealth.Died -= OnLocalDeath;
        Disconnect();
        if (Instance == this)
            Instance = null;
    }

    public bool Connect(string address, string name, int serverPort)
    {
        Disconnect();
        ResolveLocal();

        if (string.IsNullOrWhiteSpace(address))
            address = host;
        if (serverPort <= 0)
            serverPort = port;

        displayName = string.IsNullOrWhiteSpace(name) ? "OPERADOR" : name.Trim();
        if (displayName.Length > 18)
            displayName = displayName.Substring(0, 18);

        try
        {
            IPAddress ip;
            if (!IPAddress.TryParse(address, out ip))
            {
                IPAddress[] addresses = Dns.GetHostAddresses(address);
                ip = Array.Find(addresses, a => a.AddressFamily == AddressFamily.InterNetwork);
            }
            if (ip == null)
            {
                lastError = "Host nao resolvido.";
                return false;
            }

            endpoint = new IPEndPoint(ip, serverPort);
            socket = new UdpClient(0);
            socket.Connect(endpoint);
            receiving = true;
            connecting = true;
            lastError = "";
            receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            receiveThread.Start();
            Send("J|" + Sanitize(displayName));
            return true;
        }
        catch (Exception ex)
        {
            lastError = ex.Message;
            Disconnect();
            return false;
        }
    }

    public void Disconnect()
    {
        receiving = false;
        if (socket != null)
        {
            try { socket.Close(); } catch (Exception) { }
            socket = null;
        }
        connected = false;
        connecting = false;
        localId = 0;
        pingMs = -1;
        kills = 0;
        deaths = 0;
        foreach (RemotePlayer remote in remotes.Values)
        {
            if (remote.avatar != null)
                Destroy(remote.avatar);
        }
        remotes.Clear();
    }

    private void ReceiveLoop()
    {
        while (receiving)
        {
            try
            {
                IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                byte[] bytes = socket.Receive(ref from);
                string message = Encoding.UTF8.GetString(bytes);
                incoming.Enqueue(message);
            }
            catch (SocketException)
            {
                if (!receiving)
                    break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception)
            {
                if (!receiving)
                    break;
            }
        }
    }

    private void Update()
    {
        ResolveLocal();
        string packet;
        int processed = 0;
        while (processed < 200 && incoming.TryDequeue(out packet))
        {
            Handle(packet);
            processed++;
        }

        if (!connected)
            return;

        if (Time.unscaledTime - lastSendAt >= sendRate)
        {
            lastSendAt = Time.unscaledTime;
            SendState();
        }
        if (Time.unscaledTime - lastPingAt >= 1f)
        {
            lastPingAt = Time.unscaledTime;
            Send("P|" + Environment.TickCount);
        }

        float dt = Time.deltaTime;
        List<uint> stale = new List<uint>();
        foreach (KeyValuePair<uint, RemotePlayer> pair in remotes)
        {
            RemotePlayer remote = pair.Value;
            if (Time.unscaledTime - remote.lastSeen > 4f)
            {
                stale.Add(pair.Key);
                continue;
            }
            if (remote.avatar == null)
                continue;
            remote.avatar.transform.position = Vector3.Lerp(remote.avatar.transform.position, remote.position, Mathf.Clamp01(14f * dt));
            remote.avatar.transform.rotation = Quaternion.Slerp(remote.avatar.transform.rotation, remote.rotation, Mathf.Clamp01(14f * dt));
        }
        for (int i = 0; i < stale.Count; i++)
        {
            RemotePlayer remote;
            if (remotes.TryGetValue(stale[i], out remote))
            {
                if (remote.avatar != null)
                    Destroy(remote.avatar);
                remotes.Remove(stale[i]);
            }
        }
    }

    private void Handle(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;
        string[] parts = message.Split('|');
        if (parts.Length == 0)
            return;

        switch (parts[0])
        {
            case "W":
                if (parts.Length > 1)
                    uint.TryParse(parts[1], out localId);
                connecting = false;
                connected = true;
                matchEndsAt = Time.unscaledTime + 300f;
                NexusStandoffHUD.ShowBanner("ONLINE  |  " + displayName.ToUpperInvariant(), 2f);
                break;
            case "Y":
                HandleSnapshot(parts);
                break;
            case "D":
                int damage;
                if (parts.Length > 1 && int.TryParse(parts[1], out damage) && localHealth != null)
                    localHealth.TakeDamage(damage);
                break;
            case "K":
                if (parts.Length > 1)
                    int.TryParse(parts[1], out kills);
                break;
            case "F":
                if (parts.Length > 4)
                    NexusStandoffHUD.AddKill(parts[1], parts[2], parts[3], parts[4] == "1");
                break;
            case "P":
                long ticks;
                if (parts.Length > 1 && long.TryParse(parts[1], out ticks))
                    pingMs = Mathf.Max(0, (int)(Environment.TickCount - ticks));
                break;
            case "E":
                if (parts.Length > 1)
                    lastError = parts[1];
                connecting = false;
                break;
        }
    }

    private void HandleSnapshot(string[] parts)
    {
        int index = 1;
        while (index < parts.Length)
        {
            string entry = parts[index];
            index++;
            if (string.IsNullOrEmpty(entry))
                continue;
            string[] fields = entry.Split(';');
            if (fields.Length < 8)
                continue;

            uint id;
            if (!uint.TryParse(fields[0], out id) || id == localId)
                continue;

            RemotePlayer remote;
            if (!remotes.TryGetValue(id, out remote))
            {
                remote = new RemotePlayer { id = id, name = fields[1] };
                remote.avatar = CreateAvatar(remote.name);
                remotes.Add(id, remote);
            }
            remote.name = fields[1];
            remote.position = ParseVector(fields[2], fields[3], fields[4]);
            float yaw;
            float.TryParse(fields[5], NumberStyles.Float, CultureInfo.InvariantCulture, out yaw);
            remote.rotation = Quaternion.Euler(0f, yaw, 0f);
            int.TryParse(fields[6], out remote.health);
            if (fields.Length > 7)
                remote.weapon = fields[7];
            if (fields.Length > 8)
                int.TryParse(fields[8], out remote.kills);
            if (fields.Length > 9)
                int.TryParse(fields[9], out remote.deaths);
            remote.lastSeen = Time.unscaledTime;
        }
    }

    private GameObject CreateAvatar(string name)
    {
        GameObject avatar = null;
        NexusBotMatchSpawner spawner = FindObjectOfType<NexusBotMatchSpawner>();
        if (spawner != null && spawner.BotPrefab != null)
        {
            avatar = Instantiate(spawner.BotPrefab);
            MonoBehaviour[] behaviours = avatar.GetComponentsInChildren<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is NexusBotAI || behaviours[i] is NexusPlayerHealth ||
                    behaviours[i] is FPSPlayerController || behaviours[i] is FPSWeapon ||
                    behaviours[i] is CharacterController)
                    behaviours[i].enabled = false;
            }
        }

        if (avatar == null)
        {
            avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            avatar.transform.localScale = new Vector3(0.7f, avatarHeight * 0.5f, 0.7f);
            Renderer renderer = avatar.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = new Color(0.15f, 0.55f, 0.62f);
                    renderer.material = material;
                }
            }
        }

        avatar.name = "NET_Player_" + name;
        Collider collider = avatar.GetComponentInChildren<Collider>();
        if (collider != null)
            collider.gameObject.layer = 0;
        return avatar;
    }

    private void SendState()
    {
        if (localPlayer == null)
            return;
        Vector3 p = localPlayer.position;
        float yaw = localPlayer.eulerAngles.y;
        int hp = localHealth != null ? localHealth.CurrentHealth : 100;
        string weaponName = localWeapon != null ? localWeapon.displayName : "ARMA";
        int alive = localHealth != null && localHealth.IsDead ? 0 : 1;
        int moving = localPlayer.GetComponent<FPSPlayerController>() != null &&
                     localPlayer.GetComponent<FPSPlayerController>().IsMoving ? 1 : 0;
        Send("S|" + F(p.x) + "|" + F(p.y) + "|" + F(p.z) + "|" + F(yaw) + "|0|" + hp + "|" +
             Sanitize(weaponName) + "|" + alive + "|" + moving);
    }

    private void OnLocalShot()
    {
        if (!connected || viewCamera == null)
            return;

        Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, 120f);
        float best = float.MaxValue;
        RemotePlayer target = null;
        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.distance >= best)
                continue;
            foreach (KeyValuePair<uint, RemotePlayer> pair in remotes)
            {
                if (pair.Value.avatar != null && hit.collider.gameObject == pair.Value.avatar)
                {
                    best = hit.distance;
                    target = pair.Value;
                    break;
                }
            }
        }

        if (target == null)
            return;

        int damage = 24;
        bool headshot = best < float.MaxValue && target.avatar != null &&
                        hitPointIsHead(target, ray) ;
        Send("H|" + target.id + "|" + damage + "|" + (headshot ? "1" : "0") + "|" +
             Sanitize(localWeapon != null ? localWeapon.displayName : "ARMA"));
    }

    private bool hitPointIsHead(RemotePlayer target, Ray ray)
    {
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, 120f))
            return false;
        Vector3 top = target.avatar.transform.position +
                      Vector3.up * (avatarHeight * 1.5f);
        return Vector3.Distance(hit.point, top) < 0.45f;
    }

    private void OnLocalDeath()
    {
        if (!connected)
            return;
        deaths++;
        Send("X|" + deaths);
    }

    private void OnGUI()
    {
        if (!connected || viewCamera == null)
            return;

        if (tagStyle == null)
        {
            tagStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.height / 72, 10, 14),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            tagStyle.normal.textColor = Color.white;
        }

        foreach (RemotePlayer remote in remotes.Values)
        {
            if (remote.avatar == null)
                continue;
            Vector3 head = remote.avatar.transform.position + Vector3.up * (avatarHeight * 1.7f);
            Vector3 screen = viewCamera.WorldToScreenPoint(head);
            if (screen.z <= 0f)
                continue;
            float y = Screen.height - screen.y;
            GUI.Label(new Rect(screen.x - 90f, y - 16f, 180f, 20f),
                remote.name + "  " + remote.health + " HP", tagStyle);
        }
    }

    private void Send(string message)
    {
        if (socket == null)
            return;
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            socket.Send(bytes, bytes.Length);
        }
        catch (Exception)
        {
            connected = false;
            lastError = "Conexao perdida.";
        }
    }

    private static Vector3 ParseVector(string x, string y, string z)
    {
        float fx, fy, fz;
        float.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out fx);
        float.TryParse(y, NumberStyles.Float, CultureInfo.InvariantCulture, out fy);
        float.TryParse(z, NumberStyles.Float, CultureInfo.InvariantCulture, out fz);
        return new Vector3(fx, fy, fz);
    }

    private static string F(float value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string Sanitize(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "-";
        return text.Replace("|", "/").Replace(";", "/").Replace("\n", " ").Replace("\r", " ");
    }
}
