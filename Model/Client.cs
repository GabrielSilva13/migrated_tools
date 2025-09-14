using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Globalization;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Net;

namespace _4RTools.Model
{

    public class ClientDTO
    {
        public int index { get; set; }
        public string name { get; set; }
        public string description { get; set; }
        public string hpAddress { get; set; }
        public string nameAddress { get; set; }

        public int hpAddressPointer { get; set; }
        public int nameAddressPointer { get; set; }

        public ClientDTO() { }

        public ClientDTO(string name, string description, string hpAddress, string nameAddress)
        {
            this.name = name;
            this.description = description;
            this.hpAddress = hpAddress;
            this.nameAddress = nameAddress;

            this.hpAddressPointer = Convert.ToInt32(hpAddress, 16);
            this.nameAddressPointer = Convert.ToInt32(nameAddress, 16);
        }

    }


    public sealed class ClientListSingleton
    {
        private static readonly List<Client> clients = new();

        // Normaliza para comparar com Process.ProcessName
        private static string Normalize(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            name = name.Trim();

            // remove extensões comuns
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            if (name.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) name = name[..^4];

            return name;
        }

        public static void AddClient(Client c)
        {
            // evita duplicado pelo nome normalizado + endereços
            var key = Normalize(c.processName);
            if (!clients.Any(x =>
                    Normalize(x.processName).Equals(key, StringComparison.OrdinalIgnoreCase) &&
                    x.currentHPBaseAddress == c.currentHPBaseAddress &&
                    x.currentNameAddress == c.currentNameAddress))
            {
                clients.Add(c);
            }
        }

        public static void RemoveClient(Client c)
        {
            clients.RemoveAll(x =>
                Normalize(x.processName).Equals(Normalize(c.processName), StringComparison.OrdinalIgnoreCase) &&
                x.currentHPBaseAddress == c.currentHPBaseAddress &&
                x.currentNameAddress == c.currentNameAddress);
        }

        public static List<Client> GetAll() => clients;

        public static bool ExistsByProcessName(string processName)
        {
            var key = Normalize(processName);
            return clients.Any(client =>
                Normalize(client.processName).Equals(key, StringComparison.OrdinalIgnoreCase));
        }

        // Carrega do arquivo JSON da pasta da aplicação
        public static void InitializeFromFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return;

                var json = File.ReadAllText(path);
                var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<ClientDTO>>(json) ?? new();

