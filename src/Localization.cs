using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Niguang {
    // UI process only. This class has no agent, relay, audio or display commands.
    public static class L10n {
        public const string Verbatim="niguang-verbatim";
        public static readonly string[] Codes={"system","zh-Hans","zh-Hant","en","fr","ja","de","es","ko","pt-BR"};
        public static readonly string[] Names={"跟随系统 / System","简体中文","繁體中文","English","Français","日本語","Deutsch","Español","한국어","Português (Brasil)"};
        static readonly Dictionary<string,Dictionary<string,string>> catalog=Load();
        static readonly Dictionary<string,string> reverse=Reverse();
        static string selected=ReadPreference();
        public static event EventHandler Changed;
        public static string Selected {get{return selected;}}
        public static string Effective {get{return selected=="system"?Resolve(CultureInfo.CurrentUICulture.Name):selected;}}
        static string PreferencePath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"niguang","ui-language.json");}}
        static Dictionary<string,Dictionary<string,string>> Load(){using(var stream=typeof(L10n).Assembly.GetManifestResourceStream("Niguang.UiLocales")){if(stream==null)throw new InvalidDataException("Missing UI language catalog");using(var reader=new StreamReader(stream,Encoding.UTF8))return new JavaScriptSerializer{MaxJsonLength=4*1024*1024}.Deserialize<Dictionary<string,Dictionary<string,string>>>(reader.ReadToEnd());}}
        static Dictionary<string,string> Reverse(){var values=new Dictionary<string,string>(StringComparer.Ordinal);foreach(var language in catalog.Values)foreach(var item in language)if(!String.IsNullOrEmpty(item.Value)&&!values.ContainsKey(item.Value))values[item.Value]=item.Key;return values;}
        static string ReadPreference(){try{var value=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(PreferencePath));string code;if(value.TryGetValue("language",out code)&&Codes.Contains(code))return code;}catch{}return "system";}
        public static string Resolve(string tag){tag=(tag??"").Replace('_','-').ToLowerInvariant();if(tag.StartsWith("zh"))return tag.Contains("hant")||tag.Contains("-tw")||tag.Contains("-hk")||tag.Contains("-mo")?"zh-Hant":"zh-Hans";if(tag.StartsWith("pt"))return "pt-BR";string simple=tag.Split('-')[0];return catalog.ContainsKey(simple)?simple:"en";}
        public static void Select(string code,bool persist=true){if(!Codes.Contains(code))throw new ArgumentException("Unsupported UI language");if(code==selected)return;if(persist){string path=PreferencePath;Directory.CreateDirectory(Path.GetDirectoryName(path));string temporary=path+".writing-"+Guid.NewGuid().ToString("N");try{File.WriteAllText(temporary,new JavaScriptSerializer().Serialize(new{language=code}),new UTF8Encoding(false));if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}}selected=code;var handler=Changed;if(handler!=null)handler(null,EventArgs.Empty);}
        public static string T(string text){if(String.IsNullOrEmpty(text))return text??"";string source;var table=catalog[Effective];if(table.TryGetValue(text,out source))return source;if(reverse.TryGetValue(text,out source)&&table.ContainsKey(source))return table[source];char last=text[text.Length-1];if(last=='。'||last=='.'||last=='…'){string stem=text.Substring(0,text.Length-1),translated;if(table.TryGetValue(stem,out translated))return translated+(last=='…'?"…":Effective.StartsWith("zh")||Effective=="ja"?"。":".");}return text;}
        public static string DisplayName {get{int n=Array.IndexOf(Codes,selected);return selected=="system"?T("跟随系统"):Names[Math.Max(0,n)].Replace(" (Brasil)","");}}
        public static void Apply(Control root){if(root==null||root.IsDisposed)return;bool raw=Object.Equals(root.Tag,Verbatim)||root is TextBoxBase;if(!raw){SetText(root,T(root.Text));if(!String.IsNullOrEmpty(root.AccessibleName))root.AccessibleName=T(root.AccessibleName);if(!String.IsNullOrEmpty(root.AccessibleDescription))root.AccessibleDescription=T(root.AccessibleDescription);foreach(string name in new[]{"Description","Subtitle"}){var p=root.GetType().GetProperty(name);if(p!=null&&p.PropertyType==typeof(string)&&p.CanRead&&p.CanWrite){string prior=(string)p.GetValue(root,null),next=T(prior);if(prior!=next)p.SetValue(root,next,null);}}}var strip=root as ToolStrip;if(strip!=null)ApplyItems(strip.Items);foreach(Control child in root.Controls)Apply(child);root.Invalidate();}
        static void SetText(Control c,string value){if(c.Text!=value)c.Text=value;}
        public static void ApplyItems(ToolStripItemCollection items){foreach(ToolStripItem item in items){item.Text=T(item.Text);item.ToolTipText=T(item.ToolTipText);var host=item as ToolStripControlHost;if(host!=null)Apply(host.Control);var menu=item as ToolStripDropDownItem;if(menu!=null)ApplyItems(menu.DropDownItems);}}
    }
}
