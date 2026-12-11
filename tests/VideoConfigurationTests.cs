using System;
using System.Text.RegularExpressions;
using Niguang;

static class VideoConfigurationTests {
    static int checks;
    static void Check(bool value,string name){checks++;if(!value)throw new Exception(name);}
    static int Overrides(string text){return Regex.Matches(text,@"(?m)^dynamic_resolution_follow_display = false\r?$").Count;}
    public static int Main(){try{
        string original="# original host config\r\nencoder = quicksync\r\naudio_sink = existing\r\n# dynamic_resolution_follow_display = true\r\n";
        Check(HostVideoConfiguration.ForSession(original,false)==original,"original Sunshine bytes unchanged");
        string candidate=HostVideoConfiguration.ForSession(original,true);
        Check(candidate.StartsWith(original,StringComparison.Ordinal) && Overrides(candidate)==1,"Foundation session adds only the fixed-output setting");
        Check(HostVideoConfiguration.ForSession(candidate,true)==candidate,"repeated preparation is idempotent");
        foreach(string newline in new[]{"\n","\r\n"})foreach(bool finalNewline in new[]{false,true}){
            string input="encoder = quicksync"+newline+"dynamic_resolution_follow_display = true"+newline+"keep = yes"+(finalNewline?newline:"");
            string output=HostVideoConfiguration.ForSession(input,true);
            Check(Overrides(output)==1 && !output.Contains("display = true"),"existing enabled follow option replaced");
            Check(output.Contains("encoder = quicksync"+newline+"keep = yes"+newline),"unrelated lines and newline style retained");
            Check(HostVideoConfiguration.ForSession(output,true)==output,"normalized LF/CRLF config remains stable");
        }
        string duplicates="\tdynamic_resolution_follow_display\t= true\nkeep = yes\n  dynamic_resolution_follow_display = false\n";
        string deduplicated=HostVideoConfiguration.ForSession(duplicates,true);
        Check(Overrides(deduplicated)==1 && deduplicated.StartsWith("keep = yes\n"),"duplicates and leading whitespace cannot override the chosen policy");
        Check(HostVideoConfiguration.ForSession(duplicates,false)==duplicates,"original edition does not rewrite even duplicate follow options");
        string similar="my_dynamic_resolution_follow_display = true\n# dynamic_resolution_follow_display = true\n";
        Check(HostVideoConfiguration.ForSession(similar,true).StartsWith(similar,StringComparison.Ordinal),"comments and different option names preserved");
        Check(Overrides(HostVideoConfiguration.ForSession("",true))==1,"empty config receives a complete line");
        Check(HostVideoConfiguration.ForSession("keep = yes",true).StartsWith("keep = yes"+Environment.NewLine,StringComparison.Ordinal),"missing trailing newline cannot concatenate options");
        Check(StreamGeometryEvidence.Read("[time] Initial display: 2560x1600, encoding: 1652x1148, scale: 0.645312x0.7175 private-client-name") == "stream geometry: kind=initial capture=2560x1600 encoding=1652x1148","initial capture and encoder sizes recorded separately without client data");
        Check(StreamGeometryEvidence.Read("[time] New encoding resolution: 1066x824 (scale: 0.645312x0.7175)") == "stream geometry: kind=encoder size=1066x824","actual dynamic encoder shrink is distinguishable from negotiated size");
        Check(StreamGeometryEvidence.Read("dynamic_resolution_follow_display=false: keeping stream at 1652x1148 (scaler will adapt)") == "stream geometry: kind=encoder size=1652x1148","fixed negotiated output marker captured");
        Check(StreamGeometryEvidence.Read("Client requested stream resolution (clientViewport): 1652x1148") == "stream geometry: kind=client size=1652x1148","client request is not mislabeled as actual encoder output");
        Check(StreamGeometryEvidence.Read("Initial display: 999999x1600, encoding: 1652x1148")==null && StreamGeometryEvidence.Read("Initial display: 2560x1600, encoding: 20x30")==null,"invalid initial dimensions rejected");
        Check(StreamGeometryEvidence.Read("New encoding resolution: 99999x824")==null,"invalid encoded size rejected");
        Console.WriteLine("PASS: "+checks+" video configuration and sanitized geometry checks; no host, display or service calls");return 0;
    }catch(Exception error){Console.Error.WriteLine("FAIL: "+error);return 1;}}
}
