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
using RPGCreator.RuntimeLib.ECS.Components;

namespace RPGCreator.RuntimeLib.Navigation;

public static class MapPathfinder
{
    private static readonly (int dx, int dy, int cost)[] CardinalDirs =
    [
        (0, -1, 10), // UP
        (1, 0, 10), // RIGHT
        (0, 1, 10), // DOWN
        (-1, 0, 10) // LEFT
    ];
    
    private static readonly (int dx, int dy, int cost)[] DiagonalDirs =
    [
        (0, -1, 10),  // Up
        (1, 0, 10),   // Right
        (0, 1, 10),   // Down
        (-1, 0, 10),  // Left
        (1, -1, 14),  // Up-Right
        (1, 1, 14),   // Down-Right
        (-1, 1, 14),  // Down-Left
        (-1, -1, 14)  // Up-Left
    ];

    public static bool TryFindPath(
        in MapCollisionGridComponent grid,
        Point startCell,
        Point goalCell,
        Rectangle actorLocalHitbox,
        bool allowDiagonal,
        List<Point> outPath,
        int maxSearchNodes = 512)
    {
        outPath.Clear();

        if (grid.Width <= 0 || grid.Height <= 0 || grid.CellSize <= 0)
            return false;

        if (startCell == goalCell)
            return true;

        if (!IsInBounds(in grid, goalCell) || !IsCellWalkable(in grid, goalCell, actorLocalHitbox))
            return false;
        
        var openQueue = new PriorityQueue<Point, int>();
        var camFrom = new Dictionary<Point, Point>();
        var gScore = new Dictionary<Point, int>{ [startCell] = 0};
        var closedSet = new HashSet<Point>();
        
        openQueue.Enqueue(startCell, Heuristic(startCell, goalCell));

        var dirs = allowDiagonal ? DiagonalDirs : CardinalDirs;
        int explored = 0;

        while (openQueue.Count > 0 && explored < maxSearchNodes)
        {
            Point current = openQueue.Dequeue();
            if(!closedSet.Add(current))
                continue;

            if (current == goalCell)
            {
                ReconstructPath(camFrom, startCell, goalCell, outPath);
                return true;
            }

            explored++;
            
            int currentG = gScore[current];

            for (int i = 0; i < dirs.Length; i++)
            {
                var (dx, dy, stepCost) = dirs[i];
                Point neighbor = new(current.X + dx, current.Y + dy);

                if (closedSet.Contains(neighbor) || !IsInBounds(in grid, neighbor))
                    continue;

                // Test the swept hitbox from 'current' to 'neighbor' so thin walls (e.g. 32x5) are never skipped!
                if (!CanStepBetweenCells(in grid, current, neighbor, actorLocalHitbox))
                    continue;

                // Prevent diagonal corner-cutting through adjacent walls
                if (dx != 0 && dy != 0)
                {
                    Point sideX = new(current.X + dx, current.Y);
                    Point sideY = new(current.X, current.Y + dy);
                    if (!CanStepBetweenCells(in grid, current, sideX, actorLocalHitbox) ||
                        !CanStepBetweenCells(in grid, current, sideY, actorLocalHitbox) ||
                        !CanStepBetweenCells(in grid, sideX, neighbor, actorLocalHitbox) ||
                        !CanStepBetweenCells(in grid, sideY, neighbor, actorLocalHitbox))
                    {
                        continue;
                    }
                }
            
                int tentativeG = currentG + stepCost;

                if (!gScore.TryGetValue(neighbor, out int existingG) || tentativeG < existingG)
                {
                    camFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    int fScore = tentativeG + Heuristic(neighbor, goalCell);
                    openQueue.Enqueue(neighbor, fScore);
                }
            }
        }

        return false;
    }
    
    

    public static bool CanStepBetweenCells(
        in MapCollisionGridComponent grid,
        Point fromCell,
        Point toCell,
        Rectangle actorLocalHitbox)
    {
        if (!IsInBounds(in grid, toCell))
            return false;

        Rectangle startBox = GetCellWorldHitbox(in grid, fromCell, actorLocalHitbox);
        Rectangle endBox = GetCellWorldHitbox(in grid, toCell, actorLocalHitbox);

        Rectangle sweptBox = Rectangle.Union(startBox, endBox);
        return !grid.Intersects(sweptBox);
    }

    public static bool IsCellWalkable(
        in MapCollisionGridComponent grid,
        Point cell,
        Rectangle actorLocalHitbox)
    {
        if (!IsInBounds(in grid, cell))
            return false;

        return !grid.Intersects(GetCellWorldHitbox(in grid, cell, actorLocalHitbox));
    }

    private static Rectangle GetCellWorldHitbox(
        in MapCollisionGridComponent grid,
        Point cell,
        Rectangle actorLocalHitbox)
    {
        int worldX = cell.X * grid.CellSize;
        int worldY = cell.Y * grid.CellSize;

        return actorLocalHitbox.Width > 0 && actorLocalHitbox.Height > 0
            ? new Rectangle(worldX + actorLocalHitbox.X, worldY + actorLocalHitbox.Y, actorLocalHitbox.Width, actorLocalHitbox.Height)
            : new Rectangle(worldX + 4, worldY + 4, grid.CellSize - 8, grid.CellSize - 8);
    }

    
    private static bool IsInBounds(in MapCollisionGridComponent grid, Point cell)
        => cell.X >= 0 && cell.X < grid.Width && cell.Y >= 0 && cell.Y < grid.Height;

    private static int Heuristic(Point a, Point b)
    {
        int dx = Math.Abs(a.X - b.X);
        int dy = Math.Abs(a.Y - b.Y);
        return 10 * (dx + dy);
    }

    private static void ReconstructPath(
        Dictionary<Point, Point> cameFrom,
        Point start,
        Point goal,
        List<Point> outPath)
    {
        Point curr = goal;
        while (curr != start)
        {
            outPath.Add(curr);
            curr = cameFrom[curr];
        }
        
        outPath.Reverse();
    }
}