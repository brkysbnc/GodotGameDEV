using Godot;

/// <summary>
/// Duel'in menü kısmı: oyun açılınca görünen ana menü ve kasabada ESC ile açılan duraklatma menüsü.
/// İki menü aynı çizim ve girdi kodunu paylaşır, sadece seçenek listeleri farklıdır.
/// </summary>
public partial class Duel
{
    enum MenuAction { Start, Resume, Sound, MainMenu, Quit }
    static readonly MenuAction[] MainMenuItems = { MenuAction.Start, MenuAction.Sound, MenuAction.Quit };
    static readonly MenuAction[] PauseMenuItems = { MenuAction.Resume, MenuAction.Sound, MenuAction.MainMenu, MenuAction.Quit };
    const int MenuX = 640, MenuWidth = 340, MenuRowHeight = 66;
    bool paused;
    int menuCursor;

    bool MenuOpen => page == Page.Menu || paused;
    MenuAction[] MenuItems => page == Page.Menu ? MainMenuItems : PauseMenuItems;
    int MenuTop => page == Page.Menu ? 380 : 290;

    /// <summary>Menü seçeneğinin ekranda görünen adını döndürür.</summary>
    static string MenuLabel(MenuAction action) => action switch
    {
        MenuAction.Start => "OYUNA BAŞLA",
        MenuAction.Resume => "DEVAM ET",
        MenuAction.Sound => AudioServer.IsBusMute(0) ? "SESİ AÇ" : "SESİ KAPAT",
        MenuAction.MainMenu => "ANA MENÜ",
        _ => "OYUNDAN ÇIK"
    };

    /// <summary>Kasabada ESC'ye basılınca duraklatma menüsünü açar.</summary>
    void OpenPauseMenu()
    {
        paused = true;
        menuCursor = 0;
    }

    /// <summary>Seçilen menü komutunu çalıştırır.</summary>
    void RunMenu(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Start: Go(Page.Town); break;
            case MenuAction.Resume: paused = false; break;
            case MenuAction.Sound: AudioServer.SetBusMute(0, !AudioServer.IsBusMute(0)); break;
            case MenuAction.MainMenu: Go(Page.Menu); break;
            case MenuAction.Quit: GetTree().Quit(); break;
        }
        if (action != MenuAction.Quit) PlayCue(1.3f);
    }

    /// <summary>Fare konumu hangi menü satırının üstündeyse onun sırasını, hiçbirinin üstünde değilse -1 döndürür.</summary>
    int MenuRowAt(Vector2 point)
    {
        for (int i = 0; i < MenuItems.Length; i++)
        {
            int y = MenuTop + i * MenuRowHeight;
            if (new Rect2(MenuX - MenuWidth / 2, y - 30, MenuWidth, 44).HasPoint(point)) return i;
        }
        return -1;
    }

    /// <summary>Menüdeki klavye ve fare girdisini işler. Yukarı/aşağı seçer, ENTER çalıştırır, ESC duraklatma menüsünü kapatır.</summary>
    void MenuInput(InputEvent e)
    {
        if (e is InputEventMouseMotion motion)
        {
            int row = MenuRowAt(motion.Position);
            if (row >= 0) menuCursor = row;
            return;
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            int row = MenuRowAt(click.Position);
            if (row >= 0) RunMenu(MenuItems[row]);
            return;
        }
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        int count = MenuItems.Length;
        switch (k.Keycode)
        {
            case Key.Up or Key.W: menuCursor = (menuCursor + count - 1) % count; break;
            case Key.Down or Key.S: menuCursor = (menuCursor + 1) % count; break;
            case Key.Enter or Key.KpEnter or Key.Space: RunMenu(MenuItems[menuCursor]); break;
            case Key.Escape when paused: paused = false; break;
        }
    }

    /// <summary>Açık menüyü kasabanın üstüne karartılmış bir katman olarak çizer.</summary>
    void DrawMenu()
    {
        bool main = page == Page.Menu;
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(Ink, main ? .72f : .8f));
        if (main)
        {
            Text("KARA YEMİN", MenuX, 210, 64, Gold);
            Text("KÜL GEÇİDİ", MenuX, 262, 24, Paper);
        }
        else Text("DURAKLATILDI", MenuX, 200, 40, Gold);
        for (int i = 0; i < MenuItems.Length; i++)
            Banner(MenuLabel(MenuItems[i]), MenuX, MenuTop + i * MenuRowHeight, MenuWidth, i == menuCursor);
        Text(main ? "Yön tuşları   Seç        ENTER   Onayla" : "Yön tuşları   Seç        ENTER   Onayla        ESC   Devam et",
            MenuX, 680, 18, Paper);
    }
}
