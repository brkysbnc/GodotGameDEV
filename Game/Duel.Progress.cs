using Godot;
using System;
using System.IO;
using System.Text.Json;

/// <summary>Duel'in karakter ekranı ve kayıt kısmı.</summary>
public partial class Duel
{
    static readonly string[] StatNames={"Güç","Canlılık","Dayanıklılık","Ustalık","Şans","Hız"};
    static readonly string[] Benefits={"+%3 hasar","+8 can","%2 koruma","+%5 karşı vuruş","+%1 kritik","+1 sıra hızı"};
    static readonly string[] LootNames={"Kemik Parçası","Ay Taşı","Ruh Kristali","Kül Tacı"};
    static readonly string[] Rarities={"Normal","Nadir","Epik","Efsanevi"};
    static readonly Color[] LootColors={new("d1d0da"),new("73bcff"),new("cc8eff"),new("ffac4b")};
    const int RowTop=204, RowHeight=48;
    static readonly Rect2 Confirm=new(564,542,280,54), Back=new(862,542,264,54);
    Member draft;
    Fighter statPage;
    bool magePage => statPage==Fighter.Mage;
    bool hunterPage => statPage==Fighter.Hunter;
    bool warriorPage => statPage==Fighter.Warrior;
    Member Current => MemberOf(statPage);
    int selected;
    string savePath, saveError="";
    float noticeUntil;
    bool Dirty => draft!=null && draft.Points!=Current.Points;
    bool Ended => b.Phase==Phase.End;

