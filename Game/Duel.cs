using Godot;
using System;

/// <summary>
/// Oyunun ana sahnesi ve sunum katmanının merkezi (Presentation).
/// Girdiyi okur, Core katmanındaki Battle'ı çağırır, sonucu çizer ve ses çalar. Kural hesabı yapmaz.
/// Observer deseninin abonesidir: Battle.Hit ve Battle.Finished olaylarını dinler.
/// partial: kasaba, kule, karakter ekranı, taktik ve zamanlama kodları ayrı dosyalarda.
/// </summary>
public partial class Duel : Node2D
{
    Battle b;
    bool preview;
    AudioStreamPlayer cue;
    Graveyard yard;
    RelicPreview weaponView;
    readonly string[] names = {"Idle","Walk","Attack","Hurt","Death"};
    readonly Texture2D[] enemy = new Texture2D[5];
    Font font;
    Texture2D healthFrame,healthFill,actionBar;
    float clock, flash, mageLead;
    bool enemyHit;
    AudioStreamPlayer effects;
    AudioStream swing, parry, impact;
    static readonly Color Gold=new("ffbd59"), Ink=new("10111f"), Paper=new("f3ead8"), Ice=new("8ae4e2");

    /// <summary>
    /// Godot sahne hazır olunca çağırır. Görselleri ve sesleri yükler, kaydı açar, kasabayı kurar.
    /// "test" argümanıyla açılırsa sadece savaş testlerini çalıştırıp çıkar.
    /// </summary>
    public override void _Ready()
    {
        AudioServer.SetBusMute(0,true);
        if(Array.Exists(OS.GetCmdlineUserArgs(), x=>x=="test"))
        {
            SetProcess(false);
            try { BattleChecks.Run(); GD.Print("Battle checks passed"); GetTree().Quit(); }
            catch(Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
            return;
        }
        yard=new Graveyard();
        effects=new AudioStreamPlayer {VolumeDb=-9};
        AddChild(yard);
        font=GD.Load<Font>("res://art/MrPixel.ttf");
        for(int i=0;i<5;i++) enemy[i]=GD.Load<Texture2D>("res://art/"+names[i]+".png");
        healthFrame=GD.Load<Texture2D>("res://art/Player_Health_Bar.png");
        healthFill=GD.Load<Texture2D>("res://art/Health_Bar_Fill.png");
        actionBar=GD.Load<Texture2D>("res://art/Action_Bar.png");
        AddChild(effects);
        swing=GD.Load<AudioStream>("res://art/Swing.ogg");
        parry=GD.Load<AudioStream>("res://art/Parry.ogg");
        impact=GD.Load<AudioStream>("res://art/Impact.ogg");
        cue=new AudioStreamPlayer {Stream=parry,VolumeDb=-17};
        AddChild(cue);
        preview=Array.Exists(OS.GetCmdlineUserArgs(), x=>x=="preview");
        tour=Array.Exists(OS.GetCmdlineUserArgs(),x=>x=="tour");
        NewDuel(LoadProgress());
        if(preview) Display();
        else
        {
            town=new Village();
            AddChild(town);
            town.Build(yard.Hero);
            LoadTownArt();
            LoadMagic();
            LoadHunter();
            LoadWarrior();
            LoadCreatures();
            weaponView=new RelicPreview { Arena=yard,Town=town };
            AddChild(weaponView);
            Go(tour?Page.Town:Page.Menu);
        }
    }

    /// <summary>Zamanlama ipucu sesini verilen perdeyle çalar (ses kapalıysa çalmaz).</summary>
    void PlayCue(float pitch)
    {
        if(AudioServer.IsBusMute(0)) return;
        cue.PitchScale=pitch;
        cue.Play();
    }

    /// <summary>
    /// Yeni bir savaş başlatır: Battle nesnesini oluşturur, arenayı ve düşmanları hazırlar.
    /// Observer deseni: Battle'ın Hit ve Finished olaylarına burada abone olunur.
    /// </summary>
    void NewDuel(Progress hero,Encounter location=Encounter.Cemetery)
    {
        b=new Battle(hero,location);
        campaign=new Campaign(hero);
        // Observer: Campaign, Duel'den önce abone olur. Böylece hikâye ilerlemesi kayda dahil edilir.
        campaign.Track(b);
        yard.SetRoom(location);
        SetupOpponents();
        yard.Armor.SetShaderParameter("edge_tint",hero.Equipped switch {
            Sword.Moon=>Ice, Sword.Bone=>new Color("b9ff92"), Sword.Ember=>Gold, _=>Paper });
        startXp=hero.Xp;
        startGoal=hero.NextXp;
        flash=0;
        mageLead=b.Casting?1:0;
        hunterLead=b.Turn==Fighter.Hunter?1:0;
        warriorLead=b.Turn==Fighter.Warrior?1:0;
        lastBeat=-1;
        b.Finished += OnBattleFinished;
        b.Hit += target => {
            enemyHit=target; flash=.48f;
            if(AudioServer.IsBusMute(0)) return;
            effects.Stream=b.Move==Move.Parry?parry:b.Move==Move.Dodge?swing:impact;
            effects.PitchScale=b.Move==Move.Heavy?.77f:1;
            effects.Play();
        };
    }

    // Observer: savaş bittiğinde Battle haber verir, her karede durumu kontrol etmeye gerek kalmaz.
    void OnBattleFinished()
    {
        if(b.Won) { SaveProgress(); PlayCue(1.55f); }
        ShowStats();
    }

    /// <summary>Savaş tuşunu Battle'a iletir. İyi zamanlanmış vuruşta ritim sesini çalar.</summary>
    void CombatInput(bool guard,bool release)
    {
        bool goodRelease=b.Phase==Phase.Charge && release && Math.Abs(b.Time-b.Target)<=Battle.HeavyGood;
        int before=b.Hits;
        b.Input(guard,release);
        if(goodRelease || b.Hits>before)
        {
            lastBeat=clock;
            PlayCue(1+.15f*b.Hits);
        }
    }

    /// <summary>Godot her girdi olayında çağırır. Girdiyi açık olan ekrana (karakter, kasaba veya savaş) yönlendirir.</summary>
    public override void _Input(InputEvent e)
    {
        if(preview || b==null) return;
        if(e is InputEventKey {Pressed:true,Echo:false,Keycode:Key.F10})
        {
            AudioServer.SetBusMute(0,!AudioServer.IsBusMute(0));
            return;
        }
        if(draft!=null) { StatInput(e); return; }
        if(MenuOpen) { MenuInput(e); return; }
        if(page!=Page.Fight) { TownInput(e); return; }
        if(b.Group && b.Phase==Phase.Choose && e is InputEventMouseButton {Pressed:true, ButtonIndex:MouseButton.Left} mouse)
        {
            for(int i=0;i<b.Foes.Length;i++)
            {
                var p=yard.Camera.UnprojectPosition(yard.Rivals[i].Position);
                if(new Rect2(p.X-77,p.Y-290,154,302).HasPoint(mouse.Position)) b.Aim(i);
            }
            return;
        }
        if(e is not InputEventKey k || k.Echo) return;
        if(k.Pressed && k.Keycode==Key.R) { NewDuel(b.Hero,b.Location); return; }
        if(k.Pressed && k.Keycode==Key.Escape) { Go(Page.Town); return; }
        if(b.Phase==Phase.Choose && k.Pressed)
        {
            if(k.Keycode==Key.C) ShowStats(b.Current.Id);
            if(k.Keycode is Key.Left or Key.A) b.Cycle(-1);
            if(k.Keycode is Key.Right or Key.D) b.Cycle(1);
            if(k.Keycode==Key.Space) b.Select(Move.Heavy);
            if(k.Keycode==Key.Key2) b.Select(Move.Chain);
            if(k.Keycode==Key.Key3) b.Select(Move.Fury);
        }
        else if(k.Keycode==Key.Space || k.Keycode==Key.F && k.Pressed) CombatInput(k.Keycode==Key.F,!k.Pressed);
    }

    /// <summary>Godot her karede çağırır (oyun döngüsü). Kasabada yürümeyi, savaşta Battle.Tick ile zamanı ilerletir ve ekranı günceller.</summary>
    public override void _Process(double delta)
    {
        float dt=Math.Min((float)delta,.06f);
        clock+=dt;
        if(page!=Page.Fight)
        {
            float axis=0;
            if(page==Page.Town && draft==null && !paused)
                axis=(Input.IsKeyPressed(Key.D)||Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.A)||Input.IsKeyPressed(Key.Left)?1:0);
            town.Walk(axis,dt,clock);
            weaponView.Sync(b,true,axis==0?32:160+(int)(clock*20)%12,clock,icons[(int)b.Hero.Equipped]);
            QueueRedraw();
            if(tour) Tour();
            return;
        }
        flash=Math.Max(0,flash-dt);
        if(draft==null || Ended) b.Tick(dt);
        if(b.Party.Length>1 && !Ended && draft==null)
        {
            var front=b.Current.Id;
            if(!b.Cleared && (b.Phase==Phase.Strike && b.Time>.9f ||
                b.Phase==Phase.Recover && !b.Continues && b.Time>.64f ||
                b.Phase==Phase.Stagger && b.Time>.38f)) front=b.LeadsNext();
            mageLead=Mathf.MoveToward(mageLead,front==Fighter.Mage?1:0,dt*2.7f);
            hunterLead=Mathf.MoveToward(hunterLead,front==Fighter.Hunter?1:0,dt*2.7f);
            warriorLead=Mathf.MoveToward(warriorLead,front==Fighter.Warrior?1:0,dt*2.7f);
        }
        Display();
        QueueRedraw();
        if(preview) Preview();
        if(tour) Tour();
    }

