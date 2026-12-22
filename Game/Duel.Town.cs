using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

/// <summary>Duel'in kasaba, demirci, envanter ve harita kısmı.</summary>
public partial class Duel
{
    enum Page { Fight, Town, Smith, Gear, Map, Gate, Story, Menu }
    Page page;
    static string SoundHint => AudioServer.IsBusMute(0)?"F10   Sesi aç":"F10   Sesi kapat";
    Village town;
    int cursor, formation;
    bool gearMage;  // Ekipman sayfasında Isolde'nin asaları mı gösteriliyor?
    string message="";
    readonly Dictionary<string,Texture2D> atlas=new();
    Texture2D[] icons;
    Texture2D smithSheet;
    static readonly Sword[] Stock={Sword.Steel,Sword.Moon};
    bool VaultCleared => Array.IndexOf(b.Hero.Owned,Sword.Ember)>=0;
    Sword[] Items => page==Page.Smith?Stock:b.Hero.Owned;
    int ListLength => gearMage?StaffGear.All.Length:Items.Length;

    /// <summary>Harita ve kasaba arayüzü görsellerini yükler.</summary>
    void LoadTownArt()
    {
        foreach(string id in new[]{"base-paper-1","border 3","topography1","village solid","watchtower solid","battle","boss","compass","mount1","mount4","pine1 solid","tree4 solid","cave solid"})
            atlas[id]=GD.Load<Texture2D>("res://art/atlas/"+id+".png");
        smithSheet=GD.Load<Texture2D>("res://art/smith/BLACKSMITH.png");
        icons=new Texture2D[5];
        int i=0;
        foreach(int id in new[]{40,39,41,38}) icons[i++]=GD.Load<Texture2D>($"res://art/smith/weapon_{id}.png");
        icons[4]=RelicPreview.CreateBlade();
        TextureFilter=TextureFilterEnum.Nearest;
    }

    /// <summary>Başka bir sayfaya (kasaba, demirci, envanter, harita, savaş) geçer.</summary>
    void Go(Page next)
    {
        page=next;
        paused=false;
        menuCursor=0;
        gearMage=false;
        formation=0;
        if(page!=Page.Story) cursor=page==Page.Gear?Array.IndexOf(Items,b.Hero.Equipped):0;
        message="";
        draft=null;
        town.Visible=page!=Page.Fight;
        yard.Visible=!town.Visible;
        if(town.Visible)
        {
            town.Walk(0,0,clock);
            town.Camera.MakeCurrent();
        }
        else
        {
            yard.Camera.MakeCurrent();
            Display();
        }
    }

    /// <summary>Seçili menü öğesini çalıştırır: haritada savaş başlatır, demircide satın alır, envanterde kuşanır.</summary>
    void Activate()
    {
        if(page==Page.Map && chapter!=Chapter.AshPass || page==Page.Story)
        {
            var region=MapRegions[cursor];
            if(!campaign.IsOpen(region)) return;
            gateLines=StoryBefore(region.Encounter);
            if(page==Page.Map && gateLines!=null) { Go(Page.Story); return; }
            NewDuel(b.Hero,region.Encounter);
            Go(Page.Fight);
            return;
        }
        if(page==Page.Map || page==Page.Gate)
        {
            var dest=page==Page.Gate?Encounter.Tower:MapRegions[cursor].Encounter;
            if(dest==Encounter.Cemetery && b.Hero.MageJoined && formation>0)
                dest=formation==1?Encounter.Patrol:Encounter.Raid;
            if(dest==Encounter.Vault && VaultCleared) return;
            if(dest==Encounter.Tower)
            {
                if(!b.Hero.TowerOpen) return;
                if(!b.Hero.MageJoined && page==Page.Map) { Go(Page.Gate); return; }
            }
            NewDuel(b.Hero,dest);
            Go(Page.Fight);
            return;
        }
        if(gearMage)
        {
            b.Hero.VenomStaff=StaffGear.All[cursor].Venom;
            SaveProgress();
            PlayCue(1.3f);
            message="Kuşandın";
            return;
        }
        var id=Items[cursor];
        bool buy=page==Page.Smith;
        if(buy && !b.Hero.Buy(id))
        {
            message=Array.IndexOf(b.Hero.Owned,id)>=0?"Bu kılıç zaten sende":"Altının yetersiz";
            return;
        }
        b.Hero.Equip(id);
        SaveProgress();
        PlayCue(1.3f);
        message=buy?"Satın aldın ve kuşandın":"Kuşandın";
    }

