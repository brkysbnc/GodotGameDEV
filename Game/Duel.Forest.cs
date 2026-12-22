using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

/// <summary>Duel'in Sisli Orman kısmı: orman yaratıklarının görselleri, bölüm haritası ve hikâye ekranları.</summary>
public partial class Duel
{
    // Monsters Creatures Fantasy (LuizMelo, CC0): 150x150 kareler. Sıra iskelet sayfalarıyla aynı: bekle, koş, saldır, darbe, ölüm.
    const int CreatureFrame = 150;
    static readonly string[] CreatureSheets = {"Idle","Run","Attack","Take Hit","Death"};
    // İskelet sayfalarının kare sayıları. Yaratık kareleri bunlara oranlanarak seçilir.
    static readonly int[] UndeadFrames = {39,8,28,7,31};
    static readonly Dictionary<Creature,string> CreatureFolders = new() {
        [Creature.Goblin]="goblin", [Creature.Mushroom]="mushroom", [Creature.Eye]="flying-eye", [Creature.King]="king" };
    // Medieval King Pack 2 (LuizMelo, CC0): 160x111 kareler, saldırı sayfası Attack1.
    static readonly Vector2I KingFrame = new(160,111);
    /// <summary>Yaratığın bir karesinin boyutu (orman paketleri 150x150, Kral 160x111).</summary>
    static Vector2I FrameOf(Creature look) => look==Creature.King?KingFrame:new(CreatureFrame,CreatureFrame);
    // Tur sırası portresi için her yaratığın idle karesindeki yüz bölgesi.
    static readonly Dictionary<Creature,Rect2> CreatureFaces = new() {
        [Creature.Goblin]=new(60,64,28,26), [Creature.Mushroom]=new(62,62,26,24), [Creature.Eye]=new(60,62,36,30),
        [Creature.King]=new(70,49,24,22) };
    readonly Dictionary<Creature,Texture2D[]> creatures = new();
    Campaign campaign;
    Chapter chapter;
    Line[] gateLines;

    /// <summary>Orman yaratıklarının animasyon görsellerini yükler.</summary>
    void LoadCreatures()
    {
        foreach(var (look,folder) in CreatureFolders)
        {
            var sheets=new Texture2D[CreatureSheets.Length];
            for(int i=0;i<sheets.Length;i++)
            {
                string root=look==Creature.King?"res://art/king/":$"res://art/creatures/{folder}/";
                string path=root+CreatureSheets[i]+".png";
                if(!ResourceLoader.Exists(path)) path=root+CreatureSheets[i]+"1.png";
                sheets[i]=GD.Load<Texture2D>(ResourceLoader.Exists(path)?path:root+"Idle.png");
            }
            creatures[look]=sheets;
        }
    }

    /// <summary>
    /// Bir yaratığın karesini seçer. sheet ve frame iskelet animasyonu için hesaplanan değerlerdir,
    /// burada yaratığın daha kısa sayfasına oranlanır. Saldırıda kalkış, bekleme, iniş ve toparlanma ayrı eşlenir.
    /// </summary>
    void CreaturePose(Sprite3D sprite,Creature look,int sheet,int frame,int seed=0)
    {
        var tex=creatures[look][sheet];
        var size=FrameOf(look);
        int count=tex.GetWidth()/size.X;
        // Saldırı: kalkış kareleri, havada bekleme, temas ve toparlanma. 8 karelik sayfada 0-4, 5, 6, 7 olur.
        int hold=count>=8?count*5/8:Math.Max(0,count/2-1);
        int f=sheet switch {
            0=>(int)(clock*8+seed)%count,
            2=>frame<14?frame*hold/14:frame==14?hold:frame<20?hold+1:hold+2,
            _=>frame*count/UndeadFrames[sheet] };
        sprite.Texture=tex;
        sprite.RegionRect=new(size.X*Math.Clamp(f,0,count-1),0,size.X,size.Y);
    }

    /// <summary>Savaş ekranının üst başlığı: bölgenin haritadaki adı.</summary>
    string RoomTitle => b.Tower?"BÜYÜCÜ KULESİ":b.Boss?"KOR MAHZENİ":
        Upper(Array.Find(Campaign.Regions,r=>r.Encounter==b.Location)?.Name ?? "Kül Mezarlığı");

    /// <summary>Türkçe büyük harf: i İ olur, ı I olur (ToUpperInvariant bunu yapmaz).</summary>
    static string Upper(string text) => text.Replace('i','İ').Replace('ı','I').ToUpperInvariant();

    /// <summary>Haritada açık olan bölümün bölgeleri.</summary>
    Region[] MapRegions => Campaign.Of(chapter);

    /// <summary>Haritada bir sonraki açık bölüme geçer (TAB).</summary>
    void NextChapter()
    {
        var next=chapter;
        do next=(Chapter)(((int)next+1)%Enum.GetValues<Chapter>().Length);
        while(!campaign.Unlocked(next));
        if(next==chapter) return;
        chapter=next;
        cursor=0;
        formation=0;
    }

    /// <summary>Bölgeye girmeden önce gösterilecek hikâye satırları (yoksa null).</summary>
    Line[] StoryBefore(Encounter dest) => dest switch {
        Encounter.Trail when !b.Hero.Cleared.Contains(Encounter.Trail) => Campaign.MistwoodIntro,
        Encounter.Snare when !b.Hero.HunterJoined => Campaign.SnareGate,
        Encounter.Cells when !b.Hero.Cleared.Contains(Encounter.Cells) => Campaign.PalaceIntro,
        Encounter.Keep when !b.Hero.WarriorJoined => Campaign.KeepGate,
        Encounter.Throne when !b.Hero.Cleared.Contains(Encounter.Throne) => Campaign.ThroneGate,
        _ => null };

