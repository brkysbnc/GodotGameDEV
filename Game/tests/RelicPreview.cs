using Godot;
using System;

/// <summary>Şövalyenin elindeki kılıcı ve vuruş izini çizen katman. Hem oyunda hem tek başına önizlemede kullanılır.</summary>
// Both the standalone preview and the equipped character use this animation.
public partial class RelicPreview : Node2D
{
    public Graveyard Arena;
    public Village Town;
    Sprite3D actor;
    Camera3D camera;
    Texture2D equipped;
    bool left;
    ShaderMaterial original,masked;
    Font font;
    Texture2D blade;
    AudioStreamPlayer swoosh;
    bool classic, slow, capture;
    float clock, time, angle;
    int frame;
    Vector2 hand;
    const float Cycle=4.2f, SwingStart=2.28f, Contact=2.51f;
    bool skill;
    bool Swinging => !classic && time>=SwingStart && time<Contact;
    Vector2 Cell(Vector2 pixel) => camera.UnprojectPosition(actor.Position)
        +(pixel-new Vector2(71.5f,62.5f))*ScalePx;
    static readonly Color Gold=new("ffc273"), Paper=new("fff0d5");
    // Hand positions in Knight.png cells, followed by the blade angle in degrees.
    static readonly Vector3[] Rest={new(63,52,-9),new(63,52,-8),new(63,53,-7),new(63,54,-6),new(63,54,-7),new(63,52,-8)};
    static readonly Vector3[] Run={
        new(67,51,-6),new(70,52,-8),new(72,52,-15),new(73,51,-21),
        new(68,54,-8),new(63,53,-4),new(61,51,3),new(61,50,2),
        new(61,48,1),new(61,46,4),new(63,49,3),new(67,50,1)};
    static readonly Vector3[] Heavy={
        new(63,52,-9),new(64,52,-12),new(65,52,-23),new(69,50,-59),
        new(80,33,-146),new(78,33,-150),new(75,33,-154),new(74,32,-157),new(74,32,-160),
        new(80,59,4),new(80,59,5),new(80,59,5),new(80,59,4),new(80,59,4),
        new(80,59,3),new(80,59,2),new(79,58,1),new(79,57,-1),new(79,57,-3)};
    // Original pixel design. Pivot at the gauntlet, (6, 7).
    static readonly string[] Blade={
        "...............##",
        ".............#sg#",
        "...........##gb#.........##",
        "..........#sgb#....##..##sh##.........###",
        ".....###..#gb###..#sh##shddd##########sh#",
        ".##.#ssd##gdgd####sddssddbbbbddsshhhhd#",
        "#gs##dbb#gdyrggddrbrbbbrbrrrrrrodsss#",
        "#ogggdbbggoyoogboyyoorryyyoddbrrro#",
        "#bg##sdb#gborggbbrbbroobbbdddssg#",
        ".##.#bbb##bgdb#ddbbdddbbsshhhd#",
        ".....###..#gb####shshhhhd####",
        "..........#dgb#..########",
        "...........##bg#",
        ".............#dg#",
        "...............##"
    };

    /// <summary>Önizleme modunda sahneyi kurar.</summary>
    public override void _Ready()
    {
        capture=Array.Exists(OS.GetCmdlineUserArgs(),x=>x=="capture");
        slow=Array.Exists(OS.GetCmdlineUserArgs(),x=>x=="slow");
        if(Arena==null)
        {
            AudioServer.SetBusMute(0,true);
            Arena=new Graveyard();
            AddChild(Arena);
            Arena.Foe.Hide();
            Arena.Camera.Size=6.6f;
            Arena.Camera.Position+=Vector3.Up*.34f;
            font=GD.Load<Font>("res://art/MrPixel.ttf");
            swoosh=new AudioStreamPlayer {Stream=GD.Load<AudioStream>("res://art/Swing.ogg"),VolumeDb=-12};
            AddChild(swoosh);
        }
        actor=Arena.Hero;
        camera=Arena.Camera;
        blade=CreateBlade();
        original=(ShaderMaterial)actor.MaterialOverride;
        masked=new ShaderMaterial { Shader=GD.Load<Shader>("res://tests/RelicBody.gdshader") };
        masked.SetShaderParameter("sheet",actor.Texture);
        TextureFilter=TextureFilterEnum.Nearest;
        if(Town!=null)
        {
            SetProcess(false);
            SetProcessInput(false);
            ShowBehindParent=true;
            return;
        }
        actor.MaterialOverride=masked;
        Pose();
        if(capture) CheckSwing();
    }

    /// <summary>Önizleme modundaki tuşları işler (yavaş çekim, klasik görünüm).</summary>
    public override void _Input(InputEvent e)
    {
        if(capture || e is not InputEventKey {Pressed:true,Echo:false} k) return;
        switch(k.Keycode)
        {
            case Key.Tab:
                classic=!classic;
                actor.MaterialOverride=classic?original:masked;
                break;
            case Key.Space: time=1.5f; break;
            case Key.S: slow=!slow; break;
            case Key.F10: AudioServer.SetBusMute(0,!AudioServer.IsBusMute(0)); break;
            case Key.Escape: GetTree().Quit(); break;
        }
    }

