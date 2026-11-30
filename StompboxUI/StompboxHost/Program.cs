using System;
using AudioPlugSharpStandalone;

namespace Stompbox
{
    class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            StandaloneHost.ForPlugin<StompboxPlugin>().Run();
        }
    }
}