    /// <summary>Kasaba ve menü sayfalarındaki girdiyi işler.</summary>
    void TownInput(InputEvent e)
    {
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click)
        {
            var p=click.Position;
            if(page==Page.Town)
            {
                if(p.Y>590 && p.X>=100 && p.X<1180)
                    OpenTownMenu((int)((p.X-100)/270));
                else if(p.Y>106 && p.Y<480)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        float x=town.Camera.UnprojectPosition(new(side*4,2.9f,-1.45f)).X;
                        if(Math.Abs(p.X-x)<190) Go(side<0?Page.Smith:Page.Map);
                    }
                }
            }
            else if(page==Page.Gate)
            {
                if(p.Y>620) { Go(Page.Map); cursor=2; }
                else if(p.Y>490) Activate();
            }
            else if(page==Page.Story)
            {
                if(p.Y>620) BackToMap();
                else if(p.Y>490) Activate();
            }
            else if(p.Y>620) Go(Page.Town);
            else if(page==Page.Map)
            {
                if(chapter==Chapter.AshPass && cursor==0 && b.Hero.MageJoined && new Rect2(304,395,322,45).HasPoint(p)) formation=(formation+1)%3;
                else if(p.Y>=493) Activate();
                else if(p.X<316) Go(Page.Town);
                else if(chapter==Chapter.AshPass) cursor=p.X<607?0:p.X<879?1:2;
                else cursor=Array.IndexOf(MapRegions,MapRegions.MinBy(r=>new Vector2(r.X,r.Y).DistanceSquaredTo(p)));
            }
            else if(page==Page.Gear && b.Hero.MageJoined && p.Y<170) SwitchGearCharacter();
            else if(p.X>=155 && p.X<588 && p.Y>=188 && p.Y<188+ListLength*78)
            {
                cursor=(int)((p.Y-188)/78);
                message="";
            }
            else if(new Rect2(659,517,427,58).HasPoint(p)) Activate();
            return;
        }
        if(e is not InputEventKey {Pressed:true,Echo:false} k) return;
        var key=k.Keycode;
        if(key==Key.Escape)
        {
            if(page==Page.Town) OpenPauseMenu();
            else if(page==Page.Gate) { Go(Page.Map); cursor=2; }
            else if(page==Page.Story) BackToMap();
            else Go(Page.Town);
            return;
        }
        if(page==Page.Town)
        {
            if(key==Key.E && Math.Abs(Math.Abs(town.X)-4)<2.2f) Go(town.X<0?Page.Smith:Page.Map);
            if(key==Key.B) OpenTownMenu(0);
            if(key==Key.I) OpenTownMenu(1);
            if(key==Key.C) OpenTownMenu(2);
            if(key==Key.M) OpenTownMenu(3);
            return;
        }
        if(page==Page.Gear && key==Key.Tab && b.Hero.MageJoined) { SwitchGearCharacter(); return; }
        if(page==Page.Map && chapter==Chapter.AshPass && cursor==0 && key==Key.G && b.Hero.MageJoined) { formation=(formation+1)%3; return; }
        if(page==Page.Map && key==Key.Tab) { NextChapter(); return; }
        if(key==Key.Enter || key==Key.KpEnter) { Activate(); return; }
        if(page is Page.Gate or Page.Story) return;
        int count=page==Page.Map?MapRegions.Length:ListLength;
        int change=key is Key.Up or Key.Left or Key.A?-1:key is Key.Down or Key.Right or Key.D?1:0;
        if(change!=0) {cursor=(cursor+count+change)%count; message="";}
    }

    /// <summary>Ekipman sayfasında şövalyenin kılıçları ile Isolde'nin asaları arasında geçiş yapar.</summary>
    void SwitchGearCharacter()
    {
        gearMage=!gearMage;
        cursor=gearMage?(b.Hero.VenomStaff?1:0):Array.IndexOf(Items,b.Hero.Equipped);
        message="";
    }

    /// <summary>Kasaba menüsünden seçilen sayfayı açar.</summary>
    void OpenTownMenu(int index)
    {
        if(index==2) ShowStats();
        else Go(index==0?Page.Smith:index==1?Page.Gear:Page.Map);
    }

    /// <summary>Menü düğmesi çizer.</summary>
    void Banner(string label,int x,int y,int width,bool selected)
    {
        DrawRect(new Rect2(x-width/2,y-30,width,44),new Color(selected?"452b25":"141120ef"));
        DrawRect(new Rect2(x-width/2,y-30,width,44),selected?Gold:Bronze,false,2);
        foreach(int side in new[]{-1,1}) Gem(new(x+width/2*side,y-8),7,selected?Gold:Bronze);
        Text(label,x,y,20,selected?Gold:Paper);
    }

    /// <summary>Açık olan kasaba sayfasını çizer.</summary>
    void DrawTown()
    {
        if(page==Page.Menu) return;
        if(draft!=null) StatHud();
        else if(page==Page.Map) DrawMap();
        else if(page==Page.Gate) TowerGate();
        else if(page==Page.Story) StoryGate();
        else if(page!=Page.Town) DrawGear();
        else
        {
            for(int i=0;i<40;i++)
            {
                DrawRect(new Rect2(0,i*4,1280,4),new Color(Ink,.91f-i*.023f));
                DrawRect(new Rect2(0,715-i*5,1280,5),new Color(Ink,1-i*.025f));
            }
            Text("KÜL GEÇİDİ",640,54,34,Gold);
            Text("KARA YEMİN    v0.8",640,83,16,Paper);
            Text($"SV. {b.Hero.Level}    {b.Hero.Weapon.Name}",174,53,21,Paper);
            Text($"{b.Hero.Gold} ALTIN",1130,53,21,Gold);
            var (goal,tone)=campaign.Finale?("Kral yenildi   ·   Kara Yemin bozuldu",Gold)
                :b.Hero.WarriorJoined?("Ekip   4 / 4   ·   Yeni görev   Taht Salonu",Crimson)
                :b.Hero.HunterJoined?(b.Hero.Cleared.Contains(Encounter.Cells)?"Ekip   3 / 4   ·   Isolde, Sylvaine":"Yeni bölüm   Kral'ın Yolu",Leaf)
                :b.Hero.MageJoined?(b.Hero.Cleared.Contains(Encounter.Trail)?"Ekip   2 / 4   ·   Isolde":"Yeni bölüm   Sisli Orman",Violet)
                :b.Hero.TowerOpen?("Yeni görev   Büyücü Kulesi",Ice):("Görev   Kemik Bekçisi",Ice);
            Text(goal,1050,87,17,tone);
            foreach(int side in new[]{-1,1})
            {
                var p=town.Camera.UnprojectPosition(new(side*4,2.9f,-1.45f));
                bool close=Math.Abs(town.X-4*side)<2.2f;
                if(p.X>80 && p.X<1200)
                    Banner((close?"E   ":"")+(side<0?"Demirci":"Seferler"),(int)p.X,(int)p.Y,172,close);
            }
            var flame=town.Camera.UnprojectPosition(new(-4.75f,.86f,-1.45f));
            for(int i=0;i<22;i++)
            {
                float t=(clock*(.62f+i%4*.2f)+i*.37f)%1;
                DrawRect(new Rect2(flame+new Vector2(MathF.Sin(i*3+clock)*t*39,-t*77),new(4,4)),new Color(Gold,1-t));
            }
            int available=b.Hero.Points+(b.Hero.Mage?.Points??0)+(b.Hero.Hunter?.Points??0)+(b.Hero.Warrior?.Points??0);
            string[] labels={"B   Demirci","I   Ekipman","C   Karakter"+(available>0?" +"+available:""),"M   Harita"};
            for(int i=0;i<4;i++) Banner(labels[i],235+i*270,635,244,i==3);
            Text($"A / D   Yürü        E   Etkileşim        {SoundHint}        ESC   Menü",640,692,18,Paper);
        }
        if(saveError!="") Text(saveError,640,591,17,new("ff8773"));
    }

    /// <summary>Kılıç simgesini çizer.</summary>
    void Icon(Sword id,Vector2 point,float size)
    {
        var icon=icons[(int)id];
        DrawSetTransform(point,id==Sword.Ember?-.6f:.65f);
        var dim=icon.GetSize()*(size/Math.Max(icon.GetWidth(),icon.GetHeight()));
        DrawTextureRect(icon,new Rect2(-dim/2,dim),false);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Demirci veya envanter listesini ve seçili kılıcın karşılaştırmasını çizer.</summary>
    void DrawGear()
    {
        if(gearMage) { DrawStaffGear(); return; }
        bool buy=page==Page.Smith;
        var hero=b.Hero;
        Sword id=Items[cursor];
        var gear=Gear.Get(id);
        bool owned=Array.IndexOf(hero.Owned,id)>=0;
        Color rarity=LootColors[(int)gear.Rarity];
        DrawRect(new Rect2(0,0,1280,720),new Color("080617ad"));
        Panel(115,87,1050,533);
        Text(buy?"DEMİRCİ":hero.MageJoined?"EKİPMAN · ALDRIC":"EKİPMAN",buy||!hero.MageJoined?338:398,147,31,Gold);
        Text($"{hero.Gold} ALTIN",1010,143,21,Gold);
        Text("Kuşanılan   "+hero.Weapon.Name,690,143,19,Paper);
        DrawLine(new(150,166),new(1130,166),Bronze,2);
        for(int i=0;i<Items.Length;i++)
        {
            int y=188+i*78;
            Sword item=Items[i];
            var info=Gear.Get(item);
            DrawRect(new Rect2(155,y,427,71),new Color(i==cursor?"403046":"211e31"));
            if(i==cursor) DrawRect(new Rect2(155,y,427,71),Gold,false,2);
            Icon(item,new(196,y+35),58);
            Text(info.Name,330,y+43,22,LootColors[(int)info.Rarity]);
            Text(hero.Equipped==item?"Kuşanıldı":buy?Array.IndexOf(hero.Owned,item)>=0?"Sende":info.Price+" altın":"",515,y+42,16,Gold);
        }
        if(buy)
        {
            DrawTextureRectRegion(smithSheet,new Rect2(240,369,238,198),new Rect2((int)(clock*8)%7*96,0,96,80));
        }
        DrawLine(new(617,187),new(617,579),new("55425c"),2);
        Icon(id,new(710,241),115);
        Text(gear.Name,938,235,27,rarity);
        Text($"{Rarities[(int)gear.Rarity]}    +%{gear.Power} hasar",938,268,18,rarity);
        var candidate=hero with { Equipped=id };
        int change=candidate.PerfectHeavy-hero.PerfectHeavy;
        Color gain=change>0?Ice:change<0?new("ff9378"):Paper;
        DrawRect(new Rect2(642,313,458,63),new Color("241f34"));
        Text("Kusursuz ağır vuruş",783,340,18,Paper);
        Text("Kritik hariç",783,362,15,Steel);
        Text($"{candidate.PerfectHeavy}   ({change:+0;-0;0})",1017,354,23,gain);
        Text($"{gear.Heavy}    /    {gear.Chain}",871,410,20,Paper);
        Text($"Tut ve bırak    /    {gear.Beats} vuruş    /    {gear.Pace:0.00} sn",871,439,17,Steel);
        Text(gear.Passive,871,482,19,Ice);
        string action=hero.Equipped==id?"Kuşanıldı":"ENTER   Kuşan";
        if(buy) action=owned?"Zaten sende":hero.Gold<gear.Price?$"{gear.Price-hero.Gold} altın eksik":$"ENTER   Satın al ve kuşan   ({gear.Price})";
        Banner(message!=""?message:action,871,555,424,true);
        Text(GearHint,640,666,20,Paper);
    }

    string GearHint => page==Page.Gear && b.Hero.MageJoined
        ? "Yön tuşları   Seç        ENTER   Onayla        TAB   Karakter değiştir        ESC   Kasaba"
        : "Yön tuşları   Seç          ENTER   Onayla          ESC   Kasaba";

    /// <summary>Ekipman sayfasının Isolde görünümü: asaların listesi ve seçili asanın bilgisi.</summary>
    void DrawStaffGear()
    {
        var staff=StaffGear.All[cursor];
        DrawRect(new Rect2(0,0,1280,720),new Color("080617ad"));
        Panel(115,87,1050,533);
        Text("EKİPMAN · ISOLDE",398,147,31,Violet);
        Text("Kuşanılan   "+b.Hero.Staff,900,143,19,Paper);
        DrawLine(new(150,166),new(1130,166),Bronze,2);
        for(int i=0;i<StaffGear.All.Length;i++)
        {
            int y=188+i*78;
            var item=StaffGear.All[i];
            DrawRect(new Rect2(155,y,427,71),new Color(i==cursor?"403046":"211e31"));
            if(i==cursor) DrawRect(new Rect2(155,y,427,71),Violet,false,2);
            Text(item.Name,330,y+43,22,item.Venom?new Color("b9ff92"):Ice);
            Text(b.Hero.VenomStaff==item.Venom?"Kuşanıldı":"",515,y+42,16,Gold);
        }
        DrawLine(new(617,187),new(617,579),new("55425c"),2);
        DrawTextureRectRegion(companion[0],new Rect2(650,180,130,168),
            new Rect2((int)(clock*8)%8*250+92,56,85,110),new Color(1.7f,1.5f,2));
        Text(staff.Name,938,235,27,staff.Venom?new Color("b9ff92"):Ice);
        Text("Isolde'nin asası",938,268,18,Violet);
        Text($"{staff.Heavy}    /    Ay Şifası",871,410,20,Paper);
        Text("Tut ve bırak    /    2 vuruş, alan + şifa",871,439,17,Steel);
        Text(staff.Passive,871,482,19,Ice);
        Banner(message!=""?message:b.Hero.VenomStaff==staff.Venom?"Kuşanıldı":"ENTER   Kuşan",871,555,424,true);
        Text(GearHint,640,666,20,Paper);
    }

    /// <summary>Hikâye ekranından haritaya, aynı bölge seçili olarak döner.</summary>
    void BackToMap()
    {
        int keep=cursor;
        Go(Page.Map);
        cursor=keep;
    }

    /// <summary>Kule kapısı ekranını çizer.</summary>
    void TowerGate()
    {
        DrawRect(new Rect2(0,0,1280,720),new Color("080617cd"));
        Panel(126,115,1028,486);
        Text("BÜYÜCÜ KULESİ",640,183,32,Gold);
        DrawLine(new(166,211),new(1114,211),Bronze,2);
        DrawTextureRectRegion(companion[0],new Rect2(191,238,187,242),
            new Rect2((int)(clock*8)%8*250+92,56,85,110),new Color(1.7f,1.5f,2));
        Text("ISOLDE",278,520,23,Violet);
        Text("Mührün ardında",742,277,26,Violet);
        Text("Kral, köyün adını ölüler defterine yazmamı istedi.",747,335,19,Paper);
        Text("Kalemi kırdım. O günden beri bu kuledeyim.",747,373,19,Paper);
        Text("Mühürdar'ı devir. Saraya giden yolu biliyorum.",747,430,19,Ice);
        Banner("ENTER   Mührü kır",746,529,366,true);
        Text("ESC   Haritaya dön",640,657,19,Paper);
    }

    /// <summary>Dünya haritasını ve gidilebilecek yerleri çizer.</summary>
    void DrawMap()
    {
        void Stamp(string name,float x,float y,float size,float alpha=1)
        {
            var tex=atlas[name];
            var dim=tex.GetSize()*(size/Math.Max(tex.GetWidth(),tex.GetHeight()));
            DrawTextureRect(tex,new Rect2(new Vector2(x,y)-dim/2,dim),false,new Color(1,1,1,alpha));
        }
        Rect2 sheet=new(0,0,1280,720);
        DrawRect(sheet,Ink);
        DrawTextureRect(atlas["base-paper-1"],sheet,false);
        DrawTextureRect(atlas["topography1"],sheet,false,new Color(1,1,1,.15f));
        DrawTextureRect(atlas["border 3"],sheet,false);
        Stamp("compass",176,163,133,.76f);
        for(int i=0;i<17;i++) Stamp(i%2==0?"mount4":"mount1",295+i*48,164+MathF.Sin(i*.65f)*36,93+i%4*15,.56f);
        for(int i=0;i<43;i++) Stamp(i%3==1?"tree4 solid":"pine1 solid",107+i*25,452+MathF.Sin(i*.47f)*24,45+i%5*6,.73f);
        if(campaign.Unlocked(Chapter.Mistwood))
        {
            var next=chapter;
            do next=(Chapter)(((int)next+1)%Enum.GetValues<Chapter>().Length);
            while(!campaign.Unlocked(next));
            Banner("TAB   "+ChapterName(next),1080,84,250,false);
        }
        if(chapter!=Chapter.AshPass)
        {
            DrawForestMap();
            Banner("Yön tuşları   Bölge seç      ESC   Kasaba",640,666,516,false);
            return;
        }
        DrawDashedLine(new(192,331),new(467,287),Ink,4,14);
        DrawDashedLine(new(467,287),new(753,357),Ink,4,14);
        DrawDashedLine(new(467,287),new(1020,266),Ink,4,14);
        Stamp("village solid",192,322,136);
        Stamp("battle",467,287,85);
        Stamp("cave solid",753,339,133);
        Stamp("boss",818,291,43);
        Stamp("watchtower solid",1020,262,154);
        Banner("Kül Geçidi",192,406,183,false);
        Banner("Kül Mezarlığı",467,363,218,cursor==0);
        Banner("Kor Mahzeni",753,418,216,cursor==1);
        Banner("Büyücü Kulesi",1020,368,246,cursor==2);
        Banner("SEFER HARİTASI",640,84,320,false);
        if(cursor==0 && b.Hero.MageJoined)
            Banner($"G   Düşman sayısı   {formation+1}",465,425,316,true);
        Panel(151,498,978,119);
        Text(cursor switch {0=>formation switch {1=>"Devriye   /   2 düşman",2=>"Pusu   /   3 düşman",_=>"Kemik Bekçisi   /   260 can"},1=>"Kor Muhafızı   /   440 can",_=>"Mühürdar   /   380 can"},435,546,24,Paper);
        var reward=cursor==0?Sword.Bone:Sword.Ember;
        bool earned=Array.IndexOf(b.Hero.Owned,reward)>=0;
        if(cursor==0 && formation>0) Text(formation==1?"Kalkan ve Akıncı   /   90 altın":"Kalkan, Akıncı ve Kâhin   /   135 altın",435,582,18,Gold);
        else if(cursor==2)
            Text(b.Hero.MageJoined?"Isolde ekibinde   /   Kule yankısı":b.Hero.TowerOpen?"Ödül     Isolde ekibe katılır":"Önce Kemik Bekçisi'ni yen",435,582,18,Violet);
        else Text((cursor==0?"Ana yol":"İsteğe bağlı")+"     "+Gear.Get(reward).Name+(earned?"  (alındı)":""),435,582,18,cursor==0?Ice:Gold);
        bool locked=cursor==1 && VaultCleared || cursor==2 && !b.Hero.TowerOpen;
        Banner(locked?(cursor==2?"Kule kilitli":"Muhafız yenildi"):"ENTER    Savaşa gir",912,566,326,!locked);
        Banner("Yön tuşları   Bölge seç      ESC   Kasaba",640,666,516,false);
    }
}
