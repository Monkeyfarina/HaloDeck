using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Threading;
using static UiLanguage;

partial class FarinaBook
{
    FeatureCenter? center;
    void OpenCenter(Mod? id){
        if(testing)return;
        Hide();
        if(center==null){
            center=new(dark);
            center.Closed+=(_,_)=>center=null;
        }
        center.WindowState=WindowState.Normal;
        center.Show();center.Activate();center.Visit(id);
    }
    void StartCenter(){
        Features.Center=OpenCenter;
        Features.OnUi=a=>Dispatcher.BeginInvoke(a);
        Features.Execute=(id,cmd)=>{
            if(FeatureCenter.Quick(id,cmd))return;
            OpenCenter(id);center?.Execute(id,cmd);
        };
        CenterService.Start();
    }
}

internal sealed partial class FeatureCenter:Window
{
    readonly bool dark;
    Brush CanvasTone=>Paint("F3F6FB","151922");
    Brush Paper=>Paint("FFFFFF","202631");
    Brush Ink=>Paint("1B2432","F5F7FC");
    Brush Quiet=>Paint("596577","B0B9CA");
    Brush Accent=>Paint("2458B8","9BC7FF");
    Brush Tint=>Paint("E0EDFF","253E5F");
    Brush Line=>Paint("DFE6EF","303A49");
    Brush Paint(string day,string night)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+(dark?night:day)));
    readonly StackPanel menu=new(),body=new();
    readonly TextBox search=new();
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    readonly TextBlock heading=new(),subtitle=new(),foot=new();
    readonly string[] groups=[T("Mac e batteria","Mac & battery"),T("Produttività","Productivity"),T("Audio e giochi","Audio & games"),T("Intelligenza","Intelligence"),T("Aspetto","Appearance"),T("Estensioni","Extensions")];
    readonly string[] signs=["\uE770","\uE8A7","\uE8D6","\uE945","\uE790","\uE74C"];
    readonly string[] colors=["14795F","235DAE","8345AC","A45118","A83D68","086E87"];
    readonly string[] bright=["7BDEBD","93C6FF","D8ABFF","FFBE87","FFABCF","78D3EF"];
    readonly Border stamp=new(){CornerRadius=new(8),VerticalAlignment=VerticalAlignment.Center,Padding=new(11,6,11,6)};
    int group=-1;
    Mod? current;
    double prior;
    readonly DockPanel root=new();
    TextBlock Label(string value,double size=14,Brush? color=null,bool bold=false,bool icon=false)=>new(){
        Text=value,FontSize=size,Foreground=color??Ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        FontFamily=new FontFamily(icon?"Segoe Fluent Icons":"Segoe UI"),VerticalAlignment=VerticalAlignment.Center,
        TextTrimming=TextTrimming.CharacterEllipsis};
    TextBlock Paragraph(string text){
        var b=Label(text,13,Quiet);b.TextWrapping=TextWrapping.Wrap;b.LineHeight=20;b.Margin=new(0,7,4,10);return b;
    }
    static void Dock(DockPanel parent,UIElement item,Dock side){
        DockPanel.SetDock(item,side);parent.Children.Add(item);
    }
    static Border Box(UIElement child,Brush background,double radius=8)=>new(){Child=child,Background=background,CornerRadius=new(radius)};
    Button Tap(UIElement child,string title,Action click,Brush? color=null){
        var surface=Box(child,color??Brushes.Transparent,8);
        var button=new Button{Content=surface,Cursor=Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            VerticalContentAlignment=VerticalAlignment.Stretch,ToolTip=title,Template=new ControlTemplate(typeof(Button)){
                VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}};
        AutomationProperties.SetName(button,title);
        button.MouseEnter+=(_,_)=>surface.Background=Paint("E9EFF9","333D50");
        button.MouseLeave+=(_,_)=>surface.Background=color??Brushes.Transparent;
        button.IsKeyboardFocusedChanged+=(_,_)=>{surface.BorderBrush=Accent;surface.BorderThickness=new(button.IsKeyboardFocused?1:0);};
        button.Click+=(_,_)=>{try{click();}catch{Status(T("Operazione non riuscita.","Action failed."));}};
        return button;
    }
    Button ActionButton(string caption,Action action,bool primary=false){
        var text=Label(caption,13,primary?Accent:Ink,true);text.Margin=new(15,9,15,9);
        var button=Tap(text,caption,action,primary?Tint:Paper);button.Margin=new(0,0,8,7);return button;
    }
    static Brush RailText=>Brushes.White;
    static Brush RailQuiet=>new SolidColorBrush(Color.FromRgb(169,188,216));
    static Brush RailFill=>new SolidColorBrush(Color.FromRgb(26,35,52));
    Button Nav(string glyph,string title,Action go,bool active=false,string count=""){
        var row=new DockPanel{Margin=new Thickness(10,9,10,9)};
        var icon=Label(glyph,16,active?Brushes.Aquamarine:RailQuiet,false,true);icon.Width=28;
        Dock(row,icon,System.Windows.Controls.Dock.Left);
        if(count!="")Dock(row,Label(count,12,RailQuiet),System.Windows.Controls.Dock.Right);
        row.Children.Add(Label(title,13.5,RailText,active));
        var b=Tap(row,title,go,active?Paint("31435F","31435F"):null);
        b.MouseEnter+=(_,_)=>((Border)b.Content).Background=Paint("354865","354865");
        b.Margin=new(0,2,0,2);return b;
    }
    internal FeatureCenter(bool night){
        dark=night;
        Title=HubBrand.Name+"   ·   FarinaBook";Icon=HubBrand.Icon();
        Background=CanvasTone;Foreground=Ink;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Width=Math.Min(908,SystemParameters.WorkArea.Width);Height=Math.Min(680,SystemParameters.WorkArea.Height);
        MinWidth=Math.Min(690,Width);MinHeight=Math.Min(445,Height);
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        Content=root;root.Background=CanvasTone;
        var rail=new DockPanel{Width=213,Background=RailFill};
        Dock(root,rail,System.Windows.Controls.Dock.Left);
        var logo=new StackPanel{Orientation=Orientation.Horizontal,Margin=new(20,25,10,24)};
        logo.Children.Add(HubBrand.Mark(38));
        var lockup=new StackPanel{Margin=new(12,-2,0,0)};
        lockup.Children.Add(Label(HubBrand.Name,18,RailText,true));
        lockup.Children.Add(Label("FarinaBook",11.5,RailQuiet));
        logo.Children.Add(lockup);
        Dock(rail,logo,System.Windows.Controls.Dock.Top);
        var local=Label("\uE72E",15,Brushes.Aquamarine,false,true);local.Width=23;
        var note=new StackPanel{Orientation=Orientation.Horizontal,Margin=new(21,8,5,21)};
        note.Children.Add(local);note.Children.Add(Label(T("Preferenze locali","Local preferences"),12,RailQuiet));
        Dock(rail,note,System.Windows.Controls.Dock.Bottom);
        var input=new DockPanel{Margin=new(10,7,8,7)};
        var glass=Label("\uE721",15,RailQuiet,false,true);glass.Width=24;Dock(input,glass,System.Windows.Controls.Dock.Left);
        search.Background=Brushes.Transparent;search.Foreground=RailText;search.CaretBrush=RailText;search.BorderThickness=new(0);search.FontSize=13;
        search.MaxLength=64;search.ToolTip=T("Cerca funzioni","Find features")+"   Ctrl+F";
        AutomationProperties.SetName(search,(string)search.ToolTip);
        var field=new Grid();var hint=Label(T("Cerca","Search"),13,RailQuiet);hint.IsHitTestVisible=false;
        field.Children.Add(hint);field.Children.Add(search);input.Children.Add(field);
        var box=Box(input,Paint("29364D","29364D"));box.Margin=new(12,0,12,17);Dock(rail,box,System.Windows.Controls.Dock.Top);
        menu.Margin=new(10,0,10,0);rail.Children.Add(new ScrollViewer{Content=menu,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var bars=new Style(typeof(ScrollBar));
        bars.Setters.Add(new Setter(WidthProperty,10d));
        bars.Setters.Add(new Setter(OpacityProperty,night?.48:.76));
        root.Resources[typeof(ScrollBar)]=bars;
        if(night){
            scroll.Resources[SystemColors.ControlBrushKey]=Paper;
            scroll.Resources[SystemColors.ScrollBarBrushKey]=CanvasTone;
        }
        var main=new DockPanel{Margin=new(29,23,17,14)};root.Children.Add(main);
        heading.FontSize=26;heading.FontWeight=FontWeights.SemiBold;heading.TextTrimming=TextTrimming.CharacterEllipsis;
        subtitle.FontSize=13;subtitle.Foreground=Quiet;subtitle.Margin=new(1,4,10,19);subtitle.TextWrapping=TextWrapping.Wrap;
        var header=new DockPanel{Margin=new(0,0,11,0)};
        Dock(header,stamp,System.Windows.Controls.Dock.Right);
        header.Children.Add(heading);
        Dock(main,header,System.Windows.Controls.Dock.Top);Dock(main,subtitle,System.Windows.Controls.Dock.Top);
        foot.FontSize=12;foot.Foreground=Accent;foot.Margin=new(0,7,0,0);foot.TextWrapping=TextWrapping.Wrap;
        Dock(main,foot,System.Windows.Controls.Dock.Bottom);
        body.Margin=new(0,0,9,0);scroll.Content=body;main.Children.Add(scroll);
        search.TextChanged+=(_,_)=>{hint.Visibility=search.Text==""?Visibility.Visible:Visibility.Hidden;group=-1;Visit(null);};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){e.Handled=true;if(current!=null)Back();else if(search.Text!="")search.Clear();else Close();}
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
        };
        Closed+=(_,_)=>{disposed=true;Remote.Stop();};
        Visit(null);
    }
    bool disposed;
    void Status(string text){if(!disposed)foot.Text=text;}
    void Back(){Visit(null);scroll.ScrollToVerticalOffset(prior);}
    void Group(int index){search.Clear();group=index;Visit(null);}
    void Section(string text){
        var h=Label(text,13,Quiet,true);h.Margin=new(1,10,1,9);body.Children.Add(h);
    }
    void Sidebar(){
        menu.Children.Clear();
        menu.Children.Add(Nav("\uE80A",T("Tutte","All features"),()=>Group(-1),group==-1&&current==null,"32"));
        menu.Children.Add(Nav("\uE73E",T("Attive","Enabled"),()=>Group(-2),group==-2&&current==null,Features.Layout(Features.Settings).Count().ToString()));
        var title=Label(T("CATEGORIE","CATEGORIES"),11,RailQuiet,true);title.Margin=new(10,20,0,6);menu.Children.Add(title);
        for(int i=0;i<groups.Length;i++){
            int index=i;
            menu.Children.Add(Nav(signs[i],groups[i],()=>Group(index),current==null?group==i:Features.Get(current.Value).Group==i));
        }
    }
    internal void Visit(Mod? id){
        if(current==null && id.HasValue)prior=scroll.VerticalOffset;
        if(current==Mod.Connect)Remote.Stop();
        prompt=null;results=null;
        stamp.Background=id==null?Tint:Paper;
        stamp.Child=Label(id==null?Features.Layout(Features.Settings).Count()+" / 32 "+T("attive","enabled"):groups[Features.Get(id.Value).Group],12,Accent,true);
        current=id;body.Children.Clear();Status("");Sidebar();scroll.ScrollToTop();
        if(id is {} item){
            var info=Features.Get(item);
            heading.Text=info.Title;subtitle.Text=info.Description;
            var back=ActionButton("‹   "+T("Indietro","Back"),Back);back.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(back);
            body.Children.Add(Card(info,true));
            if(Features.On(item))Detail(item);
            else body.Children.Add(Paragraph(T("Attiva questa funzione per usarla sulla barra.","Enable this feature to use it on your bar.")));
            return;
        }
        string query=search.Text.Trim();
        heading.Text=query!=""?T("Risultati","Results"):group<0?group==-2?T("Funzioni attive","Enabled features"):T("Funzioni","Features"):groups[group];
        subtitle.Text=T("Scegli cosa usare. Apri una scheda per personalizzarla.","Choose your tools. Open a card to customize it.");
        int n=0;
        foreach(var f in Features.All){
            if(group>=0 && f.Group!=group || group==-2 && !Features.On(f.Id))continue;
            if(query!="" && !(f.Title+" "+f.Description+" "+groups[f.Group]+" "+f.Id).Contains(query,StringComparison.CurrentCultureIgnoreCase))continue;
            if(group<0 && (n==0 || f.Group!=Features.Get(last).Group))Section(groups[f.Group]);
            body.Children.Add(Card(f,false));n++;last=f.Id;
        }
        if(n==0)body.Children.Add(Paragraph(T("Nessuna funzione trovata.","No features found.")));
    }
    Mod last;
    Border Card(AddOn f,bool detail){
        var panel=new DockPanel{Margin=new(7,4,13,4)};
        bool on=Features.On(f.Id);
        var knob=new Ellipse{Width=14,Height=14,Fill=on?Brushes.White:Quiet,Margin=new(4,0,4,0),HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left};
        var track=Box(knob,on?Paint("1464C9","2976D9"):Paint("EBEEF3","404650"),11);
        track.Width=40;track.Height=22;track.BorderThickness=new(on?0:1);track.BorderBrush=Quiet;
        var wrap=new Grid{Width=52,Height=42,VerticalAlignment=VerticalAlignment.Center};wrap.Children.Add(track);
        var toggle=Tap(wrap,(on?T("Disattiva ","Disable "):T("Attiva ","Enable "))+f.Title,()=>Toggle(f.Id));
        Dock(panel,toggle,System.Windows.Controls.Dock.Right);
        var row=new DockPanel{Margin=new(9,8,10,8)};
        var face=Paint(colors[f.Group],bright[f.Group]);
        var glyph=Label(f.Icon,18,face,false,true);glyph.HorizontalAlignment=HorizontalAlignment.Center;
        var badge=Box(glyph,new SolidColorBrush(((SolidColorBrush)face).Color){Opacity=.12},11);
        badge.Width=badge.Height=36;badge.Margin=new(0,0,13,0);Dock(row,badge,System.Windows.Controls.Dock.Left);
        if(!detail)Dock(row,Label("\uE76C",12,Quiet,false,true),System.Windows.Controls.Dock.Right);
        var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(0,0,8,0)};
        lines.Children.Add(Label(detail?T("Disponibile sulla barra","Available on the bar"):f.Title,14,Ink,true));
        var sub=Label(detail?(on?T("Attiva","Enabled"):T("Disattivata","Disabled")):f.Description,12,Quiet);
        sub.TextWrapping=TextWrapping.Wrap;sub.Margin=new(0,3,0,0);lines.Children.Add(sub);row.Children.Add(lines);
        panel.Children.Add(detail?row:Tap(row,f.Title,()=>Visit(f.Id)));
        var card=Box(panel,Paper,12);card.BorderBrush=Line;card.BorderThickness=new(1);card.Margin=new(0,0,0,6);return card;
    }
    void Toggle(Mod id){
        bool was=Features.On(id);
        if(id==Mod.Power && was && Energy.Owned){Visit(id);Status(T("Ripristina prima il piano originale.","Restore the original plan first."));return;}
        Save(Features.Settings with{Enabled=Features.Settings.Enabled^Features.Bit(id)});
    }
    void Save(SuitePrefs next){
        try{
            var y=scroll.VerticalOffset;Features.Save(next);
            if(!Features.On(Mod.Simulator) && HaloEngine.DesktopOpen)HaloEngine.CloseDesktop();
            if(!Features.On(Mod.Connect))Remote.Stop();
            CenterService.Changed();Visit(current);scroll.ScrollToVerticalOffset(y);
            Status(T("Preferenze salvate sul Mac.","Settings saved locally."));
        }catch{Status(T("Salvataggio non riuscito.","Settings could not be saved."));}
    }
    internal void Preview(string prefix){
        foreach(var id in new Mod?[]{null,Mod.Studio,Mod.Power}){
            Visit(id);
            var size=new Size(880,629);root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
            var bitmap=new RenderTargetBitmap(880,629,96,96,PixelFormats.Pbgra32);
            bitmap.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using var file=File.Create(prefix+(id?.ToString()??"All")+".png");png.Save(file);
        }
    }
}
