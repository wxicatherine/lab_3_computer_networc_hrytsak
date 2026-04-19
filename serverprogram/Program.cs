using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Server
{
    static List<TcpClient> clients = new List<TcpClient>();
    static int tcpPort = 8888;
    static int udpPort = 9999;

    static void Main()
    {
        Thread broadcastThread = new Thread(BroadcastPresence);
        broadcastThread.IsBackground = true;
        broadcastThread.Start();

        TcpListener listener = new TcpListener(IPAddress.Any, tcpPort);
        listener.Start();
        Console.WriteLine("--- SERVER STARTED ---");
        Console.WriteLine($"Waiting for connections on port {tcpPort}...");

        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            lock (clients) clients.Add(client);
            new Thread(() => HandleClient(client)).Start();
        }
    }

    static void BroadcastPresence()
    {
        UdpClient udpServer = new UdpClient();
        IPEndPoint ip = new IPEndPoint(IPAddress.Broadcast, udpPort);
        byte[] data = Encoding.UTF8.GetBytes("SERVER_ACTIVE");

        while (true)
        {
            udpServer.Send(data, data.Length, ip);
            Thread.Sleep(2000);
        }
    }

    static void HandleClient(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[1024];
        string clientName = "Unknown";

        try
        {
            // First message from client is their Name
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            clientName = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            Console.WriteLine($"[LOG]: {clientName} joined the forum.");
            BroadcastMessage($"--- {clientName} joined the chat ---", client);

            while (true)
            {
                bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0) break;

                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Console.WriteLine($"[{clientName}]: {message}");
                BroadcastMessage($"[{clientName}]: {message}", client);
            }
        }
        catch { }
        finally
        {
            lock (clients) clients.Remove(client);
            Console.WriteLine($"[LOG]: {clientName} left.");
            BroadcastMessage($"--- {clientName} left the chat ---", client);
            client.Close();
        }
    }

    static void BroadcastMessage(string msg, TcpClient sender)
    {
        byte[] data = Encoding.UTF8.GetBytes(msg);
        lock (clients)
        {
            foreach (var client in clients)
            {
                if (client != sender)
                {
                    try { client.GetStream().Write(data, 0, data.Length); } catch { }
                }
            }
        }
    }
}