namespace StardewAccessGamepad;

/// <summary>Subset of stardew_access.IStardewAccessApi. Signatures must match exactly for SMAPI's proxy.</summary>
public interface IStardewAccessApi
{
    bool Say(string text, bool interrupt);
}
