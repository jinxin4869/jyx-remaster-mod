using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public struct GridPoint : IEquatable<GridPoint>
    {
        public readonly int X;
        public readonly int Y;

        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridPoint other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPoint && Equals((GridPoint)obj);
        }

        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }
    }

    /// <summary>
    /// Weighted Dijkstra solver for the 11x4 tactical battlefield grid.
    /// Fixes the vanilla unweighted BFS bug where entering an enemy-adjacent ZOC tile (cost 2)
    /// could mark a destination visited and prematurely block a cheaper cost-1 route.
    /// </summary>
    public static class MoveRangeSolver
    {
        public const int DefaultWidth = 11;
        public const int DefaultHeight = 4;

        private static readonly int[] DirX = { 1, 0, -1, 0 };
        private static readonly int[] DirY = { 0, 1, 0, -1 };

        public static List<GridPoint> ComputeReachable(
            int startX,
            int startY,
            int moveAbility,
            bool ignoreEnemyZoc,
            Func<int, int, bool> isEmptyTile,
            Func<int, int, bool> hasEnemyAt,
            int width = DefaultWidth,
            int height = DefaultHeight)
        {
            List<GridPoint> reachable = new List<GridPoint>();
            if (startX < 0 || startX >= width || startY < 0 || startY >= height)
            {
                return reachable;
            }

            int[,] bestCost = new int[width, height];
            bool[,] settled = new bool[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    bestCost[x, y] = int.MaxValue;
                }
            }

            bestCost[startX, startY] = 0;

            // Grid is only 11x4 (44 tiles), so linear min-extraction has zero heap allocation overhead.
            while (true)
            {
                int curX = -1;
                int curY = -1;
                int curCost = int.MaxValue;

                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (!settled[x, y] && bestCost[x, y] < curCost)
                        {
                            curCost = bestCost[x, y];
                            curX = x;
                            curY = y;
                        }
                    }
                }

                if (curX < 0 || curCost > moveAbility)
                {
                    break;
                }

                settled[curX, curY] = true;
                reachable.Add(new GridPoint(curX, curY));

                for (int d = 0; d < 4; d++)
                {
                    int nx = curX + DirX[d];
                    int ny = curY + DirY[d];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height || settled[nx, ny])
                    {
                        continue;
                    }

                    if (!isEmptyTile(nx, ny))
                    {
                        continue;
                    }

                    int stepCost = 1;
                    if (!ignoreEnemyZoc)
                    {
                        for (int e = 0; e < 4; e++)
                        {
                            int ex = nx + DirX[e];
                            int ey = ny + DirY[e];
                            if (ex >= 0 && ex < width && ey >= 0 && ey < height && hasEnemyAt(ex, ey))
                            {
                                stepCost = 2;
                                break;
                            }
                        }
                    }

                    int nextCost = curCost + stepCost;
                    if (nextCost <= moveAbility && nextCost < bestCost[nx, ny])
                    {
                        bestCost[nx, ny] = nextCost;
                    }
                }
            }

            return reachable;
        }
    }
}
