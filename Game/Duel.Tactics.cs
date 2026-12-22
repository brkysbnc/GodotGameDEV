using Godot;
using System;

/// <summary>Duel'in grup savaşı kısmı: düşman yerleşimi, hedef ve sıra göstergesi.</summary>
public partial class Duel
{
    /// <summary>Düşmanın arenadaki bekleme noktası.</summary>
    Vector3 Home(int i) => !b.Group?new(3.35f,0,0):i switch {
        0=>new(1.62f,0,.72f),1=>new(3.48f,0,-1.15f),_=>new(5.26f,0,.32f) };

    /// <summary>Grup savaşında şövalyenin hedefe doğru ne kadar ilerleyeceği.</summary>
    Vector3 Reach()
    {
        if(!b.Group || b.Phase!=Phase.Strike) return Vector3.Zero;
        return (Home(b.TargetIndex)-new Vector3(3.35f,0,0))*
            (Slide(b.Time/.32f)-Slide((b.Time-.87f)/.45f));
    }

    /// <summary>Düşman sprite'larını savaştaki düşman sayısına göre hazırlar.</summary>
    void SetupOpponents()
    {
        for(int i=0;i<yard.Rivals.Length;i++)
        {
            var sprite=yard.Rivals[i];
            sprite.Visible=i<b.Foes.Length;
            if(!sprite.Visible) continue;
            bool caster=b.Foes[i].Caster, creature=b.Foes[i].Look!=Creature.Undead;
            bool king=b.Foes[i].Look==Creature.King;
            sprite.PixelSize=king?.055f:creature?.062f:caster?(b.Group?.044f:.052f):b.Boss?.031f:.025f;
            sprite.Offset=king?new(0,49):creature?new(0,26):caster?new(0,27):new(-38,52);
        }
        yard.FocusFoe(b.TargetIndex);
    }

    /// <summary>Duruşu kırılmış düşmanın yere düşme pozunu ayarlar.</summary>
    void FallenPose(Sprite3D sprite,Opponent foe)
    {
        if(foe.Look!=Creature.Undead) { CreaturePose(sprite,foe.Look,4,Math.Min(15,(int)(foe.BreakAge*32))); return; }
        int width=foe.Caster?140:192;
        int frame=Math.Min(foe.Caster?14:15,(int)(foe.BreakAge*32));
        sprite.Texture=foe.Caster?keeper[3]:enemy[4];
        sprite.RegionRect=new(frame*width,0,width,foe.Caster?140:112);
    }

    /// <summary>Hedef dışındaki düşmanları yerlerine koyar ve animasyonlarını oynatır.</summary>
    void PositionOpponents()
    {
        yard.FocusFoe(b.TargetIndex);
        for(int i=0;i<b.Foes.Length;i++)
        {
            var rival=yard.Rivals[i];
            var e=b.Foes[i];
            bool selected=i==b.TargetIndex;
            rival.Visible=e.Hp>0 || selected;
            rival.Modulate=e.Frozen?new(.62f,1.38f,2):e.Broken?new(1.5f,.6f,.5f):e.Look!=Creature.Undead?Colors.White:
                i==1?new(1.85f,.88f,.68f):i==2?new(1.45f,1.24f,2):Colors.White;
            if(selected || !rival.Visible) continue;
            rival.Position=Home(i);
            bool hit=b.Phase==Phase.Strike && b.Area && b.Time is >=.52f and <.78f;
            if(e.Broken) { FallenPose(rival,e); continue; }
            if(e.Look!=Creature.Undead) CreaturePose(rival,e.Look,hit?3:0,hit?3:0,i*3);
            else if(e.Caster)
            {
                rival.Texture=keeper[hit?2:0];
                rival.RegionRect=new(140*(hit?1:(int)(clock*9)%10),0,140,140);
            }
            else
            {
                rival.Texture=enemy[hit?3:0];
                rival.RegionRect=new(192*(hit?3:(int)(clock*12+i*8)%39),0,192,112);
            }
        }
    }

