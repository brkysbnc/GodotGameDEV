using Godot;
using System;

/// <summary>Duel'in Sylvaine (avcı) ve üç kişilik parti kısmı. Sadece çizim yapar, kurallar HunterKit'te.</summary>
public partial class Duel
{
    // Huntress (LuizMelo, CC0): 150x150 kareler.
    const int HunterFrame = 150;
    static readonly string[] HunterSheets = {"Idle","Run","Attack1","Attack2","Attack3","Take hit","Death"};
    enum HunterSheet { Idle, Run, Heavy, Chain, Fury, Hit, Death }
    static readonly Color Leaf = new("9be07a");
    readonly Texture2D[] huntress = new Texture2D[HunterSheets.Length];
    float hunterLead;

    /// <summary>Sylvaine'in animasyon görsellerini yükler.</summary>
    void LoadHunter()
    {
        for(int i=0;i<HunterSheets.Length;i++)
            huntress[i]=GD.Load<Texture2D>("res://art/hunter/"+HunterSheets[i]+".png");
    }

    /// <summary>Savaşta öne çıkan üye şövalye değilse true (Isolde veya Sylvaine oynuyor ya da savunuyor).</summary>
    bool SupportFront => b.Current.Id!=Fighter.Knight;

    /// <summary>Karakterin kalıcı statları (karakter ekranı için).</summary>
    Member MemberOf(Fighter who) => who switch { Fighter.Mage=>b.Hero.Mage, Fighter.Hunter=>b.Hero.Hunter, _=>b.Hero };
    static string NameOf(Fighter who) => who switch { Fighter.Mage=>"ISOLDE", Fighter.Hunter=>"SYLVAINE", _=>"ALDRIC" };
    static Color ColorOf(Fighter who) => who switch { Fighter.Mage=>Violet, Fighter.Hunter=>Leaf, _=>Gold };
    /// <summary>Kayıtta ekibe katılmış üyeler, parti sırasıyla.</summary>
    Fighter[] Joined => b.Hero.HunterJoined && b.Hero.MageJoined ? [Fighter.Knight,Fighter.Mage,Fighter.Hunter]
        : b.Hero.MageJoined ? [Fighter.Knight,Fighter.Mage] : b.Hero.HunterJoined ? [Fighter.Knight,Fighter.Hunter] : [Fighter.Knight];

    /// <summary>Üyenin arenadaki sprite'ı. Hasar ve şifa yazıları bunun üstünde çıkar.</summary>
    Sprite3D SpriteOf(Fighter who) => who switch { Fighter.Mage=>yard.Mage, Fighter.Hunter=>yard.Hunter, _=>yard.Hero };

    /// <summary>Sylvaine'in konumunu ve animasyonunu seçer. Avcı Kapanı'nda esirken ağda bekler.</summary>
    void HunterPose(float lead)
    {
        bool captive=b.Location==Encounter.Snare && !b.Hero.HunterJoined;
        var ally=b.Member(Fighter.Hunter);
        var sprite=yard.Hunter;
        sprite.Visible=captive || ally!=null;
        if(!sprite.Visible) return;
        var sheet=HunterSheet.Idle;
        int frame=(int)(clock*9)%8;
        float t=b.Time;
        bool acting=b.Turn==Fighter.Hunter, defending=b.Turn==Fighter.Enemy && b.Defender==Fighter.Hunter;
        float x=Mathf.Lerp(-5.55f,-2.77f,lead);
        float z=Mathf.Lerp(1.0f,.43f,lead);
        if(lead is >0 and <1) { sheet=HunterSheet.Run; frame=(int)(lead*7); }
        if(!captive && ally.Hp==0)
        {
            sheet=HunterSheet.Death;
            frame=defending && b.Phase==Phase.Recover?Math.Min(7,(int)(t*12)):7;
        }
        else if(defending && b.Phase==Phase.Recover && b.Move==Move.Miss && t<.3f)
        {
            sheet=HunterSheet.Hit;
            frame=Math.Min(2,(int)(t*10));
        }
        else if(defending && b.Attempt==Move.Dodge && b.AttemptAge<.54f)
        {
            sheet=HunterSheet.Run;
            frame=(int)(b.AttemptAge*16)%8;
            x-=1.1f*MathF.Sin(b.AttemptAge*Mathf.Pi/.54f);
        }
        else if(acting && b.Phase==Phase.Strike)
        {
            x+=3.55f*(Slide(t/.32f)-Slide((t-.86f)/.44f));
            if(t<.29f || t>.93f) { sheet=HunterSheet.Run; frame=(int)(t*24)%8; }
            else
            {
                sheet=b.Move switch { Move.Heavy=>HunterSheet.Heavy, Move.Chain=>HunterSheet.Chain, _=>HunterSheet.Fury };
                int frames=huntress[(int)sheet].GetWidth()/HunterFrame;
                frame=Math.Clamp((int)((t-.26f)*(frames+1)*1.6f),0,frames-1);
            }
        }
        else if(acting && b.Phase==Phase.Charge)
        {
            sheet=HunterSheet.Heavy;
            frame=Math.Min(2,(int)(t*3));
        }
        yard.Net.Visible=captive;
        sprite.Position=captive?Graveyard.CaptiveSpot:new Vector3(x,0,z)+(acting?Reach():Vector3.Zero);
        sprite.Texture=huntress[(int)sheet];
        sprite.RegionRect=new(frame*HunterFrame,0,HunterFrame,HunterFrame);
        sprite.Modulate=captive?new Color(1.1f,1.5f,1.2f):new Color(1.45f,1.45f,1.4f);
    }

    /// <summary>Hamle çubuğundaki Sylvaine ikonlarını çizer (ağır, seri, öfke için farklı kareler).</summary>
    void HunterIcon(int slot,Rect2 dst,bool ready)
    {
        var sheet=slot==0?HunterSheet.Heavy:slot==1?HunterSheet.Chain:HunterSheet.Fury;
        DrawTextureRectRegion(huntress[(int)sheet],dst,new Rect2(3*HunterFrame+40,40,74,60),ready?Colors.White:Colors.Gray);
    }

    /// <summary>Tur sırası portresinde Sylvaine'in yüzü.</summary>
    void HunterPortrait(Rect2 dst) =>
        DrawTextureRectRegion(huntress[0],dst,new Rect2(64,52,26,25),new Color(2,2,2));
}
