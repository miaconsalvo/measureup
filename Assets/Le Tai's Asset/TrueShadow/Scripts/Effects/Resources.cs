// Copyright (c) Le Loc Tai <leloctai.com> . All rights reserved. Do not redistribute.

using UnityEngine;

namespace LeTai.Effects
{
public static class Resources
{
    static        Texture2D blueNoise;
    public static Texture2D BLUE_NOISE => blueNoise ??= UnityEngine.Resources.Load<Texture2D>("True Shadow Blue Noise");
}
}