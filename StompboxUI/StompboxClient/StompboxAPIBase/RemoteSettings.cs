using System;
using System.IO;
using System.Xml.Serialization;

namespace Stompbox
{
    /// <summary>
    /// A remote's saved settings (the server it connects to), in RemoteSettings.xml in the stompbox app data folder
    /// (<see cref="StompboxClient.PluginPath"/>).
    /// </summary>
    public class RemoteSettings
    {
        public const string DefaultServerName = "raspberrypi";
        public const int DefaultPort = 24639;

        public string ServerName { get; set; } = DefaultServerName;
        public int Port { get; set; } = DefaultPort;

        static string GetFilePath(StompboxClient client)
        {
            return Path.Combine(client.PluginPath, "RemoteSettings.xml");
        }

        /// <summary>The saved settings, or the defaults when there are none (or they can't be read).</summary>
        public static RemoteSettings Load(StompboxClient client)
        {
            string path = GetFilePath(client);

            try
            {
                if (File.Exists(path))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(RemoteSettings));

                    using (Stream stream = File.OpenRead(path))
                    {
                        if (serializer.Deserialize(stream) is RemoteSettings settings)
                            return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                client.Debug("Couldn't read " + path + ": " + ex.Message);
            }

            return new RemoteSettings();
        }

        public void Save(StompboxClient client)
        {
            string path = GetFilePath(client);

            try
            {
                Directory.CreateDirectory(client.PluginPath);

                XmlSerializer serializer = new XmlSerializer(typeof(RemoteSettings));

                using (Stream stream = File.Create(path))
                {
                    serializer.Serialize(stream, this);
                }
            }
            catch (Exception ex)
            {
                client.Debug("Couldn't save " + path + ": " + ex.Message);
            }
        }
    }
}
