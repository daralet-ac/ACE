namespace ACE.Server.Entity;

public enum EsperThawPhase
{
    None,

    /// <summary>
    /// The Gelidites come for the fires: players choose which to hold
    /// </summary>
    Defence,

    /// <summary>
    /// The Firestorm stands on the highest peak
    /// </summary>
    Firestorm,
}

/// <summary>
/// One run of the Thaw, from the fourteenth fire to the Firestorm's end. Holds no game objects: EsperMountains drives it.
/// </summary>
public class EsperThaw
{
    /// <summary>
    /// Held fires that make the Firestorm weakest, and middling
    /// </summary>
    public const int HeldForWeakest = 8;
    public const int HeldForMiddling = 4;

    private readonly double _firestormSeconds;
    private double _phaseEnds;

    public EsperThawPhase Phase { get; private set; } = EsperThawPhase.Defence;

    /// <summary>
    /// How strong the Firestorm rose, 1 to 3. 0 before it does.
    /// </summary>
    public int Strength { get; private set; }

    public EsperThaw(double now, double defenceSeconds, double firestormSeconds)
    {
        _firestormSeconds = firestormSeconds;
        _phaseEnds = now + defenceSeconds;
    }

    /// <summary>
    /// Whether the mountain may wake: every fire burns, it isn't warm already, and it has rested since the last time
    /// </summary>
    public static bool CanStart(int fires, bool warm, long now, long restsUntil) =>
        fires >= EsperMountains.FireCount && !warm && now >= restsUntil;

    public static int GetStrength(long held) =>
        held >= HeldForWeakest ? 1
        : held >= HeldForMiddling ? 2
        : 3;

    /// <summary>
    /// Moves on when it's time. True if it did.
    /// </summary>
    /// <param name="held">How many fires were held so far</param>
    public bool Tick(double now, long held)
    {
        if (Phase == EsperThawPhase.None || now < _phaseEnds && !(Phase == EsperThawPhase.Defence && held >= EsperMountains.FireCount))
        {
            return false;
        }

        if (Phase == EsperThawPhase.Defence)
        {
            Strength = GetStrength(held);
            Phase = EsperThawPhase.Firestorm;
            _phaseEnds = now + _firestormSeconds;
        }
        else
        {
            Phase = EsperThawPhase.None;
        }

        return true;
    }
}
