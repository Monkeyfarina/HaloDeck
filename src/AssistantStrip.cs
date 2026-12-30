using System.Diagnostics;
using WindowsTouchBar.Events;
using Shortcut=WorkContext.Shortcut;

// Default Windows shortcuts for the unified desktop app. No chat contents,
// clipboard operations, submission keys or automatic commands on window changes.
internal static class AssistantKeys
{
    const ushort Ctrl=17,Shift=16,Alt=18;
    const string AppId=WorkContext.AssistantFamily+"!App";
    internal static bool Installed{
        get{
            try{return Windows.ApplicationModel.AppInfo.GetFromAppUserModelId(AppId)!=null;}
            catch{return false;}
        }
    }
    internal static void Open(){
        if(!Installed)return;
        try{
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                @"shell:AppsFolder\"+AppId){UseShellExecute=false});
        }catch(Exception e) when(e is System.ComponentModel.Win32Exception or InvalidOperationException){ }
    }
    static readonly Shortcut[] chat=[
        new("Nuova",78,Ctrl),new("Cerca",70,Ctrl),new("Modelli",77,Alt),
        new("Impegno",77,Ctrl,Shift),new("Comandi",80,Ctrl,Shift),new("Prima",33,Ctrl),new("Dopo",34,Ctrl)];
    static readonly Shortcut[] code=[
        new("Apri Codex",51,Alt),new("Cerca file",80,Ctrl),new("Albero",69,Ctrl,Shift),
        new("Revisione",71,Ctrl,Shift),new("Chat a lato",83,Ctrl,Alt),new("Pannello",74,Ctrl),new("In attesa",65,Ctrl,Alt)];
    static readonly string[] chatEn=["New chat","Find","Models","Effort","Commands","Previous","Next"];
    static readonly string[] codeEn=["Open Codex","Find files","Files","Review","Side chat","Panel","Attention"];
    internal static Shortcut[] For(bool workspace)=>workspace?code:chat;
    internal static string Name(bool workspace,int i)=>UiLanguage.Italian?For(workspace)[i].Caption:(workspace?codeEn:chatEn)[i];
    internal static readonly string[] ChatIcons=["\uE710","\uE721","\uE8B1","\uE945","\uE756","\uE76B","\uE76C"];
    internal static readonly string[] CodeIcons=["\uE8A7","\uE721","\uE8B7","\uE73E","\uE8BD","\uE8A1","\uEA8F"];
}

internal sealed partial class DeskTools
{
    // Switching tool sets changes only the strip. "Open Codex" is a separate, explicit action.
    bool codeTools,codeDown;
    int assistantX;
    static readonly int[] aiEdges=[0,104,310,490,700,888,1064,1264,1480,1670,1852,2008];
    internal static int AssistantCell(int x){
        if(x<0 || x>=aiEdges[^1])return -1;
        for(int i=1;i<aiEdges.Length;i++)if(x<aiEdges[i])return i-1;
        return -1;
    }
    int AssistantTouch(TouchEventType type,int x,long now){
        int key=AssistantCell(x);
        if(type==TouchEventType.TouchDown){
            Cancel();
            menuSwipe.Begin(x);
            assistantX=x;codeDown=codeTools;
            start=key;pressedPage=Office;pressedAt=now;pressed=active;
        }
        if(start<0 || key<0 || pressedPage!=Office || pressed!=active || codeDown!=codeTools ||
           now-pressedAt>8000 || MusicServices.InCall){Cancel();return Office;}
        if(menuSwipe.Consume(x,2008,key!=start,type,out bool back)){
            if(type==TouchEventType.TouchUp){
                Cancel();
                if(back && !codeTools)return 0;
                if(back)codeTools=false;
                else if(x-assistantX<=-126)codeTools=true;
            }
            return Office;
        }
        if(type!=TouchEventType.TouchUp)return Office;
        try{
            if(key==0)return 0;
            if(key==10)return Mixer;
            if(key is 1 or 2){codeTools=key==2;return Office;}
            if(!pressed.Send(key-3,codeDown)){
                notice=T("Verifica finestra","Check window");noticeUntil=now+1250;scanAt=0;
            }
            return Office;
        }finally{Cancel();}
    }
    void DrawAssistant(Graphics g,long now){
        var mint=Color.FromArgb(119,235,202);
        var ice=Color.FromArgb(154,208,255);
        var white=Color.FromArgb(247,249,252);
        var tint=codeTools?ice:mint;
        using var font=new Font("Segoe UI Semibold",24,GraphicsUnit.Pixel);
        using var icon=new Font("Segoe Fluent Icons",26,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,
            LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
        void Label(string s,int x,int w,Color color,Font face){
            using var brush=new SolidBrush(color);
            g.DrawString(s,face,brush,new RectangleF(x,1,w,58),fmt);
        }
        for(int k=0;k<11;k++){
            int left=aiEdges[k]+4,w=aiEdges[k+1]-aiEdges[k]-8;
            var bg=k==1 && !codeTools?Color.FromArgb(17,61,52):k==2 && codeTools?Color.FromArgb(28,57,90):DeckFrame.Slate;
            DeckFrame.Draw(g,left,w,bg,start==k);
            if(k==0)Label("\uE80F",left,w,white,icon);
            else if(k==10){
                Label("\uE9E9",left+3,47,ice,icon);
                Label("Mixer",left+43,w-53,white,font);
            }else if(k is 1 or 2){
                bool selected=(k==2)==codeTools;
                Label(k==1?"ChatGPT":"Codex",left,w,selected?tint:Color.Silver,font);
                if(selected){
                    using var marker=new SolidBrush(tint);
                    g.FillRoundedRectangle(marker,new RectangleF(left+w/2-24,49,48,4),new SizeF(4,4));
                }
            }else{
                int i=k-3;
                Label((codeTools?AssistantKeys.CodeIcons:AssistantKeys.ChatIcons)[i],left+3,45,tint,icon);
                Label(AssistantKeys.Name(codeTools,i),left+43,w-52,white,font);
            }
        }
        if(now<noticeUntil){
            DeckFrame.Draw(g,aiEdges[5]+4,aiEdges[7]-aiEdges[5]-8,DeckFrame.Active);
            Label(notice,aiEdges[5],aiEdges[7]-aiEdges[5],white,font);
        }
    }
}