    /// <summary>Üstteki tur sırası portrelerini çizer.</summary>
    void DrawOrder()
    {
        int count=0;
        foreach(int slot in b.Order) if(b.Alive(slot)) count++;
        int x=640-39*(count-1);
        foreach(int slot in b.Order)
        {
            if(!b.Alive(slot)) continue;
            bool active=slot==b.Order[0];
            bool ally=b.IsAlly(slot);
            var who=ally?b.Party[slot].Id:Fighter.Enemy;
            bool mage=who==Fighter.Mage;
            Color tint=ally?ColorOf(who):new("ff927c");
            DrawRect(new Rect2(x-33,96,66,62),new Color("100f1df5"));
            DrawRect(new Rect2(x-29,100,58,36),new Color(tint,active?.23f:.09f));
            DrawRect(new Rect2(x-33,96,66,62),active?tint:Steel.Darkened(.35f),false,active?3:1);
            var dst=new Rect2(x-19,99,38,37);
            if(who==Fighter.Knight)
                DrawTextureRectRegion(yard.Hero.Texture,dst,new Rect2(14*144+57,64+29,25,24),new Color(2,2,2));
            else if(mage)
                DrawTextureRectRegion(companion[0],dst,new Rect2(105,111,39,38),new Color(2,2,2));
            else if(who==Fighter.Hunter) HunterPortrait(dst);
            else if(who==Fighter.Warrior) WarriorPortrait(dst);
            else if(b.Foes[b.FoeIndex(slot)].Look is var look && look!=Creature.Undead)
                DrawTextureRectRegion(creatures[look][0],dst,CreatureFaces[look],Colors.White);
            else if(b.Foes[b.FoeIndex(slot)].Caster)
                DrawTextureRectRegion(keeper[0],dst,new Rect2(56,39,34,33),new Color(2,2,2));
            else DrawTextureRectRegion(enemy[0],dst,new Rect2(59,23,39,38),b.FoeIndex(slot)==1?new Color(2,1,.6f):Colors.White);
            string label=ally?NameOf(who):b.Group?b.Foes[b.FoeIndex(slot)].Name:"RAKİP";
            Text(label,x,152,label.Length>6?11:12,tint);
            if(active) Gem(new(x,163),6,tint);
            x+=78;
        }
        DrawRect(new Rect2(872,96,339,7),Ink);
        DrawRect(new Rect2(872,96,339f*b.Foe.Posture/b.Foe.Guard,7),Ice);
        Text(b.Foe.Broken?"DURUŞ KIRILDI":$"DURUŞ  {b.Foe.Posture}/{b.Foe.Guard}",1041,124,16,Ice);
        Text(b.Foe.Effects.Trim(),1041,143,15,Gold);
    }

    /// <summary>Düşmanların üstündeki can, duruş ve etki bilgilerini, seçili hedefin çerçevesini çizer.</summary>
    void DrawTargets()
    {
        if(!b.Group) return;
        for(int i=0;i<b.Foes.Length;i++)
        {
            var e=b.Foes[i];
            if(e.Hp==0) continue;
            var p=yard.Camera.UnprojectPosition(yard.Rivals[i].Position);
            var c=new Vector2(Math.Clamp(p.X,74,1206),Math.Max(191,p.Y-(e.Look==Creature.King?296:e.Caster?264:228)));
            bool marked=i==b.TargetIndex;
            if(b.Phase==Phase.Strike && !marked && b.Time>=.52f && b.Time<1 && e.LastDamage>0)
                Text("-"+e.LastDamage,p.X,p.Y-170-(b.Time-.52f)*80,29,Gold);
            if(e==b.FoeHealed && b.Phase==Phase.Enemy && b.Time<1.2f)
                Text("+"+b.FoeHealing,p.X,p.Y-170-b.Time*60,29,new("9be07a"));
            if(b.Phase!=Phase.Choose) continue;
            DrawRect(new Rect2(c.X-70,c.Y-24,140,50),new Color("0e0c18ed"));
            DrawRect(new Rect2(c.X-70,c.Y-24,140,50),marked?Gold:Steel,false,marked?3:1);
            Text($"{i+1}  {e.Name}",c.X,c.Y-3,15,marked?Gold:Paper);
            DrawRect(new Rect2(c.X-60,c.Y+5,120,7),new Color("482532"));
            DrawRect(new Rect2(c.X-60,c.Y+5,120f*e.Hp/e.MaxHp,7),new Color("da4743"));
            DrawRect(new Rect2(c.X-60,c.Y+15,120f*e.Posture/e.Guard,4),Ice);
            if(marked) Gem(c+new Vector2(0,32),8,Gold);
            if(e.Burn>0 || e.Poison>0 || e.Bleed>0)
            {
                bool fire=e.Burn>0;
                Color fx=fire?new("ff943a"):e.Poison>0?new("99ee71"):new("e03b52");
                for(int j=0;j<14;j++)
                {
                    float age=(clock*(.6f+j%4*.16f)+j*.31f)%1;
                    var delta=new Vector2((j%2==0?-1:1)*(35+18*MathF.Sin(j*7+age*3)),-age*124);
                    DrawRect(new Rect2((p+delta).Round(),new(4,6)),new Color(fx,1-age));
                }
            }
        }
        if(b.Phase==Phase.Choose) Text("A / D   Hedef seç",1050,525,17,Gold);
    }
}
