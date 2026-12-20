using Godot;
using System;

/// <summary>Duel'in zamanlama göstergeleri kısmı.</summary>
public partial class Duel
{
    static readonly Color Violet=new("be94ff"), Steel=new("928b9e"), Bronze=new("885840");

    float lastBeat=-1;

    const float ChargeRadius=54, BeatRadius=43, Overlap=.24f;

    /// <summary>Zamanlama halkasının ekrandaki merkezini hesaplar.</summary>
    Vector2 TargetCenter(int beat)
    {
        var feet=yard.Camera.UnprojectPosition(yard.Foe.Position).Round();
        var p=feet+(beat switch {
            0=>new Vector2(-201,-148),
            1=>new Vector2(-32,-266),
            2=>new Vector2(135,-148),
            3=>new Vector2(-34,-115),
            _=>new Vector2(-185,-179)
        });
        return new(Math.Clamp(p.X,95,1185),Math.Clamp(p.Y,198,612));
    }

    /// <summary>İyi zamanlanmış vuruştan sonra kısa bir parlama efekti çizer.</summary>
    void TimingBurst()
    {
        float t=(clock-lastBeat)/.28f;
        if(t>=1) return;
        bool chain=b.Move==Move.Chain;
        var p=TargetCenter(chain?b.Hits-1:-1);
        float radius=(chain?BeatRadius:ChargeRadius)+38*t;
        Color glow=new(Gold,1-t);
        Ring(p,radius,glow,4);
        for(int i=0;i<12;i++)
        {
            var n=Vector2.Up.Rotated(i*Mathf.Tau/12);
            DrawLine(p+n*(radius+6),p+n*(radius+22-14*t),glow,4);
        }
    }

    /// <summary>Elmas biçimli bir süs çizer.</summary>
    void Gem(Vector2 p,float r,Color color)
    {
        if(r<1) return;
        Vector2 top=p+Vector2.Up*r,left=p+Vector2.Left*r*.78f;
        Vector2 right=p+Vector2.Right*r*.78f,bottom=p+Vector2.Down*r;
        DrawColoredPolygon(new[]{top,right,bottom,left},color.Darkened(.42f));
        DrawColoredPolygon(new[]{top,left,right},color);
        DrawColoredPolygon(new[]{top,left,p},color.Lightened(.6f));
    }

    /// <summary>Halka çizer.</summary>
    void Ring(Vector2 p,float r,Color color,float width)
    {
        DrawArc(p,r,0,Mathf.Tau,64,color,width);
    }

    /// <summary>Ağır vuruş veya seri sırasında zamanlama halkalarını çizer.</summary>
    void TimingHud()
    {
        bool chain=b.Phase==Phase.Combo;
        float remaining=b.Target-b.Time;
        if(chain)
        {
            if(b.Hits>0) TimingBurst();
            if(b.Hits+1<b.Beats && remaining<Overlap)
                TargetRing(b.Hits+1,remaining+b.Pace,true);
        }
        TargetRing(chain?b.Hits:-1,remaining,false);
    }

    /// <summary>Tek bir zamanlama halkasını, hedef ana kalan süreye göre küçülerek çizer.</summary>
    void TargetRing(int beat,float remaining,bool upcoming)
    {
        bool chain=beat>=0;
        float radius=chain?BeatRadius:ChargeRadius;
        float perfect=chain?Battle.ComboPerfect:Battle.HeavyPerfect;
        float good=chain?Battle.ComboGood:Battle.HeavyGood;
        bool aligned=Math.Abs(remaining)<=perfect;
        Vector2 p=TargetCenter(beat);
        float opacity=upcoming?.64f*Slide((b.Pace+Overlap-remaining)/.12f):1;
        Color accent=new(aligned?Gold:Math.Abs(remaining)<=good?Paper:Violet,opacity);
        Color edge=new(upcoming?Steel:Gold,opacity);
        float moving=radius+Math.Max(-12,remaining*(chain?55:64));

        DrawCircle(p,radius+3,new Color(Ink,.82f*opacity));
        Ring(p,radius-6,new Color(Bronze,opacity),2);
        Ring(p,radius,edge,3);
        for(int i=0;i<4;i++)
        {
            var n=Vector2.Up.Rotated(i*Mathf.Pi/2);
            Gem(p+n*(radius+5),7,edge);
        }
        Ring(p,moving,new Color(Ink,opacity),7);
        Ring(p,moving,accent,4);
        if(aligned)
        {
            Ring(p,moving+4,Paper,2);
            Ring(p,radius+8,new Color(Gold,.27f),12);
        }
        for(int i=0;i<4;i++)
        {
            var n=Vector2.Up.Rotated(clock*1.8f+i*Mathf.Pi/2);
            Gem(p+n*moving,6,accent);
        }
        if(upcoming) return;
        if(chain)
        {
            Text((beat+1).ToString(),p.X,p.Y-2,22,accent);
            Text("SPACE",p.X,p.Y+18,15,Paper);
        }
        else
        {
            Text("SPACE",p.X,p.Y-3,20,Paper);
            Text(remaining>perfect?"TUT":"BIRAK",p.X,p.Y+21,17,accent);
        }
    }
}
