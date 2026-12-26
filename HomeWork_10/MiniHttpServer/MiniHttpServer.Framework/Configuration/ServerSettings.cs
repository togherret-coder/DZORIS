using System;
using System.Collections.Generic;
using System.Text;



namespace MiniHttpServer.Framework.Configuration
{
    public class ServerSettings
    {
        public string ConnectionString { get; set; } = string.Empty;

        public string RoutePrefix => "/" + (Path.Trim('/') + "/").TrimStart('/');

        public int Port { get; set; }

        public string Path { get; set; } = string.Empty;

        public string PublicDirectoryPath { get; set; } = string.Empty;
    }
}
