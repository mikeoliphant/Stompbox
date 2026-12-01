using System;
using System.Collections.Generic;
using System.Text;
using Stompbox;

namespace StompboxAPI
{
    public class RemoteClient : StompboxClient
    {
        // A remote app makes its client first: its plugins and parameters reach it through here
        public static new RemoteClient Instance
        {
            get { return StompboxClient.Instance as RemoteClient ?? throw new InvalidOperationException("No RemoteClient has been made"); }
        }

        public bool SuppressCommandUpdates { get; set; }

        Dictionary<string, string> slotPlugins = new();
        Dictionary<string, List<IAudioPlugin>> chains = new();

        public override IEnumerable<IAudioPlugin> AllActivePlugins
        {
            get
            {
                foreach (string slot in slotPlugins.Keys)
                {
                    string? pluginID = GetSlotPlugin(slot);

                    if (pluginID != null)
                    {
                        IAudioPlugin? plugin = GetPluginDefinition(pluginID);

                        if (plugin != null)
                        {
                            yield return plugin;
                        }
                    }
                }

                foreach (var chain in chains.Values)
                {
                    foreach (IAudioPlugin plugin in chain)
                    {
                        yield return plugin;
                    }
                }
            }
        }

        NetworkClient networkClient;
        ProtocolClient protocolClient;

        public override bool Connected
        {
            get
            {
                return networkClient.Connected;
            }
        }

        public override int CurrentPresetIndex
        {
            get => base.CurrentPresetIndex;
            
            set
            {
                base.CurrentPresetIndex = value;

                if ((CurrentPresetIndex >= 0) && !SuppressCommandUpdates)
                {
                    SendCommand("LoadPreset " + PresetNames[base.CurrentPresetIndex]);
                }
            }
        }

        public RemoteClient()
            : base()
        {
            InClientMode = true;

            protocolClient = new ProtocolClient(this);

            networkClient = new NetworkClient();
            networkClient.LineHandler = HandleCommand;
            networkClient.DebugAction = delegate (string debug)
            {
                Debug(debug);
            };
        }

        Action<bool>? connectCallback;

        public override void Connect(string serverName, int port, Action<bool> connectCallback)
        {
            if (InClientMode)
            {
                this.connectCallback = connectCallback;

                Debug("Connect to server: " + serverName + ":" + port);

                ConnectError = "";

                networkClient.Start(serverName, port, ConnectCallback);
            }
        }

        public void Disconnect()
        {
            if (InClientMode)
            {
                networkClient.Stop();
            }
        }

        void ConnectCallback(bool result)
        {
            if (result)
            {
                Debug("Connected");

                networkClient.LineHandler = HandleCommand;

                RequestConfigDump();

                connectCallback?.Invoke(true);
            }
            else
            {
                Debug("Connect failed");

                ConnectError = networkClient.LastError;

                connectCallback?.Invoke(false);
            }
        }

        public override void UpdatePresets()
        {
            base.UpdatePresets();

            SendCommand("List Presets");
        }

        public override void UpdateProgram()
        {
            base.UpdateProgram();

            SendCommand("Dump Program");
        }

        public override void SaveCurrentPreset()
        {
            SendCommand("SavePreset " + PresetNames[CurrentPresetIndex]);
        }

        public override void SavePresetAs(string presetName)
        {
            SendCommand("SavePreset " + presetName);
            SendCommand("List Presets");
            UpdateProgram();
        }

        public override void DeleteCurrentPreset()
        {
            SendCommand("DeletePreset " + PresetNames[CurrentPresetIndex]);

            UpdateProgram();
        }

        public void RequestConfigDump()
        {
            //Thread.Sleep(500);

            SendCommand("Dump Config");
            SendCommand("List Presets");

            if (InClientMode)
                SendCommand("PluginOutputOn");

            UpdateProgram();
        }

        // The server's plugin config has arrived (a connection's first program follows it)
        internal void PluginConfigReceived()
        {
            UpdatePluginDefinitions();
        }

        public override IEnumerable<string> GetAllPluginNames()
        {
            return protocolClient.PluginNames;
        }

        public override IAudioPlugin? GetPluginDefinition(string pluginName)
        {
            return protocolClient.GetPluginDefinition(pluginName);
        }

        public override IAudioPlugin? CreatePlugin(string pluginName, string pluginID)
        {
            return protocolClient.CreateNewPlugin(pluginName, pluginID);
        }

        string[] lineSeparator = new string[] { "\r", "\n" };

        public void HandleCommand(string commandStr)
        {
            if (InClientMode)
            {
                string[] commands = commandStr.Split(lineSeparator, 0);

                foreach (string command in commands)
                {
                    if (!string.IsNullOrWhiteSpace(command))
                    {
                        protocolClient.HandleCommand(command);
                    }
                }
            }
        }

        public override void SendCommand(string command)
        {
            Debug("Send command: " + command);

            if (SuppressCommandUpdates)
            {
                Debug("*** Command suppressed");
            }
            else
            {
                if (networkClient != null)
                {
                    if (!networkClient.Connected)
                    {
                        Debug("*** Network client not connected");
                    }
                    else
                    {
                        Debug("Actullay sending");
                        networkClient.SendData(command + "\r\n");
                    }
                }
            }
        }

        public override void SetSlotPlugin(string slotName, string pluginID)
        {
            slotPlugins[slotName] = pluginID;

            string cmd = "SetPluginSlot " + slotName + " " + pluginID;

            SendCommand(cmd);
        }

        public override string? GetSlotPlugin(string slotName)
        {
            string? pluginID;

            if (slotPlugins.TryGetValue(slotName, out pluginID))
            {
                return pluginID;
            }

            return null;
        }

        public override void SetChain(string name, List<IAudioPlugin> plugins)
        {
            chains[name] = plugins;
        }

        public override List<IAudioPlugin> GetChain(string name)
        {
            if (chains.ContainsKey(name))
            {
                return chains[name];
            }

            return new List<IAudioPlugin>();
        }
    }
}
