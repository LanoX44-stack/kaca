namespace Kaca.Core.Game;

/// <summary>Nastavitve posamezne igre, ki jih uporabljajo jedro in adapterji.</summary>
public sealed record GameConfig(int Seed, bool AsciiMode = false, TimeProvider? TimeProvider = null);
