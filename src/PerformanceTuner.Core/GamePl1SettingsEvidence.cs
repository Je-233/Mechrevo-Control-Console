namespace PerformanceTuner.Core;

public sealed record GamePl1SettingsEvidence(GamePl1Observation Before, GamePl1Observation Applied)
{
    public bool Verified =>
        Before is { Phase: "before", ReadError: null or "", Window: { Values: { Pl1: 80, Pl2: 80, Pl4: 165 } } beforeWindow }
        && Applied is { Phase: "applied", ReadError: null or "", Window: { Values: { Pl1: 75, Pl2: 80, Pl4: 165 } } appliedWindow }
        && !string.IsNullOrWhiteSpace(beforeWindow.Id) && beforeWindow.Id == appliedWindow.Id
        && Before.Firmware == beforeWindow.Values && Applied.Firmware == appliedWindow.Values;
}