    /// <summary>"preview" modunda savaşı kendi kendine oynatıp ekran görüntüleri alır ve arayüzü kontrol eder.</summary>
    void Preview()
    {
        if(clock<.65f) return;
        if(draft!=null && !Ended)
        {
            Capture("karakter");
            GetTree().Quit();
            return;
        }
        switch(b.Phase)
        {
            case Phase.Choose:
                if(b.Round==1) Capture("demo");
                b.Select(b.Round==2 ? Move.Chain : b.Rage==100 ? Move.Fury : Move.Heavy);
                break;
            case Phase.Charge:
                if(b.Round==1 && b.Time>=.55f && b.Time<.57f) Capture("agir-kesik");
                if(b.Time>=b.Target) CombatInput(false,true);
                break;
            case Phase.Combo:
                if(b.Time>=1.04f && b.Time<1.06f) Capture("uclu-seri");
                if(b.Time>=1.42f && b.Time<1.44f) Capture(".tools/third");
                if(b.Time>=b.Target) CombatInput(false,false);
                break;
            case Phase.Enemy when b.Move==Move.Miss && b.Time>=b.Impact-.05f:
                if(b.Round==1) Capture("savunma");
                CombatInput(true,false);
                break;
            case Phase.End when b.Time>=1.5f:
                Capture("seviye");
                StatInput(new InputEventKey { Pressed=true, Keycode=Key.Right });
                StatInput(new InputEventKey { Pressed=true, Keycode=Key.Escape });
                StatInput(new InputEventMouseButton { Pressed=true, ButtonIndex=MouseButton.Left, Position=new(1101,295) });
                StatInput(new InputEventKey { Pressed=true, Keycode=Key.Enter });
                StatInput(new InputEventKey { Pressed=true, Keycode=Key.R });
                bool ok=b.Phase==Phase.Choose && b.Hp==108 && b.Hero.Points==2 && draft==null;
                if(ok) GD.Print("Victory, undo, mouse allocation, confirm and restart passed");
                else GD.PushError("Progress UI check failed");
                if(!ok) { GetTree().Quit(1); return; }
                NewDuel(new Progress { Level=4, Xp=125, Gold=280 });
                ShowStats();
                break;
        }
    }

