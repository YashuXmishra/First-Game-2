using UnityEngine;

namespace BubbleShooter
{
    public struct CellSpec
    {
        public bool occupied;
        public BubbleColor color;
        public PowerType power;
        public ObstacleType obstacle;
    }

    /// <summary>
    /// Generates the 10 visibly distinct starting board layouts AND level-specific
    /// row patterns for subsequent ceiling drops.
    /// </summary>
    public static class RowPatternGenerator
    {
        /// <summary>
        /// Builds a 2D starting layout [row, col] tailored to the LevelConfig's PatternType.
        /// </summary>
        public static CellSpec[,] GenerateStartingBoard(LevelConfig level, int maxCols, int parityOffset)
        {
            int rows = level.startingRows;
            CellSpec[,] board = new CellSpec[rows, maxCols];
            int colors = Mathf.Clamp(level.colorCount, 3, 6);

            for (int r = 0; r < rows; r++)
            {
                int colsInRow = (((r + parityOffset) % 2) == 1) ? maxCols - 1 : maxCols;
                for (int c = 0; c < colsInRow; c++)
                {
                    board[r, c] = EvaluatePatternCell(level, r, c, rows, colsInRow, colors);
                }
            }

            return board;
        }

        /// <summary>
        /// Generates a single new top row matching the level's pattern style (not pure random).
        /// </summary>
        public static CellSpec[] GenerateDropRow(LevelConfig level, int colsInRow, int dropIndex)
        {
            CellSpec[] row = new CellSpec[colsInRow];
            int colors = Mathf.Clamp(level.colorCount, 3, 6);

            for (int c = 0; c < colsInRow; c++)
            {
                CellSpec spec = EvaluatePatternCell(level, dropIndex, c, level.startingRows, colsInRow, colors);
                // Keep drop rows mostly filled so the board stays cohesive
                if (!spec.occupied && Random.value < 0.7f)
                {
                    spec.occupied = true;
                    spec.color = (BubbleColor)((c + dropIndex) % colors);
                }
                row[c] = spec;
            }

            return row;
        }

        private static CellSpec EvaluatePatternCell(
            LevelConfig level,
            int r,
            int c,
            int totalRows,
            int colsInRow,
            int colors)
        {
            CellSpec spec = new CellSpec { occupied = true };
            float centerCol = (colsInRow - 1) * 0.5f;
            float centerRow = (totalRows - 1) * 0.5f;
            float dc = Mathf.Abs(c - centerCol);
            float dr = Mathf.Abs(r - centerRow);

            switch (level.patternType)
            {
                case PatternType.HorizontalBands:
                    // Level 1: Clean horizontal colour bands
                    spec.color = (BubbleColor)(r % colors);
                    break;

                case PatternType.StripesWithGaps:
                    // Level 2: Vertical/diagonal stripes with intentional gaps
                    if ((c + r) % 5 == 4) spec.occupied = false;
                    spec.color = (BubbleColor)((c / 2) % colors);
                    break;

                case PatternType.Checkerboard:
                    // Level 3: Alternating 4-colour checkerboard
                    spec.color = (BubbleColor)(((r * 2) + (c % 2)) % colors);
                    break;

                case PatternType.HollowPyramid:
                    // Level 4: Pyramid silhouette with a hollow centre
                    float halfWidth = 1.5f + r * 0.85f;
                    bool inPyramid = dc <= halfWidth;
                    bool hollowCore = r >= 1 && r <= totalRows - 2 && dc <= 1.2f;
                    spec.occupied = inPyramid && !hollowCore;
                    spec.color = (BubbleColor)((r + Mathf.FloorToInt(dc)) % colors);
                    break;

                case PatternType.DiamondRings:
                    // Level 5: Concentric diamond colour rings
                    float manhattan = dc / 1.1f + dr;
                    spec.occupied = manhattan <= (totalRows * 0.85f);
                    spec.color = (BubbleColor)(Mathf.FloorToInt(manhattan) % colors);
                    break;

                case PatternType.WaveZigZag:
                    // Level 6: Diagonal zig-zag wave bands
                    int wave = Mathf.FloorToInt(c + Mathf.Sin(r * 1.1f) * 2f + 10f);
                    spec.color = (BubbleColor)(wave % colors);
                    break;

                case PatternType.Spiral:
                    // Level 7: Outside-in spiral rings based on distance from edge
                    int layer = Mathf.Min(Mathf.Min(r, totalRows - 1 - r), Mathf.Min(c, colsInRow - 1 - c));
                    spec.color = (BubbleColor)((layer * 2 + (r + c) / 3) % colors);
                    break;

                case PatternType.DualClustersWithTraps:
                    // Level 8: Two distinct side clusters with a gap in the middle + lower trap anchors
                    bool centerGap = dc < 1.1f && r < totalRows - 1;
                    spec.occupied = !centerGap;
                    int sideOffset = c < centerCol ? 0 : 2;
                    spec.color = (BubbleColor)((r + sideOffset) % colors);
                    break;

                case PatternType.HeartWithLocks:
                    // Level 9: Dense heart/arrow silhouette
                    float nx = (c - centerCol) / (colsInRow * 0.45f);
                    float ny = (centerRow - r) / (totalRows * 0.48f);
                    bool inHeart = (nx * nx + Mathf.Pow(ny - Mathf.Sqrt(Mathf.Abs(nx)) * 0.55f, 2f)) <= 0.95f;
                    spec.occupied = inHeart || r == 0;
                    spec.color = (BubbleColor)((Mathf.FloorToInt(dc) + r) % colors);
                    break;

                case PatternType.BossSymmetry:
                default:
                    // Level 10: Symmetrical 6-colour boss fortress
                    int symC = Mathf.RoundToInt(dc);
                    spec.occupied = !(r == totalRows - 1 && symC == 0);
                    spec.color = (BubbleColor)((symC + r * 2) % colors);
                    break;
            }

            if (!spec.occupied) return spec;

            // Assign Obstacles based on level probabilities (keep row 0 mostly clear of Locked so board stays fair)
            float roll = Random.value;
            if (r > 0 && level.bombTrapChance > 0f && roll < level.bombTrapChance)
            {
                spec.obstacle = ObstacleType.BombTrap;
            }
            else if (r > 0 && level.lockedChance > 0f && roll < level.bombTrapChance + level.lockedChance)
            {
                spec.obstacle = ObstacleType.Locked;
            }
            else if (level.stoneChance > 0f && roll < level.bombTrapChance + level.lockedChance + level.stoneChance)
            {
                spec.obstacle = ObstacleType.Stone;
            }
            else if (r > 0 && level.movingChance > 0f && roll < level.bombTrapChance + level.lockedChance + level.stoneChance + level.movingChance)
            {
                spec.obstacle = ObstacleType.Moving;
            }
            else if (level.powerUpChance > 0f && Random.value < level.powerUpChance)
            {
                spec.power = (PowerType)Random.Range(1, 7);
            }

            return spec;
        }
    }
}
