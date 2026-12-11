// Retired after a real-desktop recovery incident. This entry point intentionally
// cannot switch displays, move icons, install programs or run a batch sequence.
using System;
class WallpaperNativeValidation {
 static int Main(string[] args){Console.Error.WriteLine("Real-desktop wallpaper automation is disabled. Run test-desktop-safety.ps1 with isolated fixtures. Future physical acceptance must be a separate attended step.");return 2;}
}
