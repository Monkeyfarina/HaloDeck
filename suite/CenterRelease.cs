using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Threading;
using static UiLanguage;
internal static class ReleaseCheck
{
    internal const string Page="https://github.com/Monkeyfarina/Farinabook-hub/releases";
    internal static volatile string Message="";
    static readonly HttpClient http=new(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){
        Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=2_000_000};
    static readonly SemaphoreSlim busy=new(1,1);
    internal static Version? Parse(string tag)=>Regex.IsMatch(tag,@"^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$") &&
        Version.TryParse(tag[1..],out var v)?v:null;
    internal static bool Matches(string? digest,string local)=>digest!=null && Regex.IsMatch(digest,@"\Asha256:[a-f0-9]{64}\z",RegexOptions.CultureInvariant) &&
        digest[7..].Equals(local,StringComparison.OrdinalIgnoreCase);
    internal static async Task<string> Check(string? file){
        if(!Features.On(Mod.Updates) || MusicServices.InCall)return "";
        if(!await busy.WaitAsync(0))return T("Controllo già in corso.","Check already running.");
        try{
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/Monkeyfarina/Farinabook-hub/releases?per_page=10");
            request.Headers.UserAgent.ParseAdd("FarinaBook");
            using var reply=await http.SendAsync(request);
            reply.EnsureSuccessStatusCode();
            using var doc=JsonDocument.Parse(await reply.Content.ReadAsByteArrayAsync());
            var release=doc.RootElement.EnumerateArray().Where(a=>!a.GetProperty("draft").GetBoolean())
                .Select(a=>(tag:Parse(a.GetProperty("tag_name").GetString()??""),body:a))
                .Where(x=>x.tag!=null && x.body.GetProperty("assets").EnumerateArray().Any(IsSetup))
                .OrderByDescending(x=>x.tag).First();
            if(!Features.On(Mod.Updates) || MusicServices.InCall)return "";
            string label="GitHub  ·  v"+release.tag;
            if(file!=null){
                var asset=release.body.GetProperty("assets").EnumerateArray().Single(IsSetup);
                if(!asset.TryGetProperty("digest",out var field) || string.IsNullOrEmpty(field.GetString()))
                    return label+T("   ·   Checksum non disponibile.","   ·   Checksum unavailable.");
                var item=new FileInfo(file);
                if(!item.Name.Equals("FarinaBook-Setup.exe",StringComparison.OrdinalIgnoreCase)||item.Length>600_000_000 ||
                    item.Attributes.HasFlag(FileAttributes.ReparsePoint) || item.FullName.StartsWith(@"\\") || item.Length!=asset.GetProperty("size").GetInt64())
                    return T("File diverso dalla release.","File differs from release.");
                await using var stream=File.OpenRead(item.FullName);
                string hash=Convert.ToHexString(await SHA256.HashDataAsync(stream));
                return Matches(field.GetString(),hash)?label+T("   ·   SHA-256 corrispondente.","   ·   SHA-256 matches."):
                    T("Il file non corrisponde. Non eseguirlo.","File mismatch. Do not run it.");
            }
            var local=FileVersionInfo.GetVersionInfo(typeof(ReleaseCheck).Assembly.Location);
            var installed=new Version(local.FileMajorPart,local.FileMinorPart,local.FileBuildPart);
            bool update=release.tag>installed;
            if(update && Features.On(Mod.Updates) && !MusicServices.InCall)SurfaceEffects.Note(label,Mod.Updates);
            return Message=label+"   ·   "+T("Installata ","Installed ")+installed+(update?T("   ·   Aggiornamento disponibile","   ·   Update available"):"");
        }catch{return Message=T("Controllo GitHub non disponibile.","GitHub check unavailable.");}
        finally{busy.Release();}
    }
    static bool IsSetup(JsonElement e)=>e.GetProperty("name").GetString()=="FarinaBook-Setup.exe";
}
