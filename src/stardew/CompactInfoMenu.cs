using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using System.Reflection;

namespace CoopValley;

internal static class CompactInfoMenu
{
    internal static void Register(IModHelper helper, IMonitor monitor, Harmony harmony)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            Type? page = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UIInfoSuite2.Options.ModOptionsPage", false))
                .FirstOrDefault(t => t != null);
            if (page == null) return;
            foreach (ConstructorInfo ctor in page.GetConstructors())
                harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(CompactInfoMenu), nameof(Reflow)));
            MethodInfo? onMenuChanged = AccessTools.Method(page, "OnMenuChanged");
            if (onMenuChanged != null)
                harmony.Patch(onMenuChanged, postfix: new HarmonyMethod(typeof(CompactInfoMenu), nameof(Reflow)));
            monitor.Log("A página do UI Info Suite 2 se adapta à área de cada jogador.", LogLevel.Info);
        };
    }

    private static void Reflow(object __instance)
    {
        if (__instance is not IClickableMenu menu) return;
        int viewWidth = Game1.uiViewport.Width;
        int viewHeight = Game1.uiViewport.Height;
        if (viewWidth <= 0 || viewHeight <= 0) return;
        int width = Math.Min(menu.width, Math.Max(320, viewWidth - 96));
        int height = Math.Min(menu.height, Math.Max(280, viewHeight - 92));
        if (width == menu.width && height == menu.height && menu.xPositionOnScreen >= 0 &&
            menu.xPositionOnScreen + width + 64 <= viewWidth) return;
        menu.width = width;
        menu.height = height;
        menu.xPositionOnScreen = Math.Max(0, Math.Min(menu.xPositionOnScreen, viewWidth - width - 64));
        menu.yPositionOnScreen = Math.Max(0, Math.Min(menu.yPositionOnScreen, viewHeight - height - 16));

        var slots = AccessTools.Field(__instance.GetType(), "_optionSlots")?.GetValue(__instance)
            as List<ClickableComponent>;
        if (slots != null)
        {
            int rowHeight = Math.Max(28, (height - Game1.tileSize * 2) / 7);
            for (int i = 0; i < slots.Count; i++)
                slots[i].bounds = new Rectangle(menu.xPositionOnScreen + Game1.tileSize / 4,
                    menu.yPositionOnScreen + Game1.tileSize * 5 / 4 + Game1.pixelZoom + i * rowHeight,
                    width - Game1.tileSize / 2, rowHeight + Game1.pixelZoom);
        }
        var up = AccessTools.Field(__instance.GetType(), "_upArrow")?.GetValue(__instance)
            as ClickableTextureComponent;
        var down = AccessTools.Field(__instance.GetType(), "_downArrow")?.GetValue(__instance)
            as ClickableTextureComponent;
        var scroll = AccessTools.Field(__instance.GetType(), "_scrollBar")?.GetValue(__instance)
            as ClickableTextureComponent;
        if (up == null || down == null || scroll == null) return;
        up.bounds.X = menu.xPositionOnScreen + width + Game1.tileSize / 4;
        up.bounds.Y = menu.yPositionOnScreen + Game1.tileSize;
        down.bounds.X = up.bounds.X;
        down.bounds.Y = menu.yPositionOnScreen + height - Game1.tileSize;
        scroll.bounds.X = up.bounds.X + Game1.pixelZoom * 3;
        scroll.bounds.Y = up.bounds.Bottom + Game1.pixelZoom;
        var runnerField = AccessTools.Field(__instance.GetType(), "_scrollBarRunner");
        if (runnerField != null)
            runnerField.SetValue(__instance, new Rectangle(scroll.bounds.X, scroll.bounds.Y,
                scroll.bounds.Width, Math.Max(10, height - Game1.tileSize * 2 - up.bounds.Height - Game1.pixelZoom * 2)));
    }
}
