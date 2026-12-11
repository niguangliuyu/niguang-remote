using System;
using System.Security.Principal;
using Niguang;
static class PreferenceTests {
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static Status Send(Command command){return PipeClient.Send(command,true);}
    static int Main(){
        using(var host=new AgentHost(new Settings{OwnerSid=WindowsIdentity.GetCurrent().User.Value},true)){
            host.Start();
            Check(!Send(new Command{Action="status"}).MuteHostOnRemote,"mute is opt-in");
            Check(!Send(new Command{Action="status"}).MuteAfterRemote,"end mute is opt-in");
            Check(Send(new Command{Action="set_audio_preferences",MuteHostOnRemote=true}).MuteHostOnRemote,"mute preference saves separately");
            Check(!Send(new Command{Action="set_audio_preferences"}).Ok,"missing audio value rejected");
            Send(new Command{Action="activate"});
            var gated=Send(new Command{Action="set_audio_preferences",MuteHostOnRemote=false,MuteAfterRemote=true});
            Check(gated.Ok && !gated.MuteHostOnRemote && gated.MuteAfterRemote && gated.State=="ready","ready audio changes retain session");
            Send(new Command{Action="simulate_connected"});
            var staleEnd=Send(new Command{Action="end_reconnect_wait"});Check(staleEnd.Ok&&staleEnd.State=="connected","wait-only command cannot end an active connection");
            gated=Send(new Command{Action="set_audio_preferences",MuteHostOnRemote=true});
            Check(gated.Ok && gated.MuteHostOnRemote && gated.MuteAfterRemote && gated.State=="connected","live preference preserves connection and omitted end policy");
            gated=Send(new Command{Action="set_audio_preferences",MuteAfterRemote=false});
            Check(gated.Ok && gated.MuteHostOnRemote && !gated.MuteAfterRemote && gated.State=="connected","end-only change does not touch current mute or connection");
            Send(new Command{Action="simulate_disconnected"});
            gated=Send(new Command{Action="set_audio_preferences",MuteHostOnRemote=false,MuteAfterRemote=true});
            Check(gated.Ok && gated.State=="reconnect" && !gated.MuteHostOnRemote && gated.MuteAfterRemote,"reconnect audio changes do not reactivate session");
            Send(new Command{Action="deactivate"});
            Check(!Send(new Command{Action="set_audio_preferences",MuteHostOnRemote=false}).MuteHostOnRemote,"mute preference can be disabled while idle");
            foreach(string mode in new[]{DisplayModes.Tablet,DisplayModes.Sync,DisplayModes.Extended}){
                var result=Send(new Command{Action="set_preferences",BlackScreenOnRemote=false,LockOnEnd=false,DisplayMode=mode,Profile="balanced"});
                Check(result.Ok && result.DisplayMode==mode && !result.BlackScreenOnRemote,"mode and booleans save together");
                result=Send(new Command{Action="set_preferences",BlackScreenOnRemote=true,LockOnEnd=true});
                Check(result.Ok && result.DisplayMode==mode,"legacy caller preserves selected mode");
                result=Send(new Command{Action="set_preferences",BlackScreenOnRemote=false,LockOnEnd=false,DisplayMode="invalid",Profile="native"});
                Check(!result.Ok && result.DisplayMode==mode && result.Profile=="balanced" && result.BlackScreenOnRemote && result.LockOnEnd,"invalid mode must not partially mutate preferences");
                Check(Send(new Command{Action="activate"}).Ok,"preview activation");
                result=Send(new Command{Action="set_preferences",BlackScreenOnRemote=false,LockOnEnd=false,DisplayMode=DisplayModes.Sync});
                Check(!result.Ok && result.DisplayMode==mode && result.BlackScreenOnRemote,"active session rejects mode changes");
                Check(Send(new Command{Action="deactivate"}).Ok,"preview stop");
            }
            var trial=Send(new Command{Action="set_physical_screen",PhysicalScreenMode="wallpaper-preview"});Check(trial.Ok && trial.WallpaperPreview && trial.WallpaperOnRemote,"uncovered trial policy");
            var wall=Send(new Command{Action="set_physical_screen",PhysicalScreenMode="wallpaper"});Check(wall.Ok && wall.WallpaperOnRemote && !wall.BlackScreenOnRemote,"wallpaper policy saves");
            var badWall=Send(new Command{Action="set_physical_screen",PhysicalScreenMode="unknown"});Check(!badWall.Ok && badWall.WallpaperOnRemote,"invalid wallpaper mode preserves settings");
            Check(Send(new Command{Action="activate_mobile",MobileWidth=1280,MobileHeight=608}).Ok,"phone active profile");
            Send(new Command{Action="simulate_connected"});var activeWall=Send(new Command{Action="set_physical_screen",PhysicalScreenMode="desktop"});Check(!activeWall.Ok && activeWall.WallpaperOnRemote,"active topology policy change rejected");
            foreach(bool black in new[]{false,true,false}){
                var status=Send(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=black,LockOnEnd=!black});
                Check(status.Ok && status.State=="connected" && status.BlackScreenOnRemote==black && status.LockOnEnd==!black && status.SessionProfile=="mobile-1280x608","runtime preferences preserve active phone and connection");
            }
            var invalid=Send(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=true,LockOnEnd=true,Profile="native"});Check(!invalid.Ok && !invalid.BlackScreenOnRemote && invalid.LockOnEnd,"runtime resize injection rejected atomically");
            invalid=Send(new Command{Action="set_runtime_preferences",LockOnEnd=false});Check(!invalid.Ok && invalid.LockOnEnd,"missing boolean rejected atomically");
            Send(new Command{Action="simulate_disconnected"});
            var grace=Send(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=true,LockOnEnd=false});Check(grace.Ok && grace.State=="reconnect" && grace.ReconnectRemaining>0,"grace preferences do not reactivate/lock console");
            var cancelledWait=Send(new Command{Action="end_reconnect_wait"});Check(cancelledWait.Ok&&cancelledWait.State=="idle"&&!cancelledWait.LockOnEnd,"wait-only pipe command ends grace and preserves policy");Check(Send(new Command{Action="end_reconnect_wait"}).State=="idle","duplicate wait-only command is harmless");
            Send(new Command{Action="deactivate"});
        }
        Console.WriteLine("PASS: local pipe mode selection, old caller compatibility, invalid mode atomic rejection, live/end audio policy, connection preservation");return 0;
    }
}