    /// <summary>Önizleme modunda animasyonu ilerletir.</summary>
    public override void _Process(double delta)
    {
        float dt=Math.Min(.05f,(float)delta);
        clock+=dt;
        float old=time;
        bool review=slow && time>=SwingStart-.08f && time<Contact+.10f;
        time=(time+dt*(review?.25f:1))%Cycle;
        if(old<SwingStart && time>=SwingStart && !AudioServer.IsBusMute(0)) swoosh.Play();
        Pose();
        QueueRedraw();
        if(capture && time<old) GetTree().Quit();
    }

    /// <summary>Kılıcın o anki karedeki konumunu ve açısını hesaplar.</summary>
    void Pose()
    {
        Vector3 pose;
        bool retreat=time>=3.3f && time<3.8f;
        if(time<1 || time>=3.8f)
        {
            int i=(int)(time*8)%6;
            frame=32+i; pose=Rest[i];
        }
        else if(time<1.5f || retreat)
        {
            int i=retreat?11-Math.Min(11,(int)((time-3.3f)*24)):Math.Min(11,(int)((time-1)*24));
            frame=160+i; pose=Run[i];
        }
        else
        {
            int i=time<Contact ? Math.Min(8,(int)((time-1.5f)*20))
                : Math.Min(18,9+(int)((time-Contact)*16));
            frame=44+i; pose=Heavy[i];
        }
        angle=Mathf.DegToRad(pose.Z);
        // The atlas bakes a stationary fire arc into 53–58. Use the clean landing pose.
        if(!classic && frame>=53 && frame<=58) frame=58;
        if(Town==null)
        {
            float advance=Mathf.SmoothStep(1,1.5f,time)*1.6f + Lunge(time);
            float recover=Mathf.SmoothStep(3.3f,3.8f,time);
            actor.Position=new(-1.35f+advance*(1-recover),0,0);
        }
        actor.RegionRect=new(frame%18*144+1,frame/18*64+1,142,62);
        actor.Layers=Swinging?0u:1u;
        hand=Cell(new(left?143-pose.X:pose.X,pose.Y));
        if(left) angle=Mathf.Pi-angle;
        if(Swinging)
        {
            arm=Downstroke((time-SwingStart)/(Contact-SwingStart));
            hand=Cell(arm.Wrist);
            angle=arm.Angle;
        }
    }

    /// <summary>Oyundaki şövalyenin durumuna göre kılıç katmanını günceller.</summary>
    public void Sync(Battle battle,bool inTown,int sprite,float elapsed,Texture2D icon)
    {
        clock=elapsed;
        actor=inTown?Town.Knight:Arena.Hero;
        camera=inTown?Town.Camera:Arena.Camera;
        left=actor.FlipH;
        equipped=battle.Hero.Equipped==Sword.Ember?null:icon;
        bool knight=battle.Current.Id==Fighter.Knight;
        bool heavy=!inTown && knight && battle.Phase==Phase.Strike && battle.Move==Move.Heavy;
        bool charging=!inTown && knight && battle.Phase==Phase.Charge;
        skill=!inTown && battle.Hp>0 && knight && (
            battle.Phase==Phase.Strike && battle.Move!=Move.Heavy && battle.Time is >=.24f and <.96f ||
            battle.Phase==Phase.Recover && battle.Move==Move.Parry && battle.Time<(battle.Continues?.29f:.55f) ||
            battle.Phase==Phase.Enemy && battle.Attempt==Move.Parry && battle.AttemptAge<.41f);
        Visible=skill || inTown || heavy || charging || sprite is >=32 and <=37 or >=160 and <=171;
        actor.Layers=1;
        actor.MaterialOverride=Visible?masked:original;
        if(!Visible) return;
        if(skill)
        {
            SkillPose(battle);
            return;
        }
        time=sprite>=160?1+(sprite-160)/24f:elapsed%1;
        if(charging) time=Math.Min(2.24f,1.5f+battle.Time);
        if(heavy)
        {
            float t=battle.Time;
            time=t<.22f?1+t*2.2f:t<.29f?1.7f+(t-.22f)*8: t<.87f?Contact+t-.52f:3.3f+(t-.87f);
            actor.Position+=new Vector3((4.04f*Mathf.SmoothStep(0,.29f,t)+Lunge(time))*(1-Mathf.SmoothStep(.87f,1.32f,t)),0,0);
        }
        Pose();
        QueueRedraw();
    }

    float ScalePx => actor.PixelSize*720/camera.Size;

