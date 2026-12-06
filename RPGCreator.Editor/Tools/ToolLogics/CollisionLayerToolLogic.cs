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

using System.Collections.Generic;
using Fluxor;
using Microsoft.Xna.Framework;
using RPGCreator.SDK.Services.Map;
using RPGCreator.SDK.Tools;

namespace RPGCreator.Editor.Tools.ToolLogics;

[ToolLogic("rpgc://layer_type/collision_layer")]
public class CollisionLayerToolLogic(IState<CollisionLayerToolState> state, IDispatcher dispatcher) : IToolLogic
{
    public IReadOnlyList<Point> Apply(IMapLayer targetLayer, Point gridPos, bool forPhantom = false)
    {
        if (targetLayer is not CollisionLayer collisionLayer)
            return [];

        collisionLayer.Add(gridPos, new CollisionCellData(state.Value.SelectedOverride));
        return [gridPos];
    }

    public void Erase(IMapLayer targetLayer, Point gridPos, bool forPhantom = false)
    {
        if (targetLayer is not CollisionLayer collisionLayer)
            return;

        collisionLayer.Remove(gridPos);
    }

    public void Pick(IMapLayer targetLayer, Point gridPos)
    {
        if (targetLayer is not CollisionLayer collisionLayer || !collisionLayer.Has(gridPos))
            return;

        var mode = collisionLayer.Get(gridPos).OverrideType;
        dispatcher.Dispatch(new CollisionLayerToolActions.SetOverrideType(mode));
    }

    public void UpdateState()
    {
    }
}