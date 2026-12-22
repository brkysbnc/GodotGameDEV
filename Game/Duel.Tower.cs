using Godot;
using System;

/// <summary>Duel'in Büyücü Kulesi ve Isolde kısmı.</summary>
public partial class Duel
{
    readonly Texture2D[] keeper=new Texture2D[4], companion=new Texture2D[6];
    Texture2D bolt,burst;
    /// <summary>Isolde'nin ve Mühürdar'ın animasyon görsellerini yükler.</summary>
    void LoadMagic()
    {
        string[] frames={"Idle","Attack","Get hit","Death"};
        string[] spells={"Idle","Run","Attack1","Attack2","Take hit","Death"};
        for(int i=0;i<frames.Length;i++)
            keeper[i]=GD.Load<Texture2D>("res://art/warden/"+frames[i]+".png");
        for(int i=0;i<spells.Length;i++)
            companion[i]=GD.Load<Texture2D>("res://art/ally/"+spells[i]+".png");
        bolt=GD.Load<Texture2D>("res://art/warden/Moving.png");
        burst=GD.Load<Texture2D>("res://art/warden/Explode.png");
    }

    /// <summary>Büyücü düşmanın (Mühürdar, Kâhin) animasyon karesini seçer.</summary>
    void KeeperPose()
    {
        float t=b.Time;
        int sheet=0, frame=(int)(clock*9)%10;
        if(b.EnemyHp==0)
        {
            sheet=3;
            frame=b.Phase==Phase.End?17:Math.Clamp((int)((b.Phase==Phase.Strike?t-.52f:t)*23),0,17);
        }
        else if(b.Phase==Phase.Strike && t>=.52f && t<.79f ||
            b.Phase==Phase.Recover && b.Move==Move.Parry && t<.28f)
        {
            sheet=2;
            frame=Math.Min(2,(int)((b.Phase==Phase.Strike?t-.52f:t)*11));
        }
        else if(b.Phase==Phase.Enemy)
        {
            sheet=1;
            float release=b.Impact-Battle.Flight;
            if(t<b.Swing.Raise) frame=(int)(6*t/b.Swing.Raise);
            else if(b.Swing.Feint && t<b.Swing.Raise+Swing.FakeDuration)
                frame=6-(int)(3*MathF.Sin((t-b.Swing.Raise)*Mathf.Pi/Swing.FakeDuration));
            else if(t<release-Swing.Downstroke) frame=6;
            else if(t<release) frame=7+(int)(2*(t-release+Swing.Downstroke)/Swing.Downstroke);
            else frame=Math.Min(12,9+(int)((t-release)*10));
        }
        yard.Foe.Texture=keeper[sheet];
        yard.Foe.RegionRect=new(frame*140,0,140,140);
    }

    /// <summary>Isolde'nin konumunu ve animasyonunu ayarlar. Kulede esirken farklı görünür.</summary>
    void MagePose(float lead)
    {
        bool captive=b.Tower && !b.Hero.MageJoined;
        var mage=yard.Mage;
        mage.Visible=captive || b.HasMage;
        if(!mage.Visible) return;
        int sheet=0, frame=(int)(clock*8)%8;
        float t=b.Time;
        float x=Mathf.Lerp(-5.17f,-2.77f,lead);
        if(lead is >0 and <1)
        {
            sheet=1;
            frame=(int)(lead*7);
        }
        if(!captive && b.MageHp==0)
        {
            sheet=5;
            frame=b.MageTarget && b.Phase==Phase.Recover?Math.Min(6,(int)(t*10)):6;
        }
        else if(b.MageTarget && b.Phase==Phase.Recover && b.Move==Move.Miss && t<.3f)
        {
            sheet=4;
            frame=Math.Min(2,(int)(t*10));
        }
        else if(b.MageTarget && b.Attempt==Move.Dodge && b.AttemptAge<.54f)
        {
            sheet=1;
            frame=(int)(b.AttemptAge*16)%8;
            x-=1.1f*MathF.Sin(b.AttemptAge*Mathf.Pi/.54f);
        }
        else if(b.Casting && b.Phase==Phase.Strike)
        {
            x+=3.55f*(Slide(t/.32f)-Slide((t-.86f)/.44f));
            if(t<.29f || t>.93f)
            {
                sheet=1;
                frame=(int)(t*24)%8;
            }
            else
            {
                sheet=b.Move==Move.Heavy?2:3;
                frame=Math.Clamp((int)((t-.26f)*13),0,7);
            }
        }
        mage.Position=captive?new Vector3(0,.18f,-2.45f):new Vector3(x,0,Mathf.Lerp(-.72f,.43f,lead))+(b.Casting?Reach():Vector3.Zero);
        mage.Texture=companion[sheet];
        mage.RegionRect=new(frame*250,0,250,250);
        mage.Modulate=captive?new Color(.75f,1.1f,1.8f):new Color(1.65f,1.55f,1.95f);
    }

