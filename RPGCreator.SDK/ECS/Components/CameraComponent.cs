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
using Microsoft.Xna.Framework;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.SDK.ECS.Components;

public struct CameraComponent
{
    public bool IsActive = false;
    
    public float Rotation = 0.0f;
    public float Zoom = 1.0f;
    public Vector2 ViewportSize;
    
    public Vector2 Offset = Vector2.Zero; 

    public bool IsFollowingEntity = false;
    
    public Entity FollowedEntity = Entity.Null; 

    public Matrix ViewMatrix = Matrix.Identity;
    public Rectangle BoundingBox = Rectangle.Empty;

    public CameraComponent(Vector2 viewportSize)
    {
        ViewportSize = viewportSize;
    }
    
    public Vector2 Origin => new(ViewportSize.X * 0.5f, ViewportSize.Y * 0.5f);
    
    public static Matrix GetViewMatrix(in CameraComponent camera, in TransformComponent transform)
    {
        var origin = new Vector3(MathF.Round(camera.Origin.X), MathF.Round(camera.Origin.Y), 0f);
        var camX = MathF.Round(transform.Position.X);
        var camY = MathF.Round(transform.Position.Y);

        return 
            Matrix.CreateTranslation(new Vector3(-camX, -camY, 0f)) *
        
            Matrix.CreateTranslation(new Vector3(-origin.X, -origin.Y, 0f)) *
        
            Matrix.CreateRotationZ(camera.Rotation) *
        
            Matrix.CreateScale(camera.Zoom, camera.Zoom, 1f) *
        
            Matrix.CreateTranslation(origin);
    }
}