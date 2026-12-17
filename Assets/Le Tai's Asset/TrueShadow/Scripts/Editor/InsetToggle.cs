// Copyright (c) Le Loc Tai <leloctai.com> . All rights reserved. Do not redistribute.

using UnityEditor;
using UnityEngine;

namespace LeTai.TrueShadow.Editor
{
[CustomPropertyDrawer(typeof(InsetToggleAttribute))]
public class InsetToggle : InlineToolbar
{
    static Texture[] textures;

    protected override Texture[] Textures => textures ??= new[] {
        Utility.FindEditorResource<Texture>("Outer Shadow"),
        Utility.FindEditorResource<Texture>("Inner Shadow"),
    };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return Textures[0].height + 4;
    }
}
}