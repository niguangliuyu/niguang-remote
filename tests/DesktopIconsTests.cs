// Read-only diagnostic; mutating real-desktop test modes are retired.
using System;using System.Windows.Forms;using Niguang;
class DesktopIconsTests {
 [STAThread]static int Main(string[] args){try{if(args.Length>0&&args[0]!="inspect"){Console.Error.WriteLine("Real-desktop mutation tests are disabled");return 2;}Console.WriteLine(Json.Write(DesktopIcons.Inspect(Screen.PrimaryScreen.Bounds)));return 0;}catch(Exception error){Console.Error.WriteLine(error.Message);return 1;}}
}
