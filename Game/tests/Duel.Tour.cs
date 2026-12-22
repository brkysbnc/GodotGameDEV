using Godot;
using System;
using System.Linq;

public partial class Duel
{
    bool tour;
    int step;
    const int FacingStep=60;

    /// <summary>Savaşı kusursuz zamanlamayla kendi kendine oynar: öfke dolunca öfke saldırısı, yoksa ağır vuruş, düşmana parry. Savaş bittiyse true döner.</summary>
    bool AutoFight()
    {
        if(b.Phase==Phase.Choose && b.Time>.3f) _Input(new InputEventKey { Keycode=b.Rage>=100?Key.Key3:Key.Space,Pressed=true });
        if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
        if(b.Phase==Phase.Enemy && b.Move==Move.Miss && b.Time>=b.Impact-.05f) CombatInput(true,false);
        return Ended;
    }

    /// <summary>"tour" modunda oyunu baştan sona kendi kendine oynatan uçtan uca test.</summary>
    void Tour()
    {
        if(clock<.6f+step*.23f) return;
        void KeyTap(Key key) => _Input(new InputEventKey { Keycode=key,Pressed=true });
        void Snap(string name)
        {
            if(DisplayServer.GetName()!="headless") Capture(".tools/"+name);
        }
        switch(step)
        {
            case 0:
                if(!AudioServer.IsBusMute(0)) throw new InvalidOperationException("Audible startup");
                KeyTap(Key.F10);
                if(AudioServer.IsBusMute(0)) throw new InvalidOperationException("F10 unmute failed");
                KeyTap(Key.F10);
                if(!AudioServer.IsBusMute(0)) throw new InvalidOperationException("F10 mute failed");
                GD.Print("Muted startup and F10 passed");
                Snap("town04"); KeyTap(Key.B); break;
            case 1: Snap("shop04"); KeyTap(Key.Down); KeyTap(Key.Enter); break;
            case 2: KeyTap(Key.Escape); KeyTap(Key.I); break;
            case 3: Snap("gear04"); KeyTap(Key.Escape); KeyTap(Key.M); break;
            case 4: Snap("map04"); KeyTap(Key.Right); KeyTap(Key.Enter); break;
            case 5: Snap("boss04"); KeyTap(Key.Key2); break;
            case 6:
                if(b.Phase==Phase.Choose) KeyTap(Key.Key2);
                if(b.Phase==Phase.Combo && b.Time>=b.Target) CombatInput(false,false);
                if(b.Phase==Phase.Enemy && b.Move==Move.Miss && b.Time>=b.Impact-.05f) CombatInput(true,false);
                if(!Ended) return;
                if(!b.Boss || b.Hero.Equipped!=Sword.Moon || b.Hero.Gold<=5 || b.Hits!=4 || b.Round<3)
                    throw new InvalidOperationException("Purchase / travel / skill failed");
                GD.Print($"Boss cleared in {b.Round} rounds with {b.Parries} parries");
                break;
            case 7:
                if(!Ended || b.Time<.8f) return;
                Snap("reward04");
                KeyTap(Key.R); KeyTap(Key.I); KeyTap(Key.Down); KeyTap(Key.Enter);
                break;
            case 8:
                Snap("relic04");
                if(b.Hero.Equipped!=Sword.Ember) throw new InvalidOperationException("Boss reward failed");
                KeyTap(Key.Escape); KeyTap(Key.M); KeyTap(Key.Enter); KeyTap(Key.Space);
                break;
            case 9:
                if(b.Time<b.Target) return;
                CombatInput(false,true);
                break;
            case 10:
                if(b.Time<.48f) return;
                Snap("strike04");
                KeyTap(Key.Escape);
                break;
            case 11:
                if(page!=Page.Town || savePath!=null) throw new InvalidOperationException("Return failed");
                KeyTap(Key.M); KeyTap(Key.Right); KeyTap(Key.Enter);
                if(page!=Page.Map) throw new InvalidOperationException("Cleared vault reopened");
                KeyTap(Key.Left); KeyTap(Key.Enter);
                break;
            case 12:
                if(b.Phase==Phase.Choose) KeyTap(Key.Space);
                if(!Ended) return;
                if(b.Hp!=0 || b.Hero.Equipped!=Sword.Ember || b.Hero.Owned.Length!=3)
                    throw new InvalidOperationException("Loss did not preserve equipment");
                KeyTap(Key.R);
                break;
            case 13:
                if(page!=Page.Town) throw new InvalidOperationException("Defeat return failed");
                GD.Print("Town, smith, four hits, boss reward, relic, defeat and return passed");
                KeyTap(Key.M); KeyTap(Key.Left);
                break;
            case 14:
                Snap("tower-map"); KeyTap(Key.Enter);
                if(page!=Page.Gate) throw new InvalidOperationException("Missing tower introduction");
                break;
            case 15: Snap("nera"); KeyTap(Key.Enter); break;
            case 16: Snap("tower"); KeyTap(Key.Space); break;
            case 17:
                if(b.Phase==Phase.Choose) KeyTap(Key.Space);
                if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
                if(b.Phase==Phase.Enemy && b.Round==1 && b.Impact-b.Time is >.18f and <=.225f) Snap("bolt");
                if(b.Phase==Phase.Enemy && b.Move==Move.Miss && b.Time>=b.Impact-.05f) CombatInput(true,false);
                if(!Ended || b.Time<1) return;
                if(!b.Recruited || !b.Hero.MageJoined) throw new InvalidOperationException("Rescue failed");
                Snap("joined"); KeyTap(Key.R);
                break;
            case 18: KeyTap(Key.M); KeyTap(Key.Enter); break;
            case 19:
                if(b.Time<.25f) return;
                Snap("knight-turn");
                if(b.Casting || !yard.Mage.Visible || yard.Hero.Position.Z<=yard.Mage.Position.Z)
                    throw new InvalidOperationException("Missing knight lead");
                KeyTap(Key.Space);
                break;
            case 20:
                if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
                if(b.Phase!=Phase.Choose || b.Time<.25f) return;
                Snap("party");
                if(!b.Casting || b.Round!=1 || yard.Mage.Position.Z<=yard.Hero.Position.Z)
                    throw new InvalidOperationException("Missing mage lead");
                KeyTap(Key.Key2);
                break;
            case 21:
                if(b.Phase==Phase.Combo && b.Time>=b.Target) CombatInput(false,false);
                if(b.Phase!=Phase.Strike || b.Time<.59f) return;
                Snap("cast");
                if(b.MageRage!=16 || b.EnemyHp==b.EnemyMax) throw new InvalidOperationException("Spell failed");
                break;
            case 22:
                if(b.Phase==Phase.Choose) KeyTap(Key.Space);
                if(b.Phase==Phase.Charge && b.Time>.3f) CombatInput(false,true);
                if(b.Phase!=Phase.Enemy || !b.MageTarget || b.Time<b.Impact-.05f) return;
                Snap("defend-nera");
                CombatInput(true,false);
                break;
            case 23:
                if(b.Phase!=Phase.Recover || b.Time<.1f) return;
                Snap("nera-parry");
                if(b.Round!=2 || b.Parries!=1 || b.MageHp!=b.MageMaxHp || b.Hp==b.Hero.MaxHp)
                    throw new InvalidOperationException("Party defense failed");
                b.Hp=1;
                break;
            case 24:
                if(b.Phase==Phase.Choose && b.Hp==0)
                {
                    if(!b.Casting || yard.Mage.Position.Z<=yard.Hero.Position.Z)
                        throw new InvalidOperationException("Isolde should lead after knight falls");
                    break;
                }
                if(b.Phase==Phase.Choose) KeyTap(Key.Space);
                if(b.Phase==Phase.Charge && b.Time>.3f) CombatInput(false,true);
                return;
            case 25:
                if(b.Time<.2f) return;
                Snap("nera-alone");
                b.EnemyHp=1;
                KeyTap(Key.Space);
                break;
            case 26:
                if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
                if(!Ended || b.Time<.8f) return;
                if(!b.Won || b.Hp!=0 || b.GoldEarned==0 || draft==null)
                    throw new InvalidOperationException("Missing Isolde victory");
                Snap("nera-win");
                KeyTap(Key.R);
                GD.Print("Tower, recruitment, automatic turns, knight hit, Isolde parry and solo victory passed");
                break;
            case 27:
                NewDuel(new Progress { Equipped=Sword.Ember },Encounter.Vault);
                Go(Page.Fight);
                KeyTap(Key.Key2);
                break;
            case 28:
                if(b.Phase==Phase.Combo && b.Time>=b.Target) CombatInput(false,false);
                if(b.Phase!=Phase.Strike || b.Time<.53f) return;
                if(!weaponView.Visible || yard.Hero.Layers!=0) throw new InvalidOperationException("Series weapon missing");
                Snap("ember-chain");
                break;
            case 29:
                if(b.Phase==Phase.Choose) KeyTap(b.Rage==100?Key.Key3:Key.Key2);
                if(b.Phase==Phase.Combo && b.Time>=b.Target) CombatInput(false,false);
                if(b.Phase==Phase.Enemy && b.Move==Move.Miss && b.Time>=b.Impact-.05f) CombatInput(true,false);
                if(b.Phase==Phase.Recover && b.Time is >.14f and <.19f) Snap("ember-parry");
                if(b.Phase!=Phase.Strike || b.Move!=Move.Fury || b.Time<.68f) return;
                if(!weaponView.Visible || yard.Hero.Layers!=0) throw new InvalidOperationException("Fury weapon missing");
                Snap("ember-fury");
                GD.Print("Equipped blade on series and fury passed");
                KeyTap(Key.Escape);
                break;
            case 30:
                NewDuel(new Progress { Level=4, MageJoined=true, Equipped=Sword.Ember, Owned=[Sword.Oath,Sword.Ember] });
                KeyTap(Key.C);
                KeyTap(Key.Tab);
                KeyTap(Key.Up);
                KeyTap(Key.Right);
                KeyTap(Key.Right);
                KeyTap(Key.Right);
                break;
            case 31:
                Snap("nera-stats");
                KeyTap(Key.Enter);
                KeyTap(Key.C);
                KeyTap(Key.I);
                KeyTap(Key.Tab);
                KeyTap(Key.Down);
                KeyTap(Key.Enter);
                if(!b.Hero.VenomStaff || b.Hero.Mage.Stats[5]!=3 || b.Hero.Stats[5]!=0)
                    throw new InvalidOperationException("Mage gear or stats failed");
                KeyTap(Key.Escape);
                KeyTap(Key.M);
                KeyTap(Key.G);
                KeyTap(Key.G);
                break;
            case 32:
                Snap("raid-map");
                KeyTap(Key.Enter);
                break;
            case 33:
                if(b.Time<.5f) return;
                if(b.Foes.Length!=3 || !b.Casting) throw new InvalidOperationException("Speed or encounter failed");
                KeyTap(Key.Left);
                break;
            case 34:
                if(b.Mark!=2) throw new InvalidOperationException("Target selection failed");
                Snap("raid");
                KeyTap(Key.Key2);
                break;
            case 35:
                if(b.Phase==Phase.Combo && b.Time>=b.Target) CombatInput(false,false);
                if(b.Phase!=Phase.Strike || b.Time<.69f) return;
                Snap("raid-area");
                if(Array.Exists(b.Foes,e=>e.Hp==e.MaxHp)) throw new InvalidOperationException("Area hit failed");
                break;
            case 36:
                if(b.Phase==Phase.Choose)
                {
                    if(b.Round==2 && b.Casting) Snap("raid-two");
                    if(b.Rage>=100) KeyTap(Key.Key3);
                    else KeyTap(Key.Space);
                }
                if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
                if(b.Phase==Phase.Enemy && b.Time>=b.Impact-.05f && b.Move==Move.Miss)
                {
                    if(b.Spellcaster) Snap("raid-spell");
                    CombatInput(true,false);
                }
                if(b.Phase==Phase.Stagger && b.Time is >.21f and <.26f) Snap("raid-break");
                if(!Ended) return;
                if(!b.Won || !b.Cleared || b.GoldEarned<135 || savePath!=null)
                    throw new InvalidOperationException("Party encounter failed");
                GD.Print($"Raid cleared, {b.Round} rounds, {b.Parries} parries, area, targeting, speed and staff passed");
                KeyTap(Key.R);
                break;
            case 37:
                KeyTap(Key.M);
                KeyTap(Key.G);
                KeyTap(Key.Enter);
                if(b.Foes.Length!=2) throw new InvalidOperationException("Patrol selection failed");
                break;
            case 38:
                if(b.Phase==Phase.Choose)
                {
                    if(b.Round==2 && b.Casting && b.Time<.3f) return;
                    if(b.Round==2 && b.Casting) Snap("patrol-break");
                    KeyTap(Key.Space);
                }
                if(b.Phase==Phase.Charge && b.Time>=b.Target) CombatInput(false,true);
                if(b.Phase==Phase.Enemy && b.Time>=b.Impact-.05f && b.Move==Move.Miss) CombatInput(true,false);
                if(!Ended) return;
                if(!b.Won || !b.Cleared || b.GoldEarned<90) throw new InvalidOperationException("Patrol failed");
                GD.Print("Patrol victory and rewards passed");
                KeyTap(Key.R);
                break;
            case 39:
                NewDuel(new Progress { Level=3, MageJoined=true });
                Go(Page.Town);
                KeyTap(Key.M);
                KeyTap(Key.Tab);
                if(chapter!=Chapter.Mistwood || MapRegions[0].Encounter!=Encounter.Trail) throw new InvalidOperationException("Forest map failed");
                break;
            case 40:
                Snap("forest-map");
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(page!=Page.Map) throw new InvalidOperationException("Locked grove opened");
                KeyTap(Key.Left);
                KeyTap(Key.Enter);
                if(page!=Page.Story || gateLines!=Campaign.MistwoodIntro) throw new InvalidOperationException("Forest intro failed");
                break;
            case 41:
                Snap("forest-story");
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Trail || b.Foes[0].Look!=Creature.Goblin) throw new InvalidOperationException("Trail failed");
                break;
            case 42:
                if(b.Phase==Phase.Enemy && b.Time>.3f) Snap("goblin-attack");
                if(!AutoFight()) return;
                if(!b.Won || !b.Hero.Cleared.Contains(Encounter.Trail)) throw new InvalidOperationException("Trail victory failed");
                KeyTap(Key.R);
                KeyTap(Key.M);
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Grove || page!=Page.Fight) throw new InvalidOperationException("Grove failed");
                break;
            case 43:
                if(b.FoeHealing>0 && b.Phase==Phase.Enemy && b.Time is >.3f and <.35f) Snap("mushroom-heal");
                if(!AutoFight()) return;
                if(!b.Won) throw new InvalidOperationException("Grove victory failed");
                GD.Print("Forest map, intro, trail and grove passed");
                KeyTap(Key.R);
                KeyTap(Key.M);
                KeyTap(Key.Right);
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(page!=Page.Story || gateLines!=Campaign.SnareGate) throw new InvalidOperationException("Snare story failed");
                break;
            case 44:
                Snap("snare-story");
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Snare || !yard.Hunter.Visible || b.Party.Length!=2) throw new InvalidOperationException("Captive hunter failed");
                break;
            case 45:
                if(b.Round==1 && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("snare-fight");
                if(!AutoFight()) return;
                if(!b.Won || campaign.Joined!=Fighter.Hunter || !b.Hero.HunterJoined) throw new InvalidOperationException("Rescue failed");
                break;
            case 46:
                Snap("alara-joined");
                KeyTap(Key.R);
                KeyTap(Key.M);
                KeyTap(Key.Enter);
                if(b.Party.Length!=3 || b.Turn!=Fighter.Hunter) throw new InvalidOperationException("Three-member party failed");
                break;
            case 47:
                if(b.Turn==Fighter.Hunter && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("hunter-turn");
                if(b.Turn==Fighter.Hunter && b.Phase==Phase.Strike && b.Time is >.55f and <.6f) Snap("hunter-strike");
                if(b.Turn==Fighter.Enemy && b.Defender==Fighter.Hunter && b.Phase==Phase.Enemy && b.Time>.4f && b.Time<.45f) Snap("hunter-defend");
                if(!AutoFight()) return;
                if(!b.Won) throw new InvalidOperationException("Party of three failed");
                KeyTap(Key.Tab);
                KeyTap(Key.Tab);
                if(statPage!=Fighter.Hunter) throw new InvalidOperationException("Hunter stats page failed");
                break;
            case 48:
                Snap("hunter-stats");
                GD.Print("Snare rescue, Sylvaine joins, three-member battle and stats passed");
                KeyTap(Key.R);
                break;
            case 49:
                Go(Page.Town);
                KeyTap(Key.M);
                KeyTap(Key.Tab);
                if(chapter!=Chapter.Palace || MapRegions[0].Encounter!=Encounter.Cells) throw new InvalidOperationException("Palace map failed");
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(page!=Page.Map) throw new InvalidOperationException("Locked road opened");
                KeyTap(Key.Left);
                KeyTap(Key.Left);
                break;
            case 50:
                Snap("palace-map");
                KeyTap(Key.Enter);
                if(page!=Page.Story || gateLines!=Campaign.PalaceIntro) throw new InvalidOperationException("Palace intro failed");
                break;
            case 51:
                Snap("palace-story");
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Cells || b.Party.Length!=3) throw new InvalidOperationException("Cells failed");
                break;
            case 52:
                if(b.Round==1 && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("cells-fight");
                if(!AutoFight()) return;
                if(!b.Won || !b.Hero.Cleared.Contains(Encounter.Cells)) throw new InvalidOperationException("Cells victory failed");
                KeyTap(Key.R);
                KeyTap(Key.M);
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(page!=Page.Story || gateLines!=Campaign.KeepGate) throw new InvalidOperationException("Keep story failed");
                break;
            case 53:
                Snap("keep-story");
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Keep || !yard.Warrior.Visible || !yard.Net.Visible || b.Party.Length!=3) throw new InvalidOperationException("Captive Kaelen failed");
                break;
            case 54:
                if(b.Round==1 && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("keep-fight");
                if(!AutoFight()) return;
                if(!b.Won || campaign.Joined!=Fighter.Warrior || !b.Hero.WarriorJoined) throw new InvalidOperationException("Kaelen rescue failed");
                break;
            case 55:
                Snap("kaelen-joined");
                KeyTap(Key.R);
                KeyTap(Key.M);
                KeyTap(Key.Right);
                KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(b.Location!=Encounter.Gate || b.Party.Length!=4 || b.Turn!=Fighter.Warrior) throw new InvalidOperationException("Four-member party failed");
                break;
            case 56:
                if(b.Turn==Fighter.Warrior && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("warrior-turn");
                if(b.Turn==Fighter.Warrior && b.Phase==Phase.Strike && b.Time is >.55f and <.6f) Snap("warrior-strike");
                if(b.Turn==Fighter.Enemy && b.Defender==Fighter.Warrior && b.Phase==Phase.Enemy && b.Time>.4f && b.Time<.45f) Snap("warrior-defend");
                if(!AutoFight()) return;
                if(!b.Won) throw new InvalidOperationException("Palace gate failed");
                KeyTap(Key.Tab);
                KeyTap(Key.Tab);
                KeyTap(Key.Tab);
                if(statPage!=Fighter.Warrior) throw new InvalidOperationException("Warrior stats page failed");
                break;
            case 57:
                Snap("warrior-stats");
                KeyTap(Key.R);
                KeyTap(Key.M);
                for(int i=0;i<3;i++) KeyTap(Key.Right);
                KeyTap(Key.Enter);
                if(page!=Page.Story || gateLines!=Campaign.ThroneGate) throw new InvalidOperationException("Throne story failed");
                break;
            case 58:
                Snap("throne-story");
                KeyTap(Key.Enter);
                if(!b.Royal || b.Foes[0].Look!=Creature.King) throw new InvalidOperationException("Throne failed");
                break;
            case 59:
                if(b.Turn==Fighter.Enemy && b.TargetIndex==0 && b.Phase==Phase.Enemy && b.Time>.5f && b.Time<.55f) Snap(KingPlan.Enraged(b.Foes[0])?"king-verdict":"king-attack");
                if(b.Round==1 && b.Phase==Phase.Choose && b.Time>.2f && b.Time<.25f) Snap("throne-fight");
                if(!AutoFight()) return;
                if(!b.Won || !campaign.Finale) throw new InvalidOperationException("King fight failed");
                Snap("finale");
                GD.Print("Palace fork, Kaelen joins, four-member battle and the king passed");
                KeyTap(Key.R);
                break;
            default:
                // Capture both facings at the same idle frame on the temporary hero.
                int pose=step-FacingStep;
                if(pose>0) Snap($"facing-{(Sword)((pose-1)/2)}-{((pose-1)%2==0?"right":"left")}");
                if(pose==icons.Length*2) { GetTree().Quit(); return; }
                b.Hero.Equipped=(Sword)(pose/2);
                town.Walk(pose%2==0?1:-1,0,0);
                weaponView.Sync(b,true,32,0,icons[pose/2]);
                break;
        }
        step++;
    }
}