                foreach (var dto in list)
                {
                    if (string.IsNullOrWhiteSpace(dto?.name) ||
                        string.IsNullOrWhiteSpace(dto?.hpAddress) ||
                        string.IsNullOrWhiteSpace(dto?.nameAddress))
                        continue;

                    AddClient(new Client(dto));
                }
            }
            catch { /* silencioso para não travar startup */ }
        }
    }


    public sealed class ClientSingleton
    {
        private static Client client;
        private ClientSingleton(Client client)
        {
            ClientSingleton.client = client;
        }

        public static ClientSingleton Instance(Client client)
        {
            return new ClientSingleton(client);
        }

        public static Client GetClient()
        {
            return client;
        }
    }

    public class Client
    {
        public Process process { get; }

        public string processName { get; private set; }
        private Utils.ProcessMemoryReader PMR { get; set; }
        public int currentNameAddress { get; set; }
        public int currentHPBaseAddress { get; set; }
        private int statusBufferAddress { get; set; }
        private int _num = 0;

        public Client(string processName, int currentHPBaseAddress, int currentNameAddress)
        {
            this.currentNameAddress = currentNameAddress;
            this.currentHPBaseAddress = currentHPBaseAddress;
            this.processName = processName;
            this.statusBufferAddress = currentHPBaseAddress + 0x474;
        }

        private static int ParseHex(string? s)
        {
            s ??= "0";
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s[2..];
            return int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        public Client(ClientDTO dto)
        {
            this.processName = dto.name;
            this.currentHPBaseAddress =  ParseHex(dto.hpAddress);
            this.currentNameAddress = ParseHex(dto.nameAddress);
            this.statusBufferAddress = this.currentHPBaseAddress + 0x474;
        }

        public Client(string processName)
        {
            PMR = new Utils.ProcessMemoryReader();
            string rawProcessName = processName.Split(new string[] { ".exe - " }, StringSplitOptions.None)[0];
            int choosenPID = int.Parse(processName.Split(new string[] { ".exe - " }, StringSplitOptions.None)[1]);

            foreach (Process process in Process.GetProcessesByName(rawProcessName))
            {
                if (choosenPID == process.Id)
                {
                    this.process = process;
                    PMR.ReadProcess = process;
                    PMR.OpenProcess();

                    try
                    {
                        Client c = GetClientByProcess(rawProcessName);
                        if (c == null) throw new Exception("no-match");

                        this.currentHPBaseAddress = c.currentHPBaseAddress;
                        this.currentNameAddress = c.currentNameAddress;
                        this.statusBufferAddress = c.statusBufferAddress;
                    }
                    catch
                    {
                        MessageBox.Show("This client is not supported. Only Spammers and macro will works.",
                                        "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        this.currentHPBaseAddress = 0;
                        this.currentNameAddress = 0;
                        this.statusBufferAddress = 0;
                    }

                    //Do not block spammer for non supported Versions

                }
            }
        }

        private string ReadMemoryAsString(int address)
        {
            byte[] bytes = PMR.ReadProcessMemory((IntPtr)address, 40u, out _num);
            List<byte> buffer = new List<byte>(); //Need a list with dynamic size 
            for (int i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] == 0) break; //Check Nullability based ON ASCII Table

                buffer.Add(bytes[i]); //Add only bytes needed
            }

            return Encoding.Default.GetString(buffer.ToArray());

        }

        private uint ReadMemory(int address)
        {
            return BitConverter.ToUInt32(PMR.ReadProcessMemory((IntPtr)address, 4u, out _num), 0);
        }
        public void WriteMemory(int address, uint intToWrite)
        {
            PMR.WriteProcessMemory((IntPtr)address, BitConverter.GetBytes(intToWrite), out _num);
        }

        public void WriteMemory(int address, byte[] bytesToWrite)
        {
            PMR.WriteProcessMemory((IntPtr)address, bytesToWrite, out _num);
        }

        public bool IsHpBelow(int percent)
        {
            return ReadCurrentHp() * 100 < percent * ReadMaxHp();
        }

        public bool IsSpBelow(int percent)
        {
            return ReadCurrentSp() * 100 < percent * ReadMaxSp();
        }

        public uint ReadCurrentHp()
        {
            return ReadMemory(this.currentHPBaseAddress);
        }

        public uint ReadCurrentSp()
        {
            return ReadMemory(this.currentHPBaseAddress + 8);
        }

        public uint ReadMaxHp()
        {
            return ReadMemory(this.currentHPBaseAddress + 4);
        }

        public string ReadCharacterName()
        {
            return ReadMemoryAsString(this.currentNameAddress);
        }

        public uint ReadMaxSp()
        {
            return ReadMemory(this.currentHPBaseAddress + 12);
        }

        public uint CurrentBuffStatusCode(int effectStatusIndex)
        {
            return ReadMemory(this.statusBufferAddress + effectStatusIndex * 4);
        }


        private static string Normalize(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            name = name.Trim();
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            if (name.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            return name;
        }
        public Client GetClientByProcess(string processName)
        {
            var key = Normalize(processName);
            foreach (Client c in ClientListSingleton.GetAll())
            {
                if (Normalize(c.processName).Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    // Confiar na configuração; leitura poderá falhar por anti-cheat.
                    return c;
                }
            }
            return null;
        }

        public static Client FromDTO(ClientDTO dto)
        {
            return ClientListSingleton.GetAll()
                .Where(c => c.processName == dto.name)
                .Where(c => c.currentHPBaseAddress == dto.hpAddressPointer)
                .Where(c => c.currentNameAddress == dto.nameAddressPointer).FirstOrDefault();
        }
    }
}
