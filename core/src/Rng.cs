namespace Cardomancer.Core;

/// <summary>Deterministic random generator. The full state is one ulong, saved in the game state.</summary>
public static class Rng
{
    private const ulong NonZeroFallback = 0x9E3779B97F4A7C15UL;

    public static ulong NormalizeSeed(ulong seed) => seed == 0 ? NonZeroFallback : seed;

    public static ulong NextState(GameState state)
    {
        ulong x = state.RngState == 0 ? NonZeroFallback : state.RngState;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        state.RngState = x;
        return x * 2685821657736338717UL;
    }

    public static int Range(GameState state, int maxExclusive)
    {
        if (maxExclusive <= 0) return 0;
        return (int)((NextState(state) >> 11) % (ulong)maxExclusive);
    }

    public static void Shuffle<T>(GameState state, IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Range(state, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