    /// <summary>Kayıt dosyasını yükler. Kayıt bozuksa yeni oyun başlatır ve uyarı gösterir.</summary>
    Progress LoadProgress()
    {
        if(preview) return new Progress();
        if(tour) return new Progress { Gold=150 };
        savePath=ProjectSettings.GlobalizePath("user://progress.json");
        try { return SaveGame.Load(savePath); }
        catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning(e.Message);
            savePath=null;
            saveError="Kayıt okunamadı. Dosya korunuyor, ilerleme geçici.";
            return new Progress();
        }
    }

    /// <summary>İlerlemeyi kaydeder, hata olursa ekranda gösterir.</summary>
    void SaveProgress()
    {
        if(savePath==null) return;
        try
        {
            SaveGame.Store(savePath,b.Hero);
            saveError="";
            noticeUntil=clock+1.6f;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(e.Message);
            saveError="Kayıt yazılamadı. İlerleme bu oturumda kalacak.";
        }
    }

    /// <summary>Karakter ekranını açar. Değişiklikler önce taslak (draft) üzerinde yapılır.</summary>
    void ShowStats(Fighter who=Fighter.Knight)
    {
        statPage=Array.IndexOf(Joined,who)>=0?who:Fighter.Knight;
        draft=Current with {Stats=(int[])Current.Stats.Clone()};
        selected=0;
    }

    /// <summary>Seçili stata taslakta puan ekler veya geri alır.</summary>
    void Adjust(int change)
    {
        if(change>0) draft.Spend((Stat)selected);
        else if(draft.Stats[selected]>Current.Stats[selected]) draft.Stats[selected]--;
    }

    /// <summary>Taslaktaki stat değişikliklerini onaylar ve kaydeder. Canlılık arttıysa savaştaki can da artar.</summary>
    void ConfirmStats()
    {
        if(!Dirty) return;
        int gain=(draft.Stats[1]-Current.Stats[1])*8;
        Current.Stats=(int[])draft.Stats.Clone();
        var ally=b.Member(statPage);
        if(!Ended && ally!=null && ally.Hp>0) ally.Hp+=gain;
        SaveProgress();
        PlayCue(1.3f);
    }

    /// <summary>Karakter ekranından çıkar. Onaylanmamış değişiklik varsa önce onları geri alır.</summary>
    void LeaveStats()
    {
        if(Dirty) { ShowStats(statPage); return; }
        if(Ended)
        {
            NewDuel(b.Hero);
            if(!preview) Go(Page.Town);
        }
        draft=null;
    }

    /// <summary>Karakter ekranındaki fare ve klavye girdisini işler.</summary>
    void StatInput(InputEvent e)
    {
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click)
        {
            Vector2 p=click.Position;
            if(Confirm.HasPoint(p)) ConfirmStats();
            else if(Back.HasPoint(p)) LeaveStats();
            else if(new Rect2(564,RowTop,562,RowHeight*6).HasPoint(p))
            {
                selected=(int)(p.Y-RowTop)/RowHeight;
                if(p.X>=1076) Adjust(1);
                if(p.X>=960 && p.X<1010) Adjust(-1);
            }
        }
        if(e is not InputEventKey {Pressed:true,Echo:false} k) return;
        switch(k.Keycode)
        {
            case Key.Tab when Joined.Length>1 && !Dirty:
                ShowStats(Joined[(Array.IndexOf(Joined,statPage)+1)%Joined.Length]);
                break;
            case Key.Up: selected=(selected+5)%6; break;
            case Key.Down: selected=(selected+1)%6; break;
            case Key.Left: Adjust(-1); break;
            case Key.Right: Adjust(1); break;
            case Key.Enter: case Key.KpEnter: ConfirmStats(); break;
            case Key.R: case Key.C: LeaveStats(); break;
            case Key.Escape:
                LeaveStats();
                break;
        }
    }

    /// <summary>Koyu çerçeveli bir panel çizer.</summary>
    void Panel(int x,int y,int w,int h)
    {
        DrawRect(new Rect2(x,y,w,h),Ink);
        DrawRect(new Rect2(x+4,y+4,w-8,h-8),new Color("564765"),false,4);
        DrawRect(new Rect2(x+10,y+10,w-20,h-20),new Color("92836e"),false,1);
    }

    /// <summary>Panel köşelerindeki süsleri çizer.</summary>
    void Corners()
    {
        foreach(int a in new[]{114,526,1165}) foreach(int d in new[]{86,640})
        {
            Vector2 p=new(a,d);
            Gem(p,27,new("463952"));
            Gem(p,23,Ink);
            Gem(p,17,Bronze);
            Gem(p,14,Violet);
        }
    }

    int startXp, startGoal;

    /// <summary>XP çubuğunu ve savaş sonu ödüllerini (rütbe, altın, ganimet) çizer.</summary>
    void Experience(bool won)
    {
        bool levelUp=won && statPage==Fighter.Knight && b.LevelUp;
        bool fillingOld=levelUp && b.Time<.62f;
        int level=draft.Level-(fillingOld?1:0);
        int goal=fillingOld?startGoal:draft.NextXp;
        int from=statPage!=Fighter.Knight?draft.Xp:levelUp && !fillingOld?0:startXp;
        int to=fillingOld?goal:draft.Xp;
        float t=levelUp && !fillingOld?b.Time-.62f:b.Time;
        int xp=won?(int)MathF.Round(Mathf.Lerp(from,to,Slide(t/.52f))):draft.Xp;
        bool raised=levelUp && !fillingOld;
        Text(raised?"SEVİYE ATLADIN":$"SEVİYE  {level}",315,276,23,raised?Gold:Paper);

        // Stepped metal rim, inset crystal and a highlight at the current XP.
        const int left=196, width=256, y=313;
        int fill=(int)MathF.Round(width*(float)xp/goal);
        Color rim=raised?Gold:new("c4ad89");
        DrawRect(new Rect2(left-8,y-16,width+16,32),new Color("302538"));
        DrawRect(new Rect2(left-6,y-14,width+12,28),rim);
        DrawRect(new Rect2(left-6,y-12,width+12,24),new Color("5d4850"));
        DrawRect(new Rect2(left-6,y-10,width+12,20),new Color("090817"));
        DrawRect(new Rect2(left,y-7,width,14),new Color("2f2345"));
        if(fill>0)
        {
            DrawRect(new Rect2(left,y-7,fill,14),new Color("6438ad"));
            DrawRect(new Rect2(left,y-5,fill,8),new Color("a365ed"));
            DrawRect(new Rect2(left,y-5,fill,2),new Color("e4caff"));
            DrawRect(new Rect2(left+fill-2,y-7,2,14),Paper);
            if(fill>4) Gem(new(left+fill-1,y),5+MathF.Sin(clock*4),new("f6daff"));
        }
        for(int i=1;i<4;i++)
        {
            int x=left+i*width/4;
            DrawRect(new Rect2(x-1,y-7,2,14),new Color("10082580"));
            Gem(new(x,y-12),4,rim);
            Gem(new(x,y+12),4,rim);
        }
        foreach(int x in new[]{166,469})
        {
            float r=x==166?34:23;
            var p=new Vector2(x,y);
            Gem(p,r+4,new Color("403149"));
            Gem(p,r,rim);
            Gem(p,r-4,Ink);
            Gem(p,r-9,Violet);
            if(x==166 && raised) DrawCircle(p,17,Ink);
        }
        if(raised) Text(level.ToString(),166,y+7,level<100?20:14,Paper);
        Text($"{xp} / {goal} XP",315,361,19,Violet);
        if(raised && t<.58f)
        {
            float u=t/.58f;
            for(int i=0;i<12;i++)
                Gem(new(left+i*24,y-14-(26+i%3*11)*u),6*(1-u),Gold);
        }
    }

    /// <summary>Karakter ekranının tamamını çizer.</summary>
    void StatHud()
    {
        bool won=b.Won;
        DrawRect(new Rect2(0,0,1280,720),new Color("080617bf"));
        Panel(114,86,403,554);
        Panel(535,86,630,554);
        Corners();
        Text(magePage?"ISOLDE":hunterPage?"SYLVAINE":warriorPage?"KAELEN":!Ended?"ALDRIC":won?"ZAFER":"YENİLGİ",315,150,34,won?Gold:Paper);
        if(warriorPage)
        {
            Text("Sürgün kılıcı",315,192,22,Crimson);
            Text($"Karşı vuruş +%{WarriorKit.CounterPercent}   /   Rüzgâr Kesiği",315,224,16,Steel);
        }
        else if(hunterPage)
        {
            Text("Avcı mızrağı",315,192,22,Leaf);
            Text("Kusursuz atış ve kapan   /   İz",315,224,16,Steel);
        }
        else if(magePage)
        {
            // Isolde'nin silah bilgisi, şövalyeninki gibi gösterilir. Asa Ekipman sayfasında değişir.
            Text(b.Hero.StaffGear.Name,315,192,22,Ice);
            Text(b.Hero.StaffGear.Passive,315,224,16,Steel);
        }
        else if(won)
        {
            Text($"Derece {b.Rank}   +{Progress.VictoryXp} XP   +{b.GoldEarned} altın",315,188,18,Paper);
            Text($"+1 {LootNames[(int)b.Drop]}  ({Rarities[(int)b.Drop]})",315,214,17,LootColors[(int)b.Drop]);
            if(b.Recruited) Text("Isolde ekibe katıldı",315,239,17,Violet);
            if(campaign.Joined==Fighter.Hunter) Text("Sylvaine ekibe katıldı",315,239,17,Leaf);
            if(campaign.Joined==Fighter.Warrior) Text("Kaelen ekibe katıldı",315,239,17,Crimson);
            if(b.Royal) Text(Campaign.Epilogue,315,239,15,Gold);
            if(b.Reward is Sword reward) Text("Yeni kılıç   "+Gear.Get(reward).Name,315,239,17,LootColors[(int)Gear.Get(reward).Rarity]);
        }
        else
        {
            Text(Ended?"İlerlemen korundu":b.Hero.Weapon.Name,315,192,22,Ice);
            Text(Ended?"XP ve altın kaybetmedin":b.Hero.Weapon.Passive,315,224,16,Steel);
        }
        Experience(won);
        Text($"{b.Hero.Gold} ALTIN",315,405,23,Gold);
        DrawLine(new(149,429),new(480,429),new Color("52445a"),2);
        for(int i=0;i<4;i++)
        {
            int y=471+i*39;
            Gem(new(162,y-8),9,LootColors[i]);
            Text(LootNames[i],286,y,20,LootColors[i]);
            Text("x"+b.Hero.Loot[i],439,y,19,Paper);
        }

        Text(Joined.Length>1?NameOf(statPage)+"   /   NİTELİKLER":"NİTELİKLER",846,147,26,statPage==Fighter.Knight?Paper:ColorOf(statPage));
        Text($"Dağıtılabilir puan   {draft.Points}",846,187,22,draft.Points>0?Gold:Steel);
        for(int i=0;i<6;i++)
        {
            int y=RowTop+i*RowHeight;
            bool active=selected==i, changed=draft.Stats[i]>Current.Stats[i];
            bool capped=draft.Stats[i]>=Progress.Cap((Stat)i);
            DrawRect(new Rect2(564,y,562,44),active?new("382b4c"):new("1c192c"));
            if(active) DrawRect(new Rect2(564,y,4,44),Violet);
            Text(StatNames[i],660,y+29,20,active?Gold:Paper);
            Text(capped?"Üst sınır":Benefits[i],850,y+33,17,active?Paper:Steel);
            Text("-",985,y+30,25,changed?Gold:Steel);
            Text(draft.Stats[i].ToString(),1043,y+30,22,changed?Ice:Paper);
            Text("+",1101,y+30,25,draft.Points>0&&!capped?Gold:Steel);
        }
        int hp=(magePage?72+4*(draft.Level-1):hunterPage?84+5*(draft.Level-1):warriorPage?92+5*(draft.Level-1):100)+draft.Stats[1]*8;
        Text($"Can {hp}   Hasar +%{draft.Stats[0]*3+(statPage==Fighter.Knight?b.Hero.Weapon.Power:0)}   Koruma %{draft.Stats[2]*2}   Karşı +%{draft.Stats[3]*5}   Kritik %{draft.Stats[4]}   Hız {PartyFactory.KitOf(statPage).BaseSpeed+draft.Stats[5]}",846,518,14,Paper);
        DrawRect(Confirm,Dirty?new("724126"):new("262035"));
        DrawRect(Back,new Color("382b4c"));
        Text("ENTER   Onayla",704,578,21,Dirty?Gold:Steel);
        Text(Dirty?"ESC   Geri al":Ended?"R   Kasaba":"C   Geri dön",994,578,21,Paper);
        Text(Joined.Length>1?(Dirty?"ENTER   Kaydet    /    ESC   Geri al":"TAB   Karakter değiştir     /     Yön tuşları   Puan ver"):"Yön tuşlarıyla seç ve dağıt  /  Fareyle - veya +",846,621,16,Steel);
        if(saveError=="") Text(Dirty?"Değişiklikleri onayla":noticeUntil>clock?"Kaydedildi":"KARA YEMİN    v0.8",640,690,18,Dirty?Gold:Ice);
    }
}
