using Godot;
using System;

/// <summary>Duel'in Kaelen (sürgün kılıççı) ve dört kişilik parti kısmı. Sadece çizim yapar, kurallar WarriorKit'te.</summary>
public partial class Duel
{
    // Fantasy Warrior (LuizMelo, CC0): 162x162 kareler. Sayfa sırası Sylvaine'inkiyle aynı.
    const int WarriorFrame = 162;
    static readonly Color Crimson = new("ff7a6b");
    readonly Texture2D[] warrior = new Texture2D[HunterSheets.Length];
    float warriorLead;

    /// <summary>Kaelen'in animasyon görsellerini yükler (dosya adları Huntress ile aynı).</summary>
    void LoadWarrior()
    {
        for(int i=0;i<HunterSheets.Length;i++)
            warrior[i]=GD.Load<Texture2D>("res://art/warrior/"+HunterSheets[i]+".png");
    }

    /// <summary>Kaelen Kara Zindan'da zincirli mi?</summary>
    bool WarriorCaptive => b.Location==Encounter.Keep && !b.Hero.WarriorJoined;

    /// <summary>Kaelen'in konumunu ve animasyonunu seçer. Geride, şövalyenin arkasında bekler.</summary>
    void WarriorPose(float lead) => CompanionPose(Fighter.Warrior,yard.Warrior,warrior,WarriorFrame,lead,
        new(-3.95f,0,-1.85f),WarriorCaptive,new Color(1.5f,1.1f,1.1f),new Color(1.5f,1.45f,1.4f));

    /// <summary>Hamle çubuğundaki Kaelen ikonları (ağır, seri, öfke için farklı saldırı kareleri).</summary>
    void WarriorIcon(int slot,Rect2 dst,bool ready)
    {
        var sheet=slot==0?HunterSheet.Heavy:slot==1?HunterSheet.Chain:HunterSheet.Fury;
        DrawTextureRectRegion(warrior[(int)sheet],dst,new Rect2(4*WarriorFrame+44,38,92,68),ready?Colors.White:Colors.Gray);
    }

    /// <summary>Tur sırası portresinde Kaelen'in yüzü.</summary>
    void WarriorPortrait(Rect2 dst) =>
        DrawTextureRectRegion(warrior[0],dst,new Rect2(74,53,22,21),new Color(1.8f,1.8f,1.8f));

    /// <summary>Kral'ın yüzü (diyalog ve tur sırası).</summary>
    void KingPortrait(Rect2 dst,bool large) =>
        DrawTextureRectRegion(creatures[Creature.King][0],dst,
            large?new Rect2((int)(clock*8)%8*KingFrame.X+52,44,52,56):new Rect2(70,49,24,22),new Color(1.3f,1.3f,1.3f));
}
