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

using Arch.Core;
using Fluxor;
using Microsoft.Xna.Framework;
using RPGCreator.SDK.Assets.Tileset;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Scenes;

namespace RPGCreator.SDK.Services.Map;

public enum CollisionOverrideType : byte
{
    /// <summary>
    /// Uses the collision rectangles defined in the underlying Tilesets / AutoTiles.
    /// </summary>
    Default = 0,

    /// <summary>
    /// Forces the entire map cell to be solid (blocks movement).
    /// </summary>
    ForceSolid = 1,

    /// <summary>
    /// Forces the entire map cell to be passable (ignores underlying Tileset collisions).
    /// </summary>
    ForcePassable = 2
}

public struct CollisionCellData(CollisionOverrideType overrideType)
{
    public CollisionOverrideType OverrideType { get; set; } = overrideType;

    public static CollisionCellData Empty => new(CollisionOverrideType.Default);
}

[LayerType("rpgc", "layer_type", "collision_layer", DisplayName = "Collision Layer")]
public class CollisionLayer(IDispatcher dispatcher) : MapLayer<CollisionCellData>
{
    public override void Remove(Point gridPos)
    {
        if (!IsValid(gridPos)) return;

        Tiles[GetIndex(gridPos)] = CollisionCellData.Empty;

        if (!IsPhantom)
            dispatcher.Dispatch(new SceneStateActions.MapModified());
    }

    public override bool Has(Point gridPos)
    {
        if (!IsValid(gridPos)) return false;

        return Tiles[GetIndex(gridPos)].OverrideType != CollisionOverrideType.Default;
    }

    public override void Add(Point gridPos, in CollisionCellData obj)
    {
        if (!IsValid(gridPos)) return;

        Tiles[GetIndex(gridPos)] = obj;

        if (!IsPhantom)
            dispatcher.Dispatch(new SceneStateActions.MapModified());
    }

    public override CollisionCellData Get(Point gridPos)
    {
        return !IsValid(gridPos) ? CollisionCellData.Empty : Tiles[GetIndex(gridPos)];
    }

    public override ReadOnlySpan<CollisionCellData> GetAll()
    {
        return Tiles.AsSpan();
    }

    public override void CreateEntityForEcs(World world)
    {
        if (world.IsAlive(LayerEntity))
            world.Destroy(LayerEntity);

        LayerEntity = world.Create(new CollisionLayerComponent(this), new LayerComponent(ZIndex, IsVisible));
    }

    /// <summary>
    /// Helper that transforms a tile-local collision rectangle into world coordinates, applying Horizontal/Vertical tile flips.
    /// </summary>
    public static Rectangle GetWorldCollisionRect(
        Point gridPos,
        TilesetDefinition tilesetDef,
        Rectangle localRect,
        TileFlipType flip)
    {
        int tw = tilesetDef.TileWidth;
        int th = tilesetDef.TileHeight;

        int rx = flip.HasFlag(TileFlipType.Horizontal)
            ? tw - (localRect.X + localRect.Width)
            : localRect.X;

        int ry = flip.HasFlag(TileFlipType.Vertical)
            ? th - (localRect.Y + localRect.Height)
            : localRect.Y;

        return new Rectangle(
            gridPos.X * tw + rx,
            gridPos.Y * th + ry,
            localRect.Width,
            localRect.Height);
    }
}
