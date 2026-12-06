// RPG Creator - Open-source RPG Engine.
// (c) 2026 Ward
// 
// This file is part of RPG Creator and is distributed under the Apache 2.0 License.
// You are free to use, modify, and distribute this file under the terms of the Apache 2.0 License.
// See LICENSE for details.
// 
// ---
// 
// Ce fichier fait partie de RPG Creator et est distribué sous licence Apache 2.0.
// Vous êtes libre de l'utiliser, de le modifier et de le distribuer sous les termes de la licence Apache 2.0.
// Voir LICENSE pour plus de détails.
// 
// Contact:
// => Mail: Ward727a@gmail.com
//    Please use this object: "RPG Creator [YourObject]"
// => Discord: ward727
// 
// For urgent inquiries, sending both an email and a message on Discord is highly recommended for a quicker response.

using Microsoft.Xna.Framework;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.SDK.ActorFeatures;

/// <summary>
/// Context passed to <see cref="IActorFeatureDrawer.DrawViewport"/> allowing any feature or plugin
/// to draw and interactively manipulate 2D shapes (boxes, anchor points, circles) in the CharacterEditor viewport.
/// </summary>
public interface IActorViewportContext
{
    /// <summary>
    /// True if this feature is currently the selected item in the CharacterEditor's left hierarchy.
    /// </summary>
    bool IsFeatureSelected { get; }

    /// <summary>
    /// Current zoom factor of the 2D viewport.
    /// </summary>
    float Zoom { get; }

    /// <summary>
    /// Draws a box in actor-local pixel coordinates (where 0,0 is the top-left of the actor's base tile).
    /// If <paramref name="allowInteraction"/> is true, the user can move and resize its 4 edges with the mouse.
    /// Returns true if <paramref name="localBounds"/> was modified by mouse dragging.
    /// </summary>
    bool DrawInteractiveBox(
        int boxId,
        ref Rectangle localBounds,
        Vector4 color,
        string? label = null,
        bool allowInteraction = true,
        bool allowResize = true);

    /// <summary>
    /// Draws a circle in actor-local pixel coordinates (e.g., for perception/hearing/light radius).
    /// </summary>
    void DrawCircle(Vector2 localCenter, float radiusPixels, Vector4 color, string? label = null);
    
    Vector2 LocalToScreen(Vector2 localPos);
}