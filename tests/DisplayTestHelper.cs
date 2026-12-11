using System;
using System.IO;
using Niguang;
class DisplayTestHelper {
    static int Main(string[] args){try{Paths.Root=AppDomain.CurrentDomain.BaseDirectory;WindowsDesktop.Helper(args[0],args.Length>1?args[1]:"balanced");Console.WriteLine(Json.Write(WindowsDesktop.Inspect()));return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
