// Read-only state probe. Unattended real-display cycles are retired.
using System;using Niguang;
class BlackLockNativeValidation {
 static int Main(string[] args){if(args.Length==1&&args[0]=="state"){Console.WriteLine(Json.Write(new{locked=WindowsDesktop.Locked()}));return 0;}Console.Error.WriteLine("Unattended real-display validation is disabled; use isolated safety fixtures.");return 2;}
}
