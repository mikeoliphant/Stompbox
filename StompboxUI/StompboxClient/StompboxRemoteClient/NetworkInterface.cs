using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace StompboxAPI
{
    public class NetworkClient
    {
        public bool Running { get; private set; }
        public bool Connected { get; private set; }
        public string LastError { get; private set; } = "";

        // Made by Start
        TcpClient? client;
        NetworkStream? stream;
        Thread? runThread = null;
        volatile bool stopped;

        public Action<String>? LineHandler { get; set; }
        public Action<String>? DebugAction { get; set; }

        Action<bool>? resultCallback = null;

        public NetworkClient()
        {
        }

        /// <summary>
        /// Connects, on a thread of its own (for up to 5 seconds), which then reads what the server sends. The result
        /// callback is called on that thread: once it's ready for responses, or if it failed, with <see cref="LastError"/>
        /// saying why. Not after a <see cref="Stop"/>.
        /// </summary>
        public void Start(string serverName, int port, Action<bool> resultCallback)
        {
            this.resultCallback = resultCallback;

            LastError = "";

            TcpClient newClient = new TcpClient();

            client = newClient;
            stopped = false;

            Debug("** Connecting to " + serverName + ":" + port);

            // Background: it doesn't keep a closed app running
            runThread = new Thread(() => Run(newClient, serverName, port)) { IsBackground = true };
            runThread.Start();
        }

        void Run(TcpClient newClient, string serverName, int port)
        {
            try
            {
                if (!newClient.ConnectAsync(serverName, port).Wait(5000))
                    LastError = "Timed out";
            }
            catch (Exception ex)
            {
                LastError = ex.GetBaseException().Message;
            }

            if (stopped)
            {
                newClient.Close();

                return;
            }

            if (!newClient.Connected)
            {
                if (LastError == "")
                    LastError = "Not connected";

                Debug("** Connect failed with: " + LastError);

                newClient.Close();

                resultCallback?.Invoke(false);

                return;
            }

            NetworkStream newStream = newClient.GetStream();

            stream = newStream;

            Connected = true;

            Debug("** Connected!");

            // It calls the result callback
            RunServer(newClient, newStream);
        }

        void Debug(string debugStr)
        {
            if (DebugAction != null)
                DebugAction(debugStr);
        }

        public void Stop()
        {
            stopped = true;

            client?.Close();

            if (runThread != null)
                runThread.Join();
        }

        public void SendData(String data)
        {
            NetworkStream? stream = this.stream;

            if (!Running || (stream == null))
                return;

            try
            {
                Byte[] byteData = System.Text.Encoding.UTF8.GetBytes(data);

                stream.Write(byteData, 0, byteData.Length);
            }
            catch
            {
            }
        }

        void RunServer(TcpClient client, NetworkStream stream)
        {
            try
            {
                using (StreamReader reader = new StreamReader(stream))
                {
                    Running = true;

                    resultCallback?.Invoke(true);  // Do this here to make sure we don't send any messages before we are ready to get the response

                    do
                    {
                        string? line = reader.ReadLine();

                        if (String.IsNullOrEmpty(line))
                        {
                            if (client.Client.Poll(0, SelectMode.SelectRead))
                            {
                                byte[] buff = new byte[1];

                                if (client.Client.Receive(buff, SocketFlags.Peek) == 0)
                                {
                                    break;
                                }
                            }
                        }
                        else
                        {
                            if (LineHandler != null)
                                LineHandler(line);
                        }
                    }
                    while (true);
                }
            }
            catch
            {
            }

            Debug("** Connection ended");

            Running = false;
            Connected = false;
        }
    }
}
