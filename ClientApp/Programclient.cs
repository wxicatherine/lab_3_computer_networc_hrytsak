using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Client
{
    static void Main()
    {
        int udpPort = 9999;
        int tcpPort = 8888;

        Console.WriteLine("=== FORUM CLIENT ===");
        Console.Write("Enter your name: ");
        string name = Console.ReadLine();
        if (string.IsNullOrEmpty(name)) name = "Guest" + new Random().Next(100, 999);

        using (UdpClient udpListener = new UdpClient(udpPort))
        {
            IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, udpPort);
            Console.WriteLine("Searching for server... Please wait.");

            byte[] receiveBytes = udpListener.Receive(ref groupEP);
            string serverIp = groupEP.Address.ToString();
            udpListener.Close();

            try
            {
                TcpClient client = new TcpClient(serverIp, tcpPort);
                NetworkStream stream = client.GetStream();

                // Send name to server first
                byte[] nameData = Encoding.UTF8.GetBytes(name);
                stream.Write(nameData, 0, nameData.Length);

                Console.WriteLine($"Connected to server at {serverIp}!");
                Console.WriteLine("-----------------------------------");
                Console.WriteLine("You can now type messages and press Enter.");

                Thread receiveThread = new Thread(() => {
                    try
                    {
                        byte[] buffer = new byte[1024];
                        while (true)
                        {
                            int bytes = stream.Read(buffer, 0, buffer.Length);
                            if (bytes == 0) break;
                            // Move cursor to start of line to prevent message overlap
                            Console.WriteLine("\r" + Encoding.UTF8.GetString(buffer, 0, bytes));
                            Console.Write("You: ");
                        }
                    }
                    catch { }
                });
                receiveThread.IsBackground = true;
                receiveThread.Start();

                while (true)
                {
                    Console.Write("You: ");
                    string msg = Console.ReadLine();
                    if (!string.IsNullOrEmpty(msg))
                    {
                        byte[] data = Encoding.UTF8.GetBytes(msg);
                        stream.Write(data, 0, data.Length);
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error: " + e.Message);
                Console.ReadLine();
            }
        }
    }
}