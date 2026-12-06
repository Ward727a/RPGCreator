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
using RPGCreator.SDK.Services.Map;

namespace RPGCreator.RuntimeLib.ECS.Components;

public struct MapCollisionGridComponent
{
    public int Width;
    public int Height;
    public int CellSize;

    /// <summary>
    /// Pre-calculated world-space collision rectangles for each cell (index = x + y * Width).
    /// </summary>
    public List<Rectangle>?[] CellRects;

    /// <summary>
    /// Override mode per cell (used by the Editor overlay to color ForceSolid in red and ForcePassable in green).
    /// </summary>
    public CollisionOverrideType[] CellOverrides;

    /// <summary>
    /// Hash/version used to detect when layers changed in the Editor.
    /// </summary>
    public int LastBuiltHash;

    public readonly bool Intersects(Rectangle worldBox)
    {
        if (CellRects == null || Width <= 0 || Height <= 0 || CellSize <= 0)
            return false;

        int minX = Math.Clamp((int)MathF.Floor((float)worldBox.Left / CellSize), 0, Width - 1);
        int maxX = Math.Clamp((int)MathF.Floor((float)(worldBox.Right - 1) / CellSize), 0, Width - 1);
        int minY = Math.Clamp((int)MathF.Floor((float)worldBox.Top / CellSize), 0, Height - 1);
        int maxY = Math.Clamp((int)MathF.Floor((float)(worldBox.Bottom - 1) / CellSize), 0, Height - 1);

        for (int cy = minY; cy <= maxY; cy++)
        {
            int rowOffset = cy * Width;
            for (int cx = minX; cx <= maxX; cx++)
            {
                var rects = CellRects[rowOffset + cx];
                if (rects == null) continue;

                for (int i = 0; i < rects.Count; i++)
                {
                    if (worldBox.Intersects(rects[i]))
                        return true;
                }
            }
        }

        return false;
    }
}
