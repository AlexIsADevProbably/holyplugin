using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;

namespace Mayhem;

public static class CustomEffectDisplay
{
    public static readonly List<Func<Player, string>> Providers = new();
}