    /// <summary>O anki ekranın görüntüsünü PNG olarak kaydeder.</summary>
    void Capture(string name) => GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath($"res://../{name}.png"));
    /// <summary>0 ile 1 arasında yumuşak geçiş eğrisi. Animasyonlarda kullanılır.</summary>
    static float Slide(float t) => Mathf.SmoothStep(0,1,Math.Clamp(t,0,1));
    /// <summary>Düşman saldırısının hangi animasyon karesinde olduğunu hesaplar (kalkış, aldatma, iniş).</summary>
    // Attack.png uses frame 15 for the raised pose and frame 20 for contact (one-based).
    int AttackFrame(float t)
    {
        Swing swing=b.Swing;
        if(t<swing.Raise) return (int)(14*t/swing.Raise);
        t-=swing.Raise;
        if(swing.Feint && t<Swing.FakeDuration)
        {
            if(t<.14f) return 14+(int)(3*t/.14f);
            if(t<.28f) return 16-(int)(5*(t-.14f)/.14f);
            return 11+(int)(3*(t-.28f)/.11f);
        }
        float remaining=b.Impact-b.Time;
        if(remaining>Swing.Downstroke) return 14;
        return Math.Clamp(15+(int)(4*(1-remaining/Swing.Downstroke)),15,19);
    }

    /// <summary>Battle'ın o anki durumuna göre şövalyeyi, düşmanı, Isolde'yi ve kamerayı konumlandırır, animasyon karelerini seçer.</summary>
    void Display()
    {
        PositionOpponents();
        float t=b.Time,x=-3.35f,y=3.35f;
        int h=32+(int)(clock*8)%6, s=0, f=(int)(clock*12)%39;
        if(b.Phase==Phase.Charge && b.Turn==Fighter.Knight) h=47+Math.Min(5,(int)(t*12));
        if(b.Phase==Phase.Strike)
        {
            if(b.Move!=Move.Heavy || weaponView==null) x+=4.5f*(Slide(t/.36f)-Slide((t-.87f)/.45f));
            h=b.Move==Move.Heavy && t is >=.26f and <=.96f?
                44+Math.Clamp((int)((t-.23f)*25),0,18):160+(int)(t*20)%12;
            if(t>=.52f) { s=b.EnemyHp==0?4:3; f=(int)((t-.52f)*(s==4?32:16)); if(f>6 && s==3)s=0; }
        }
        if(b.Phase==Phase.Enemy)
        {
            float run=b.RunUp;
            float lunge=Slide((t-b.Impact+Swing.Downstroke)/Swing.Downstroke);
            y-=(SupportFront?3.87f:4.45f)*Slide((t+Battle.Approach-run)/Battle.Approach)+.55f*lunge;
            if(t<run){s=1;f=(int)(t*15)%8;}
            else {s=2;f=AttackFrame(t-run);}
            float age=b.AttemptAge;
            if(b.Attempt==Move.Parry && age<.41f)
                h=age<.19f ? 257+(int)(age*30) : 278+Math.Min(2,(int)((age-.19f)*13));
            if(b.Attempt==Move.Dodge && age<.54f)
            {
                h=124+(int)(age*22);
                x-=1.25f*MathF.Sin(age*5.82f);
            }
        }
        if(b.Phase==Phase.Recover)
        {
            float retreat=b.Continues?0:Slide((t-.43f)/.62f);
            y-=((SupportFront?4.42f:5)-.55f*Slide(t/Battle.Recoil))*(1-retreat);
            if(t<.45f) {s=b.Move==Move.Parry?3:2;f=s==3?(int)(t*15):19+(int)(t*19);}
            else {s=1;f=(int)(t*14)%8;}
            float speed=b.Continues?1.85f:1;
            if(b.Move==Move.Parry && t*speed<.55f) h=263+(int)(t*speed*26);
            if(b.Move==Move.Miss && t*speed<.4f) h=286+(int)(t*speed*12);
            if(b.Move==Move.Dodge)
            {
                float roll=Slide((t*speed)/.4f);
                float age=b.AttemptAge-t;
                float u=Mathf.Lerp(Math.Clamp(age/.54f,0,1),1,roll);
                h=124+(int)(u*11);
                x-=1.25f*MathF.Sin(u*Mathf.Pi);
            }
            if(b.EnemyHp==0){s=4; f=(int)(t*32);y=SupportFront?-1.07f:-1.65f;}
        }
        if(b.Won) { s=4; f=30; }
        float lead=Slide(mageLead), hunt=Slide(hunterLead), duel=Slide(warriorLead);
        if(SupportFront)
        {
            x=-3.35f;
            h=32+(int)(clock*8)%6;
        }
        if(b.Hp>0)
        {
            // Isolde öne çıkınca şövalye geri-sola, Sylvaine öne çıkınca geri-öne, Kaelen öne çıkınca onun yerine (geriye) çekilir.
            x-=1.73f*lead+1.95f*hunt+.7f*duel;
            float step=Math.Max(Math.Max(lead,hunt),duel);
            if(step is >0 and <1 && h is >=32 and <=37) h=160+(int)(step*11);
        }
        if(b.Hp==0) h=b.Phase==Phase.Recover && !SupportFront?291+Math.Min(8,(int)(t*11)):299;
        var reach=Reach();
        yard.Hero.Position=new Vector3(x,0,b.Hp>0?-1.45f*lead+.95f*hunt-1.6f*duel:0)+(b.Turn==Fighter.Knight?reach:Vector3.Zero);
        var home=Home(b.TargetIndex);
        float travel=b.Phase==Phase.Enemy?Slide((t+Battle.Approach-b.RunUp)/Battle.Approach):
            b.Phase==Phase.Recover?(b.Continues?1:1-Slide((t-.43f)/.62f)):0;
        yard.Foe.Position=b.Spellcaster?home:home.Lerp(new Vector3(3.35f,0,.35f),travel)+Vector3.Right*(y-3.35f);
        if(b.Boss) yard.Foe.Modulate=b.Enraged?new Color(1.95f,.82f,.53f):new Color(1.6f,1.12f,.66f);
        yard.Hero.RegionRect=new(h%18*144+1,h/18*64+1,142,62);
        yard.Foe.Texture=enemy[s];
        yard.Foe.RegionRect=new(192*Math.Min(f,enemy[s].GetWidth()/192-1),0,192,112);
        if(b.Foe.Look!=Creature.Undead) CreaturePose(yard.Foe,b.Foe.Look,s,f);
        if(b.Spellcaster) KeeperPose();
        if(b.Foe.Broken && b.EnemyHp>0) FallenPose(yard.Foe,b.Foe);
        if(!preview) { MagePose(lead); HunterPose(hunt); WarriorPose(duel); yard.Net.Visible=HunterCaptive || WarriorCaptive; }
        float shake=Math.Max(0,flash-.33f);
        yard.Camera.Position=new(shake*MathF.Sin(clock*155),3.4f+shake*.45f*MathF.Cos(clock*103),11);
        yard.Camera.Size=Mathf.Lerp(yard.Camera.Size,b.Phase is Phase.Enemy or Phase.Strike || b.Phase==Phase.Recover && b.Continues?7.25f:8,.08f);
        if(weaponView!=null) weaponView.Sync(b,false,h,clock,icons[(int)b.Hero.Equipped]);
    }

    /// <summary>Gölgeli ve ortalanmış yazı çizer.</summary>
    void Text(string value,float x,float y,int size, Color color)
    {
        float w=font.GetStringSize(value,HorizontalAlignment.Left,-1,size).X;
        var p=new Vector2(MathF.Round(x-w/2),y);
        DrawString(font,p+new Vector2(2,3),value,HorizontalAlignment.Left,-1,size,Colors.Black);
        DrawString(font,p,value,HorizontalAlignment.Left,-1,size,color);
    }
    /// <summary>Can çubuğunu çizer. mirror ile sağ taraftaki düşman çubuğu ters çizilir.</summary>
    void Bar(int x,string name,int hp,int max,bool mirror)
    {
        Text(name,x+(mirror?246:174),48,22,Paper);
        Text($"{hp} / {max}",x+(mirror?74:346),48,18,Paper);
        if(mirror) DrawSetTransform(new Vector2(1280,0),0,new Vector2(-1,1));
        DrawTextureRectRegion(healthFrame,new Rect2(15,37,420,72),new Rect2(31,160,2095,360));
        if(mirror) DrawSetTransform(Vector2.Zero);
        float ratio=(float)hp/max;
        if(hp>0) DrawTextureRectRegion(healthFill,new Rect2(x+(mirror?27+340*(1-ratio):53),62,340*ratio,22),
            new Rect2(80,288,2014*ratio,135));
    }

    /// <summary>Seçim aşamasındaki hamle çubuğunu (ağır vuruş, seri, öfke) çizer.</summary>
    void Actions()
    {
        // Sample the two end caps and three sockets of the six-slot strip.
        void Part(int x,int width,int source,int span) =>
            DrawTextureRectRegion(actionBar,new Rect2(x,509,width,175),new Rect2(source,72,span,588));
        Part(52,102,0,296);
        var weapon=b.Hero.Weapon;
        bool hunter=b.Turn==Fighter.Hunter, blade=b.Turn==Fighter.Warrior;
        string[] actions=blade?new[]{"Şimşek Kesiği","Üçlü Kesik","Rüzgâr Kesiği"}:hunter?new[]{"Delici Mızrak","Mızrak Yağmuru","Avcı Kapanı"}
            :b.Casting?new[]{b.Hero.StaffGear.Heavy,"Ay Şifası","Gece Yarığı"}:new[]{weapon.Heavy,weapon.Chain,"Kül Fırtınası"};
        string[] keys={"SPACE","2","3"};
        string[] hints={"Tut ve bırak",hunter?$"{b.Beats} kez / Alan":b.Casting?"2 kez / Alan + Şifa":blade?$"{b.Beats} kez / +Öfke":$"{b.Beats} kez SPACE",
            hunter?"İz / 100 öfke":b.Group?"Alan / 100 öfke":"100 öfke"};
        int[] frames={54,67,77};
        for(int i=0;i<3;i++)
        {
            int x=154+330*i;
            Part(x,288,325,173);
            if(i<2) Part(x+288,42,i==0?510:760,90);
            bool ready=i!=2||b.Rage==100;
            int frame=frames[i];
            if(blade) WarriorIcon(i,new Rect2(x+9,550,82,60),ready);
            else if(hunter) HunterIcon(i,new Rect2(x+13,552,74,56),ready);
            else if(b.Casting)
                DrawTextureRectRegion(companion[i==0?2:3],new Rect2(x+13,552,74,56),new Rect2((i+3)*250+64,65,149,113),ready?Colors.White:Colors.Gray);
            else DrawTextureRectRegion(yard.Hero.Texture,new Rect2(x+9,562,78,45),
                new Rect2(frame%18*144+(i==1?14:38),frame/18*64+21,72,42),ready?Colors.White:Colors.Gray);
            Text(keys[i],x+50,625,16,ready?Gold:Colors.Gray);
            Text(actions[i],x+178,593,23,ready?Paper:Colors.Gray);
            Text(hints[i],x+178,621,19,ready?Gold:Colors.Gray);
        }
        Part(1102,126,1770,303);
    }

    /// <summary>Godot çizim çağrısı. Savaş ekranının arayüzünü (can, öfke, sıra, hasar yazısı, zamanlama) çizer.</summary>
    public override void _Draw()
    {
        if(font==null) return;
        if(page!=Page.Fight)
        {
            DrawTown();
            if(MenuOpen) DrawMenu();
            return;
        }
        for(int i=0;i<50;i++)
        {
            float u=(clock*(10+i%11)+37*i)%260;
            float x=640+(i%2==0?-1:1)*(i%4<2?170:427)+MathF.Sin(i*13+clock)*u*.24f;
            DrawRect(new Rect2(x,444-u,3,4),new Color(Gold,.78f*(1-u/260)));
        }
        for(int i=0;i<28;i++)
        {
            DrawRect(new Rect2(0,i*5,1280,5),new Color(Ink,.7f-i*.025f));
            DrawRect(new Rect2(0,720-(i+1)*8,1280,8),new Color(Ink,.96f-i*.034f));
        }
        if(b.HasMage) PartyHud();
        else Bar(15,"ALDRIC",b.Hp,b.Hero.MaxHp,false);
        Bar(845,b.Foe.Name,b.EnemyHp,b.EnemyMax,true);
        Text(RoomTitle,640,57,30,Gold);
        Text("TUR  "+b.Round,640,86,19,Paper);
        DrawOrder();
        if(b.Boss && b.EnemyHp>0)
        {
            Color ember=b.Enraged?new("ff8047"):Gold;
            Text(b.Enraged?"KOR ÖFKESİ":"MAHZENİN BEYİ",1058,160,18,ember);
            foreach(int side in new[]{-1,1}) Gem(new(1058+side*106,153),9,ember);
            var feet=yard.Camera.UnprojectPosition(yard.Foe.Position);
            for(int i=0;i<(b.Enraged?24:10);i++)
            {
                float age=(clock*(.56f+i%5*.09f)+i*.39f)%1;
                var offset=new Vector2((i%2==0?1:-1)*(64+19*MathF.Sin(i*7+age*4)),-age*(b.Enraged?188:103));
                DrawRect(new Rect2((feet+offset).Round(),new(4,6)),new Color(ember,1-age));
            }
        }
        if(b.Royal && b.Foes[0].Hp>0)
        {
            bool verdict=KingPlan.Enraged(b.Foes[0]);
            Color crown=verdict?Crimson:Gold;
            Text(verdict?"HÜKÜM":"DEFTERİN SAHİBİ",1058,b.Group?186:160,18,crown);
            foreach(int side in new[]{-1,1}) Gem(new(1058+side*(verdict?62:110),(b.Group?186:160)-7),9,crown);
        }
        if(!b.HasMage)
        {
            DrawRect(new Rect2(69,97,338,6),Ink);
            DrawRect(new Rect2(69,97,b.Rage*3.38f,6),Gold);
            Text("ÖFKE  "+b.Rage,122,129,18,Gold);
            Text($"SV. {b.Hero.Level}   {b.Hero.Xp}/{b.Hero.NextXp} XP",307,129,18,Paper);
            Text(b.Hero.Weapon.Name,210,156,17,LootColors[(int)b.Hero.Weapon.Rarity]);
        }
        if(draft!=null)
        {
            StatHud();
            if(saveError!="") Text(saveError,640,690,19,new("ff8773"));
            return;
        }
        DrawTargets();
        DrawMagic();
        if(flash>0)
        {
            var p=yard.Camera.UnprojectPosition((enemyHit?yard.Foe:SpriteOf(b.Current.Id)).Position+Vector3.Up*1.5f);
            if(b.Damage>0) Text("-"+b.Damage,p.X,p.Y-105+(int)(flash*90),48,enemyHit?Gold:new("ff8773"));
            for(int i=0;i<20 && b.Damage>0;i++){
                Vector2 v=Vector2.Right.Rotated(i*2.4f);
                DrawLine(p+v*(.48f-flash)*(210+i*13),p+v*(.48f-flash)*(230+i*14),new Color(Gold,flash*2),4);
            }
        }
        if(b.Phase==Phase.Choose)
        {
            Actions();
            if(b.Party.Length>1)
                Text(NameOf(b.Turn)+"   /   "+(b.Turn==Fighter.Warrior?"Sürgün kılıcı  ·  Karşı vuruş +%"+WarriorKit.CounterPercent:b.Turn==Fighter.Hunter?"Avcı mızrağı":b.Casting?b.Hero.Staff:b.Hero.Weapon.Name),640,519,20,ColorOf(b.Turn));
            int available=MemberOf(b.Turn).Points;
            string points=available>0?$" (+{available})":"";
            Text($"C   Karakter{points}      R   Yeniden başlat      ESC   Kasaba      {SoundHint}",640,697,19,available>0?Gold:new("c0bdd0"));
        }
        else if(b.Phase==Phase.Strike || b.Phase==Phase.Recover && flash>0)
        {
            if(b.Phase==Phase.Strike) TimingBurst();
            Text(b.Critical?"KRİTİK   "+b.Result:b.Result,640,612,36,Gold);
        }
        else if(b.Phase==Phase.Stagger) Text(b.Result,640,612,31,Ice);
        else if(b.Phase is Phase.Charge or Phase.Combo) TimingHud();
    }
}
