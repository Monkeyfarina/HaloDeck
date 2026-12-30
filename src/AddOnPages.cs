using System.Text.Json;
using ModuleKey=DeskTools.TileAction;
using static UiLanguage;
internal static class AddOnPages
{
    internal const string FileName="plugins.json";
    internal const string Example="""[{"label":"Focus","page":"Widgets"},{"label":"Windows","page":"Windows"},{"label":"Audio","page":"Output"}]""";
    internal static ModuleKey[] Parse(string json){
        if(json.Length>8192)throw new InvalidDataException();
        using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=3});
        var list=new List<ModuleKey>();
        foreach(var row in doc.RootElement.EnumerateArray()){
            if(list.Count>=20 || row.EnumerateObject().Count()!=2)throw new InvalidDataException();
            string? name=row.GetProperty("label").GetString();
            string? page=row.GetProperty("page").GetString();
            if(string.IsNullOrWhiteSpace(name) || name.Length>20 || name.Any(c=>!(char.IsLetterOrDigit(c)||" +-_.".Contains(c))) ||
                !Enum.TryParse<Mod>(page,out var id) || page!=id.ToString() || !Features.SafeFlow(id))
                throw new InvalidDataException();
            if(Features.On(id))list.Add(new(name,"#"+(int)id,Features.Get(id).Icon));
        }
        return list.ToArray();
    }
    static DateTime last;
    static uint enabled;
    static ModuleKey[]? cache;
    internal static ModuleKey[] Load(){
        try{
            var file=new FileInfo(FileName);
            if(!file.Exists)return [new(T("Configura","Configure"),"manage")];
            if(file.Length>8192 || file.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new InvalidDataException();
            if(cache==null || last!=file.LastWriteTimeUtc || enabled!=Features.Settings.Enabled){
                enabled=Features.Settings.Enabled;
                cache=Parse(File.ReadAllText(file.FullName));last=file.LastWriteTimeUtc;
            }
            return cache;
        }catch{return [new(T("Verifica JSON","Check JSON"),"manage")];}
    }
}