    /// <summary>Kılıç görselini koddan üretir.</summary>
    public static ImageTexture CreateBlade()
    {
        using var pixels=Image.CreateEmpty(42,Blade.Length,false,Image.Format.Rgba8);
        for(int y=0;y<Blade.Length;y++)
        for(int x=0;x<Blade[y].Length;x++)
        {
            char c=Blade[y][x];
            if(c=='.') continue;
            pixels.SetPixel(x,y,c switch {
                'd'=>new("49405c"),'s'=>new("877e9c"),'h'=>new("efe0cb"),'g'=>new("ba773e"),
                'b'=>new("241d34"),'r'=>new("cc3923"),'o'=>new("ff8417"),'y'=>new("fff598"),_=>new("100c1c")
            });
        }
        return ImageTexture.CreateFromImage(pixels);
    }

    /// <summary>Kılıcı çizer.</summary>
    void DrawBlade()
    {
        var dir=Vector2.Right.Rotated(angle);
        float px=ScalePx*.83f;
        if(equipped!=null)
        {
            float scale=ScalePx*29/equipped.GetHeight();
            // Upright icons mirror across local X. The horizontal relic mirrors across Y.
            DrawSetTransform(hand,angle+Mathf.Pi/2,new Vector2(left?scale:-scale,scale));
            DrawTexture(equipped,new(-equipped.GetWidth()*.5f,-equipped.GetHeight()*.84f));
            DrawSetTransform(Vector2.Zero);
            return;
        }
        float heat=Mathf.SmoothStep(1.78f,2.38f,time)*(1-Mathf.SmoothStep(2.56f,3.3f,time));
        float pulse=.5f+.5f*MathF.Sin(clock*5);
        Color amber=new Color("ff7417").Lerp(Gold,heat*.7f+pulse*.2f);
        for(int i=0;i<12;i++)
        {
            float k=i/12f;
            DrawCircle(hand+dir*px*(6+i*1.95f),px*(8-3*k),new Color("ff4714",.023f+.045f*heat));
        }
        DrawSetTransform(hand,angle,new Vector2(px,left?-px:px));
        DrawTexture(blade,new Vector2(-6.5f,-7.5f));
        if(skill || frame>=48 && frame<=62)
        {
            // Keep the fingers in front of the grip through the lift, swing and landing.
            DrawRect(new Rect2(-2.5f,-2.5f,5,5),new Color("15121f"));
            DrawRect(new Rect2(-1.5f,-1.5f,3,4),new Color("403c48"));
            DrawRect(new Rect2(-1.5f,-1.5f,3,1),new Color("8a8da5"));
            DrawRect(new Rect2(.5f,-.5f,2,1),new Color("625c6d"));
        }
        DrawSetTransform(Vector2.Zero);
        DrawCircle(hand+dir*px*5,px*(1.2f+.4f*pulse),new Color("ffb227",.23f+heat*.4f));
        for(int i=0;i<10;i++)
        {
            float age=(clock*1.7f+i*.27f)%1;
            var p=hand+dir*(px*(10+i*7%21))+new Vector2(MathF.Sin(i*14+clock)*age*14,-age*age*(42+heat*54));
            DrawRect(new Rect2(p.Round(),Vector2.One*(i%2==0?3:5)),new Color(amber,(1-age)*(.6f+heat*.4f)));
        }
    }

    /// <summary>Önizleme ekranına yazı çizer.</summary>
    void Label(string value,float y,int size,Color col)
    {
        float x=(1280-font.GetStringSize(value,HorizontalAlignment.Left,-1,size).X)/2;
        DrawString(font,new(x+2,y+3),value,HorizontalAlignment.Left,-1,size,Colors.Black);
        DrawString(font,new(x,y),value,HorizontalAlignment.Left,-1,size,col);
    }

    /// <summary>Kılıcı ve vuruş izini çizer.</summary>
    public override void _Draw()
    {
        if(Town==null) for(int i=0;i<32;i++)
        {
            DrawRect(new Rect2(0,i*5,1280,5),new Color("0c091c",.8f-i*.025f));
            DrawRect(new Rect2(0,715-i*5,1280,5),new Color("0c091c",.96f-i*.03f));
        }
        if(skill || !classic && equipped==null && time>SwingStart && time<Contact+FireLife) DrawWake();
        if(skill || Swinging) DrawSwingBody();
        if(!classic) DrawBlade();
        if(Town!=null) return;
        Label("KARA YEMİN",28,16,Paper);
        Label(classic?"İLK KILIÇ":"KOR YARASI",69,33,Gold);
        Label(slow?"Yavaş iniş   x0.25":time<1 || time>=3.8f?"Bekleme":time<1.5f?"Koşu":time>=3.3f?"Geri çekilme":"Ağır Kesik",622,20,Gold);
        Label("TAB  Kılıç değiştir      SPACE  Saldır      S  Hız      F10  Ses      ESC  Çıkış",674,19,Paper);
    }
}