    /// <summary>Parti (iki, üç veya dört kişi) için can ve öfke çubuklarını çizer.</summary>
    void PartyHud()
    {
        void Row(int y,Fighter member,string name,int hp,int max,int rage,Color color)
        {
            bool active=b.Turn==member || b.Turn==Fighter.Enemy && b.Defender==member;
            Color tint=hp==0?Steel:active?color:Paper;
            Text(name,130,y,19,tint);
            Text(hp==0?"DÜŞTÜ":$"{hp} / {max}",250,y,17,hp==0?Steel:Paper);
            Text("ÖFKE "+rage,361,y,16,hp==0?Steel:color);
            DrawTextureRectRegion(healthFrame,new Rect2(15,y-7,420,55),new Rect2(31,160,2095,360));
            float ratio=(float)hp/max;
            if(hp>0) DrawTextureRectRegion(healthFill,new Rect2(68,y+12,340*ratio,17),new Rect2(80,288,2014*ratio,135));
            DrawRect(new Rect2(69,y+39,338,5),Ink);
            DrawRect(new Rect2(69,y+39,3.38f*rage,5),color);
            if(active && hp>0) Gem(new(46,y+20),12,color);
        }
        Row(35,Fighter.Knight,"ALDRIC",b.Hp,b.Hero.MaxHp,b.KnightRage,Gold);
        Row(111,Fighter.Mage,"ISOLDE",b.MageHp,b.MageMaxHp,b.MageRage,Violet);
        if(b.Member(Fighter.Hunter) is Ally hunter)
            Row(187,Fighter.Hunter,"SYLVAINE",hunter.Hp,hunter.MaxHp,hunter.Rage,Leaf);
        if(b.Member(Fighter.Warrior) is Ally blade)
            Row(b.Member(Fighter.Hunter)!=null?263:187,Fighter.Warrior,"KAELEN",blade.Hp,blade.MaxHp,blade.Rage,Crimson);
        if(!b.Group) Text($"SV. {b.Hero.Level}   {b.Hero.Xp}/{b.Hero.NextXp} XP",1058,b.Boss?188:165,16,Paper);
    }

    /// <summary>Büyü ve iyileştirme efektlerini çizer.</summary>
    void DrawMagic()
    {
        if(b.Phase==Phase.Strike && b.Healing>0 && b.Time>=.52f)
        {
            var p=yard.Camera.UnprojectPosition(SpriteOf(b.HealTarget.Id).Position+Vector3.Up*2.1f);
            Text("+"+b.Healing,p.X,p.Y-(b.Time-.52f)*85,28,Ice);
        }
        if(b.MageTarget && b.Attempt==Move.Parry && b.AttemptAge<.39f)
        {
            var p=yard.Camera.UnprojectPosition(yard.Mage.Position+new Vector3(.5f,1.2f,0));
            float u=b.AttemptAge/.39f;
            DrawArc(p,72+20*u,-1.32f,1.32f,16,new Color(Violet,1-u),8);
            DrawArc(p,66+20*u,-1.32f,1.32f,16,new Color(Paper,1-u),3);
        }
        if(!b.Spellcaster) return;
        if(!b.Hero.MageJoined)
        {
            var center=yard.Camera.UnprojectPosition(yard.Mage.Position+Vector3.Up*1.25f);
            for(int i=0;i<3;i++)
            {
                float angle=clock*.7f+i*Mathf.Tau/3;
                var p=center+new Vector2(87*MathF.Cos(angle),39*MathF.Sin(angle));
                Gem(p,10,Violet);
                DrawLine(p,center+new Vector2(87*MathF.Cos(angle+.36f),39*MathF.Sin(angle+.36f)),new Color(Violet,.68f),3);
            }
        }
        var origin=yard.Camera.UnprojectPosition(yard.Foe.Position+new Vector3(-1.48f,1.99f,0));
        var target=yard.Camera.UnprojectPosition(SupportFront?new Vector3(-2.77f,1.22f,.43f):new Vector3(-3.35f,1.22f,0));
        if(b.Phase==Phase.Enemy)
        {
            float elapsed=b.Time-b.Impact+Battle.Flight;
            if(elapsed<0) return;
            var pos=origin.Lerp(target,Math.Min(1,elapsed/Battle.Flight));
            DrawTextureRectRegion(bolt,new Rect2(pos-new Vector2(98,98),new(196,196)),new Rect2((int)(elapsed*16)%4*50,0,50,50));
        }
        if(b.Phase==Phase.Recover && b.Time<.28f)
        {
            var pos=b.Move==Move.Parry?origin:target;
            DrawTextureRectRegion(burst,new Rect2(pos-new Vector2(94,94),new(188,188)),new Rect2(Math.Min(6,(int)(b.Time*25))*50,0,50,50));
        }
    }
}