    /// <summary>Bölüm haritasının başlığı, başlangıç noktası ve görseli.</summary>
    static (string Title,string Start,string Stamp) ChapterInfo(Chapter c) => c==Chapter.Palace
        ? ("KRAL'IN YOLU","Yol Ayrımı","compass") : ("SİSLİ ORMAN","Orman Girişi","tree4 solid");
    static string ChapterName(Chapter c) => c switch { Chapter.Mistwood=>"Sisli Orman", Chapter.Palace=>"Kral'ın Yolu", _=>"Kül Geçidi" };

    /// <summary>Sisli Orman veya Kral'ın Yolu haritasını çizer. Bölgeler ve yol ayrımı Campaign tablosundan gelir.</summary>
    void DrawForestMap()
    {
        var regions=MapRegions;
        for(int i=0;i<regions.Length;i++)
        {
            var r=regions[i];
            Vector2 from=r.From<0?new(192,331):new(Campaign.Regions[r.From].X,Campaign.Regions[r.From].Y);
            DrawDashedLine(from,new(r.X,r.Y),campaign.IsOpen(r)?Ink:new Color(Ink,.35f),4,14);
        }
        var info=ChapterInfo(chapter);
        MapStamp(info.Stamp,192,322,120);
        Banner(info.Start,192,406,183,false);
        for(int i=0;i<regions.Length;i++)
        {
            var r=regions[i];
            MapStamp(r.Stamp,r.X,r.Y,r.Size,campaign.IsOpen(r)?1:.45f);
            Banner(r.Name,(int)r.X,(int)r.Y+76,226,cursor==i);
        }
        Banner(info.Title,640,84,320,false);
        var selected=regions[cursor];
        bool open=campaign.IsOpen(selected);
        bool cleared=b.Hero.Cleared.Contains(selected.Encounter);
        Panel(151,498,978,119);
        Text(selected.Name,435,546,24,Paper);
        string note=!open?"Önce "+Array.Find(Campaign.Regions,x=>x.Encounter==selected.Requires).Name+" bölgesini geç"
            :selected.Encounter==Encounter.Snare && !b.Hero.HunterJoined?"Ödül     Sylvaine ekibe katılır"
            :selected.Encounter==Encounter.Keep && !b.Hero.WarriorJoined?"Ödül     Kaelen ekibe katılır"
            :selected.Encounter==Encounter.Throne && campaign.Finale?"Kral yenildi   /   Defter yandı"
            :selected.Detail+(cleared?"   (geçildi)":"");
        Color tone=!open?Steel:selected.Encounter switch { Encounter.Snare=>Leaf, Encounter.Keep=>Crimson, _=>Gold };
        Text(note,435,582,18,tone);
        Banner(open?"ENTER    Savaşa gir":"Bölge kilitli",912,566,326,open);
    }

    /// <summary>Haritaya bir atlas görseli basar.</summary>
    void MapStamp(string name,float x,float y,float size,float alpha=1)
    {
        var tex=atlas[name];
        var dim=tex.GetSize()*(size/Math.Max(tex.GetWidth(),tex.GetHeight()));
        DrawTextureRect(tex,new Rect2(new Vector2(x,y)-dim/2,dim),false,new Color(1,1,1,alpha));
    }

    /// <summary>Konuşmacının portresini (Isolde, Sylvaine veya şövalye) diyalog ekranına çizer.</summary>
    void Portrait(Fighter who,Rect2 dst)
    {
        if(who==Fighter.Mage)
            DrawTextureRectRegion(companion[0],dst,new Rect2((int)(clock*8)%8*250+92,56,85,110),new Color(1.7f,1.5f,2));
        else if(who==Fighter.Hunter)
            DrawTextureRectRegion(huntress[0],dst,new Rect2((int)(clock*9)%8*HunterFrame+52,48,50,52),new Color(1.45f,1.45f,1.4f));
        else if(who==Fighter.Warrior)
            DrawTextureRectRegion(warrior[0],dst,new Rect2((int)(clock*9)%10*WarriorFrame+60,50,50,52),new Color(1.5f,1.45f,1.4f));
        else if(who==Fighter.Enemy) KingPortrait(dst,true);
        else DrawTextureRectRegion(yard.Hero.Texture,dst,new Rect2(14*144+44,64+14,50,48),new Color(2,2,2));
    }

    /// <summary>Bölge öncesi hikâye ekranını çizer: konuşmacının portresi ve satırlar.</summary>
    void StoryGate()
    {
        DrawRect(new Rect2(0,0,1280,720),new Color("061108cd"));
        Panel(126,115,1028,486);
        var dest=MapRegions[cursor];
        Text(Upper(dest.Name),640,183,32,Gold);
        DrawLine(new(166,211),new(1114,211),Bronze,2);
        var lead=gateLines[0].Speaker;
        Portrait(lead,new Rect2(191,238,187,242));
        Text(NameOf(lead),278,520,23,ColorOf(lead));
        for(int i=0;i<gateLines.Length;i++)
        {
            var line=gateLines[i];
            Text(line.Speaker==lead?line.Text:NameOf(line.Speaker)+":  "+line.Text,747,300+i*52,19,i==gateLines.Length-1?Ice:Paper);
        }
        Banner("ENTER   Yola çık",746,529,366,true);
        Text("ESC   Haritaya dön",640,657,19,Paper);
    }
}
