using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace StardewAccessGamepad.Modules;

/// <summary>
/// Speaks what Stardew Access leaves silent when a menu is used with a controller: everything inside a
/// community center bundle, and why B doesn't close a menu while an item is still held.
/// </summary>
internal sealed class MenuNarrationModule
{
    private readonly KeybindList _infoKey;
    private readonly StardewAccessBridge _bridge;

    private Bundle? _bundle;
    private ClickableComponent? _focus;
    private Item? _held;
    private int _heldStack;
    private int _donated;
    private int _money;

    /// <param name="infoKey">Repeats what the open bundle needs.</param>
    public MenuNarrationModule(KeybindList infoKey, StardewAccessBridge bridge)
    {
        _infoKey = infoKey;
        _bridge = bridge;
    }

    public void Update(IInputHelper input)
    {
        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu is GameMenu gameMenu)
            menu = gameMenu.GetCurrentPage();

        if (menu is JunimoNoteMenu { specificBundlePage: true, currentPageBundle: not null } note)
            NarrateBundle(note, clicked: input.GetState(SButton.ControllerA) == SButtonState.Pressed);
        else
        {
            // buying a bundle closes its page at once
            if (_bundle is not null && menu is JunimoNoteMenu && Game1.player.Money < _money)
                _bridge.Say($"Bought. Bundle complete. {Game1.player.Money} gold left");
            _bundle = null;
        }

        Item? held = menu switch
        {
            JunimoNoteMenu junimo => junimo.heldItem,
            MenuWithInventory inventory => inventory.heldItem,
            _ => null
        };
        if (held is not null && input.GetState(SButton.ControllerB) == SButtonState.Pressed && !menu!.readyToClose())
            _bridge.Say($"Still holding {Describe(held)}. Put it in your inventory with A, then press B.");
    }

    private void NarrateBundle(JunimoNoteMenu menu, bool clicked)
    {
        Bundle bundle = menu.currentPageBundle;
        int donated = bundle.ingredients.Count(p => p.completed);
        var parts = new List<string>();

        if (bundle != _bundle)
        {
            parts.Add($"{bundle.label} bundle. {DescribeNeeds(menu)}");
            _focus = null;
            _held = null;
        }
        else if (donated > _donated)
        {
            int left = bundle.numberOfIngredientSlots - donated;
            parts.Add(left > 0 ? $"Donated. {left} more needed" : "Donated. Bundle complete");
            if (menu.heldItem is not null)
                parts.Add($"still holding {Describe(menu.heldItem)}");
        }
        else if (menu.heldItem != _held || (menu.heldItem?.Stack ?? 0) != _heldStack)
        {
            parts.Add(menu.heldItem is not null
                ? $"Holding {Describe(menu.heldItem)}"
                : IsSlot(menu, menu.currentlySnappedComponent) ? "Added, but more is needed" : "Put back");
        }
        else if (clicked && menu.heldItem is not null && IsSlot(menu, menu.currentlySnappedComponent))
            parts.Add(menu.currentlySnappedComponent.item is not null ? "This slot is full" : Shortage(menu, menu.heldItem) ?? "Not accepted");
        else if (clicked && !bundle.complete && menu.purchaseButton is not null && menu.currentlySnappedComponent == menu.purchaseButton)
            parts.Add($"Not enough money. You have {Game1.player.Money} gold");
        else if (_infoKey.JustPressed())
            parts.Add(DescribeNeeds(menu));

        if (menu.currentlySnappedComponent != _focus && menu.currentlySnappedComponent is { } focus && !bundle.complete)
            parts.Add(DescribeFocus(menu, focus));

        _bundle = bundle;
        _donated = donated;
        _money = Game1.player.Money;
        _held = menu.heldItem;
        _heldStack = _held?.Stack ?? 0;
        _focus = menu.currentlySnappedComponent;
        if (parts.Count > 0)
            _bridge.Say(string.Join(". ", parts));
    }

    private static string DescribeNeeds(JunimoNoteMenu menu)
    {
        Bundle bundle = menu.currentPageBundle;
        if (menu.purchaseButton is not null)
            return $"Costs {bundle.ingredients.Last().stack} gold";

        var open = new List<string>();
        for (int i = 0; i < bundle.ingredients.Count && i < menu.ingredientList.Count; i++)
        {
            BundleIngredientDescription ingredient = bundle.ingredients[i];
            if (!ingredient.completed)
                open.Add($"{ingredient.stack} {QualityName(ingredient.quality)}{menu.ingredientList[i].hoverText}");
        }
        int left = bundle.numberOfIngredientSlots - (bundle.ingredients.Count - open.Count);
        return $"Needs {(left < open.Count ? $"any {left} of " : "")}{string.Join(", ", open)}";
    }

    private static string DescribeFocus(JunimoNoteMenu menu, ClickableComponent focus)
    {
        if (focus == menu.backButton)
            return "Back button";
        if (focus == menu.purchaseButton)
            return $"Purchase button, {menu.currentPageBundle.ingredients.Last().stack} gold";

        int slot = menu.ingredientSlots.FindIndex(p => p == focus);
        if (slot >= 0)
            return $"Donation slot {slot + 1} of {menu.ingredientSlots.Count}, {(focus.item is null ? "empty" : Describe(focus.item))}";

        int needed = menu.ingredientList.FindIndex(p => p == focus);
        if (needed >= 0 && needed < menu.currentPageBundle.ingredients.Count)
        {
            BundleIngredientDescription ingredient = menu.currentPageBundle.ingredients[needed];
            return $"{(ingredient.completed ? "Already donated" : "Needed")}, {ingredient.stack} {QualityName(ingredient.quality)}{menu.ingredientList[needed].hoverText}";
        }

        int index = menu.inventory.inventory.IndexOf(focus);
        if (index < 0)
            return focus.name;
        Item? item = index < menu.inventory.actualInventory.Count ? menu.inventory.actualInventory[index] : null;
        if (item is null)
            return index < Game1.player.MaxItems ? "Empty slot" : "Locked slot";
        return $"{Describe(item)}, {(menu.inventory.highlightMethod(item) ? Shortage(menu, item) ?? "can be donated" : "not needed")}";
    }

    /// <summary>What to say if the player has too few of a needed item, else null. The game only accepts it if all their stacks add up to enough.</summary>
    private static string? Shortage(JunimoNoteMenu menu, Item item)
    {
        Bundle bundle = menu.currentPageBundle;
        int index = bundle.GetBundleIngredientDescriptionIndexForItem(item);
        if (index < 0)
            return null;

        BundleIngredientDescription ingredient = bundle.ingredients[index];
        int total = Game1.player.Items.Append(menu.heldItem).Append(menu.partialDonationItem)
            .Where(p => p is not null && bundle.IsValidItemForThisIngredientDescription(p, ingredient))
            .Sum(p => p!.Stack);
        return total < ingredient.stack ? $"not enough, {ingredient.stack} needed" : null;
    }

    private static bool IsSlot(JunimoNoteMenu menu, ClickableComponent? focus) => menu.ingredientSlots.Any(p => p == focus);

    private static string Describe(Item item) => $"{(item.Stack > 1 ? $"{item.Stack} " : "")}{QualityName(item.Quality)}{item.DisplayName}";

    private static string QualityName(int quality) => quality switch
    {
        0 => "",
        1 => "silver ",
        2 => "gold ",
        _ => "iridium "
    };
}
