using System;
using System.Collections.Generic;
using UnityEngine;

// A tiny global list of "things that have happened" in the world, by name, e.g. "clock_solved".
// Any script can raise a flag with one line; NPCDialogue reads them to decide what to say.
// Static, so it survives scene loads (Level_1 -> Level_2) but is NOT saved to disk.
public static class DialogueFlags
{
    private static readonly HashSet<string> flags = new HashSet<string>();

    // Fired once when a flag goes from "not set" to "set". The "!" icon will listen to this.
    public static event Action<string> FlagSet;

    public static bool IsSet(string flag)
    {
        return !string.IsNullOrWhiteSpace(flag) && flags.Contains(flag);
    }

    public static void Set(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag)) return;

        // Add() returns false if it was already there, so listeners hear about each flag only once.
        if (flags.Add(flag)) FlagSet?.Invoke(flag);
    }

    public static void Clear(string flag)
    {
        if (!string.IsNullOrWhiteSpace(flag)) flags.Remove(flag);
    }

    public static void ClearAll()
    {
        flags.Clear();
    }

    // Statics survive entering Play Mode when Domain Reload is off, so start every Play session empty.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        flags.Clear();
        FlagSet = null;
    }
}
